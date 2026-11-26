import fs from 'node:fs';
import path from 'node:path';
import http from 'node:http';
import crypto from 'node:crypto';
import {spawn} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import {store,jobsRoot,jobFile,read,atomic,safeId,inside,alive,preset,settings,unityReadiness,ordinaryCheck} from './core.mjs';
import {createJob,runJob} from './worker.mjs';
import {waveResults,stageAttempts} from './stages.mjs';
import {compareJobs} from './compare.mjs';
import {rebuildJobReports} from './reports.mjs';

const here=path.dirname(fileURLToPath(import.meta.url));
if(process.argv[2]==='worker'){await runJob(safeId(process.argv[3]));process.exit(0);}
if(process.argv[2]==='run'){const job=createJob(read(process.argv[3]));console.log('Job: '+job.id);await runJob(job.id);console.log(read(jobFile(job.id)).status);process.exit(read(jobFile(job.id)).status==='completed'?0:1);}
if(process.argv[2]==='rebuild-reports'){await rebuildJobReports(safeId(process.argv[3]));process.exit(0);}
const token=crypto.randomBytes(32).toString('hex'),port=Number(process.env.BALANCE_LAB_PORT||8877);
let checkingLaunch=false;
function launch(id){
 const job=read(jobFile(id));if(job.schema!==2)throw Error('Архивные запуски доступны для просмотра.');if(job.status==='completed')throw Error('Завершённый эксперимент неизменяем; создай новый');
 const lock=path.join(store,'worker.lock');if(fs.existsSync(lock)&&alive(read(lock).pid))throw Error('Уже идёт эксперимент');
 if(job.pid&&alive(job.pid))throw Error('Эта задача уже работает');
 const stop=path.join(path.dirname(jobFile(id)),'stop.request');if(fs.existsSync(stop))fs.unlinkSync(stop);
 job.status='queued';atomic(jobFile(id),job);
 const workerLogPath=path.join(path.dirname(jobFile(id)),'worker.log');
 const workerLog=fs.openSync(workerLogPath,'a');
 let child;
 try {
  child=spawn(process.execPath,[fileURLToPath(import.meta.url),'worker',id],{cwd:here,windowsHide:true,stdio:['ignore','ignore',workerLog],detached:false,env:process.env});
 } finally { fs.closeSync(workerLog); }
 child.once('exit',(code,signal)=>{
  if(code===0) return;
  const message=new Date().toISOString()+' Worker '+id+' exited: '+(signal || 'code '+code);
  try { fs.appendFileSync(workerLogPath,'\n'+message+'\n'); }
  catch(error) { console.error(message,error.message); }
 });
 child.on('error',error=>{const failed=read(jobFile(id));failed.status='failed';failed.error=error.message;atomic(jobFile(id),failed);});
 job.pid=child.pid;atomic(jobFile(id),job);return job;
}
function listJobs(){return fs.readdirSync(jobsRoot).flatMap(id=>{try{const job=read(jobFile(id));if(['preflight','sampling','evaluating','learning','publishing','queued'].includes(job.status)&&job.pid&&!alive(job.pid)){job.status='interrupted';job.error='Процесс прерван. Завершённые кампании сохранены; возобновление повторит незавершённую.';atomic(jobFile(id),job);}return[job];}catch{return[];}}).sort((a,b)=>b.createdAt.localeCompare(a.createdAt));}
function send(res,status,value){res.writeHead(status,{'Content-Type':'application/json; charset=utf-8','Cache-Control':'no-store'});res.end(JSON.stringify(value));}
async function body(req){let data='';for await(const chunk of req){data+=chunk;if(data.length>64_000)throw Error('Слишком большой запрос');}return JSON.parse(data||'{}');}
const server=http.createServer(async(req,res)=>{
 try{
  if(req.headers.host!==`127.0.0.1:${port}`)return send(res,403,{error:'Локальный адрес не совпадает'});
  const url=new URL(req.url,`http://127.0.0.1:${port}`);
  if(req.method==='GET'&&url.pathname==='/'){res.writeHead(200,{'X-SkillTree-Balance-Lab':'3','Content-Type':'text/html; charset=utf-8','Cache-Control':'no-store','Content-Security-Policy':"default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'"});return res.end(fs.readFileSync(path.join(here,'index.html'),'utf8').replace('__TOKEN__',token));}
  if(req.method==='GET'&&['/launcher.css','/launcher.js','/results.js','/stages.js','/behaviors.mjs'].includes(url.pathname)){
   res.writeHead(200,{'Content-Type':url.pathname.endsWith('.css')?'text/css; charset=utf-8':'text/javascript; charset=utf-8','Cache-Control':'no-cache'});
   return res.end(fs.readFileSync(path.join(here,url.pathname.slice(1))));
  }
  if(req.method==='GET'&&url.pathname.startsWith('/files/')){
   const parts=decodeURIComponent(url.pathname.slice(7)).split('/');safeId(parts[0]);const root=path.dirname(jobFile(parts.shift())),file=inside(root,parts.join('/'));
   const real=fs.realpathSync(file);if(!real.startsWith(fs.realpathSync(root)+path.sep)||!fs.statSync(real).isFile())throw Error('Недоступный файл');
   const ext=path.extname(real);if(!['.html','.md','.json','.gz'].includes(ext))throw Error('Недоступный тип файла');
   res.writeHead(200,{'Content-Type':ext==='.html'?'text/html; charset=utf-8':ext==='.json'?'application/json':'application/octet-stream','X-Content-Type-Options':'nosniff'});fs.createReadStream(real).pipe(res);return;
  }
  if(!url.pathname.startsWith('/api/'))return send(res,404,{error:'Не найдено'});
  if(req.headers['x-lab-token']!==token)return send(res,403,{error:'Недействительный ключ локального приложения'});
  if(req.method==='GET'&&url.pathname==='/api/state'){
   const saved=path.join(store,'last-settings.json');
   const previous=fs.existsSync(saved)?read(saved):{locations:2,runsPerStrategy:1,maxAttemptsPerStage:1,maxWaveSeconds:60};
   const defaults=settings({...previous,mode:undefined,policy:undefined,modelId:undefined});
   const jobs=listJobs().map(j=>({
    id:j.id,schema:j.schema,createdAt:j.createdAt,status:j.status,config:j.config,completed:j.completed,total:j.total,
    viewer:j.viewer,error:j.error,current:j.current,lastMessage:j.lastMessage,summary:j.summary,
    comparable:ordinaryCheck(j),series:j.epochs.map(e=>({count:e.episodes.filter(Boolean).length,viewer:e.viewer}))
   }));
   const base=preset();
   return send(res,200,{jobs,strategies:base.strategies,locations:base.locationIds,defaults});
  }
  if(req.method!=='POST')return send(res,405,{error:'Недопустимый метод'});
  if(req.headers.origin&&req.headers.origin!==`http://127.0.0.1:${port}`)return send(res,403,{error:'Внешний сайт не может запускать эксперименты'});
  const input=await body(req);
  if(url.pathname==='/api/waves')return send(res,200,waveResults(input.jobId,input.series));
  if(url.pathname==='/api/attempts')return send(res,200,stageAttempts(input));
  if(url.pathname==='/api/settings'){const config=settings(input);atomic(path.join(store,'last-settings.json'),config);return send(res,200,{saved:true});}
  if(url.pathname==='/api/start'||url.pathname==='/api/resume'){
   const busy=listJobs().some(j=>['queued','preflight','sampling','evaluating','learning','publishing'].includes(j.status)&&j.pid&&alive(j.pid));
   const lock=path.join(store,'worker.lock');
   if(checkingLaunch||busy||(fs.existsSync(lock)&&alive(read(lock).pid)))return send(res,409,{error:'Уже идёт запуск. Его прогресс доступен в истории.'});
   checkingLaunch=true;
   try {
    const readiness=await unityReadiness();
    if(!readiness.ready)return send(res,409,{error:readiness.message,readiness});
    const id=url.pathname==='/api/start'?createJob(input).id:safeId(input.id);
    return send(res,200,launch(id));
   } finally {checkingLaunch=false;}
  }
  if(url.pathname==='/api/stop'){const job=read(jobFile(input.id));if(job.status==='completed')throw Error('Эксперимент уже завершён');atomic(path.join(path.dirname(jobFile(input.id)),'stop.request'),'stop');return send(res,200,{requested:true});}
  if(url.pathname==='/api/compare')return send(res,200,compareJobs(safeId(input.left),safeId(input.right)));
  if(url.pathname==='/api/preflight')return send(res,200,await unityReadiness());
  send(res,404,{error:'Не найдено'});
 }catch(error){send(res,400,{error:error.message});}
});
server.on('error',error=>{console.error(error.message);process.exit(1);});
server.listen(port,'127.0.0.1',()=>console.log(`Balance Lab: http://127.0.0.1:${port}`));
