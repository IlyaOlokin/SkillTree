import {jobFile, read, episodeReport} from './core.mjs';
import {selectionForStrategy} from './behaviors.mjs';

function seriesOf(job, index) {
  const series = Number.isInteger(index) && job.epochs[index];
  if (!series) throw Error('Серия отсутствует в отчёте.');
  return series;
}

// Count a campaign once per wave, even when the stage is attempted many times.
export function waveResults(id, index) {
  const job = read(jobFile(id));
  const series = seriesOf(job, index);
  const rows = new Map();
  for (const episode of series.episodes.filter(Boolean)) {
    const bot = episodeReport(job, episode).campaigns[0];
    const reached = new Set(), won = new Set();
    const last = bot.waveLog.at(-1);
    for (const wave of bot.waveLog) {
      const key = JSON.stringify([bot.strategy, wave.location, wave.stage, wave.wave]);
      if (!rows.has(key)) rows.set(key, {
        strategy:bot.strategy, location:wave.location, stage:wave.stage, wave:wave.wave, boss:wave.boss,
        reached:0, first:0, later:0, stops:0, deaths:0, timeouts:0, attempts:0
      });
      const row = rows.get(key);
      if (!reached.has(key)) { reached.add(key); row.reached++; }
      row.attempts++;
      if (wave.outcome === 'won' && !won.has(key)) {
        won.add(key);
        if (job.config.target || wave.attempt === 1) row.first++; else row.later++;
      }
      if (wave.outcome === 'dead') row.deaths++;
      if (wave.outcome === 'timeout') row.timeouts++;
      if (wave === last && bot.status === 'stopped') row.stops++;
    }
  }
  return [...rows.values()].sort((a,b) => b.stops-a.stops || b.deaths-a.deaths || b.timeouts-a.timeouts
    || a.stage-b.stage || a.wave-b.wave || a.strategy.localeCompare(b.strategy));
}

export function stageAttempts({jobId,series,location,stage,strategy}) {
  const job = read(jobFile(jobId));
  const choices = [];
  for (const [episode, record] of seriesOf(job,series).episodes.entries()) {
    if (record?.strategy !== strategy) continue;
    const bot = episodeReport(job,record).campaigns[0];
    for (const snap of bot.snapshots) {
      if (snap.boundary !== 'before-stage' || snap.location !== location || snap.stage !== stage || !snap.entrySave) continue;
      choices.push({episode,seed:bot.seed,attempt:snap.attempt,level:snap.level});
    }
  }
  return choices;
}

export function loadStageEntry(config) {
  const {jobId,series,episode,location,stage,attempt} = config.target;
  const job = read(jobFile(jobId));
  const record = seriesOf(job,series).episodes[episode];
  if (!record || selectionForStrategy(record.strategy).strategies[0] !== config.strategies[0]) throw Error('Билд не совпадает с сохранённой кампанией.');
  const bot = episodeReport(job,record).campaigns[0];
  const snap = bot.snapshots.find(s => s.boundary === 'before-stage' && s.location === location && s.stage === stage && s.attempt === attempt);
  if (!snap?.entrySave) throw Error('В отчёте нет полного состояния на входе в этап.');
  return {location,stage,attempt,prepared:!!snap.prepared,save:snap.entrySave};
}
