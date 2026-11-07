# Skill-tree content coverage — 2026-11-07

[Content guide](../../../Docs/SkillTree/SkillTreeFillingGuide.md) · [Editor tools](../../../Docs/Reference/EditorAndBuildTools.md) · [Project map](../../../Docs/ProjectMap.md)

## Scope and evidence

Read-only inventory of the live `Assets/Scenes/MainScene.unity`, including the
owner's unsaved Editor changes. The scene was already dirty and was not saved or
modified by this analysis. Editor was not playing. Source of truth is
[`tree-inventory.json`](tree-inventory.json), exported through Unity CLI `eval_file`
using SkillTreeAnalyzerWindow's own FindSceneNodes, GetModifierContainers and
GetHierarchyPath methods. 2,839 nodes and 673 Modifier definitions were exported.
All current node Power values are zero, so ordinary multipliers are one.

| Node kind | Total | Empty modifier list |
| --- | ---: | ---: |
| Small | 1,975 | 246 |
| Big | 479 | 172 |
| Travel | 238 | 0 |
| Limited | 82 | 0 |
| Special | 13 | 1 |
| Infinite | 15 | 0 |
| Socket | 36 | 36 |
| Root | 1 | 1 |

There are 418 empty ordinary nodes. Root/socket emptiness is structural, not a
missing stat. No content, links, node configuration or gameplay code was edited.
No tests, compilation, builds, simulations or combat playtests were run.

The numerical tables describe **content supply across the tree**, not the final
stats of an attainable build. Limited alternatives, path costs, level, selected
attributes and conditional uptime prevent interpreting all entries as one build.
Finite unconditional BaseModifier totals are separated from conditional
parameters and one point of each Infinite node. Infinite scaling is not assigned
an arbitrary point budget.

Counts below mean distinct host nodes unless explicitly marked entries. Multiple
bonuses of the same family on one host are not separate placement alternatives.
Positive totals exclude penalties, which remain separately available in CSV.
Added, Increased and More are not combined. Summed More parameters in the raw
CSV are inventory statistics, not combat multipliers.

Analyzer limitation confirmed in `Assets/Editor/SkillTreeAnalyzerWindow.cs:427`:
it reads directly serialized ModifierContainer fields and collections, but does
not evaluate conditions, multiply per-count rewards, follow BaseModifier
references or extract scalar special-mechanic fields. Those families therefore
need separate source interpretation. A few old asset names disagree with their
actual serialized stats; this report uses containers and class fields.

## Repeatable modifier families

These families make independent numeric contributions. Their presence in a
SpecialMods folder, or on a Limited host, does not itself make duplicates useless.
Binary rules, full conversions and overriding setters are excluded from the
recommendation pool.

| Condition / scaling family | Hosts | Ordinary hosts | Interpretation |
| --- | ---: | ---: | --- |
| Has Light or Darkness Absorption | 0 | 0 | Implemented reverse setting of the existing state wrapper; unused condition |
| No ailments | 1 | 1 | Strong candidate for broader condition coverage |
| No Light or Darkness Absorption | 1 | 1 | Strong candidate, distinct from no ailments |
| Per maximum BarrierCount | 1 | 1 | Sparse support for investment in maximum charges |
| No Armor | 1 | 1 | Repeatable niche; rewards giving up Armor |
| Similar Armor and Evasion | 1 | 1 | Niche; predicate also passes when both are zero |
| Target on Full Life | 1 | 0 | Numeric and repeatable despite current Limited host |
| Not on Full Life | 2 | 2 | Strongest imbalance against Full Life's 11 hosts |
| Per total attributes | 2 | 1 | Few ordinary alternatives for mixed attribute investment |
| Per current active Barrier | 3 | 2 | Distinct from maximum charges; current charge retention matters |
| Critical-hit ModifierContainer | 4 | 3 | Attack-local rewards; moderate expansion opportunity |
| Per target Bleed stack | 4 | 4 | Generic inner container despite class name BleedPowerForBleedStacks |
| Low Life | 5 | 4 | Underrepresented relative to Full Life, but not a two-host family |
| HasBarrier | 8 | 8 | Nine entries; checks maximum BarrierCount > 0, not current charges |
| Full Life | 11 | 11 | Twelve entries; comparatively well represented |

