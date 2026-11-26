export const buildNames = {
  'strength-balanced':'Сила',
  'dexterity-balanced':'Ловкость',
  'intelligence-fire-balanced':'Интеллект · огонь',
  'intelligence-lightning-balanced':'Интеллект · молния',
  'intelligence-cold-balanced':'Интеллект · холод'
};

// The first choice on each axis is the original v3 policy.
export const axes = [
  {key:'nodeFocuses', label:'Приоритет узлов', choices:{standard:'Стандартный', major:'Большие узлы', sockets:'Сокеты под самоцветы'}},
  {key:'treeDirections', label:'Путь по дереву', choices:{neutral:'Без предпочтения', near:'Ближе к старту', far:'Дальше от старта'}},
  {key:'combatStyles', label:'Боевой приоритет', choices:{balanced:'Баланс', damage:'Урон', defence:'Защита'}}
];

export function selectedChoices(config, axis) {
  return config[axis.key] === undefined ? [Object.keys(axis.choices)[0]] : config[axis.key];
}

export function behaviorSelections(input) {
  const result = {};
  for (const axis of axes) {
    const requested = selectedChoices(input, axis);
    const options = Object.keys(axis.choices);
    if (!Array.isArray(requested) || !requested.length || new Set(requested).size !== requested.length ||
        requested.some(id => !options.includes(id))) throw Error('Проверьте выбор в группе «'+axis.label+'».');
    result[axis.key] = options.filter(id => requested.includes(id));
  }
  return result;
}

export function variants(config) {
  const result = [];
  for (const base of config.strategies)
    for (const nodeFocus of selectedChoices(config,axes[0]))
      for (const treeDirection of selectedChoices(config,axes[1]))
        for (const style of selectedChoices(config,axes[2])) {
          const standard = nodeFocus === 'standard' && treeDirection === 'neutral' && style === 'balanced';
          const name = standard ? base : [base,nodeFocus,treeDirection,style].join('__');
          result.push({name,base,nodeFocus,treeDirection,style});
        }
  return result;
}

export function selectionForStrategy(name) {
  const [base, nodeFocus='standard', treeDirection='neutral', style='balanced'] = name.split('__');
  return {strategies:[base], nodeFocuses:[nodeFocus], treeDirections:[treeDirection], combatStyles:[style]};
}

export function variantLabel(name) {
  const config = selectionForStrategy(name);
  const base = config.strategies[0];
  const choices = axes.map(axis => axis.choices[config[axis.key][0]]);
  if (choices.some(choice=>!choice)) return name;
  return [buildNames[base] || base,...choices].join(' · ');
}
