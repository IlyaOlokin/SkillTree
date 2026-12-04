window.reviewFindings.push(...[
  {
    id: 'TIP-01', area: 'Термины и предметы', level: 'mechanic',
    title: 'Порог Freeze считается по фактически потерянному здоровью',
    key: 'description.freeze1, description.chill4',
    why: 'Фраза «deals more than 40%» включает в чтение урон, поглощённый защитой. В коде порог проверяется после получения урона. Достаточно успешного броска на Chill, даже при нулевой длительности Chill. При естественном окончании Freeze возвращается только замещённый Chill.',
    before: "A hit that applies {chill|Chill} and deals more than 40% of the target's Maximum Health replaces {chill|Chill} with Freeze. This {chill|Chill} returns when Freeze ends.\nIf a hit applies Chill and deals more than 40% of the target's Maximum Health, it applies {freeze|Freeze} instead.",
    after: "Freeze: A hit that passes its {chill|Chill} roll and removes more than 40% of the target's Maximum Health can apply Freeze instead. Any {chill|Chill} it replaces returns when Freeze expires.\nChill: A successful Chill roll can cause {freeze|Freeze} if the hit removes more than 40% of the target's Maximum Health.",
    question: 'Уточнить обе подсказки или оставить порог только в Freeze и дать на него короткую ссылку из Chill?',
    refs: ['Assets/Localization/Descriptions_en.asset:107', 'Assets/Localization/Descriptions_en.asset:487', 'Assets/Scripts/Battle/Effects/Chill.cs:139', 'Assets/Scripts/Battle/Effects/Chill.cs:188', 'Assets/Scripts/Battle/Effects/Freeze.cs:44']
  },
  {
    id: 'TIP-02', area: 'Термины и предметы', level: 'mechanic',
    title: 'Шанс ailment зависит от урона до Block и Barrier',
    key: 'description.ailments3, description.block2',
    why: 'Обе подсказки описывают один порядок расчёта. «Hit damage» можно понять как потерю Health. Обычные Bleed, Ignite, Chill и Overcharge считают шанс после ранней защиты, но до Block и Barrier. Отдельная проверка Freeze происходит после урона.',
    before: "For {bleed|Bleed}, {ignite|Ignite}, {chill|Chill} and {overcharge|Overcharge}, base application chance equals matching hit {damage|damage} as a percentage of the target's Maximum Health.\nBlock does not prevent {effect|Effects} from being applied",
    after: "For {bleed|Bleed}, {ignite|Ignite}, {chill|Chill} and {overcharge|Overcharge}, divide the hit's matching {damage|damage} by the target's Maximum Health to get the base chance. Use damage before {block|Block} and {barrier|Barrier}.\nA hit can still apply {effect|effects} when blocked.",
    question: 'Добавить порядок в общую подсказку Ailments, а в Block оставить короткое следствие?',
    refs: ['Assets/Localization/Descriptions_en.asset:43', 'Assets/Localization/Descriptions_en.asset:91', 'Assets/Scripts/Battle/AttackProcessor.cs:109', 'Assets/Scripts/Battle/AttackProcessor.cs:124', 'Assets/Scripts/Battle/AttackProcessor.cs:144']
  },
  {
    id: 'TIP-03', area: 'Термины и предметы', level: 'mechanic',
    title: 'Полностью заблокированный удар не снимает Fortification',
    key: 'effect.fortification.description, effect.fortification.limit, effect.fortification.consumption',
    why: 'Проверка снятия стаков требует положительного урона после Block и Parry, до Barrier. Максимум 30 указан без оговорки, хотя отдельный стат меняет максимум. Эти правила повторяются в подсказках эффекта и термина.',
    before: 'Maximum 30 stacks. Receiving an attack removes up to 5 stacks, without going below your minimum.',
    after: 'Base maximum: 30 stacks. A hit that still deals damage after {block|Block} and {parryChance|Parry} removes up to 5 stacks before {barrier|Barrier}. Your minimum still applies.',
    question: 'Показать базовый максимум или подставлять текущий максимум владельца?',
    refs: ['Assets/Localization/Descriptions_en.asset:682', 'Assets/Localization/Descriptions_en.asset:805', 'Assets/Scripts/Battle/Effects/FortificationEffect.cs:10', 'Assets/Scripts/Battle/Effects/FortificationEffect.cs:17', 'Assets/Scripts/Battle/Unit.cs:166']
  },
  {
    id: 'TIP-04', area: 'Термины и предметы', level: 'mechanic',
    title: 'Промах не расходует Pain или Vengeance',
    key: 'description.pain1–description.pain4, description.vengeance1, effect.vengeance.description',
    why: 'Тексты обещают расход на следующей атаке. При уклонении обе проверки пропускаются. Для Pain также не назван стат Pain Received и тяжело разобрать, как из запаса получается прирост урона.',
    before: 'Gain percentage of lost Health as Pain. Pain is consumed by your next attack to gain increased {damage|Damage} equal to current Pain percentage of your Maximum Health.\nYour next attack consumes all stacks. Each stack grants 5% more {damage|Damage} and 10% increased {ailment|Ailment} Chance.',
    after: 'Pain: Pain Received sets how much Health lost to hits becomes Pain. Gain twice as much on {lowLife|Low Life}. Your next hit spends all Pain and gains increased {damage|Damage} based on Pain as a percentage of Maximum Health.\nVengeance: Your next hit spends all stacks. Gain [[0]]% more {damage|Damage} and [[1]]% increased {ailment|Ailment} Chance per stack.',
    question: 'Исправить оба эффекта и объединить правила Pain в общую подсказку?',
    refs: ['Assets/Localization/Descriptions_en.asset:297', 'Assets/Localization/Descriptions_en.asset:410', 'Assets/Localization/Descriptions_en.asset:1159', 'Assets/Scripts/Battle/AttackProcessor.cs:62', 'Assets/Scripts/Battle/Effects/Pain.cs:52', 'Assets/Scripts/Battle/Unit.cs:187']
  },
  {
    id: 'TIP-05', area: 'Термины и предметы', level: 'mechanic',
    title: 'Elemental Resistance и сопротивление стихии перемножаются',
    key: 'description.resistance1–description.resistance5',
    why: '«Stack» не говорит, складываются ли проценты. Сопротивления последовательно уменьшают оставшийся урон и имеют отдельные лимиты. В этом же блоке есть опечатка «type have».',
    before: 'Each {elemental|Elemental} {damage|damage} type have also its own matching Resistance. Each Resistance has a default maximum value of 50%. {elemental|Elemental} Resistance and matching Resistance stack',
    after: 'Elemental Resistance reduces all {elemental|elemental} {damage|damage}. Fire, Cold and Lightning Resistance each reduce the remaining damage of their type. Each Resistance is capped at 50% by default.',
    question: 'Объединить пять строк в три предложения с явным порядком расчёта?',
    refs: ['Assets/Localization/Descriptions_en.asset:211', 'Assets/Scripts/Battle/Resistance.cs:57', 'Assets/Scripts/Battle/Resistance.cs:70', 'Assets/Scripts/SkillTree/Modifiers/UnitInnateStats.asset:32']
  },
  {
    id: 'TIP-06', area: 'Термины и предметы', level: 'mechanic',
    title: 'Parry Power не объяснён отдельной подсказкой',
    key: 'description.parry1, description.parry2, orphan IDs 46845600000000003, 46845600000000021',
    why: 'Строки Parry Chance и Parry Power показывают один общий тултип. Две более подробные записи в английской таблице не имеют ключей в Shared Data. Игрок видит «scaled by Parry Power», но не видит, что Power меняет только Attack Progress и как именно.',
    before: 'Parry is rolled only after a successful {block|Block}. Parry doubles the flat damage absorbed by {blockPower|Block Power} for that hit and grants 30% Attack Progress, scaled by Parry Power.',
    after: 'Parry Chance: Chance to parry a blocked hit. A parry applies {blockPower|Block Power} twice and grants 30% base Attack Progress.\nParry Power: Scales the Attack Progress gained on a {parryChance|Parry}. Apply Parry Power to the 30% base gain. The result cannot be below 0%.',
    question: 'Сделать отдельную подсказку Parry Power или дополнить общую? Удалить две записи без ключей после сверки?',
    refs: ['Assets/Localization/Descriptions_en.asset:552', 'Assets/Localization/Descriptions_en.asset:562', 'Assets/Localization/Descriptions_en.asset:568', 'Assets/Scripts/Battle/Parry.cs:20', 'Assets/Scenes/MainScene.unity:212016', 'Assets/Scenes/MainScene.unity:363892']
  },
  {
    id: 'TIP-07', area: 'Термины и предметы', level: 'standard',
    title: 'Hallowed Health и Profaned Health нужны одинаковые условия',
    key: 'description.hallowedHealth1, description.profanedHealth1',
    why: 'В Hallowed Health двойная запятая, а «current Health is within» тяжело читать. Оба эффекта проверяются на входящей атаке перед снижением урона. Добавление «from hits» прояснит область действия.',
    before: 'While your current Health is within Hallowed Health,, take 50% less {damage|Damage}\nWhile your current Health is within Profaned Health, take 100% more {damage|Damage}',
    after: 'While your Health is in the Hallowed segment, take 50% less {damage|damage} from hits.\nWhile your Health is in the Profaned segment, take 100% more {damage|damage} from hits.',
    question: 'Использовать «Health segment» в обеих подсказках и соответствующих модификаторах?',
    refs: ['Assets/Localization/Descriptions_en.asset:262', 'Assets/Localization/Descriptions_en.asset:513', 'Assets/Scripts/SkillTree/Modifiers/SpecialMods/HallowedDamageTakenModifier.cs:15', 'Assets/Scripts/SkillTree/Modifiers/SpecialMods/ProfanedDamageTakenModifier.cs:14']
  },
  {
    id: 'TIP-08', area: 'Термины и предметы', level: 'standard',
    title: 'У Sunder, Distract и Expose общий шаблон',
    key: 'description.sunder1–3, description.distract1–3, description.expose1–3',
    why: 'Каждая подсказка начинает с одинаковой фразы «can be applied to units». Эффекты совпадают по длительности и используют базовое снижение, которое могут менять Power и Mitigation.',
    before: 'Sunder is an {effect|Effect} that can be applied to units. It reduces {armor|Armor} by 20%. Sunder lasts 5 seconds.',
    after: 'Sunder: Reduces {armor|Armor} by 20% for 5 seconds by default.\nDistract: Reduces {accuracy|Accuracy} by 20% for 5 seconds by default.\nExpose: Reduces {ailmentGuard|Ailment Guard} by 30% for 5 seconds by default.',
    question: 'Привести все три описания к одному предложению?',
    refs: ['Assets/Localization/Descriptions_en.asset:126', 'Assets/Localization/Descriptions_en.asset:199', 'Assets/Localization/Descriptions_en.asset:329', 'Docs/Systems/AilmentsAndDebuffs.md:161']
  },
  {
    id: 'TIP-09', area: 'Термины и предметы', level: 'standard',
    title: 'У Bleed и Ignite вместо «stores» описать, как наносится урон',
    key: 'description.bleed1–3, description.ignite1–3',
    why: 'Bleed и Ignite похожи по базовой доле, но отличаются повторным наложением и распределением урона. Прямой параллельный шаблон показывает различие и экономит строку. «By default» оставляет место для Power и Mitigation.',
    before: 'It stores 30% of dealt {physical|Physical} {damage|damage} as {damage|damage} over time. Each Bleed stack is a separate effect, and deals its stored {damage|damage} evenly over 5 seconds.\nIt stores 30% of dealt {fire|Fire} {damage|damage} in a single burning pool.',
    after: "Bleed: By default, each stack deals 30% of the hit's {physical|physical} {damage|damage} over 5 seconds. Stacks deal damage independently.\nIgnite: By default, each application adds 30% of the hit's {fire|fire} {damage|damage} to one pool. Ignite deals 40% of the remaining pool per second.",
    question: 'Переписать в одном шаблоне, сохранив тип урона, базовые проценты и различие между стаками и общим запасом?',
    refs: ['Assets/Localization/Descriptions_en.asset:73', 'Assets/Localization/Descriptions_en.asset:167', 'Docs/Systems/AilmentsAndDebuffs.md:65']
  },
  {
    id: 'TIP-10', area: 'Термины и предметы', level: 'standard',
    title: 'Barrier дублирует тип урона в каждом предложении',
    key: 'description.barrier1–description.barrier4',
    why: 'Сейчас «physical damage» повторяется четыре раза. Игроку нужны тип по умолчанию, сколько поглощает заряд, когда ломается и куда девается остаток. Правило о временных зарядах остаётся.',
    before: 'By default, Barrier charges absorb {physical|physical} {damage|damage} before Health is hit. A Barrier charge breaks when it absorbs {physical|physical} {damage|damage}. Each charge absorbs {physical|physical} {damage|damage} up to {barrierCapacity|Barrier Capacity}. Remaining {physical|physical} {damage|damage} passes from charge to charge.',
    after: 'By default, Barrier charges absorb {physical|physical} {damage|damage} up to their {barrierCapacity|Barrier Capacity}, then break. Any excess passes to the next charge or reaches Health. Temporary charges break first and cannot be restored.',
    question: 'Объединить повторяющиеся правила Barrier в три предложения?',
    refs: ['Assets/Localization/Descriptions_en.asset:53', 'Assets/Scripts/Battle/Barrier.cs', 'Docs/Systems/DefencesAndResources.md:129']
  },
  {
    id: 'TIP-11', area: 'Термины и предметы', level: 'standard',
    title: 'Mystic Damage и Absorption надо объяснить от лица цели',
    key: 'description.mystic2–4, description.lightAbsorption1–3, description.darknessAbsorption1–3',
    why: '«Absorbs target Health» звучит как лечение атакующего или немедленное уменьшение Health. Код накапливает отдельное значение. В описании обоих дебаффов «Gain 1 stack» звучит как выгода игрока. Свет и тьма уменьшают накопление друг друга.',
    before: "Mystic {damage|Damage} absorbs target Health. If target Health falls to the absorbed amount, the target dies. {light|Light} and {darkness|Darkness} {damage|Damage} cancel each other and each other's absorption.\nBuilt by {light|Light} {damage|Damage}. Gain 1 stack per 5% of Maximum Health absorbed.",
    after: "Mystic {damage|damage} builds Absorption on the target. The target dies when its Health reaches or falls below its Absorption. {light|Light} and {darkness|Darkness} {damage|damage} reduce each other's Absorption.\n{light|Light} {damage|damage} builds Light Absorption. The target gains 1 stack per 5% of its Maximum Health absorbed.\n{darkness|Darkness} {damage|damage} builds Darkness Absorption. The target gains 1 stack per 5% of its Maximum Health absorbed.",
    question: 'Утвердить общий шаблон для светлого и тёмного поглощения?',
    refs: ['Assets/Localization/Descriptions_en.asset:437', 'Assets/Localization/Descriptions_en.asset:457', 'Assets/Localization/Descriptions_en.asset:474', 'Assets/Localization/Descriptions_en.asset:492', 'Assets/Scripts/Battle/MysticHealth.cs:70', 'Assets/Scripts/Battle/MysticHealth.cs:125', 'Assets/Scripts/Battle/MysticHealth.cs:163']
  },
  {
    id: 'TIP-12', area: 'Термины и предметы', level: 'standard',
    title: 'Gem показывает английский текст в обход таблицы',
    key: 'description.gem1, description.gem2',
    why: 'Общий тултип Gem использует два английских литерала на ассете, хотя для них уже есть ключи. Правки в таблице не попадут в эту подсказку. Для эффекта гема сокет должен быть активен, а для Bridge Gem нужна законченная связь.',
    before: 'Gems can be placed into {socketnode|Socket Nodes}\nGem grants its effect only while placed in a {socketnode|Socket Node}',
    after: 'A Gem grants its effect while socketed in an active {socketnode|Socket Node}.',
    question: 'Подключить существующий ключ к ассету и сократить общее описание?',
    refs: ['Assets/Localization/Descriptions_en.asset:158', 'Assets/Scripts/TooltipSystem/Descriptions/Gem.asset:18', 'Assets/Scripts/TooltipSystem/TooltipDescriptionData.cs:62', 'Assets/Scripts/SkillTree/SocketNode.cs:34']
  },
  {
    id: 'TIP-13', area: 'Термины и предметы', level: 'standard',
    title: 'Названия предметов показывают внутренние имена ассетов',
    key: 'ItemDefinition.displayName, item.increaseNodePower.name',
    why: 'При пустом Display Name используется имя ассета. В наградах Level 10 и 20 найден IndependentNodeAllocationItem, в магазине Shop 2 найден IncreaseNodePowerItem_0.2. У варианта 0.5 и двух гемов тоже пустое имя, но вывод этих трёх в текущей игре не подтверждён.',
    before: 'IndependentNodeAllocationItem\nIncreaseNodePowerItem_0.2\nIncreaseNodePowerItem_0.5\nAddedEvasionGem_24\nAddedBarrierCapacity_24',
    after: 'Independent Allocation\nNode Power\nNode Power\nEvasion Gem\nBarrier Capacity Gem',
    question: 'Как назвать предмет независимого выделения? Нужна ли величина прямо в имени расходника Node Power?',
    refs: ['Assets/Scripts/Items/ItemDefinition.cs:19', 'Assets/Resources/Items/IndependentNodeAllocationItem.asset:16', 'Assets/EnemyConfig/Locations/Level10/Level10.asset:31', 'Assets/EnemyConfig/Locations/Level20/Level20.asset:28', 'Assets/EnemyConfig/Locations/Shops/Shop2Definition.asset:70', 'Assets/LootConfig/DefaultDropTable.asset:36']
  },
  {
    id: 'TIP-14', area: 'Термины и предметы', level: 'mechanic',
    title: 'Расходники для узлов должны говорить, что изменят',
    key: 'item.increaseNodePower.description, item.increaseNodePower.maxPermanentPower, item.independentNodeAllocation.description, item.unlockNode.description',
    why: 'Увеличение Node Power постоянное и прибавляет величину напрямую до лимита. У независимого выделения есть важное условие: узел должен быть открыт. Оно сразу выделяет узел без соединения с корнем и без траты очков. Node Key открывает узел для выделения.',
    before: "Apply to a node that can change {power|Power} to increase its {power|Power} by [[0]]%. This item cannot raise a node's permanent {power|Power} above 100%.\nApply to an unallocated node to allocate it permanently without a root connection.\nApply to a locked node to unlock it for allocation.",
    after: 'Node Power: Add [[0]]% permanent {power|Power} to an eligible node, up to 100%.\nIndependent Allocation: Permanently allocates an eligible unlocked node without a root connection or Skill Points.\nNode Key: Unlocks a locked node for allocation.',
    question: 'Утвердить эти короткие описания? Считать «[[0]]% permanent Power» достаточно ясным для прибавки в процентных пунктах?',
    refs: ['Assets/Localization/Descriptions_en.asset:401', 'Assets/Localization/Descriptions_en.asset:585', 'Assets/Scripts/Items/IndependentNodeAllocationItemDefinition.cs:14', 'Assets/Scripts/SkillTree/Node.cs:115', 'Assets/Scripts/SkillTree/Node.cs:183', 'Assets/Scripts/SkillTree/Node.cs:450']
  },
  {
    id: 'TIP-15', area: 'Термины и предметы', level: 'standard',
    title: 'Dark Soul должен объяснять, что такое «zone limit»',
    key: 'item.darkSoul.description',
    why: 'Игроку важно, что открывается дополнительное место для узлов в зоне. «Moves the camera» описывает показ результата. При последующем использовании меняется только лимит.',
    before: 'The first use increases the zone limit by 1, reveals part of the skill tree and moves the camera there. Each subsequent use increases the limit by 3.',
    after: 'First use: Reveals part of the skill tree and lets you allocate 1 more node in the zone. Later uses: Each lets you allocate 3 more nodes in that zone.',
    question: 'Оставить только результат для игрока или сохранить упоминание перемещения камеры?',
    refs: ['Assets/Localization/Descriptions_en.asset:1228', 'Assets/Scripts/SkillTree/MainSkillTree.cs:414', 'Assets/Scripts/SkillTree/MainSkillTree.cs:449']
  },
  {
    id: 'TIP-16', area: 'Термины и предметы', level: 'standard',
    title: 'Accuracy и Evasion говорят об одном расчёте разными словами',
    key: 'description.accuracy1–2, description.evasion1–2',
    why: '«Its hit chance is checked against defender Evasion» и «Its dodge chance is checked against attacker Accuracy» выглядят как две проверки. Источник вычисляет одну вероятность попадания по рейтингу обеих сторон.',
    before: 'Increases chance to land an attack. Its hit chance is checked against defender {evasion|Evasion}.\nGives attacks a chance to miss entirely. Its dodge chance is checked against attacker {accuracy|Accuracy}.',
    after: "Accuracy: Raises your chance to hit. Compared with the target's {evasion|Evasion}.\nEvasion: Raises your chance to evade a hit. Compared with the attacker's {accuracy|Accuracy}.",
    question: 'Привести эти два тултипа к одному шаблону и использовать evade как название механики?',
    refs: ['Assets/Localization/Descriptions_en.asset:26', 'Assets/Localization/Descriptions_en.asset:150', 'Assets/Scripts/Battle/Evasion.cs:20']
  },
  {
    id: 'TIP-17', area: 'Термины и предметы', level: 'standard',
    title: 'Общее описание Effect повторяет заголовок',
    key: 'description.effect1, description.effect2',
    why: '«Effects can be applied to units» почти ничего не сообщает игроку. Полезно объяснить, что эффект меняет состояние бойца и что Ailments входят в эту группу.',
    before: 'Effects can be applied to units. Effects include various negative effects, as well as {ailment|Ailments}.',
    after: 'Effects change how a fighter acts or takes damage. They include buffs, debuffs and {ailment|ailments}.',
    question: 'Оставить один короткий общий тултип или убрать его там, где конкретный эффект уже описан?',
    refs: ['Assets/Localization/Descriptions_en.asset:138', 'Assets/Scripts/TooltipSystem/Descriptions/Effect.asset:18']
  },
  {
    id: 'TIP-18', area: 'Термины и предметы', level: 'standard',
    title: 'Attack Progress в Stat Window назван по-разному',
    key: 'enum.StatType.AttackProgressOnHitTaken, AttackProgressOnMiss, AttackProgressOnAilmentApplied, AttackProgressOnEvade, AttackProgressOnCrit, AttackProgressOnKill',
    why: 'Три названия вставляют «Change», другие показывают тот же тип величины без него. «On Ailment Applied» также оставляет неясным, чьё применение считается. Знак числового значения показывает направление.',
    before: 'Attack Progress Change on Hit Taken\nAttack Progress Change on Miss\nAttack Progress Change on Ailment Applied\nAttack Progress on Evade\nAttack Progress on Crit',
    after: 'Attack Progress on Taking a Hit\nAttack Progress on Miss\nAttack Progress on Applying an Ailment\nAttack Progress on Evade\nAttack Progress on Crit',
    question: 'Убрать «Change» из всей группы или сохранить его во всех названиях?',
    refs: ['Assets/Localization/Descriptions_en.asset:822', 'Assets/Localization/Descriptions_en.asset:842', 'Assets/Localization/Descriptions_en.asset:1196', 'Assets/Scripts/Battle/Unit.cs:185']
  },
  {
    id: 'TIP-19', area: 'Термины и предметы', level: 'idea',
    title: 'Skill Point лучше объяснить действием',
    key: 'GrantSkillPointsConsumable.displayName, GrantSkillPointsConsumable.description',
    why: 'В инвентаре видно только имя «Skill Point». Предмет расходуется и выдаёт 1 очко, поэтому короткая строка снимает вопрос, считается ли предмет уже выданным очком.',
    before: 'Skill Point\n[No description]',
    after: 'Skill Point\nUse to gain 1 Skill Point.',
    question: 'Добавить короткую подсказку или оставить только название предмета?',
    refs: ['Assets/Resources/Items/GrantSkillPointsConsumable.asset:16', 'Assets/Scripts/Items/GrantSkillPointsConsumableDefinition.cs:12']
  },
  {
    id: 'TIP-20', area: 'Термины и предметы', level: 'idea',
    title: 'Пояснить, когда Crit Chance выше 100% полезен',
    key: 'description.crit1, description.crit2',
    why: 'Общая подсказка сообщает только о вероятности и бонусе. В обычной атаке есть один уровень Crit, отдельный модификатор включает дополнительные уровни. Правило полезно при выборе узлов на Crit, а формула нужна в подсказке этого модификатора.',
    before: '{crit|Crit} Chance is the chance for an attack to deal extra damage. {crit|Crit} Damage Bonus determines how much extra damage a {crit|critical} hit deals.',
    after: '{crit|Crit} Chance is the chance for a hit to deal extra damage. Chance above 100% can add extra {crit|Crit} layers when a modifier enables them. Each layer adds the {crit|Crit} Damage Bonus once.',
    question: 'Уточнить условие в общем Crit или оставить подробности только у модификатора?',
    refs: ['Assets/Localization/Descriptions_en.asset:1037', 'Assets/Scripts/Battle/DamageCalculator.cs:33', 'Assets/Scripts/SkillTree/Modifiers/SpecialMods/MultiCritModifier.cs:17']
  }
]);
