'use strict';

window.reviewFindings = [];

document.addEventListener('DOMContentLoaded', () => {
  const findings = window.reviewFindings;
  const key = 'skilltree-en-review-2026-12-04';
  const decisionLabels = {pending: 'На рассмотрении', fix: 'Исправить', keep: 'Оставить'};
  const levelLabels = {mechanic: 'Игровые правила', standard: 'Редактура', idea: 'Идея'};
  const levelRank = {mechanic: 0, standard: 1, idea: 2};
  const get = id => document.getElementById(id);
  const search = get('search');
  const area = get('area');
  const level = get('level');
  const decision = get('decision');
  const cards = get('findings');
  const resultCount = get('result-count');
  const progressCount = get('progress-count');
  const progressBar = get('progress-bar');
  const status = get('status');
  const copy = get('copy');
  const download = get('download');
  const template = get('card');
  let local = true;
  let decisions = {};
  const cardNodes = new Map();

  try {
    decisions = JSON.parse(localStorage.getItem(key) || '{}') || {};
  } catch {
    local = false;
    status.textContent = 'Хранилище браузера недоступно. Скачайте решения перед закрытием страницы.';
  }

  const ordered = [...findings].sort((a, b) => levelRank[a.level] - levelRank[b.level] || a.id.localeCompare(b.id));
  const areas = [...new Set(ordered.map(item => item.area))].sort((a, b) => a.localeCompare(b, 'ru'));
  for (const name of areas) area.add(new Option(name, name));

  function readDecision(id) {
    const saved = decisions[id];
    return {
      choice: Object.hasOwn(decisionLabels, saved?.choice) ? saved.choice : 'pending',
      note: typeof saved?.note === 'string' ? saved.note : '',
    };
  }

  function saveDecision(id, update) {
    decisions[id] = {...readDecision(id), ...update};
    if (local) {
      try {
        localStorage.setItem(key, JSON.stringify(decisions));
        status.textContent = 'Решения сохранены в этом браузере.';
      } catch {
        local = false;
        status.textContent = 'Хранилище браузера недоступно. Скачайте решения перед закрытием страницы.';
      }
    }
    updateCount();
  }

  function updateCount() {
    const resolved = ordered.filter(item => readDecision(item.id).choice !== 'pending').length;
    progressCount.textContent = `${resolved} из ${ordered.length}`;
    progressBar.max = Math.max(ordered.length, 1);
    progressBar.value = resolved;
    const anyMarked = ordered.some(item => {
      const {choice, note} = readDecision(item.id);
      return choice !== 'pending' || note.trim();
    });
    copy.disabled = download.disabled = !anyMarked;
  }

  function displayText(value) {
    return (value || '—').replace(/\{[\w.-]+\|([^{}]+)\}/g, '$1').replace(/<\/?b>/g, '');
  }

  function createCard(item) {
    const saved = readDecision(item.id);
    const card = template.content.firstElementChild.cloneNode(true);
    card.id = item.id;
    const set = (selector, value) => { card.querySelector(selector).textContent = value; };
    const title = card.querySelector('h3');
    title.id = `${item.id}-title`;
    card.setAttribute('aria-labelledby', title.id);
    set('.tag', levelLabels[item.level]);
    card.querySelector('.tag').classList.add(item.level);
    set('.area', item.area);
    set('.id', item.id);
    set('h3', item.title);
    set('.why', item.why);
    set('.before', displayText(item.before));
    set('.after', displayText(item.after));
    set('.question', item.question || 'Применить предложенную правку?');

    const list = card.querySelector('.sources ul');
    const sourceList = [...(item.key ? [item.key] : []), ...(item.refs || [])];
    for (const ref of sourceList) {
      const line = document.createElement('li');
      const code = document.createElement('code');
      code.textContent = ref;
      line.append(code);
      list.append(line);
    }
    card.querySelector('.sources').hidden = !sourceList.length;

    for (const radio of card.querySelectorAll('input[type="radio"]')) {
      radio.name = `${item.id}-choice`;
      radio.checked = radio.value === saved.choice;
      radio.addEventListener('change', () => {
        saveDecision(item.id, {choice: radio.value});
        updateFilter();
        if (card.hidden) decision.focus();
      });
    }
    const note = card.querySelector('textarea');
    note.value = saved.note;
    note.addEventListener('input', () => saveDecision(item.id, {note: note.value}));
    return card;
  }

  function updateFilter() {
    const query = search.value.trim().toLocaleLowerCase();
    let matches = 0;
    for (const item of ordered) {
      const matchesFilters = (!area.value || item.area === area.value)
        && (!level.value || item.level === level.value)
        && (!decision.value || readDecision(item.id).choice === decision.value);
      const searchable = [item.id, item.area, item.title, item.why, item.before, item.after, item.key, ...(item.refs || [])].join(' ').toLocaleLowerCase();
      const visible = matchesFilters && (!query || searchable.includes(query));
      cardNodes.get(item.id).hidden = !visible;
      matches += Number(visible);
    }
    resultCount.textContent = matches ? `Показано ${matches} из ${ordered.length}` : 'По этим фильтрам ничего не найдено.';
  }

  function exportText() {
    const lines = [
      '# SkillTree — решения по английской локализации', '',
      'Внеси правки для карточек «Исправить». Если мой комментарий уточняет предложение, следуй комментарию. Карточки «Оставить» пропусти, для карточек «На рассмотрении» дождись решения.', '',
    ];
    for (const item of ordered) {
      const {choice, note} = readDecision(item.id);
      if (choice === 'pending' && !note.trim()) continue;
      lines.push(`## ${item.id} · ${item.title}`, '', `**Решение** — ${decisionLabels[choice]}`, '');
      if (item.key) lines.push(`**Ключи** — ${item.key}`, '');
      if (choice === 'fix') {
        if (item.why) lines.push('**Причина**', '', item.why, '');
        if (item.after) lines.push('**Предложение**', '', item.after, '');
        if (item.question) lines.push('**Вопрос из карточки**', '', item.question, '');
      }
      if (note.trim()) lines.push('**Комментарий**', '', note.trim(), '');
      if (item.refs?.length) lines.push('**Источники**', '', ...item.refs.map(ref => `- ${ref}`), '');
    }
    return lines.join('\n');
  }

  function downloadText() {
    const url = URL.createObjectURL(new Blob([exportText()], {type: 'text/markdown;charset=utf-8'}));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'skilltree-en-review-decisions.md';
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }

  copy.addEventListener('click', async () => {
    try {
      await navigator.clipboard.writeText(exportText());
      status.textContent = 'Решения скопированы. Вставьте их в чат.';
    } catch {
      downloadText();
      status.textContent = 'Браузер заблокировал копирование. Решения скачаны в .md.';
    }
  });
  download.addEventListener('click', downloadText);
  search.addEventListener('input', updateFilter);
  for (const filter of [area, level, decision]) filter.addEventListener('change', updateFilter);

  for (const item of ordered) {
    const card = createCard(item);
    cardNodes.set(item.id, card);
    cards.append(card);
  }
  updateFilter();
  updateCount();
});