Existing fairly even families should not be expanded just to equalize counts:

- TargetHasEffect: Bleed 5, Ignite 3, Chill 3, Overcharge 4 hosts.
- Per-Wisp: Steel 3, Ash 3, Frost 4, Storm 3 hosts.
- Per-level: 6 hosts / 11 entries; five Limited hosts carry ten mostly attribute
  contributions. There is only one ordinary Big host, so ordinary reward variety
  is an opportunity even though the entry count looks high.
- Per-any-Wisp: one Limited host / two entries, not two placements.
- Per-Profaned-Health-percent: two Limited hosts / three entries. Technically
  repeatable numeric rewards, but expansion is a specific archetype choice.

Possible first coverage batch, **design hypotheses rather than balance targets**:
add 2–3 NotFullLife hosts, 2–3 NoAilments hosts, 1–2 HasAbsorption hosts,
1–2 NoAbsorption hosts, 2–3 per-maximum-Barrier hosts and 1–3 LowLife hosts.
Choose among these according to branch themes rather than adding every candidate.
LowLife has no ordinary INT-nearest placement in the route heuristic below.
NoAilments can reward investment in protections; HasAbsorption versus NoAbsorption
can offer different values for retaining versus cleansing absorption. Maximum
BarrierCount versus current Barriers distinguishes charge capacity from charge
retention/restoration. Inner values must retain the ordinary Big node's shared
3–3.5-small-node budget, including all of its other bonuses.

TargetHasEffect, critical-hit and TargetFullLife wrappers modify an attack
snapshot. Their inner bonuses must be stats consumed by the attack recalculation;
do not select an arbitrary defensive stat merely because the Inspector accepts it.

## Ready implemented producers with zero or one host

Two configured, repeatable definitions have **zero node references**:

| Definition under Assets/Scripts/SkillTree/Modifiers/ReactMods | Current settings | Build decision |
| --- | --- | --- |
| BleedGrantsFortificationChance_0.2.asset | 20% chance | Invest in Bleed application to generate Fortification; alternative to a Barrier-restoration producer |
| PeriodicElementalCharges_Random_2s_1.asset | One random elemental charge every 2 seconds | Invest in charge use with a time-based source that also works during long single-target encounters |

Each copy rolls or maintains its timer independently. Shared Fortification or
charge limits can reduce marginal benefit; zero references prove availability,
not that the current numeric settings are balanced.

Repeatable producers on **one node each** include EvadeRestoresHealth,
ParryRestoresHealth, CriticalRegenerationOnCrit, BleedGrantsPhysicalDamageBuff,
RepeatAppliedOverchargeChance, BarrierRestorationGrantsAdditionalBarrierChance,
UnblockedHitGrantsBlockPower, EnemyKillGrantsArmorPlates,
CombatStartGrantsArmorPlates, EnemyKillGrantsEmbers and CritGrantsSparks.
Copies add healing, buffs, independent rolls or resource production, subject to
their existing caps. Encounter-specific producers are alternatives, not equally
reliable sources during short encounters and bosses.

BlockRestoresBarrier also has one Limited host but a second copy can restore a
second missing charge. It is not intrinsically non-repeatable. TimedNextAttack
and BlockEmpowersNextAttack effects merge by class and are not recommended for
blind duplication without inspecting their particular settings.

Scalar event stats are another sparse repeatable family hidden under BaseModifier:
AttackProgressOnHitTaken 1 host, AttackProgressOnMiss 1,
AttackProgressOnAilmentApplied 2, AttackProgressOnEvade 3 and
AttackProgressOnCrit 1. Their contributions sum before modifying attack progress.
These can support distinct automatic-combat frequency plans, but have no current
small-node standards; ordinary Big values require a separate budget assessment.
ArmorAsMysticNegation likewise has one host, and
ElementalDamageTakenAsPhysicalChance has three. These are specific build enablers,
not generic missing scalar volume.

