window.reviewFindings.push(...[
  {
    id: 'MOD-01', area: 'Модификаторы', level: 'mechanic',
    title: 'Пробой от Dexterity действует только на стихийные сопротивления',
    key: 'modifier.dexterityElementalResistanceBypass.description',
    before: 'Every [[0]] {dexterity|Dexterity} grants [[1]]% chance for Hits to treat positive {resistance|Resistances} as 0%. {crit|Critical} hits have double this chance.',
    after: 'Hits gain [[1]]% chance per [[0]] {dexterity|Dexterity} to ignore positive {elemental|elemental} {resistance|resistances}. {crit|Critical} hits double this chance.',
    why: 'Проверка обнуляет положительные Elemental, Fire, Cold и Lightning Resistance. Отрицательные значения сохраняются. Шанс растёт пропорционально Dexterity, включая неполные шаги.',
    question: 'Уточнить область пробоя и сохранить короткую формулировку?',
    refs: ['Assets/Localization/Modifiers_en.asset:2083','Assets/Scripts/Battle/Resistance.cs:16','Assets/Scripts/Battle/Resistance.cs:75','Assets/Scripts/SkillTree/Modifiers/SpecialMods/DexterityElementalResistanceBypass.cs:50']
  },
  {
    id: 'MOD-02', area: 'Модификаторы', level: 'mechanic',
    title: 'Два слабых элемента всё ещё учитывают общее сопротивление',
    key: 'modifier.lowestElementalDamagePenetratesResistance.description',
    before: 'The two lowest-damage elements in each attack fully penetrate their Resistances.',
    after: 'In each attack, your two lowest-damage elements ignore their own positive {resistance|Resistances}. Shared Elemental Resistance still applies.',
    why: 'Код исключает два индивидуальных сопротивления только при положительном значении. При равном максимуме выбор делает порядок Fire, Cold, Lightning. Общее Elemental Resistance рассчитывается отдельно.',
    question: 'Уточнить пробой в модификаторе? Нужен ли в подсказке отдельный порядок разрешения ничьей?',
    refs: ['Assets/Localization/Modifiers_en.asset:2463','Assets/Scripts/Battle/Resistance.cs:16','Assets/Scripts/Battle/Resistance.cs:24','Assets/Scripts/Battle/Resistance.cs:75']
  },
  {
    id: 'MOD-03', area: 'Модификаторы', level: 'mechanic',
    title: 'Три разных способа считать Barrier',
    key: 'modifier.modifierPerBarrierCount.description, modifier.modifierContainerPerActiveBarrier.description, modifier.modifierContainerPerMissingBarrier.description',
    before: "[[0]] per Barrier Count\nAdds '[[0]]' per active {barrier|Barrier}\nGain '[[0]]' per missing {barrier|Barrier}",
    after: '[[0]] per regular {barrier|Barrier} slot and per temporary {barrier|Barrier} you have\n[[0]] per active {barrier|Barrier}, including temporary Barriers\n[[0]] per missing regular {barrier|Barrier}',
    why: 'Первый считает все обычные слоты и имеющиеся временные заряды. Второй считает занятые слоты и временные заряды. Третий считает только пустые обычные слоты. Игроку важно видеть это различие при выборе узлов на временные Barrier.',
    question: 'Утвердить regular, active и temporary для этих трёх формул?',
    refs: ['Assets/Localization/Modifiers_en.asset:1446','Assets/Localization/Modifiers_en.asset:1653','Assets/Localization/Modifiers_en.asset:2941','Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierPerBarrierCount.cs:44','Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerPerActiveBarrier.cs:40','Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerPerMissingBarrier.cs:70']
  },
  {
    id: 'MOD-04', area: 'Модификаторы', level: 'mechanic',
    title: 'Слияние Bleed срабатывает при твоём наложении',
    key: 'modifier.mergeBleedStacks.description',
    before: 'If a target has at least [[0]] {bleed|Bleed} stacks, those stacks merge into one {bleed|Bleed} with [[1]]% more remaining {damage|damage} and refreshed duration.',
    after: 'When you apply {bleed|Bleed}, merge the target’s stacks if it has at least [[0]]. The new stack has [[1]]% more remaining {damage|damage} and a fresh duration.',
    why: 'Текущий текст звучит как постоянная проверка числа стаков. Модификатор слушает событие наложения Bleed владельцем, поэтому чужой Bleed сам по себе не запускает слияние.',
    question: 'Указать источник срабатывания?',
    refs: ['Assets/Localization/Modifiers_en.asset:1888','Assets/Scripts/SkillTree/Modifiers/SpecialMods/MergeBleedStacks.cs:30','Assets/Scripts/Battle/Effects/Bleed.cs:131']
  },
  {
    id: 'MOD-05', area: 'Модификаторы', level: 'mechanic',
    title: 'Mystic shift ограничивает штраф и пропускает ничью',
    key: 'modifier.shiftMysticDamageToHigherType.description',
    before: '+[[0]] Damage to your stronger {mystic|Mystic} type and -[[0]] Damage to the weaker one.',
    after: 'Your stronger {mystic|Mystic} type gains [[0]] added {damage|damage}. Your weaker type loses up to [[0]] added {damage|damage}. Equal types are unchanged.',
    why: 'Сильный тип получает полную добавку. Слабый теряет максимум своё текущее Added Damage. При равенстве расчёт пропускает модификатор.',
    question: 'Показать оба исключения прямо в описании узла?',
    refs: ['Assets/Localization/Modifiers_en.asset:3005','Assets/Scripts/SkillTree/Modifiers/SpecialMods/ShiftMysticDamageToHigherType.cs:25']
  },
  {
    id: 'MOD-06', area: 'Модификаторы', level: 'mechanic',
    title: 'Attribute Based Resistances говорит про все сопротивления',
    key: 'modifier.attributeBasedResistances.description',
    before: 'You cannot gain {resistance|Resistance} from normal modifiers.',
    after: 'Gain {elemental|Elemental} and individual elemental {resistance|Resistances} from Attributes. Direct modifiers to those Resistances are removed.',
    why: 'Фраза normal modifiers требует догадки. Очистка касается только четырёх обычных статов сопротивления. Четыре отдельные строки на том же узле задают связь с атрибутами и значения.',
    question: 'Уточнить ограничение, оставив числовую раскладку в существующих строках?',
    refs: ['Assets/Localization/Modifiers_en.asset:2005','Assets/Scripts/SkillTree/Modifiers/SpecialMods/AttributeBasedResistancesModifier.cs:10','Assets/Scripts/StatCalculator.cs:45','Assets/Scenes/MainScene.unity:29458']
  },
  {
    id: 'MOD-07', area: 'Модификаторы', level: 'mechanic',
    title: 'Условие без Absorption допускает неверное прочтение',
    key: 'modifier.modifierContainerIfAbsorptionState.noAbsorption.description',
    before: 'While you have no {lightAbsorption|Light Absorption} or {darknessAbsorption|Darkness Absorption}, [[0]]',
    after: 'While you have neither {lightAbsorption|Light Absorption} nor {darknessAbsorption|Darkness Absorption}, [[0]]',
    why: 'Условие требует отсутствия обоих эффектов. Конструкция no A or B допускает чтение, при котором отсутствие одного эффекта уже достаточно.',
    question: 'Заменить на однозначное neither … nor?',
    refs: ['Assets/Localization/Modifiers_en.asset:2036','Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerIfAbsorptionState.cs:84']
  },
  {
    id: 'MOD-08', area: 'Модификаторы', level: 'mechanic',
    title: 'Бонус до первого попадания сбрасывается при каждой попытке',
    key: 'modifier.untilFirstHitTaken.withModifier',
    before: 'From the start of each level until you take a hit, [[0]]',
    after: '[[0]] until you take your first hit each attempt. Blocks and fully absorbed hits count.',
    why: 'Перезапуск и повторное прохождение того же уровня открывают условие заново. Полностью поглощённое или заблокированное попадание убирает бонус даже при нулевой потере Health.',
    question: 'Уточнить попытку и указать, какие попадания снимают бонус?',
    refs: ['Assets/Localization/Modifiers_en.asset:2961','Assets/Scripts/SkillTree/Modifiers/SpecialMods/UntilFirstHitTakenModifier.cs:16','Docs/Systems/StatsAndModifiers.md:83']
  },
  {
    id: 'MOD-09', area: 'Модификаторы', level: 'mechanic',
    title: 'Плоский Attack Speed дан без единиц',
    key: 'modifier.fixedAttackSpeed.description',
    before: 'Your Attack Speed is fixed at [[0]]',
    after: 'Your Attack Speed is fixed at [[0]] attacks per second.',
    why: 'Значение 0.2 само по себе можно принять за множитель или секунды. Код начисляет Attack Progress с этой скоростью до 1 за цикл основной атаки.',
    question: 'Добавить единицы к этому модификатору?',
    refs: ['Assets/Localization/Modifiers_en.asset:1534','Assets/Scripts/SkillTree/Modifiers/SpecialMods/FixedAttackSpeedModifier.cs:11','Assets/Scripts/Battle/Attacker.cs:105']
  },
  {
    id: 'MOD-10', area: 'Модификаторы', level: 'mechanic',
    title: 'Циклический шанс меняется с каждой атакой, включая промах',
    key: 'modifier.cyclicAilmentChance.description',
    before: 'Attacks cycle between [[0]]% increased {ignite|Ignite}, {chill|Chill}, and {overcharge|Overcharge} Chance.',
    after: 'Each attack has [[0]]% increased chance to apply one ailment. Cycle through {ignite|Ignite}, {chill|Chill}, then {overcharge|Overcharge}. Misses advance the cycle.',
    why: 'Бонус каждый раз относится к одному эффекту. Индекс увеличивается после завершения атаки, когда она попала или промахнулась. Дополнительная строка снимает неопределённость для планирования билда.',
    question: 'Явно назвать порядок и учёт промахов?',
    refs: ['Assets/Localization/Modifiers_en.asset:2049','Assets/Scripts/Battle/Effects/CyclicAilmentChanceIndicatorEffect.cs:18','Assets/Scripts/Battle/Effects/CyclicAilmentChanceIndicatorEffect.cs:127','Assets/Scripts/Battle/Unit.cs:209']
  },
  {
    id: 'MOD-11', area: 'Модификаторы', level: 'standard',
    title: 'Рабочие описания выпадают из английской таблицы',
    key: [
      'modifier.addAttributeModifierContainer.multi',
      'modifier.addAttributeModifierContainer.noModifier',
      'modifier.addAttributeModifierContainer.single',
      'modifier.attributePower.description',
      'modifier.attributePower.lessEffective',
      'modifier.attributePower.moreEffective',
      'modifier.attributePower.noBonuses',
      'modifier.blockEmpowersNextAttack.description',
      'modifier.chillReducesEvasionAndRegeneration.poweredDescription',
      'modifier.container.removed.LifeStealTypeMask',
      'modifier.damageTypeMask.none',
      'modifier.dualWielding.description',
      'modifier.emptyDescription',
      'modifier.enemyExperienceReward.description',
      'modifier.healthRegen.percent',
      'modifier.igniteBurstOnHit.description',
      'modifier.modifierContainerIfTargetHasEffect.description',
      'modifier.modifierContainerIfTargetHasEffect.noModifier',
      'modifier.modifierContainerPerActiveBarrier.noModifier',
      'modifier.modifierPerBarrierCount.noModifier',
      'modifier.noArmor.noModifier',
      'modifier.redistributeAttributesEvenly.description'
    ].join(', '),
    before: '{chill|Chill} also applies 20% decreased {evasion|Evasion} and 50% decreased Health Regeneration\nAfter {block|Block}: next attack gains +[[0]]% more Physical Damage and always applies {bleed|Bleed}\n[[0]] damage no longer grants {lifeSteal|Life Steal}',
    after: '{chill|Chill} also applies [[0]]% decreased {evasion|Evasion} and [[1]]% decreased Health Regeneration.\nAfter you {block|block}, your next attack deals [[0]]% more {physical|Physical} {damage|damage} and applies {bleed|Bleed} on hit.\n[[0]] {damage|damage} no longer grants {lifeSteal|Life Steal}.',
    why: 'В таблице есть все 744 объявленных ID. В Shared Data отсутствуют 22 буквальных ключа из C#. Строка Chill с 20% и 50% осталась в таблице, а рабочий ключ имеет два аргумента и показывает резервную строку C#. Последние два примера тоже идут из C#. В число 22 входят служебные варианты пустых конфигураций.',
    question: 'Внести фактически используемые строки в таблицу? Включать ли служебные варианты в тот же проход?',
    refs: ['Assets/Localization/Modifiers_en.asset:1557','Assets/Localization/Modifiers Shared Data.asset','Assets/Scripts/SkillTree/Modifiers/SpecialMods/ChillReducesEvasionAndRegeneration.cs:54','Assets/Scripts/SkillTree/Modifiers/ReactMods/BlockEmpowersNextAttack.cs:46','Assets/Scripts/SkillTree/Modifiers/SpecialMods/AddAttributeModifierContainer.cs:40','Assets/Scripts/SkillTree/Modifiers/Modifier.cs:275','Assets/Scenes/MainScene.unity:29465','Assets/Scenes/MainScene.unity:167515','Assets/Scenes/MainScene.unity:290558','Assets/Scenes/MainScene.unity:327249']
  },
  {
    id: 'MOD-12', area: 'Модификаторы', level: 'standard',
    title: 'Одинаковые триггеры оформлены разными фразами',
    key: 'modifier.blockRestoresBarrier.description, modifier.evadeRestoresHealth.description, modifier.enemyKillRestoresBarrier.description, modifier.enemyKillGrantsEmbers.description, modifier.container.added.HealthRestoredOnKill, modifier.container.added.AttackProgressOnAilmentApplied',
    before: 'After {block|Block}: restore 1 {barrier|Barrier}\nOn Evade: restore [[0]]% of Maximum Health.\nKilling an enemy restores 1 {barrier|Barrier}\nOn Kill: gain [[0]] {embers|Embers} charges.\nOn Ailment Applied: gain [[0]] Attack Progress',
    after: 'When you {block|block}, restore 1 {barrier|Barrier}.\nWhen you evade, restore [[0]]% of Maximum Health.\nWhen you kill an enemy, restore 1 {barrier|Barrier}.\nWhen you kill an enemy, gain [[0]] {embers|Embers} charges.\nWhen your attack applies an {ailment|ailment}, gain [[0]] Attack Progress.',
    why: 'У одинаковых событий перемешаны On, After, When и отглагольные конструкции. Особенно заметно при сравнении двух бонусов за убийство. Формат When you явно различает своё действие, попадание по игроку и событие на цели.',
    question: 'Выбрать полные фразы When you или короткие On Kill / On Evade как основной стиль для всего семейства?',
    refs: ['Assets/Localization/Modifiers_en.asset:1852','Assets/Localization/Modifiers_en.asset:2397','Assets/Localization/Modifiers_en.asset:2451','Assets/Localization/Modifiers_en.asset:2801','Assets/Localization/Modifiers_en.asset:2651','Assets/Localization/Modifiers_en.asset:2900']
  },
  {
    id: 'MOD-13', area: 'Модификаторы', level: 'standard',
    title: 'Формулировки на каждый стак и на каждое значение',
    key: 'modifier.modifierContainerPerTargetBleed.description, modifier.modifierContainerPerTargetAbsorptionStack.description, modifier.modifierContainerPerUniqueAilmentOnTarget.description, modifier.addTotalAttributesModifierContainer.single, modifier.addTotalAttributesModifierContainer.multi',
    before: "For this attack, gain '[[0]]' per {bleed|Bleed} on the target\nFor this attack, gain '[[0]]' per stack of [[1]] on the target\nAdds '[[0]]' per 1 total point of All Attributes\nAdds '[[0]]' per [[1]] total points of Attributes",
    after: '[[0]] for this attack per {bleed|Bleed} stack on the target.\n[[0]] for this attack per [[1]] stack on the target.\n[[0]] per point across all Attributes.\n[[0]] per [[1]] points across all Attributes.',
    why: 'Один шаблон считает Bleed stacks, но слово stack пропущено. Другой лишний раз оборачивает уже готовую строку модификатора в кавычки. У одного свойства смешаны Attributes и All Attributes.',
    question: 'Привести семейство к [[0]] per …, сохранить указание for this attack для временных бонусов и явно назвать stacks?',
    refs: ['Assets/Localization/Modifiers_en.asset:1985','Assets/Localization/Modifiers_en.asset:2505','Assets/Localization/Modifiers_en.asset:2879','Assets/Localization/Modifiers_en.asset:2932','Assets/Scripts/SkillTree/Modifiers/SpecialMods/BleedPowerForBleedStacks.cs:28']
  },
  {
    id: 'MOD-14', area: 'Модификаторы', level: 'standard',
    title: 'Встроенные подсказки Armor, Barrier и Physical местами пропущены',
    key: 'modifier.noArmor.withModifier, modifier.container.added.ArmorAsMysticNegation, modifier.container.added.BarrierDamageTypeMask, modifier.bleedHealsInsteadOfDamage.description, modifier.container.added.ElementalDamageTakenAsPhysicalChance',
    before: 'While you have no Armor, [[0]]\nGain [[0]] of Armor as additional Mystic Negation.\nBarrier blocks [[0]] {damage|damage}\nBleed on you restores Health instead of dealing Damage.',
    after: 'While you have no {armor|Armor}, [[0]]\nGain [[0]] of {armor|Armor} as {mysticNegation|Mystic Negation}.\n{barrier|Barrier} absorbs [[0]] {damage|damage}.\n{bleed|Bleed} on you restores Health instead of dealing {damage|damage}.',
    why: 'У терминов уже есть зарегистрированные подсказки. В аналогичных строках они доступны, например в отдельном модификаторе Armor as Mystic Negation. Для Barrier глагол absorbs согласуется с его глоссарием и помогает отделить его от механики Block.',
    question: 'Добавить пропущенные ссылки в описаниях и использовать absorbs для Barrier?',
    refs: ['Assets/Localization/Modifiers_en.asset:1030','Assets/Localization/Modifiers_en.asset:1438','Assets/Localization/Modifiers_en.asset:2105','Assets/Localization/Modifiers_en.asset:2455','Assets/Localization/Modifiers_en.asset:2675','Assets/Localization/Modifiers_en.asset:2700','Assets/Scripts/TooltipSystem/TooltipTerms.asset']
  },
  {
    id: 'MOD-15', area: 'Модификаторы', level: 'standard',
    title: 'Подробный текст Barrier Sacrifice можно сократить',
    key: 'modifier.barrierSacrificeAttack.description',
    before: "Before every [[0]] attacks, spend up to [[1]] available {barrier|Barriers}. Grant '[[2]]' to that attack per Barrier spent, as one modifier with its value multiplied by the number spent. Counts completed attacks, including misses. Spent Barriers and the bonus are lost on a miss. Spending triggers Barrier loss reactions.",
    after: 'Once every [[0]] attacks, spend up to [[1]] {barrier|Barriers} before attacking. Apply [[2]] to that attack, multiplied by Barriers spent. Misses spend Barriers and count toward the next trigger. Spending triggers Barrier loss effects.',
    why: 'Игроку нужны момент, цена, способ умножения, промах и реакция на потерю. Эти условия помещаются в более короткий текст без объяснения структуры модификатора.',
    question: 'Упростить текст с сохранением правил промаха, умножения и потери Barrier?',
    refs: ['Assets/Localization/Modifiers_en.asset:2425','Assets/Scripts/SkillTree/Modifiers/ReactMods/BarrierSacrificeAttackModifier.cs:24']
  },
  {
    id: 'MOD-16', area: 'Модификаторы', level: 'idea',
    title: 'Короткий модификатор и подсказка Damage Debt',
    key: 'modifier.deferredAttackDamage.description, effect.damageDebt.description',
    before: '[[0]]% of attack damage that would remove Health after defences becomes a debt, paid evenly over [[1]] seconds. Each hit has its own deadline. Damage over Time and mystic absorption are not deferred. Debt payments bypass defences and cannot create new debt.',
    after: 'Pay [[0]]% of attack damage to Health after defences as {damageDebt|Damage Debt} over [[1]] seconds.',
    why: 'У эффекта уже есть описание со сроком каждого долга, обходом защиты и запретом повторной отсрочки. Для короткого узла нужно зарегистрировать Damage Debt и вынести в его подсказку также исключения для Damage over Time и mystic absorption.',
    question: 'Разрешить зарегистрировать Damage Debt и вынести общие правила из узла в общую подсказку?',
    refs: ['Assets/Localization/Modifiers_en.asset:2444','Assets/Localization/Descriptions_en.asset:672','Assets/Scripts/Battle/Effects/DamageDebtEffect.cs:53','Assets/Scripts/SkillTree/Modifiers/ReactMods/DeferredAttackDamageModifier.cs:13','Assets/Scripts/TooltipSystem/TooltipTerms.asset']
  },
  {
    id: 'MOD-17', area: 'Модификаторы', level: 'standard',
    title: 'Шаблоны для пустых настроек выглядят как обещания игроку',
    key: 'modifier.fullLife.noModifier, modifier.criticalHitModifierContainer.noModifier, modifier.addTotalAttributesModifierContainer.noModifier, modifier.modifierContainerPerMissingBarrier.noModifier',
    before: 'While on Full Life, applies modifier\n{crit|Critical} hits have an unconfigured modifier\nAdds modifier container based on total attributes\nApplies a modifier per missing {barrier|Barrier}',
    after: 'Requires a stat modifier.',
    why: 'Эти ветки срабатывают при отсутствующей конфигурации, где бонус фактически не задан. На стороне автора точный диагностический текст полезен, а игроку слова unconfigured и modifier container ничего не объясняют.',
    question: 'Оставить единый диагностический текст для автора, убрать конфиг-заглушки из UI игрока или сохранить текущие подсказки?',
    refs: ['Assets/Localization/Modifiers_en.asset:1571','Assets/Localization/Modifiers_en.asset:1860','Assets/Localization/Modifiers_en.asset:1981','Assets/Localization/Modifiers_en.asset:2945','Assets/Scripts/SkillTree/Modifiers/FullLifeModifiers/FullLifeModifier.cs:48']
  },
  {
    id: 'MOD-18', area: 'Модификаторы', level: 'idea',
    title: 'Сохранённый linkedName ведёт к незарегистрированному термину',
    key: 'effect.BleedPhysicalDamageBuff.linkedName',
    before: '{bleedPhysicalDamageBuff|Bleed Physical Damage}',
    after: 'Bleed Physical Damage',
    why: 'ID отсутствует в TooltipTerms. Руководство специально сохраняет исторические linkedName и предписывает обычный текст Bleed Physical Damage в редактируемых описаниях. Здесь требуется решение владельца отдельно от обычной правки текста.',
    question: 'Сохранить историческую запись, согласовать простой текст или завести подсказку для существующего ID?',
    refs: ['Assets/Localization/Modifiers_en.asset:2095','Assets/Scripts/TooltipSystem/TooltipTerms.asset','Docs/Systems/Localization.md:186']
  },
  {
    id: 'MOD-19', area: 'Модификаторы', level: 'standard',
    title: 'Прибавка к Power оформлена одновременно словом gain и знаком +',
    key: 'modifier.nodePower.nearbyAllocations, modifier.nodePower.totalAllocations, modifier.nodePower.fartherFromRoot, modifier.nodePower.closerToRoot',
    before: 'Nodes gain +[[0]]% {power|Power} per other allocated node within [[1]] links.\nNodes gain +[[0]]% {power|Power} and lose [[1]]% {power|Power} per allocated node in the tree.',
    after: 'Nodes gain [[0]]% {power|Power} per other allocated node within [[1]] links.\nNodes gain [[0]]% {power|Power}, then lose [[1]]% per allocated node.',
    why: 'Gain уже сообщает направление изменения. Во втором тексте and рядом с per allocated node оставляет сомнение, относятся ли оба числа к каждой аллокации. Бонус фиксирован, штраф растёт с каждым узлом.',
    question: 'Убрать лишний + во всём семействе и отдельно написать, как растёт штраф?',
    refs: ['Assets/Localization/Modifiers_en.asset:3046','Assets/Localization/Modifiers_en.asset:3050','Assets/Localization/Modifiers_en.asset:3054','Assets/Localization/Modifiers_en.asset:3058','Assets/Scripts/SkillTree/NodePowerInfluenceService.cs:109']
  }
]);
