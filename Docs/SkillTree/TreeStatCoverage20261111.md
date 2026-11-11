# Skill tree stat coverage, 2026-11-11

[Skill tree filling guide](SkillTreeFillingGuide.md) · [Editor tools](../Reference/EditorAndBuildTools.md) · [Stat rules](../Systems/StatsAndModifiers.md#aggregate-stats)

## Live scene and method

Skill Tree Analyzer supplied the nodes, modifier containers and power rules for the open MainScene. The Editor returned **2,871 nodes**, including the existing unsaved scene changes, in Edit Mode. There were 15 infinite nodes and 252 nodes without modifier entries, including 214 Small or Big nodes. The ordinary node power multiplier was 1 throughout the snapshot. The analysis left the scene and gameplay assets untouched. [Analyzer source](../../Assets/Editor/SkillTreeAnalyzerWindow.cs#L350)

The main count is distinct finite hosts with a positive direct BaseModifier in a persistent calculation phase. The supply columns retain the analyzer's raw Added, Increased and More sums with node power applied. A value of 0.1 represents 10% in a fractional stat. More contributions multiply in a build, and the column shows their arithmetic sum for inventory only. Conditional and infinite hosts have separate counts. The analyzer does not expand groups, compute condition uptime, or inspect referenced modifiers and scalar special fields. [Calculator rules](../Systems/StatsAndModifiers.md#numeric-combination)

STR, DEX and INT indicate shortest authored-link distance to a Travel node of that attribute. The fourth number counts ties or unmapped hosts. This describes proximity. Actual purchase cost, alternate access and hybrid eligibility depend on the route. The live scene has 238 Travel anchors at +1 attribute each. Strength and Dexterity have 78 each and Intelligence has 82. [Travel-node history](../Systems/SkillTree.md#travel-nodes-and-fractional-skill-points-2026-10-08)

The proposed bands describe the finished tree at its current size. They use the role of the stat, the number of archetypes it serves, and the number of useful branch choices. Main pillars get several routes with flat entry and scaling where the formula needs both. Shared survival stats need a viable route from each archetype. A specialist branch typically gives 3–5 standard small-node equivalents. Caps, triggers and conversions usually need a few payoff sites near their prerequisites. The table gives planning targets for finite hosts. The guide's stat values and the connected branch budget determine the strength of any placement. [Small-node standards and archetypes](SkillTreeFillingGuide.md#3-small-nodes-and-modifier-permissions)

Fire damage and its Ignite support are evaluated as INT offensive themes, following the owner's clarification. Fire has 94 INT-nearest hosts out of 98, plus three STR/INT ties. Ignite Chance has 27 INT-nearest hosts and four DEX/INT ties. Ignite Power has 13 INT-nearest hosts and two DEX/INT ties. The aggregate stats and INT placement already support these builds.

## Fill priorities

| Priority | What the live tree offers | Proposed addition |
| --- | --- | --- |
| Cold Resistance Penetration | One unconditional +10 pp INT notable that grants +10 pp to all three specific penetrations. One conditional Cold source also appears in the analyzer. | Add 2–3 standard +10 pp nodes along a route that can reach +30–40 pp in total. A dedicated route can supply the full amount when the current shared notable is distant. Cold Ward is +35 pp. |
| Chill Power in STR | Two STR-nearest notables at +30% and +15% Increased in separate locations. STR has eight direct Chill Chance hosts. | Add a linked STR Cold branch worth +30–50% Increased Chill Power. Three to five standard small-node equivalents bring a clear choice between application frequency and slow strength. |
| Lightning Resistance Penetration in INT | The +10 pp shared INT notable and a +25 pp DEX-nearest notable. | Put +20–30 pp of additional specific penetration on an INT Lightning route. The objective is useful access from Lightning investment. |
| Parry Power in STR | Two adjacent small nodes with +30% in total, versus eight Parry Chance and 36 Block Chance hosts. | Add a second path near Block Chance with 3–4 equivalents of +15% Parry Power, for +45–60% total on that route. The reward is attack progress following a block and parry. |
| Bleed Mitigation in INT | Seven direct hosts, four STR-nearest and three DEX-nearest. The general Ailment Guard table also has zero INT-exclusive direct hosts. | Add one INT-facing +30–40 pp Bleed Mitigation path, or give the same route an Ailment Guard path if it needs general protection. |
| Mystic Cleanse in DEX | Eleven direct hosts and zero DEX-nearest. DEX already has five Mystic Negation hosts, which address incoming hits. | Add 2–4 equivalents at +1% of maximum HP cleansed per second per equivalent. This gives a way to invest against accumulated mystic absorption. |
| Distract Power | Five DEX hosts with +60% across four connected groups. The largest connected group has two hosts. | Add 2–4 hosts where a player can choose a connected strength route beside a chance route. |
| Sunder Power | Six hosts, five STR-nearest. STR already has one contiguous chain of three. | Add a second strength route if there is a distinct STR entry. The existing branch makes this a lower priority than Distract Power. |
| Sunder, Distract and Expose Mitigation | One STR-nearest notable carries +10 pp for each. | Consider 1–2 additional sources per stat in relevant defensive or hybrid clusters. Their value depends on the actual debuff matchups. |

Ignite Mitigation has 16 hosts and zero INT-exclusive hosts. Overcharge
Avoidance has 17 hosts and one STR-exclusive host. These are placement checks
for future shared defence branches. Inspect access from tied routes and nearby
Ailment Guard before adding more total supply.

[Specific resistance calculation](../../Assets/Scripts/Battle/Resistance.cs#L34) · [Cold Ward](../../Assets/EnemyConfig/Affixes/ColdResistance_0.35.asset) · [Lightning Ward](../../Assets/EnemyConfig/Affixes/LightningResistance_0.35.asset) · [Parry and mystic defences](../Systems/DefencesAndResources.md#block-and-parry) · [Chill and fixed debuffs](../Systems/AilmentsAndDebuffs.md)

## Stats with authoring standards

All 73 guide stats have at least one positive direct finite host. The mask rows report their authored bit patterns. Additional mask grants need deliberate overlap handling. Poison was cancelled and Freeze remains outside the current filling rules. [Authoring permissions](SkillTreeFillingGuide.md#appendix-permissions-and-standards) · [Mask backlog](../Backlog.md)

| Stat | Live hosts | STR / DEX / INT / other | Added / Increased / More | Conditional / infinite hosts | Target hosts | Role in the tree |
| --- | ---: | --- | --- | --- | --- | --- |
| Damage | 78 | 20 / 39 / 15 / 4 | — / 5.1 / — | 8 / 0 | 60–90 | Internal attack routes and cross-archetype scaling. |
| ElementalDamage | 106 | 2 / 12 / 75 / 17 | — / 9.05 / 0.6 | 10 / 0 | 80–115 | INT backbone for builds using several elements. |
| MysticDamage | 21 | 7 / 0 / 12 / 2 | — / 1.8 / — | 2 / 1 | 20–32 | INT primary. Give DEX a short shared route where it can acquire Light damage. |
| PhysicalDamage | 233 | 134 / 95 / 0 / 4 | 240 / 16.14 / 0.25 | 7 / 1 | 180–240 | Two full archetypes, with flat and Increased routes for STR and DEX. |
| FireDamage | 98 | 0 / 1 / 94 / 3 | 127 / 6.5 / 0.05 | 5 / 1 | 75–110 | INT elemental pillar. Include separate flat and Increased paths. |
| ColdDamage | 104 | 48 / 3 / 49 / 4 | 146 / 6.8 / 0.05 | 3 / 1 | 80–115 | STR damage and Chill, with access from INT elemental routes. |
| LightningDamage | 124 | 1 / 61 / 57 / 5 | 140 / 8.6 / 0.2 | 2 / 1 | 80–125 | INT elemental pillar with DEX hybrid options. |
| LightDamage | 38 | 6 / 14 / 15 / 3 | 121 / 1.25 / 0.05 | 1 / 0 | 26–42 | DEX primary, INT mystic hybrid. Flat access enables the damage type. |
| DarknessDamage | 33 | 5 / 4 / 21 / 3 | 117 / 0.85 / 0.05 | 1 / 0 | 26–42 | STR primary, INT mystic hybrid. Diversify STR entry access when filling nearby. |
| AilmentPower | 22 | 0 / 1 / 17 / 4 | — / 1.82 / — | 1 / 0 | 16–28 | INT multi-ailment scaling. A group source contributes to four effects. |
| IgnitePower | 15 | 0 / 0 / 13 / 2 | — / 1.6 / 1 | 1 / 0 | 14–24 | INT Fire specialization. Reward sustained Ignite builds. |
| ChillPower | 8 | 2 / 0 / 6 / 0 | — / 1.1 / — | 1 / 0 | 10–16 | Target 4–8 STR hosts. Give a Cold route a contiguous power option. |
| OverchargePower | 13 | 0 / 3 / 7 / 3 | — / 1.5 / — | 1 / 0 | 12–22 | INT Lightning specialization. Retain a hybrid option. |
| BleedPower | 27 | 13 / 11 / 3 / 0 | — / 2.95 / — | 3 / 0 | 20–32 | Two archetypes support the specialization, STR and DEX. |
| AilmentChance | 13 | 0 / 1 / 11 / 1 | — / 0.88 / — | 2 / 0 | 12–22 | INT multi-ailment route. Generic sources contribute to four applications. |
| IgniteChance | 31 | 0 / 0 / 27 / 4 | — / 3.15 / 1 | 2 / 0 | 22–34 | INT Fire specialization. Pair with access to flat Fire damage. |
| ChillChance | 23 | 8 / 0 / 15 / 0 | — / 2.7 / — | 0 / 0 | 18–28 | STR Cold and INT ailment options. Current chance coverage supports adding power. |
| OverchargeChance | 32 | 0 / 14 / 14 / 4 | — / 3.55 / — | 2 / 0 | 24–36 | INT Lightning and DEX hybrid. Requires matching damage. |
| BleedChance | 48 | 29 / 15 / 3 / 1 | — / 5.45 / — | 0 / 0 | 36–52 | Two archetypes can build around physical ailment frequency. |
| AilmentGuard | 19 | 16 / 2 / 0 / 1 | 1.28 / — / — | 2 / 0 | 16–26 | STR generalist protection. Give shared defences some access from both other routes. |
| IgniteMitigation | 16 | 6 / 9 / 0 / 1 | 1.85 / — / — | 0 / 0 | 12–20 | One focused route of 3–5 standard equivalents per archetype, counting accessible hybrids. |
| ChillDurationReduction | 16 | 8 / 3 / 5 / 0 | 2 / — / — | 0 / 0 | 12–20 | Shared Cold protection. Stackable with Ailment Guard. |
| OverchargeAvoidanceChance | 17 | 1 / 9 / 2 / 5 | 2 / — / — | 0 / 0 | 12–20 | Shared Lightning protection. STR has one exclusive host, so use a STR-facing route if shared access is weak. |
| BleedMitigation | 7 | 4 / 3 / 0 / 0 | 0.75 / — / — | 0 / 0 | 12–18 | Target 3–4 hosts within reach of INT, where current direct and general protection is thin. |
| SunderChance | 13 | 12 / 1 / 0 / 0 | 1.25 / — / — | 0 / 0 | 10–16 | STR flat-chance support. Keep separate from Ailment Chance. |
| SunderPower | 6 | 5 / 1 / 0 / 0 | 0.85 / — / — | 0 / 0 | 7–12 | STR specialization. The first linked route exists, with room for a second choice. |
| SunderMitigation | 1 | 1 / 0 / 0 / 0 | 0.1 / — / — | 0 / 0 | 2–3 | A narrow anti-Sunder option, about +20–30 pp along one route. |
| DistractChance | 14 | 0 / 14 / 0 / 0 | 0.85 / — / — | 0 / 0 | 10–16 | DEX flat-chance support. Keep separate from Ailment Chance. |
| DistractPower | 5 | 0 / 5 / 0 / 0 | 0.6 / — / — | 0 / 0 | 7–12 | DEX specialization. Connect 3–4 standard equivalents in one route. |
| DistractMitigation | 1 | 1 / 0 / 0 / 0 | 0.1 / — / — | 0 / 0 | 2–3 | A narrow anti-Distract option, about +20–30 pp along one route. |
| ExposeChance | 15 | 0 / 1 / 14 / 0 | 1.55 / — / — | 1 / 0 | 10–18 | INT flat-chance support. Expose is separate from the four ailments. |
| ExposePower | 11 | 0 / 0 / 11 / 0 | 1.5 / — / — | 0 / 0 | 8–14 | INT specialization with two existing connected paths. |
| ExposeMitigation | 1 | 1 / 0 / 0 / 0 | 0.1 / — / — | 0 / 0 | 2–3 | A narrow anti-Expose option, about +20–30 pp along one route. |
| CritChance | 56 | 2 / 48 / 4 / 2 | 0.02 / 2.94 / 0.55 | 3 / 0 | 45–65 | DEX pillar with flat, Increased and keystone choices. Increased scales from the available base. |
| CritDamageBonus | 42 | 0 / 36 / 4 / 2 | 4.25 / — / — | 4 / 1 | 32–50 | DEX payoff stat, valuable after reliable critical chance. |
| AttackSpeed | 65 | 3 / 61 / 0 / 1 | 0.03 / 2.48 / 0.25 | 3 / 1 | 45–70 | DEX pillar. It advances every attack cycle and scales on-hit frequency. |
| Armor | 116 | 89 / 10 / 10 / 7 | 293 / 6.76 / 0.275 | 7 / 1 | 85–125 | STR defence with flat and scaling options. DEX and INT can use hybrid support. |
| Evasion | 88 | 3 / 81 / 0 / 4 | 166 / 7.03 / 0.3 | 4 / 1 | 65–100 | DEX defence with flat and scaling options. Depends on enemy Accuracy. |
| BlockChance | 36 | 36 / 0 / 0 / 0 | 1.19 / — / — | 1 / 0 | 28–42 | STR enabling stat for block and parry. Effective block chance caps at 90%. |
| BlockPower | 25 | 25 / 0 / 0 / 0 | 111 / 0.1 / — | 1 / 0 | 20–34 | STR flat prevention on a successful block. Defence also contributes. |
| ParryChance | 8 | 8 / 0 / 0 / 0 | 1.1 / — / — | 0 / 0 | 8–14 | STR specialization. A successful block is required before rolling parry. |
| ParryPower | 2 | 2 / 0 / 0 / 0 | 0.3 / — / — | 0 / 0 | 5–8 | Two STR options tied to block access. Target +45–60% on a second route. |
| Defence | 42 | 8 / 7 / 22 / 5 | — / 1.77 / — | 2 / 0 | 30–50 | Internal routes support Armor, Evasion, Barrier Capacity and Block Power. |
| Accuracy | 37 | 6 / 24 / 7 / 0 | 285 / 1.3 / — | 1 / 0 | 30–45 | DEX primary plus a short accessible path for STR and INT. |
| MaximumHealth | 134 | 63 / 40 / 30 / 1 | 1430 / 4.25 / 0.25 | 2 / 1 | 105–145 | Shared survival pillar, weighted toward STR. |
| HealthRegenerationPerSecond | 33 | 23 / 6 / 4 / 0 | 43 / 0.2 / — | 4 / 0 | 24–38 | STR primary sustain with modest shared access. |
| HealingReceived | 10 | 10 / 0 / 0 / 0 | 0.7 / — / — | 2 / 0 | 8–16 | STR sustain multiplier. Depends on access to a healing source. |
| ProfanedHealthPercent | 6 | 4 / 1 / 0 / 1 | 0.6 / — / — | 0 / 0 | 4–8 | Threshold mechanic near modifiers that use Profaned Health. |
| HallowedHealthPercent | 6 | 6 / 0 / 0 / 0 | 0.25 / — / — | 0 / 0 | 4–8 | Threshold mechanic near modifiers that use Hallowed Health. |
| BarrierCount | 18 | 0 / 1 / 16 / 1 | 23 / — / — | 0 / 0 | 12–20 | INT enabler. Use whole charges on large or dedicated Special nodes. |
| BarrierCapacity | 137 | 8 / 9 / 118 / 2 | 783 / 6.96 / 0.05 | 0 / 1 | 100–145 | INT defence pillar. Capacity needs at least one charge and compatible damage. |
| BarrierRegenerationSpeed | 39 | 0 / 4 / 35 / 0 | — / 1.66 / — | 5 / 0 | 30–48 | INT Barrier support. Its value grows with a charge-based build. |
| BarrierDamageTypeMask | 1 | 0 / 0 / 1 / 0 | 14 / — / — | 0 / 0 | 1 dedicated site | A bit mask. Its numeric value encodes types. |
| LifeSteal | 33 | 10 / 17 / 6 / 0 | 0.71 / — / — | 3 / 0 | 24–38 | STR and DEX sustain. Physical is the innate eligible type. |
| LifeStealTypeMask | 1 | 0 / 0 / 1 / 0 | 14 / — / — | 0 / 0 | 1 dedicated site | A bit mask. Preserve dedicated conversion and account for overlapping grants. |
| ElementalResistance | 61 | 21 / 16 / 20 / 4 | 2.87 / — / — | 2 / 1 | 45–70 | Shared defence that covers three elements, with useful routes in all three archetypes. |
| FireResistance | 37 | 8 / 11 / 14 / 4 | 2.35 / — / — | 1 / 0 | 28–42 | Shared. Keep a distinct defence route even on archetypes without Fire damage. |
| ColdResistance | 35 | 13 / 7 / 13 / 2 | 2.25 / — / — | 1 / 0 | 28–42 | Shared, with stronger STR support. |
| LightningResistance | 36 | 7 / 11 / 12 / 6 | 2.25 / — / — | 1 / 0 | 28–42 | Shared, with stronger INT support. |
| MaxElementalResistance | 4 | 4 / 0 / 0 / 0 | 0.1 / — / — | 0 / 0 | 3–6 | Endgame payoff on routes that can reach the base resistance cap. |
| MaxFireResistance | 4 | 1 / 0 / 1 / 2 | 0.05 / — / — | 1 / 0 | 2–5 | Late defence specialization. Requires the cap to bind. |
| MaxColdResistance | 2 | 1 / 0 / 1 / 0 | 0.03 / — / — | 1 / 0 | 2–5 | Late defence specialization. Two live notables already cover the minimum. |
| MaxLightningResistance | 9 | 0 / 3 / 3 / 3 | 0.13 / — / — | 1 / 0 | 2–5 | Late defence specialization. Existing breadth makes this a low fill priority. |
| ElementalResistancePenetration | 9 | 0 / 1 / 8 / 0 | 0.76 / — / — | 0 / 0 | 7–12 | INT coverage. A connected +18–24 pp route answers a general resistance affix. |
| FireResistancePenetration | 2 | 0 / 0 / 2 / 0 | 0.35 / — / — | 1 / 0 | 2–4 | INT coverage. One +25 pp notable already specializes in Fire. |
| ColdResistancePenetration | 1 | 0 / 0 / 1 / 0 | 0.1 / — / — | 1 / 0 | 3–5 | INT coverage. Supply a focused +30–40 pp path against Cold Ward. |
| LightningResistancePenetration | 2 | 0 / 1 / 1 / 0 | 0.35 / — / — | 0 / 0 | 3–5 | INT coverage. Supply a +25–40 pp path accessible with Lightning damage. |
| MysticCleansePerSecond | 11 | 5 / 0 / 5 / 1 | 0.125 / — / — | 1 / 0 | 12–18 | Shared attrition defence. Add 2–4 DEX-facing standard equivalents. |
| MysticNegation | 17 | 4 / 5 / 8 / 0 | 1.2 / — / — | 0 / 0 | 14–24 | Shared prevention against individual mystic hits. Each archetype has direct sources. |
| Strength | 98 (20 cluster) | 96 / 0 / 1 / 1 | 214 / 0.1 / — | 1 / 1 | 14–24 cluster hosts | Keep existing Travel supply separate. Add attribute investment through STR clusters. |
| Dexterity | 97 (19 cluster) | 0 / 95 / 2 / 0 | 209 / 0.1 / — | 1 / 1 | 14–24 cluster hosts | Keep existing Travel supply separate. Add attribute investment through DEX clusters. |
| Intelligence | 99 (17 cluster) | 0 / 0 / 99 / 0 | 208 / 0.1 / — | 3 / 1 | 14–24 cluster hosts | Keep existing Travel supply separate. Add attribute investment through INT clusters. |
| AllAttributes | 24 | 4 / 5 / 5 / 10 | 31 / 0.03 / 0.05 | 5 / 0 | 16–30 | Shared or hybrid route. One modifier raises all three attribute pools. |

## Additional runtime stats

The guide supplies no routine small-node budget for these stats. The bands below describe sites for their existing mechanic. Zero direct positive hosts occur for Physical, Mystic, Light and Darkness Damage Mitigation. Physical has a direct −10 pp tradeoff. These layers have a lower fill priority because other stats and mechanics already address their defence roles. [Defence processing](../Systems/DefencesAndResources.md)

| Stat | Live hosts | STR / DEX / INT / other | Added / Increased / More | Conditional / infinite hosts | Target hosts | Role in the tree |
| --- | ---: | --- | --- | --- | --- | --- |
| ArmorAsMysticNegation | 1 | 1 / 0 / 0 / 0 | 0.3 / — / — | 0 / 0 | 1–2 dedicated | Conversion adds value to an Armor build. |
| AshWisp | 2 | 0 / 0 / 2 / 0 | 2 / — / — | 0 / 0 | 2–4 each | Discrete build enabler near modifiers that use the matching Wisp. |
| AttackProgressOnAilmentApplied | 2 | 0 / 1 / 0 / 1 | 0.18 / — / — | 0 / 0 | 1–3 each | A specialized payoff close to its trigger. Preserve distinct trigger roles. |
| AttackProgressOnCrit | 1 | 0 / 1 / 0 / 0 | 0.1 / — / — | 0 / 0 | 1–3 each | A specialized payoff close to its trigger. Preserve distinct trigger roles. |
| AttackProgressOnEvade | 3 | 0 / 3 / 0 / 0 | 0.2 / — / — | 0 / 0 | 1–3 each | A specialized payoff close to its trigger. Preserve distinct trigger roles. |
| AttackProgressOnHitTaken | 1 | 1 / 0 / 0 / 0 | 0.05 / — / — | 0 / 0 | 1–3 each | A specialized payoff close to its trigger. Preserve distinct trigger roles. |
| AttackProgressOnMiss | 1 | 0 / 1 / 0 / 0 | 0.15 / — / — | 0 / 0 | 1–3 each | A specialized payoff close to its trigger. Preserve distinct trigger roles. |
| ColdDamageMitigation | 1 | 0 / 0 / 1 / 0 | 0.05 / — / — | 0 / 0 | 0–1 dedicated | Extra layer alongside Cold Resistance. |
| DamageMitigation | 1 | 0 / 1 / 0 / 0 | 0.05 / — / — | 1 / 0 | 1–3 dedicated | Broad effect with high value across encounters. Fortification also supplies it. |
| DarknessDamageMitigation | 0 | 0 / 0 / 0 / 0 | — / — / — | 0 / 0 | 0 routine | Mystic defences cover the niche. |
| ElementalDamageMitigation | 1 | 0 / 0 / 1 / 0 | 0.05 / — / — | 0 / 0 | 1–2 dedicated | Niche source alongside elemental resistances. |
| ElementalDamageTakenAsPhysicalChance | 3 | 1 / 0 / 1 / 1 | 0.16 / — / — | 0 / 0 | 2–4 | Damage conversion supports Armor investment. |
| FireDamageMitigation | 1 | 0 / 0 / 1 / 0 | 0.05 / — / — | 0 / 0 | 0–1 dedicated | Extra layer alongside Fire Resistance. |
| FrostWisp | 3 | 2 / 0 / 0 / 1 | 3 / — / — | 0 / 0 | 2–4 each | Discrete build enabler near modifiers that use the matching Wisp. |
| HealthRestoredOnKill | 2 | 0 / 0 / 2 / 0 | 0.08 / — / — | 0 / 0 | 1–3 dedicated | Kill sustain favors waves and needs kills to function. |
| LightDamageMitigation | 0 | 0 / 0 / 0 / 0 | — / — / — | 0 / 0 | 0 routine | Mystic defences cover the niche. |
| LightningDamageMitigation | 1 | 0 / 0 / 1 / 0 | 0.05 / — / — | 0 / 0 | 0–1 dedicated | Extra layer alongside Lightning Resistance. |
| MaximumFortificationStacks | 4 | 4 / 0 / 0 / 0 | 6 / — / — | 0 / 0 | 3–6 | Fortification build payoff. Requires meaningful stack generation. |
| MinimumFortificationStacks | 1 | 0 / 0 / 0 / 1 | 5 / — / — | 0 / 0 | 1–2 dedicated | Fortification floor is a build-defining effect. |
| MysticDamageMitigation | 0 | 0 / 0 / 0 / 0 | — / — / — | 0 / 0 | 0 routine | Mystic Negation and Cleanse cover the defence niche. |
| PainReceived | 14 | 14 / 0 / 0 / 0 | 0.65 / 0.2 / — | 0 / 0 | 10–16 | STR reactive resource with existing sustain and consumption paths. |
| PhysicalDamageMitigation | 0 | 0 / 0 / 0 / 0 | — / — / — | 0 / 0 | 0 routine | Armor and block cover the defence niche. One negative direct tradeoff exists. |
| SteelWisp | 3 | 1 / 1 / 0 / 1 | 3 / — / — | 0 / 0 | 2–4 each | Discrete build enabler near modifiers that use the matching Wisp. |
| StormWisp | 2 | 0 / 1 / 0 / 1 | 2 / — / — | 0 / 0 | 2–4 each | Discrete build enabler near modifiers that use the matching Wisp. |
