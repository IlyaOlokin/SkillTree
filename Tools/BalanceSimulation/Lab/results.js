const $ = id => document.getElementById(id);
function strategyLabel(id,job) {
  if(job && job.schema !== 2) return behaviors.buildNames[id] || id;
  return behaviors.variantLabel(id);
}
const phases = {
  queued: 'В очереди', preflight: 'Подключение',
  evaluating: 'Идёт проверка', publishing: 'Подготовка отчёта',
  completed: 'Завершён', cancelled: 'Остановлен', failed: 'Ошибка', interrupted: 'Прерван'
};
const activePhases = new Set(['queued','preflight','sampling','evaluating','learning','publishing']);
const dateFormat = new Intl.DateTimeFormat('ru-RU', {day:'numeric', month:'short', year:'numeric', hour:'2-digit', minute:'2-digit'});
function el(tag, text, className) {
  const result = document.createElement(tag);
  if (text != null) result.textContent = text;
  if (className) result.className = className;
  return result;
}
function notice(message, error = false) {
  $('notice').textContent = message;
  $('notice').className = error ? 'error' : 'ok';
}
async function api(path, data) {
  const options = {headers:{'X-Lab-Token':document.querySelector('meta[name="lab-token"]').content}};
  if (data !== undefined) {
    options.method = 'POST';
    options.headers['Content-Type'] = 'application/json';
    options.body = JSON.stringify(data);
  }
  const response = await fetch('/api/' + path, options);
  const result = await response.json();
  if (!response.ok) {
    const error = Error(result.error || 'Сервер не принял запрос.');
    error.readiness = result.readiness;
    throw error;
  }
  return result;
}
function setOptions(select, choices) {
  const signature = JSON.stringify(choices);
  if (select.dataset.options === signature) return;
  select.dataset.options = signature;
  const old = select.value;
  select.replaceChildren(...choices.map(([value,label]) => new Option(label,value)));
  if (choices.some(([value]) => value === old)) select.value = old;
}
function plur(n, forms) {
  const last = n % 10, tens = n % 100;
  if (last === 1 && tens !== 11) return forms[0];
  if (last >= 2 && last <= 4 && (tens < 12 || tens > 14)) return forms[1];
  return forms[2];
}
function count(n, forms) { return n.toLocaleString('ru-RU') + ' ' + plur(n, forms); }
function numberText(v) {
  return typeof v === 'number' ? v.toLocaleString('ru-RU',{maximumSignificantDigits:8}) : String(v ?? '—');
}
function table(rows, columns, job) {
  const wrap = el('div',null,'scroll'), t = el('table'), head = t.createTHead().insertRow();
  for (const [,label] of columns) head.append(el('th',label));
  const body = t.createTBody();
  for (const row of rows) {
    const tr = body.insertRow();
    for (const [key] of columns) {
      const value = row[key], cell = tr.insertCell();
      if (value instanceof Node) cell.append(value);
      else if (key === 'strategy') cell.textContent = strategyLabel(value,job);
      else cell.textContent = Array.isArray(value) ? value.map(numberText).join(' … ') : numberText(value);
    }
  }
  wrap.append(t);
  return wrap;
}
function link(jobId, file, label) {
  const a = el('a',label);
  a.href = '/files/' + [jobId,...file.split(/[\\/]/)].map(encodeURIComponent).join('/');
  a.target = '_blank'; a.rel = 'noopener';
  return a;
}
function jobTitle(job) {
  const mode = job.schema !== 2 ? 'Архив' : job.config.target ? 'Повтор этапа' : job.config.until ? 'До этапа' : 'Кампания';
  return mode + ' · ' + dateFormat.format(new Date(job.createdAt));
}
function action(label, fn) {
  const btn = el('button',label);
  btn.type = 'button';
  btn.onclick = async () => {
    btn.disabled = true;
    try { await fn(); } catch (error) { notice(error.message,true); }
    finally { btn.disabled = false; }
  };
  return btn;
}
function jobCard(job) {
  const card = el('article',null,'job');
  card.dataset.jobId = job.id; card.tabIndex = -1;
  card.append(el('h2',jobTitle(job)),el('span',phases[job.status] || job.status,'badge'));
  const target = job.config.target || job.config.until;
  card.append(el('p',job.config.strategies.map(id => behaviors.buildNames[id] || id).join(', ') +
    (target ? ' · ' + target.location + ' · этап ' + target.stage : '')));
  card.append(el('p','Кампаний завершено ' + job.completed + ' из ' + job.total));
  if (activePhases.has(job.status)) {
    const bar = el('progress'); bar.max = job.total; bar.value = job.completed;
    bar.setAttribute('aria-label','Прогресс запуска'); card.append(bar);
  }
  if (job.current && activePhases.has(job.status))
    card.append(el('p',strategyLabel(job.current.strategy,job) + ' · сид ' + job.current.seed));
  if (job.error) card.append(el('p',String(job.error).trim().slice(-500),'error'));
  const buttons = el('div',null,'actions');
  if (job.viewer) buttons.append(link(job.id,job.viewer,'Открыть отчёт'));
  if (activePhases.has(job.status) && job.status !== 'publishing')
    buttons.append(action('Остановить',async () => { await api('stop',{id:job.id}); notice('Остановка запрошена. Бот завершит текущий этап.'); }));
  if (job.schema === 2 && ['cancelled','interrupted','failed'].includes(job.status))
    buttons.append(action('Возобновить',async () => { await api('resume',{id:job.id}); await refresh(); }));
  if (job.schema === 2 && !activePhases.has(job.status))
    buttons.append(action('Повторить настройки',() => { loadConfig(job.config); location.hash = 'launch'; notice('Настройки перенесены в новый запуск.'); }));
  if (job.completed) buttons.append(action('Разобрать волны',async () => {
    location.hash = 'analysis'; $('waveJob').value = job.id; selectSeries(); await showWaves();
  }));
  card.append(buttons);
  if (job.config.target && job.summary?.length) card.append(table(job.summary.map(row=>({...row,won:Math.round(row.routeCompletion*row.runs)})),[['strategy','Билд'],['won','Этап пройден'],['runs','Прогонов']]));
  else if (job.summary?.length) card.append(table(job.summary,[['strategy','Билд и поведение'],['mean','Средний этап'],['median','Медиана'],['min','Мин.'],['max','Макс.']],job));
  const log = el('details'); log.dataset.key='log';
  log.append(el('summary','Подробности запуска'),link(job.id,'job.json','Манифест'),el('pre',job.error || job.lastMessage || job.id));
  card.append(log);
  return card;
}
function renderJobs(jobs) {
  const host = $('jobs');
  if (!jobs.length) { host.replaceChildren(el('p','Здесь появятся ваши запуски и отчёты.')); return; }
  const old = new Map([...host.querySelectorAll('.job')].map(c => [c.dataset.jobId,c]));
  for (const [index,job] of jobs.entries()) {
    let card = old.get(job.id);
    const signature = JSON.stringify(job);
    if (!card || card.dataset.signature !== signature) {
      const next = jobCard(job); next.dataset.signature = signature;
      if (card) {
        for (const open of card.querySelectorAll('details[open]')) {
          const target = next.querySelector('details[data-key="'+open.dataset.key+'"]');
          if (!target) continue;
          target.open = true;
          const scroller = open.querySelector('.scroll'), replacement = target.querySelector('.scroll');
          if (scroller && replacement) {
            const top=scroller.scrollTop,left=scroller.scrollLeft;
            requestAnimationFrame(() => { replacement.scrollTop=top; replacement.scrollLeft=left; });
          }
        }
        card.replaceWith(next);
      }
      card = next;
    }
    if (host.children[index] !== card) host.insertBefore(card,host.children[index] || null);
  }
  while (host.children.length > jobs.length) host.lastChild.remove();
}
