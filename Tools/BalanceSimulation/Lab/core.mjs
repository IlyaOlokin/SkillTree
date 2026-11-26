import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import zlib from 'node:zlib';
import {fileURLToPath} from 'node:url';
import {spawn, execFileSync} from 'node:child_process';
import {behaviorSelections} from './behaviors.mjs';

export const toolsRoot=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
export const project=path.resolve(toolsRoot,'../..');
export const store=path.join(project,'Reports/BalanceSimulation/Lab');
export const jobsRoot=path.join(store,'jobs');
fs.mkdirSync(jobsRoot,{recursive:true});
export function canonical(value){if(Array.isArray(value))return value.map(canonical);if(value&&typeof value==='object')return Object.fromEntries(Object.keys(value).sort().map(k=>[k,canonical(value[k])]));return value;}
export const digest=value=>crypto.createHash('sha256').update(typeof value==='string'||Buffer.isBuffer(value)?value:JSON.stringify(canonical(value))).digest('hex');
const retryTimer = new Int32Array(new SharedArrayBuffer(4));
export function atomic(file, value) {
 fs.mkdirSync(path.dirname(file), {recursive:true});
 const tmp = file + '.' + crypto.randomUUID() + '.tmp';
 try {
  fs.writeFileSync(tmp, typeof value === 'string' ? value : JSON.stringify(value,null,2));
  for (let attempt = 0; ; attempt++) {
   try { fs.renameSync(tmp,file); return; }
   catch (error) {
    if (process.platform !== 'win32' || !['EACCES','EPERM','EBUSY'].includes(error.code) || attempt >= 6) throw error;
    Atomics.wait(retryTimer,0,0,40 * 2 ** attempt);
   }
  }
 } finally {
  if (fs.existsSync(tmp)) fs.rmSync(tmp,{force:true});
 }
}
export function read(file){return JSON.parse(fs.readFileSync(file,'utf8').replace(/^\uFEFF/,''));}
export function report(file){return JSON.parse(zlib.gunzipSync(fs.readFileSync(file)).toString('utf8'));}
export function safeId(id){if(typeof id!=='string'||!/^[a-zA-Z0-9_-]{1,100}$/.test(id))throw Error('Некорректный идентификатор');return id;}
export const jobFile=id=>path.join(jobsRoot,safeId(id),'job.json');
function readEpisodeFile(file,episode) {
 const bytes=fs.readFileSync(file), sha256=digest(bytes);
 if(episode.sha256 && sha256!==episode.sha256) throw Error('Завершённый отчёт изменён — результат нельзя использовать');
 const data=JSON.parse(zlib.gunzipSync(bytes).toString('utf8'));
 const bot=data.campaigns?.[0];
 if(data.isPartial || data.campaigns?.length!==1 || bot.seed!==episode.seed || bot.strategy!==episode.strategy || !['completed','stopped'].includes(bot.status))
  throw Error('Неполный или некорректный результат кампании: ' + file);
 return {data,sha256};
}
export function episodeReport(job,episode) {
 return readEpisodeFile(inside(path.dirname(jobFile(job.id)),episode.report),episode).data;
}
export function publishedEpisode(jobRoot,attemptDir,config,strategy,seed) {
 const file=path.join(attemptDir,'report.json.gz');
 if(!['report.json.gz','report.html','report.md','report.label.txt'].every(name=>fs.existsSync(path.join(attemptDir,name)))) return null;
 const {data,sha256}=readEpisodeFile(file,{strategy,seed});
 if(digest(data.preset)!==digest(config) || data.seed!==seed || data.runsPerStrategy!==1 ||
    !data.treeCatalog?.length || !data.campaigns[0].snapshots?.length)
  throw Error('Сохранённый отчёт не соответствует сценарию запуска: ' + file);
 return {strategy,seed,report:path.relative(jobRoot,file),sha256,stage:data.campaigns[0].highestCompletedStage};
}
export function inside(root,file){const resolved=path.resolve(root,file);if(!resolved.startsWith(path.resolve(root)+path.sep))throw Error('Путь за пределами результатов');return resolved;}
export function alive(pid){try{process.kill(pid,0);return true;}catch{return false;}}
export function runtime(name){const env=name==='pwsh'?process.env.BALANCE_PWSH:process.env.BALANCE_UNITY;if(env&&fs.existsSync(env))return env;try{return execFileSync('where.exe',[name],{encoding:'utf8',windowsHide:true}).trim().split(/\r?\n/)[0];}catch{throw Error(`Не найден ${name}. Запускай через StartLab.ps1 или укажи путь в окружении.`);}}
export function execute(exe,args,onLine=()=>{},env={}) {
 return new Promise((resolve,reject) => {
  const child = spawn(exe,args,{cwd:project,windowsHide:true,env:{...process.env,...env},stdio:['ignore','pipe','pipe']});
  let output='', progressError;
  for (const stream of [child.stdout,child.stderr]) stream.on('data',chunk => {
   const text=chunk.toString();
   output+=text;
   if (output.length>2_000_000) output=output.slice(-1_000_000);
   // A locked progress file must not crash Node while the simulator is still running.
   if (!progressError) {
    try { onLine(text); } catch (error) { progressError=error; }
   }
  });
  child.on('error',reject);
  child.on('close',(code,signal) => {
   if (code!==0) reject(Error(output.trim() || 'Процесс завершился: ' + (signal || code)));
   else if (progressError) reject(progressError);
   else resolve(output);
  });
 });
}
export const preset=()=>read(path.join(toolsRoot,'Presets/balanced-push.json'));
const defaultStrategies = ['strength-balanced', 'dexterity-balanced', 'intelligence-lightning-balanced'];

