import fs from 'node:fs';
import path from 'node:path';
import {jobFile,read,atomic,digest,episodeReport,publishedEpisode,toolsRoot,execute,runtime} from './core.mjs';

export async function recoverEpisode(root,dir,config,strategy,seed,pwsh,output) {
 const existing=publishedEpisode(root,dir,config,strategy,seed);
 if(existing) return existing;
 const work=path.join(dir,'report.json.work');
 if(!fs.existsSync(path.join(work,'campaign-0000.json')) || !fs.existsSync(path.join(work,'run.json'))) return null;
 const manifest=read(path.join(work,'run.json'));
 if(manifest.seed!==seed || manifest.totalRuns!==1 || digest(manifest.preset)!==digest(config))
  throw Error('Контрольная точка относится к другому сценарию: ' + work);
 await execute(pwsh,['-NoProfile','-File',path.join(toolsRoot,'Recover.ps1'),'-WorkDirectory',work],output);
 return publishedEpisode(root,dir,config,strategy,seed);
}

export async function publishEpoch(job,index,{final=false,pwsh=runtime('pwsh'),output=()=>{}}={}){
 const root=path.dirname(jobFile(job.id)),epoch=job.epochs[index];
 if(epoch.episodes.filter(Boolean).length!==job.total)throw Error('Отчёт проверки требует все завершённые кампании');
 const directory=final?root:path.join(root,`epoch-${index+1}`);
 const input=path.join(directory,'aggregate-input.json');
 const campaigns=[], strategies=new Map();
 let treeCatalog, preset;
 for(const record of epoch.episodes){
  const data=episodeReport(job,record);
  treeCatalog??=data.treeCatalog;
  preset??=data.preset;
  campaigns.push(data.campaigns[0]);
  for(const strategy of data.preset.strategies) strategies.set(strategy.name,strategy);
 }
 atomic(input,{campaigns,treeCatalog,preset:{...preset,strategies:[...strategies.values()]}});
 await execute(pwsh,['-NoProfile','-File',path.join(toolsRoot,'Lab/PublishJob.ps1'),'-JobDirectory',root,'-Epoch',String(index+1),'-InputFile',input,'-OutputFile',path.join(directory,'report.json')],output);
 return path.relative(root,path.join(directory,'report.html')).replaceAll('\\','/');
}

export async function rebuildJobReports(id){
 const job=read(jobFile(id));
 if(job.status!=='completed')throw Error('Пересборка доступна только для завершённых задач');
 if(job.schema!==2)throw Error('Архивные отчёты доступны в исходном виде.');
 job.viewer=await publishEpoch(job,0,{final:true});
 atomic(jobFile(id),job);return job;
}
