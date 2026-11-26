let waveRows = [], selectionVersion = 0;

function clearWaves() {
  selectionVersion++;
  waveRows = [];
  $('waveResults').replaceChildren();
  $('attemptPicker').replaceChildren();
}
function selectSeries(reset = true) {
  const job = state.jobs.find(j=>j.id === $('waveJob').value);
  const old = $('waveSeries').value;
  const options = job?.series.flatMap((s,index)=>s.count ? [[String(index),'Серия '+(index+1)+' · '+count(s.count,campaignWords)]] : []) || [];
  setOptions($('waveSeries'), options);
  if (reset || old !== $('waveSeries').value) clearWaves();
  $('showWaves').disabled = !options.length;
}
async function showWaves() {
  clearWaves();
  const version = selectionVersion;
  $('waveResults').textContent = 'Читаем отчёты кампаний…';
  try {
    const rows = await api('waves',{jobId:$('waveJob').value,series:Number($('waveSeries').value)});
    if (version !== selectionVersion) return;
    waveRows = rows;
    renderWaves();
  } catch (error) { if(version === selectionVersion) $('waveResults').textContent = error.message; }
}
function renderWaves() {
  const rows = $('problemOnly').checked ? waveRows.filter(r=>r.stops || r.deaths || r.timeouts) : waveRows;
  if (!rows.length) {
    $('waveResults').textContent = 'Для этого отбора волн нет.';
    return;
  }
  const items = rows.map(row=>({...row,waveLabel:row.wave+(row.boss?' · босс':''),open:action('Выбрать этап',()=>chooseStage(row))}));
  $('waveResults').replaceChildren(table(items,[
    ['strategy','Билд'],['location','Локация'],['stage','Этап'],['waveLabel','Волна'],['reached','Дошли'],
    ['first','Прошли с 1-й попытки этапа'],['later','Прошли позже'],['stops','Застряли'],['attempts','Боёв'],
    ['deaths','Смертей'],['timeouts','По времени'],['open','Проверить']
  ], state.jobs.find(j=>j.id===$('waveJob').value)),el('p','Дошли, прошли и застряли — число кампаний. Бои, смерти и тайм-ауты учитывают каждую попытку.'));
}
async function chooseStage(row) {
  const version = ++selectionVersion;
  const jobId = $('waveJob').value, series = Number($('waveSeries').value);
  const job = state.jobs.find(j=>j.id===jobId);
  const source = {jobId,series,location:row.location,stage:row.stage};
  const choices = await api('attempts',{...source,strategy:row.strategy});
  if (version !== selectionVersion) return;
  const picker = $('attemptPicker');
  picker.replaceChildren(el('h3',strategyLabel(row.strategy,job)+' · '+row.location+' · этап '+row.stage));
  const config = {...job.config,...behaviors.selectionForStrategy(row.strategy),target:null,until:null};
  if (choices.length) {
    const label = el('label','Сохранённое состояние'), select = el('select');
    label.append(select);
    choices.forEach((c,i)=>select.add(new Option('Сид '+c.seed+' · попытка '+c.attempt+' · уровень '+c.level,String(i))));
    picker.append(label,action('Переиграть этап',()=>{
      const c=choices[Number(select.value)];
      loadConfig({...config,seed:c.seed,runsPerStrategy:1,maxAttemptsPerStage:1,target:{...source,episode:c.episode,attempt:c.attempt}});
      location.hash='launch'; $('advanced').open=true;
    }));
  } else {
    picker.append(el('p','В архиве есть результаты волн. Для повтора этапа сначала получите состояние персонажа в кампании обычного бота.'));
  }
  picker.append(action('Пройти до этого этапа ботом v3',()=>{
    loadConfig({...config,seed:config.seed+series*config.runsPerStrategy,until:{location:row.location,stage:row.stage}});
    location.hash='launch';
  }));
  picker.scrollIntoView({block:'center'});
}
$('waveJob').onchange=()=>selectSeries();
$('waveSeries').onchange=clearWaves;
$('showWaves').onclick=showWaves;
$('problemOnly').onchange=()=>{ if(waveRows.length) renderWaves(); };
