window.reviewFindings.push(...[
  {
    id: 'TUT-01', area: 'Обучение', level: 'mechanic',
    title: 'В обучении видны служебные токены терминов',
    key: 'tutorial.damage_types.paragraph2 / paragraph3; tutorial.ailments.damage_types',
    why: 'Текст урока присваивается напрямую полю TMP. В MainScene у поля Body есть Layout и TextMeshPro, а обработчика терминов нет. Игроку могут показываться фигурные скобки и ID рядом со словами вместо обычного текста.',
    before: '{armor|Armor} reduces {physical|physical} damage. {barrier|Barrier} charges absorb it by default.',
    after: 'Armor reduces physical damage. Barrier charges absorb it by default.',
    question: 'Подключить в уроках тот же обработчик терминов, что в подсказках, или убрать разметку и оставить читаемый текст?',
    refs: ['Assets/Localization/Tutorial_en.asset:85', 'Assets/Localization/Tutorial_en.asset:118', 'Assets/Scripts/Tutorials/TutorialWindow.cs:101', 'Assets/Scenes/MainScene.unity:328091', 'Assets/Scripts/TooltipSystem/TooltipLinkedText.cs:34']
  },
  {
    id: 'TUT-02', area: 'Обучение', level: 'mechanic',
    title: 'Развести базовый шанс Ailments и отдельное правило Freeze',
    key: 'tutorial.ailments.paragraph1 / paragraph2 / paragraph3 / damage_types',
    why: 'Фраза always обещает шанс для любого урона. Их обычные проверки проходят после снижения урона, ещё до блока и барьеров, и только у четырёх перечисленных состояний. Freeze требует успешной проверки Chill и потери более 40% Maximum Health одним попаданием.',
    before: "Ailments are harmful effects that attacks can apply. They can deal damage over time or weaken the target.\n\nPhysical - Bleed\nFire - Ignite\nCold - Chill\nLightning - Overcharge\n\nDealing damage always gives you a chance to apply the matching ailment. This chance depends on how much damage of that type the attack deals.\n\nThe base chance is the share of the target's maximum health that this damage represents. A bigger share means a higher chance.",
    after: "Hits can apply Ailments that deal damage over time or weaken the target.\n\nPhysical: Bleed\nFire: Ignite\nCold: Chill\nLightning: Overcharge\n\nFor these four Ailments, the base chance equals the matching damage after mitigation as a percentage of the target's Maximum Health.\n\nA hit that would inflict Chill can Freeze the target if it removes more than 40% of its Maximum Health.",
    question: 'Указать условие Freeze прямо в уроке или дать ссылку на его подсказку после подключения терминов?',
    refs: ['Assets/Localization/Tutorial_en.asset:103', 'Assets/Scripts/Battle/AttackProcessor.cs:112', 'Assets/Scripts/Battle/Effects/Chill.cs:134', 'Assets/Scripts/Battle/Effects/Chill.cs:187', 'Docs/Systems/Localization.md:104']
  },
  {
    id: 'TUT-03', area: 'Обучение', level: 'mechanic',
    title: 'Объяснить, куда нажимать в Lethal Strike',
    key: 'tutorial.lethalStrike.paragraph2; minigame.lethalRule',
    why: 'Текущая инструкция задаёт момент нажатия. Игра принимает нажатие внутри круга, требует отбить каждый настоящий снаряд, а раннее нажатие запускает короткую паузу перед следующей попыткой.',
    before: 'Click when a projectile reaches the target ring to deflect it. Ignore projectiles that stop short of the ring.\n\nCLICK WHEN THE SHOT TOUCHES THE RING',
    after: 'Click inside the ring as each projectile touches it. Ignore shots that stop short. Clicking too early briefly prevents another deflection.\n\nCLICK INSIDE THE RING WHEN A SHOT TOUCHES IT',
    question: 'Обновить одновременно урок и подсказку внутри мини-игры?',
    refs: ['Assets/Localization/Tutorial_en.asset:232', 'Assets/Localization/GameUI_en.asset:125', 'Assets/Scripts/Battle/MiniGames/Views/LethalStrikeMiniGameView.cs:151', 'Assets/Scripts/Battle/MiniGames/Views/LethalStrikeMiniGameView.cs:237']
  },
  {
    id: 'TUT-04', area: 'Обучение', level: 'standard',
    title: 'Объяснить сопротивления без формулировки stacks multiplicatively',
    key: 'tutorial.damage_types.paragraph1 / paragraph2 / paragraph3 / paragraph4',
    why: 'Про элементы сейчас дважды говорится одно и то же. Правило сопротивлений можно объяснить через два последовательных уменьшения. Для барьеров полезно сказать, что заряд тратится, чтобы объяснить уменьшение их счётчика.',
    before: 'One attack can deal several types of damage at once. Physical damage is the most common type.\n\nArmor reduces physical damage. Barrier charges absorb it by default. Remaining damage passes from charge to charge. Any unabsorbed damage reaches Health.\n\nAttacks can also deal elemental damage. Fire, cold and lightning are the three elemental damage types.\n\nResistances reduce elemental damage. Elemental resistance applies to all three elements and stacks multiplicatively with each element\'s own resistance.',
    after: 'An attack can deal more than one type of damage.\n\nArmor reduces Physical damage. By default, Barrier charges are spent to absorb the rest. Any damage left reaches Health.\n\nElemental Resistance reduces Fire, Cold and Lightning damage. Each element\'s own Resistance reduces that damage again.',
    question: 'Сократить урок до трёх абзацев и оставить формулу в подсказке сопротивления?',
    refs: ['Assets/Localization/Tutorial_en.asset:80', 'Assets/Scripts/Battle/AttackProcessor.cs:109', 'Assets/Scripts/Battle/Resistance.cs:53', 'Assets/Scripts/Battle/Barrier.cs:78']
  },
  {
    id: 'TUT-05', area: 'Обучение', level: 'standard',
    title: 'Показать срок запуска мини-игры и убрать повторы',
    key: 'tutorial.miniGames.paragraph1 / paragraph2 / paragraph3',
    why: 'Текущий урок дважды говорит о появлении мини-игр и дважды о бонусах. Главное условие действия — иконка исчезнет. Отдельные модификаторы награды за пропуск остаются в своих описаниях.',
    before: 'A mini-game has appeared on the battlefield! Mini-games appear periodically during battle. Click their icons to take part.\n\nSuccessfully complete a mini-game to give your hero a bonus. Different mini-games grant different bonuses.\n\nYou can unlock more mini-games in the skill tree. Explore its branches to find new ways to support your hero in battle.',
    after: 'Mini-game icons appear during battle. Click an icon before it disappears.\n\nComplete the mini-game to earn its bonus.\n\nUnlock more mini-games in the skill tree.',
    question: 'Заменить повторяющееся вступление коротким правилом запуска и награды?',
    refs: ['Assets/Localization/Tutorial_en.asset:193', 'Assets/Scripts/Battle/MiniGames/BattleMiniGameController.cs:598', 'Assets/Scripts/Battle/MiniGames/BattleMiniGameController.cs:610']
  },
  {
    id: 'TUT-06', area: 'Обучение', level: 'standard',
    title: 'Уточнить, как Absorption ослабляет цель',
    key: 'tutorial.mystic.paragraph1 / paragraph2 / paragraph3',
    why: 'Урок говорит, что Absorption ослабляет цель, и двумя фразами повторяет взаимную отмену Light и Darkness. Ослабление можно описать через конкретные статы. Порог смерти по текущему Health стоит сохранить.',
    before: "Light and Darkness are Mystic damage types. Instead of directly reducing health, they build absorption. Absorption weakens the target and becomes fatal when it reaches the target's current health.\n\nLight and Darkness cancel each other's absorption. Incoming damage of the opposite type first cancels existing absorption, while more damage of the same type increases it.\n\nMystic Negation reduces incoming Mystic damage, helping prevent absorption from building up. Mystic Cleanse gradually removes existing absorption.",
    after: 'Light and Darkness damage build Absorption. Light Absorption lowers Accuracy. Darkness Absorption lowers damage. The target dies when Absorption reaches its current Health.\n\nLight and Darkness cancel each other out.\n\nMystic Negation reduces Mystic damage. Mystic Cleanse removes Absorption over time.',
    question: 'Назвать Accuracy и damage сразу или оставить эти детали в подсказках видов Absorption?',
    refs: ['Assets/Localization/Tutorial_en.asset:212', 'Assets/Scripts/Battle/MysticHealth.cs:70', 'Assets/Scripts/Battle/MysticHealth.cs:123', 'Assets/Scripts/Battle/Effects/LightAbsorption.cs:9', 'Assets/Scripts/Battle/Effects/DarknessAbsorption.cs:9']
  },
  {
    id: 'TUT-07', area: 'Обучение', level: 'idea',
    title: 'Сократить первые уроки до действия и результата',
    key: 'tutorial.combat_basics.paragraph1 / paragraph2; tutorial.choose_class.paragraph1 / paragraph2; tutorial.experience.paragraph1 / paragraph2; tutorial.travelNodes.paragraph1 / paragraph2',
    why: 'Уроки повторяют видимый заголовок или общее обещание развития. Конкретный клик, 1 очко за уровень и стоимость Travel node помогают быстрее понять следующий шаг.',
    before: 'Combat is automatic. Your character and enemies attack on their own. Each unit has a health bar and an attack bar. When the attack bar is full, the unit attacks. Then the bar starts filling again.\n\nYour character grows through the skill tree. Each point you spend unlocks new strengths and shapes your build. You have your first skill point! Left-click a class node in the skill tree to choose your class.\n\nDefeat enemies to earn experience. When you have enough, you level up and get skill points. Use these points in the skill tree. You can explore any branch and choose the skills you want.\n\nNodes can cost different amounts of skill points. Most nodes cost 1 skill point, while Travel Nodes cost only 0.5. Travel Nodes are small nodes that form routes throughout the entire skill tree. They help you reach distant branches more easily. Use them to explore new parts of the tree and find more options for your build.',
    after: 'Combat is automatic. You and your enemies attack when your attack bars fill.\n\nLeft-click a class node in the skill tree to spend your first skill point and choose your class.\n\nDefeat enemies to gain experience. Each level gives you 1 skill point to spend in the skill tree.\n\nMost nodes cost 1 skill point. Travel nodes cost 0.5 and connect distant branches.',
    question: 'Сделать ранние уроки настолько короткими или сохранить вводные фразы для тона игры?',
    refs: ['Assets/Localization/Tutorial_en.asset:38', 'Assets/Localization/Tutorial_en.asset:52', 'Assets/Localization/Tutorial_en.asset:66', 'Assets/Localization/Tutorial_en.asset:153', 'Assets/Scripts/Battle/UnitLevel.cs:80', 'Assets/Prefabs/Nodes/TravelNode.prefab:62']
  },
  {
    id: 'TUT-08', area: 'Обучение', level: 'idea',
    title: 'Оставить в уроке карты только полезные действия',
    key: 'tutorial.world_map.paragraph1 / paragraph2 / paragraph3',
    why: 'Фраза о расстоянии на карте звучит как правило выбора силы врагов и наград. На карте также есть магазины и испытания. Открытие путей и просмотр этапов дают игроку конкретные действия.',
    before: 'The first boss is defeated! This is the world map, where you choose where to go next.\n\nClick a location to view its information, stages, and rewards. Choose an available location and enter when you are ready for battle.\n\nThe farther a location is from the start of your journey, the stronger its enemies and the greater its rewards. Move forward, strengthen your hero, and unlock new locations!',
    after: 'You defeated the first boss. Click a battle location to see its stages and rewards. Clear locations to unlock new paths.',
    question: 'Оставить только навигацию и прогресс или отдельно объяснить на карте магазины и испытания?',
    refs: ['Assets/Localization/Tutorial_en.asset:133', 'Assets/Scripts/Battle/Locations/LocationFlowController.cs:75', 'Assets/Scripts/Battle/Locations/LocationInfoWindow.cs:188', 'Docs/Systems/LocationsAndEnemies.md:22']
  },
  {
    id: 'TUT-09', area: 'Обучение', level: 'idea',
    title: 'Решить, возвращать ли короткий урок об этапах и волнах',
    key: 'tutorial.locationStructure.paragraph1 / paragraph2 / paragraph3',
    why: 'Английские строки и определение сохранены. В текущем TutorialCatalog этот урок отсутствует, поэтому текст из таблицы сам по себе не покажется. При возвращении стоит описать восстановление между этапами без слова only: вход в бой и возврат на карту тоже сбрасывают состояние.',
    before: 'Each location has several stages. Each stage consists of a series of enemy waves.\n\nClear every wave in the current stage to unlock the next one. Defeat all enemies in a wave to move on to the next wave.\n\nYour hero is fully restored only when you move to another stage, so your build needs to last through the whole series of waves.',
    after: 'Defeat every enemy in a wave to reach the next one. Clear all waves to unlock the next stage. Health and Barriers fully restore when you start a stage.',
    question: 'Вернуть урок, использовать это объяснение в существующем уроке карты или оставить тему скрытой?',
    refs: ['Assets/Localization/Tutorial_en.asset:174', 'Assets/Scripts/Tutorials/TutorialCatalog.asset:15', 'Assets/Scripts/Tutorials/Definitions/LocationStructure.asset.meta:2', 'Assets/Scripts/Battle/EnemySystem/EnemySpawner.cs:572', 'Assets/Scripts/Battle/Locations/LocationFlowController.cs:104']
  },
  {
    id: 'ENM-01', area: 'Враги', level: 'mechanic',
    title: 'В подсказках врагов пропущены восемь обычных названий аффиксов',
    key: 'enemy.affix.armored / avatar / barrier / crits / dangerous / evasive / regen / vamp',
    why: 'Аффиксы используются в пулах уровней 3–10 и у некоторых боссов. Ключей нет в Enemies Shared Data и английской таблице. Запасной вывод сохраняет точки и префикс, поэтому игрок увидит строку вида enemy.affix.armored. Ещё один активный ключ сопротивления разобран отдельно.',
    before: 'enemy.affix.armored\nenemy.affix.avatar\nenemy.affix.barrier\nenemy.affix.crits\nenemy.affix.dangerous\nenemy.affix.evasive\nenemy.affix.regen\nenemy.affix.vamp',
    after: 'Armored\nHigher Elemental Damage\nExtra Barrier\nHigher Crit Chance and Damage\nHigher Damage\nEvasive\nRegenerating\nLife Steal',
    question: 'Добавить недостающие названия в Enemies? Предпочтительнее короткие имена или буквальные названия механик во всех аффиксах?',
    refs: ['Assets/Localization/Enemies Shared Data.asset:18', 'Assets/Scripts/Battle/EnemySystem/EnemyIntelSource.cs:53', 'Assets/Scripts/Battle/EnemySystem/EnemyIntelSource.cs:86', 'Assets/Scripts/Localization/GameLocalization.cs:112', 'Assets/EnemyConfig/Affixes/Crits_0.3.asset:15', 'Assets/EnemyConfig/Locations/Level10/Level10EnemyConfigDatabase.asset']
  },
  {
    id: 'ENM-02', area: 'Враги', level: 'mechanic',
    title: 'Общее Elemental Resistance использует отсутствующий ключ Lightning',
    key: 'enemy.affix.lightningres / enemy.affix.elementalward',
    why: 'У ElemRes_0.2 тот же стат и величина, что у ElementalResistance_0.2, но используется отсутствующий ключ lightningres. Рядом есть старый LightningRes_0.35 с тем же ключом и отдельным статом. Активному аффиксу подходит уже существующий elementalward.',
    before: 'enemy.affix.lightningres\nElement-resistant',
    after: 'Elementally Resistant',
    question: 'Использовать существующий ключ elementalward для общего сопротивления и привести его имя к одному варианту?',
    refs: ['Assets/EnemyConfig/Affixes/ElemRes_0.2.asset:15', 'Assets/EnemyConfig/Affixes/ElementalResistance_0.2.asset:15', 'Assets/EnemyConfig/Affixes/LightningRes_0.35.asset:15', 'Assets/Localization/Enemies_en.asset:86', 'Assets/Scripts/StatType.cs:92']
  },
  {
    id: 'ENM-03', area: 'Враги', level: 'mechanic',
    title: 'Freezing названо как Freeze, но аффикс повышает Chill Power',
    key: 'enemy.affix.freezing / searing / surging / lacerating / jaggedwound',
    why: 'Freezing легко принять за отдельное состояние Freeze. По данным аффикс добавляет вес Chill Power. Если раскрывать механику в имени, четыре усиления Ailments можно сформулировать одинаково, а отдельный шанс Bleed обозначить прямо.',
    before: 'Freezing\nSearing\nSurging\nLacerating\nJagged Wound',
    after: 'Stronger Chill\nStronger Ignite\nStronger Overcharge\nStronger Bleed\nHigher Bleed Chance',
    question: 'Исправить только Freezing или привести к общей формулировке всю группу?',
    refs: ['Assets/Localization/Enemies_en.asset:50', 'Assets/Localization/Enemies_en.asset:94', 'Assets/EnemyConfig/Affixes/ChillPower_0.3.asset:15', 'Assets/EnemyConfig/Affixes/BleedChance_0.2.asset:15', 'Assets/Scripts/StatType.cs:22']
  }
]);
