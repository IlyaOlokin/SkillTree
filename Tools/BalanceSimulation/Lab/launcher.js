const fields = ['runsPerStrategy','seed','locations','maxAttemptsPerStage','maxWaveSeconds'];
let activeTarget = null;
let behaviors;
const profiles = {
  quick:{runsPerStrategy:1,locations:2,maxAttemptsPerStage:1,maxWaveSeconds:60},
  regular:{runsPerStrategy:5,locations:20,maxAttemptsPerStage:20,maxWaveSeconds:180}
};
const campaignWords = ['кампания','кампании','кампаний'];
let state, initialized = false, refreshing = false, submitting = false, pendingJob = null, customProfile = false;
function showPage() {
  const requested = location.hash.slice(1);
  const page = ['launch','history','analysis'].includes(requested) ? requested : 'launch';
  for (const section of document.querySelectorAll('.page')) section.hidden = section.id !== page;
  for (const a of document.querySelectorAll('nav a')) {
    if (a.hash === '#' + page) a.setAttribute('aria-current','page'); else a.removeAttribute('aria-current');
  }
}
function config() {
  const values = Object.fromEntries(fields.map(id=>[id,$(id).valueAsNumber]));
  const strategies = [...document.querySelectorAll('#strategies input:checked')].map(i=>i.value);
  for (const axis of behaviors.axes)
    values[axis.key] = [...$(axis.key).querySelectorAll('input:checked')].map(i=>i.value);
  if (activeTarget) return {...values,strategies,target:activeTarget};
  if ($('scope').value === 'stage') values.until={location:$('endLocation').value,stage:$('endStage').valueAsNumber};
  return {...values,strategies};
}
function loadConfig(c) {
  customProfile = false;
  activeTarget = c.target || null;
  $('scope').value = c.until ? 'stage' : 'route';
  $('endStage').value = c.until?.stage || 1;
  if (c.until) $('endLocation').value = c.until.location;
  for (const input of document.querySelectorAll('#strategies input')) input.checked = c.strategies.includes(input.value);
  for (const axis of behaviors.axes) {
    const selected = behaviors.selectedChoices(c,axis);
    for (const input of $(axis.key).querySelectorAll('input')) input.checked = selected.includes(input.value);
  }
  for (const id of fields) $(id).value = c[id];
  $('advanced').open = false;
  updateForm();
}
function updateForm() {
  if (!initialized) return;
  const c = config();
  $('destination').hidden = !c.until;
  $('endStage').disabled = !c.until;
  $('entryInfo').hidden = !activeTarget;
  $('scope').disabled = !!activeTarget;
  $('entryLabel').textContent = activeTarget ? 'Повтор из сохранения · ' + activeTarget.location + ' · этап ' + activeTarget.stage + ' · попытка ' + activeTarget.attempt : '';
  for(const box of document.querySelectorAll('#strategies input')) box.disabled=!!activeTarget;
  for(const id of ['profile','locations','maxAttemptsPerStage']) $(id).disabled=!!activeTarget;
  const preset = Object.entries(profiles).find(([,values]) => Object.entries(values).every(([id,v]) => c[id] === v));
  $('profile').value = customProfile ? 'custom' : preset?.[0] || 'custom';
  const variants = behaviors.variants(c);
  const total = c.runsPerStrategy * variants.length, last = c.seed + c.runsPerStrategy-1;
  $('total').textContent = Number.isSafeInteger(total) && total >= 0 ? numberText(total) : '—';
  $('totalLabel').textContent = plur(total,campaignWords);
  $('formula').textContent = count(variants.length,['комбинация','комбинации','комбинаций']) + ' × ' +
    (Number.isFinite(c.runsPerStrategy) ? count(c.runsPerStrategy,['сид','сида','сидов']) : '—');
  const variantList = $('variantList'), signature = variants.map(v=>v.name).join('|');
  if (variantList.dataset.signature !== signature) {
    variantList.replaceChildren(...variants.map(v=>el('li',behaviors.variantLabel(v.name))));
    variantList.dataset.signature = signature;
  }
  $('seedSummary').textContent = Number.isSafeInteger(last) && last >= c.seed ? (last === c.seed ? String(last) : c.seed + ' – ' + last) : '—';
  $('routeSummary').textContent = Number.isInteger(c.locations) ? count(c.locations,['локация','локации','локаций']) : '—';
  $('limitSummary').textContent = Number.isInteger(c.maxAttemptsPerStage) && Number.isInteger(c.maxWaveSeconds)
    ? count(c.maxAttemptsPerStage,['попытка','попытки','попыток']) + ' на этап · ' + c.maxWaveSeconds + ' с на волну' : '—';
  if(activeTarget || c.until) {
    const goal = activeTarget || c.until;
    $('routeSummary').textContent = goal.location + ' · этап ' + goal.stage;
  }
  const live = state?.jobs.some(j => activePhases.has(j.status));
  const invalidField = $('form').querySelector('input:invalid');
  let issue = '';
  if (!c.strategies.length) issue = 'Выберите хотя бы один билд.';
  else if (!variants.length) issue = 'Выберите хотя бы один вариант в каждой группе поведения.';
  else if (invalidField) issue = 'Проверьте поле «' + invalidField.labels[0].textContent.trim() + '».';
  else if (c.until && !state.locations.slice(0,c.locations).includes(c.until.location)) issue = 'Целевая локация за пределами маршрута. Увеличьте число локаций.';
  else if (last > 2000000000) issue = 'Последний сид превышает 2 000 000 000. Уменьшите первый сид или число прогонов.';
  $('validation').textContent = issue || (live || pendingJob ? 'Сейчас выполняется запуск. Прогресс доступен в истории.' : '');
  $('start').disabled = !initialized || submitting || !!issue || live || !!pendingJob;
  $('start').textContent = submitting ? 'Запускаем…' : 'Запустить проверку';
  $('save').disabled = !initialized || !!issue;
}
async function checkUnity() {
  const btn = $('check'); btn.disabled = true;
  $('unityStatus').textContent = 'Проверяем связь…';
  try {
    const result = await api('preflight',{});
    showReadiness(result);
  } catch (err) {
    $('unityStatus').textContent = 'Нет связи с Unity';
    $('unityStatus').className = 'error'; notice(err.message,true);
  } finally { btn.disabled = false; }
}
function showReadiness(result) {
  $('unityStatus').textContent = result.ready ? result.message : 'Unity требует внимания';
  $('unityStatus').className = result.ready ? 'ok' : 'error';
  $('unityHelp').textContent = result.ready ? 'Редактор подключён к проекту SkillTree.' : result.message;
}
async function refresh() {
  if (refreshing) return;
  refreshing = true;
  try {
    state = await api('state');
    if (!initialized) {
      setOptions($('endLocation'),state.locations.map(id=>[id,id]));
      for (const s of state.strategies) {
        const label = el('label'), input = el('input'); input.type = 'checkbox'; input.value = s.name;
        label.append(input,document.createTextNode(behaviors.buildNames[s.name] || s.name)); $('strategies').append(label);
      }
      for (const axis of behaviors.axes) {
        const field=el('fieldset'), options=el('div',null,'builds');
        options.id=axis.key;
        for(const [id,title] of Object.entries(axis.choices)) {
          const label=el('label'), box=el('input');
          box.type='checkbox'; box.value=id;
          label.append(box,document.createTextNode(title)); options.append(label);
        }
        field.append(el('legend',axis.label),options);
        $('behaviorFields').append(field);
      }
      initialized = true; loadConfig(state.defaults);
      if (!state.jobs.some(j => activePhases.has(j.status))) checkUnity();
    }
    if (pendingJob && state.jobs.some(j => j.id === pendingJob)) pendingJob = null;
    updateForm(); renderJobs(state.jobs);
    const checks = state.jobs.filter(j => j.status === 'completed' && j.comparable);
    const opts = checks.map(j => [j.id,jobTitle(j) + ' · ' + j.total + ' камп. · ' + j.id.slice(-6)]);
    const firstLoad = !$('right').dataset.options;
    setOptions($('left'),opts); setOptions($('right'),opts);
    if (firstLoad && opts.length > 1) $('left').value = opts[1][0];
    updateCompare();
    const sources = state.jobs.filter(j=>j.series.some(e=>e.count));
    const oldJob = $('waveJob').value;
    setOptions($('waveJob'),sources.map(j=>[j.id,jobTitle(j)+' · '+j.id.slice(-6)]));
    selectSeries(oldJob !== $('waveJob').value);
  } catch (err) { notice(err.message,true); }
  finally { refreshing = false; }
}
function updateCompare() {
  $('compare').disabled = !$('left').value || !$('right').value || $('left').value === $('right').value;
}
$('form').addEventListener('input',e => { if(e.target !== $('profile')) updateForm(); });
$('profile').onchange = () => {
  const chosen = profiles[$('profile').value];
  customProfile = !chosen;
  if (chosen) { for (const [id,val] of Object.entries(chosen)) $(id).value = val; updateForm(); }
  else { $('advanced').open = true; $('runsPerStrategy').focus(); }
};
$('form').onsubmit = async event => {
  event.preventDefault();
  if ($('start').disabled) return;
  submitting = true; updateForm();
  try {
    const job = await api('start',config());
    pendingJob = job.id;
    location.hash = 'history'; showPage();
    notice('Запуск принят. Здесь появятся прогресс и отчёт.');
    await refresh();
  } catch (err) {
    if (err.readiness) showReadiness(err.readiness);
    notice(err.message,true);
  }
  finally { submitting = false; updateForm(); }
};
$('save').onclick = async () => {
  try { await api('settings',config()); notice('Настройки сохранены для следующего запуска лаборатории.'); }
  catch (err) { notice(err.message,true); }
};
$('check').onclick = checkUnity;
$('compare').onclick = async () => {
  try {
    const c = await api('compare',{left:$('left').value,right:$('right').value});
    $('comparison').replaceChildren(el('p',c.metric === 'stage-pass' ? 'Доля прохождений этапа, от 0 до 1.' : 'Максимальный пройденный этап.'),table(c.groups,[['strategy','Билд'],['leftMean','До'],['rightMean','После'],['pairedDelta','Средняя разница'],['medianDelta','Медиана разницы'],['bootstrap95','95% интервал'],['improved','Лучше'],['worse','Хуже'],['unchanged','Без изменений'],['exactGameplayMatches','Полных совпадений']]),el('p',c.warning));
  } catch (err) { $('comparison').replaceChildren(el('p',err.message,'error')); }
};
for (const id of ['left','right']) $(id).onchange = () => { $('comparison').replaceChildren(); updateCompare(); };
$('leaveReplay').onclick=()=>{ activeTarget=null; updateForm(); };
window.addEventListener('hashchange', showPage);
import('./behaviors.mjs').then(module=>{
  behaviors=module;
  showPage(); refresh(); setInterval(refresh,2500);
}).catch(error=>notice(error.message,true));