Excluded examples: fixed attack speed, MultiCrit enablement, resistance-bypass
flags, Bleed healing conversion, threshold setters, full Added Fire-to-Light and
Cold-to-Darkness conversions, and other binary attack-payload rules. Freeze and
retired Poison are not approved content gaps. Repeated mask grants also have the
recorded BL-040 scalar-arithmetic risk and are not suggested as reusable filler.

## Stat priorities

Finite, positive, unconditional contributions, with existing Power applied:

| Stat | Positive supply | Assessment |
| --- | --- | --- |
| MysticDamage Increased | +164%, 19 hosts | Largest broad scaling shortage relative to ElementalDamage +832%, 97 hosts |
| DarknessDamage Increased | +60%, 4 positive hosts | Weakest individual damage scaling; a separate fifth host has -25% |
| LightDamage Increased | +100%, 7 positive hosts | Sparse scaling; a separate eighth host has -25% |
| BlockPower Added | +92, 22 hosts | 23 standard small-node equivalents, roughly half Armor's flat budget |
| ParryPower Added | +30%, 2 Small hosts | Very thin support beside ParryChance +65% across 6 hosts |
| ChillPower Increased | +110%, 8 hosts | Secondary specialization gap: Ignite +160%/14, Overcharge +130%/11, Bleed +295%/27 |
| Sunder/Distract/Expose Mitigation | +10% each, one Big each | Real availability gap; AilmentGuard does not cover these. Priority depends on encounter prevalence |

Mystic scaling remains much thinner after including common Increased Damage:
positive pools are Physical 1,872%, Cold 1,795%, Fire 1,895%, Lightning 1,965%,
Light 717% and Darkness 677%, before conditional rewards and attributes. These
percentages are content pools, not relative DPS estimates. Flat damage pools are
closer: Physical 213, Cold 146, Fire 127, Lightning 134, Light 108, Darkness 104.
The strongest proposal is more **scaling routes** for Mystic/Light/Darkness,
especially Darkness, rather than simply adding more flat damage everywhere.

Increased BlockPower appears once at +10%, but the content guide forbids that
modifier type. Recommend permitted **Added BlockPower**, standard 4 per Small,
instead of copying this existing exception. ParryPower's current standard is
Added 0.15. Chill's aggregate AilmentPower already adds +182% from 22 hosts, so
its shortage concerns dedicated choices rather than absence of any scaling.

SunderPower +85% across 6 hosts and DistractPower +60% across 5 are also sparse
beside ExposePower +150% across 11. They are secondary expansion candidates;
their different debuff roles do not justify mechanically equal totals.

## Stats that do not show a clear global shortage

| Stat | Positive finite pool | Role-aware conclusion |
| --- | --- | --- |
| MaximumHealth Added | +1,360 | 68 standard Small equivalents |
| MaximumHealth Increased | +380% | 76 standard Small equivalents; 62 positive hosts, two negative hosts separately |
| Armor Added / Increased | 287 / +574% | 47.8 / 47.8 standard Small equivalents |
| Evasion Added / Increased | 166 / +595% | 41.5 / 49.6 equivalents; DEX additionally supplies Increased Evasion |
| BarrierCapacity Added / Increased | 603 / +412% | 50.3 / 51.5 equivalents; INT additionally supplies Increased capacity |
| Health regeneration Added | 43 HP/s, 31 hosts | No obvious global absence; %MaximumHealth and reactive regeneration also exist |
| CritChance Increased / CritDamageBonus Added | +279% / +385% | 49 / 38 positive hosts; low Added CritChance count alone does not establish a content shortage |
| Accuracy Added / Increased | 230 / +130% | 21 / 12 hosts; DEX emphasis matches the guide, no established global shortage |
| ElementalResistance | +258%, net +228% | Default maximum 50%; no global supply shortage |
| Fire / Cold / Lightning Resistance | +205% / +200% / +190% | Ample global pools, with broad route distribution |
| Ignite / Bleed protection including AilmentGuard | 268% / 178% | Already beyond 100% saturation globally |
| Chill / Overcharge protection including AilmentGuard | 303% / 283% | Already beyond 100% saturation globally |

