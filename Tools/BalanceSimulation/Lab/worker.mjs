import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {toolsRoot,store,jobFile,read,atomic,episodeReport,publishedEpisode,safeId,settings,preset,fingerprint,digest,runtime,execute,alive,aggregate,unityReadiness} from './core.mjs';
import {loadStageEntry} from './stages.mjs';
import {publishEpoch,recoverEpisode} from './reports.mjs';
import {variants,variantLabel} from './behaviors.mjs';

export function createJob(input){const config=settings(input),id=new Date().toISOString().replace(/[-:.TZ]/g,'').slice(0,17)+'-'+crypto.randomUUID().slice(0,8);const job={schema:2,id,createdAt:new Date().toISOString(),status:'queued',config,epochs:[],completed:0,total:variants(config).length*config.runsPerStrategy,error:null};atomic(jobFile(id),job);return job;}
const lock=path.join(store,'worker.lock');
function acquire(id){try{fs.writeFileSync(lock,JSON.stringify({pid:process.pid,id}),{flag:'wx'});}catch(error){if(fs.existsSync(lock)&&!alive(read(lock).pid)){fs.unlinkSync(lock);return acquire(id);}throw Error('Другой эксперимент уже использует Unity. Дождись завершения или останови его.');}}
export async function runJob(id){
 acquire(id);let job=read(jobFile(id));const root=path.dirname(jobFile(id)),stop=path.join(root,'stop.request'),log=path.join(root,'worker.log');
 function update(fields={}){Object.assign(job,fields,{updatedAt:new Date().toISOString()});atomic(jobFile(id),job);}
 function output(text){fs.appendFileSync(log,text);update({lastMessage:text.trim().slice(-1500)});}
 function cancelled(){return fs.existsSync(stop);}
 try{
  if(job.schema!==2)throw Error('Архивный запуск доступен для просмотра. Создайте новую проверку.');
  job.config=settings(job.config);update({status:'preflight',pid:process.pid,error:null});
  const unity=runtime('unity'),pwsh=runtime('pwsh');
  const readiness=await unityReadiness();
  if(!readiness.ready)throw Error(readiness.message);
  const environment=fingerprint();if(job.environment&&(job.environment.content!==environment.content||job.environment.engine!==environment.engine))throw Error('Игра или симулятор изменились. Этот эксперимент нельзя возобновить; создай новый.');
  if(!job.environment){job.environment=environment;job.scenarioHash=digest(job.config);update();}
  const target=job.config.target ? loadStageEntry(job.config) : null;
  const batch=job.epochs[0] ??= {index:0,episodes:[]};
  let ordinal=0;
  for(const variant of variants(job.config))for(let run=0;run<job.config.runsPerStrategy;run++,ordinal++){
   const strategy=variant.name;
   if(batch.episodes[ordinal]?.report){episodeReport(job,batch.episodes[ordinal]);continue;}
   if(cancelled()){update({status:'cancelled'});return;}
   const current=fingerprint();if(current.content!==environment.content||current.engine!==environment.engine)throw Error('Входные файлы изменились во время эксперимента. Проверка остановлена, завершённые кампании сохранены.');
   const seed=job.config.seed+run;
   const episodeDir=path.join(root,'epoch-1',`episode-${ordinal+1}`);
   const config=preset();
   const base=config.strategies.find(s=>s.name===variant.base);
   config.strategies=[{...base,name:strategy,displayName:variantLabel(strategy),nodeFocus:variant.nodeFocus,
    treeDirection:variant.treeDirection,style:variant.style}];
   config.locationIds=config.locationIds.slice(0,job.config.locations);config.maxAttemptsPerStage=job.config.maxAttemptsPerStage;config.maxWaveSeconds=job.config.maxWaveSeconds;config.controlledRun=true;
   config.captureStageEntries=true;
   if(target) config.stageEntry=target;
   if(job.config.until) config.until=job.config.until;
   const prior=job.current;
   let record=null;
   if(prior?.attempt && prior.strategy===strategy && prior.seed===seed) {
    record=await recoverEpisode(root,path.join(episodeDir,safeId(prior.attempt)),config,strategy,seed,pwsh,output);
    if(record) output('Восстановлен готовый результат кампании, сид ' + seed + '\n');
   }
   if(!record) {
    const attempt=crypto.randomUUID().slice(0,8), dir=path.join(episodeDir,attempt);
    fs.mkdirSync(dir,{recursive:true});
    atomic(path.join(dir,'preset.json'),config);
    update({status:'evaluating',current:{strategy,seed,attempt},lastMessage:'Запуск кампании'});
    try {
     await execute(pwsh,['-NoProfile','-File',path.join(toolsRoot,'RunCampaign.ps1'),'-Preset',path.join(dir,'preset.json'),'-RunsPerStrategy','1','-Seed',String(seed),'-UnityCli',unity,'-Output',path.join(dir,'report.json'),'-StopFile',stop],output);
    } catch(error) {
     if(cancelled()){update({status:'cancelled'});return;}
     record=await recoverEpisode(root,dir,config,strategy,seed,pwsh,output);
     if(!record) throw error;
     output('Кампания завершена. Результат восстановлен после ошибки: ' + error.message.slice(-1200) + '\n');
    }
    record??=publishedEpisode(root,dir,config,strategy,seed);
    if(!record) throw Error('Нет полного отчёта по завершённой кампании: ' + dir);
   }
   const after=fingerprint();
   if(after.content!==environment.content||after.engine!==environment.engine) {
    update({current:null});
    throw Error('Файлы изменились во время кампании. Этот результат не включён в результаты.');
   }
   batch.episodes[ordinal]=record;job.completed=job.epochs.reduce((sum,e)=>sum+e.episodes.filter(Boolean).length,0);update();
  }
  const rows=batch.episodes.map(p=>{
   const {strategy,seed,highestCompletedStage,deaths,status}=episodeReport(job,p).campaigns[0];
   return {strategy,seed,highestCompletedStage,deaths,status};
  });
  job.summary=aggregate(rows);
  update({status:'publishing',current:null,lastMessage:'Подготовка отчёта'});
  job.viewer=await publishEpoch(job,0,{final:true,pwsh,output});
  update({status:'completed',lastMessage:'Отчёт готов'});
 }catch(error){fs.appendFileSync(log,'\nERROR: '+error.stack+'\n');update({status:'failed',error:error.message,lastMessage:'Эксперимент остановлен; завершённые кампании сохранены'});}
 finally{if(fs.existsSync(lock)&&read(lock).pid===process.pid)fs.unlinkSync(lock);}
}