export async function unityReadiness() {
 const inspect = 'var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); return new { busy = UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating, playing = UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode, path = scene.path, dirty = scene.isDirty };';
 try {
  const response = JSON.parse(await execute(runtime('unity'), ['command','eval','--project-path',project,'--caller','plugin','--skill','unity-cli','--format','json','--code',inspect]));
  const scene = response.data?.result?.result;
  if (!response.data?.result?.success || !scene) throw Error('Unity ещё не ответила.');
  if (scene.busy) return {ready:false, message:'Unity обновляет проект. Повторите проверку после компиляции и импорта.'};
  if (scene.playing) return {ready:false, message:'Остановите Play Mode в Unity.'};
  if (scene.path !== 'Assets/Scenes/MainScene.unity') return {ready:false, message:'Откройте MainScene в проекте SkillTree.'};
  if (scene.dirty) return {ready:false, message:'В MainScene есть несохранённые изменения. Сохраните сцену в Unity и повторите проверку.'};
  return {ready:true, message:'MainScene готова'};
 } catch (error) {
  return {ready:false, message:'Нет ответа от Unity. Проверьте, открыт ли SkillTree и включён ли Pipeline.', detail:error.message};
 }
}
function number(value,name,min,max,integer=false){if(typeof value!=='number'||!Number.isFinite(value)||value<min||value>max||(integer&&!Number.isInteger(value)))throw Error(`Настройка ${name}: допустимо ${min}–${max}`);return value;}
export function settings(input){
 if ((input.mode && input.mode !== 'evaluate') || (input.policy && input.policy !== 'heuristic') || input.modelId)
  throw Error('Этот режим запуска больше не поддерживается. Выберите обычного бота.');
 const defaults={strategies:defaultStrategies,runsPerStrategy:5,seed:101,locations:20,maxAttemptsPerStage:20,maxWaveSeconds:180};
 const value=Object.fromEntries(Object.entries(defaults).map(([key,fallback])=>[key,input[key] ?? fallback]));
 Object.assign(value,behaviorSelections(input));
 const allowed=preset().strategies.map(s=>s.name);
 if(!Array.isArray(value.strategies)||!value.strategies.length||new Set(value.strategies).size!==value.strategies.length||value.strategies.some(s=>!allowed.includes(s)))throw Error('Выберите доступные билды');
 for(const [key,min,max] of [['runsPerStrategy',1,1000],['seed',0,2000000000],['locations',2,20],['maxAttemptsPerStage',1,20],['maxWaveSeconds',1,3600]])number(value[key],key,min,max,true);
 if(value.seed + value.runsPerStrategy - 1 > 2000000000)throw Error('Последний сид превышает 2 000 000 000.');
 if (input.until) {
  const {location,stage}=input.until;
  if(input.target || !preset().locationIds.slice(0,value.locations).includes(location))throw Error('Выберите цель на маршруте кампании.');
  number(stage,'этап',1,2000000000,true);
  value.until={location,stage};
 }
 if (input.target) {
  const {jobId,series,episode,location,stage,attempt}=input.target;
  safeId(jobId); safeId(location);
  for (const [key,n,min] of [['series',series,0],['episode',episode,0],['stage',stage,1],['attempt',attempt,1]])number(n,key,min,2000000000,true);
  if(value.strategies.length!==1)throw Error('Для повтора нужен один сохранённый билд.');
  value.target={jobId,series,episode,location,stage,attempt};
 }
 return value;
}
export function ordinaryCheck(job) {
 return job.schema === 2 || (job.config.mode === 'evaluate' && job.config.policy === 'heuristic');
}
export function fingerprint(){
 const game=crypto.createHash('sha256'),engine=crypto.createHash('sha256');let files=0;
 function walk(root,hash,filter){if(!fs.existsSync(root))return;for(const item of fs.readdirSync(root,{withFileTypes:true}).sort((a,b)=>a.name.localeCompare(b.name))){const file=path.join(root,item.name);if(item.isSymbolicLink())throw Error('Ссылки в контролируемых входных данных не поддерживаются');if(item.isDirectory())walk(file,hash,filter);else if(filter(file)){hash.update(path.relative(project,file).replaceAll('\\','/'));hash.update(fs.readFileSync(file));files++;}}}
 walk(path.join(project,'Assets'),game,f=>/\.(cs|asset|prefab|unity|json|csv|meta)$/i.test(f));
 walk(path.join(project,'ProjectSettings'),game,()=>true);walk(path.join(project,'Packages'),game,f=>/\.(json|asmdef|cs)$/i.test(f));
 walk(path.join(toolsRoot,'Runtime'),engine,f=>f.endsWith('.cs')&&!path.basename(f).startsWith('Parity'));
 for(const file of ['RunCampaign.ps1','Internal/UnityBridge.ps1','Presets/balanced-push.json'])engine.update(fs.readFileSync(path.join(toolsRoot,file)));
 engine.update(fs.readFileSync(fileURLToPath(import.meta.url)));for(const file of ['worker.mjs','stages.mjs','behaviors.mjs'])engine.update(fs.readFileSync(path.join(path.dirname(fileURLToPath(import.meta.url)),file)));
 return {content:game.digest('hex'),engine:engine.digest('hex'),files,unity:fs.readFileSync(path.join(project,'ProjectSettings/ProjectVersion.txt'),'utf8').trim()};
}
export const mean=values=>values.reduce((a,b)=>a+b,0)/values.length;
export function aggregate(rows){return [...new Set(rows.map(r=>r.strategy))].map(strategy=>{const group=rows.filter(r=>r.strategy===strategy),stages=group.map(r=>r.highestCompletedStage).sort((a,b)=>a-b),mid=Math.floor(stages.length/2);return {strategy,runs:group.length,mean:mean(stages),median:stages.length%2?stages[mid]:(stages[mid-1]+stages[mid])/2,min:stages[0],max:stages.at(-1),deaths:mean(group.map(r=>r.deaths)),routeCompletion:group.filter(r=>r.status==='completed').length/group.length,seeds:group.map(r=>r.seed),stages};});}