Health has two positive More sources whose factors multiply to 1.26. STR also
adds health. Thus HP is not a compelling first target for extra global volume.
The modest flat Evasion gap does not establish overall Armor/Evasion imbalance:
their raw flat standards differ, Increased budgets are similar, and DEX supports
Evasion. Defence contributes Increased Armor/Evasion/BarrierCapacity/BlockChance,
not BlockPower.

BlockChance caps at 90%; BlockPower is uncapped flat absorption. ParryChance caps
at 100% and is rolled after a successful Block; ParryPower remains uncapped.
CritChance saturates at 100% in ordinary builds but MultiCrit changes its utility.
Added CritChance is allowed but has no small-node standard in the guide.

General and specific resistances are separate multiplicative mitigation layers.
General penetration +46% and individual Cold +10%, Fire/Lightning +35% are rare
by host count but already substantial against their respective default 50%
resistance caps. Do not infer a bulk shortage from only one Cold penetration host.

AilmentChance and individual ailment Chance are damage-derived multipliers with
baseline one after the November 5 migration. +100% Increased is not a proc cap.
MysticNegation and MysticCleanse are not resistances with a 100% usefulness cap;
their needed amounts depend on incoming mystic damage and absorption accumulation.

## Placement holes despite sufficient global totals

Shortest authored-link distance to actual STR/DEX/INT Travel nodes was calculated
with ties retained. This is **nearest-route proximity, not certified authored
cluster ownership or a build-reachability audit**. It is stronger evidence than
Euclidean screen proximity, but final placement must inspect actual entries.

| Direct positive supply | STR-nearest | DEX-nearest | INT-nearest | Tied |
| --- | ---: | ---: | ---: | ---: |
| AilmentGuard | 12 hosts, 73% | 2, 20% | 0 | 1, 10% |
| IgniteMitigation | 6, 65% | 8, 80% | 0 | 1, 20% |
| BleedMitigation | 4, 35% | 3, 40% | 0 | 0 |
| MysticCleansePerSecond | 3, 3% MaxHP/s | 0 | 8, 9.5% MaxHP/s | 0 |

Most useful local additions: ailment protection near INT routes, and MysticCleanse
near DEX routes. Existing global saturation does not make these local alternatives
redundant. The guide explicitly treats these protections as shared stats.
INT-nearest flat HP is also lower, +280 versus DEX +500 and STR +560, but the
Barrier archetype makes this weaker evidence of a problem than the protection gaps.

Observed documentation discrepancy: all 238 Travel attribute nodes currently
grant +1, while the filling guide retains the older +2 route description. This
inventory follows current scene values and does not rebalance those nodes.

## Artifacts and inspected sources

- [Full stat totals](stat-totals.csv): categories, positive/negative supply and host counts.
- [Every stat contribution](stat-sources.csv): exact asset, host ID, node kind and coordinates.
- [Modifier families](modifier-families.csv): distinct hosts versus entry counts, node kinds.
- [Modifier occurrences](modifier-occurrences.csv): exact wrapper placements and assets.
- [Nearest-route stat pools](stat-nearest-route.csv): positive finite unconditional supply.
- [Reproduction script](analyze_tree.py): processes the saved snapshot only.

Runtime interpretation was checked against StatCalculator, PlayerUnit prefab,
UnitInnateStats/PlayerInnateStats, Block, Parry, Armor, Evasion, Resistance,
MysticNegation, Unit event-stat hooks, DamageCalculator, ailment consumers and the
relevant wrapper/producer/effect classes. Producer repeatability was inspected in
source; it was not established through a new playtest. Backlog BL-040 mask risk
and the recorded compilation-versus-playtest limits remain relevant. This report
is a content-design analysis, not a balance certification.
