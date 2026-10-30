# Locations and generated enemies

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Content rules](../Locations/LocationCreationGuide.md)

Status: **source-reviewed, 2026-09-28**. Covers location progress, wave generation
and completion handoff. No Unity playtest or asset-by-asset balance audit was run.
The [authoring guide](../Locations/LocationCreationGuide.md) remains authoritative
for content; [content history](../Locations/ContentHistory.md) records older tuning.

## Terms and ownership

A location is a map node. A stage is an absolute difficulty level (usually named
`level` in code). A wave is one encounter inside that stage. A location can be a
battle or a shop; entering a shop does not create an enemy wave.

| Owner | Responsibility |
| --- | --- |
| `LocationDefinition` / `LocationCatalog` | Identity, map content, prerequisites, database or shop, stage rewards and catalog lookup |
| `LocationFlowController` | Map/Battle/Shop transitions, battle tick pause/resume and player combat reset |
| `EnemyLocationProgressService` | Selected location/stage, unlocked frontier, completed stages and claimed reward IDs |
| `EnemySpawner` | Active enemy pool, wave context, deaths, wave clear and respawn |
| `WaveFactory` / `EnemyFactory` | Wave composition and per-enemy stat packages |
| `LocationCompleteWindowController` | Completion window and reward collection handoff |

## Unlocking and progress

Prerequisites are **OR**, not AND: any completed prerequisite unlocks the location;
an empty list unlocks immediately. A location is complete when its recorded highest
completed absolute stage reaches its database's `MaxWaveLevel`.

Despite its name, `CompletedLevelCount` stores the highest completed absolute stage,
not the number of stages completed in the location. `RegisterCompletedLevel` returns
true only when this frontier increases. Selecting a stage clamps it between the
database starting stage and the unlocked frontier. Selecting an older stage disables
automatic progression; selecting the frontier enables it.

Progress is stored per location ID. Save capture includes selection, unlocked and
completed frontiers, and claimed reward IDs; it does not serialize live enemies or
partial-wave combat. On restore, stage bounds are clamped to the current database.
See [saves and profiles](SavesAndProfiles.md) before changing IDs or stage ranges.

## From stage to enemy

`EnemySpawner` builds a context from the selected absolute stage and the next wave
number. Boss rules can supply boss count, forced enemy count and a boss affix cap.
`WaveFactory` combines level power with the wave power multiplier, then assembles
enemy packages. Ordinary waves use a normalized resource budget and randomized
weights; forced boss-wave counts bypass the ordinary budget stopping rule.

`EnemyFactory` scales enemy power by the generated definition's wave weight and
passes the definition, rarity, budgets, affix settings and generation modifiers to
the stat-package builder. Global modifiers are appended. Enemy composition is
therefore the result of several configurations, not just a stage's power value.
Use [stats and modifiers](StatsAndModifiers.md) for arithmetic and the authoring
guide for zero-budget categories and compatible module pools.

The spawner initializes as many packages as its available unit pool can hold,
disposes unused packages, and supplies the active enemy set to the attack resolver.
Pool capacity is a runtime limit even if content requests a larger wave.

`EnemyPool` selects separate Inspector position lists for one, two and three
enemies before activation, using the spawn count after the pool capacity limit.
The former `spawnPositions` assignments are preserved as the three-enemy list.
Assign the new one- and two-enemy lists in the Inspector; missing entries fall
back to the corresponding three-enemy position for existing scene compatibility.
Enemies are not rearranged after deaths. This change was source-reviewed on
2026-09-30; no Unity playtest was run.

## Enemy survivability growth (2026-10-04)

`EnemyStatBudgetConfig` exposes `survivabilityStartPower` (12 by default) and
`survivabilityGrowth` (0.1 by default). EnemyStatPackageBuilder multiplies evaluated
budget contributions to MaximumHealth and BarrierCapacity by
`max(1, finalPower / survivabilityStartPower) ^ survivabilityGrowth`. This applies
to both core/module budgets and affix-added stat weights. It preserves the existing
budget allocation and stat conversion rules; other stats are not directly scaled.
The shared config currently uses start power 15 and growth 0.1, as inspected on
2026-10-16; missing configs use the code defaults of 12 and 0.1. A growth of zero
disables the additional scaling; the denominator is
bounded to 0.0001 and growth to nonnegative values at evaluation time.

The input is individual final enemy power, including wave weight, rarity,
definition multipliers and random variance, not absolute stage power. Bosses and
rarer enemies therefore also receive the stronger growth. Stage power tables,
experience/reward power, barrier count and regeneration speed are unchanged.
Budget-derived HP regeneration already uses generated maximum health and therefore
also grows indirectly. Mystic negation uses health and barrier capacity, so it can
increase indirectly too. These consequences require balance playtesting; no target
fight duration is guaranteed by the formula.

Source: `Assets/Scripts/Battle/EnemySystem/EnemyStatBudgetConfig.cs`,
`Assets/Scripts/Battle/EnemySystem/EnemyStatPackageBuilder.cs`.

## Slower enemy damage growth (2026-10-16)

Select `Assets/EnemyConfig/EnemyStatBudgetConfig.asset` in Unity. Alongside the
survivability controls, `Damage Start Power` sets the threshold, and
`Damage Growth Reduction` sets how strongly damage growth slows. The initial
settings are 15 and 0.1, respectively. Higher reduction means slower growth;
zero restores the original curve. The reduction is clamped to 0–1 and the
threshold to at least 0.0001. Missing configs use the same damage defaults.

Budget-derived damage is multiplied by
`max(1, finalPower / damageStartPower) ^ -damageGrowthReduction`.
This covers all damage types, including generic/elemental/mystic damage weights
and affix-added weights. For unchanged composition and linear damage rules,
damage above the threshold grows as power to 0.9 with the initial setting.
At power 15/150/1500 the multiplier relative to the previous curve is
1/0.794/0.631. A reduction of 1 makes linear budget damage flat above the threshold.
These values are an initial tuning choice, not a playtested balance target.

The input is individual final enemy power, including wave weight, rarity,
definition multipliers and variance. Direct definition/global/affix modifiers,
attack speed, crit stats and ailment power retain their existing rules; resulting
combat damage can therefore grow differently. Damage-based ailments can change
indirectly. HP growth, level-power tables and rewards retain their existing rules.
The HUD's normal-enemy physical-damage estimate applies the same multiplier to
its representative enemy power. Config edits affect newly generated enemies.

Verification on 2026-10-16: Unity CLI `recompile` / `recompile_status` completed
with `failed: false`. Live evaluation saved the shared asset through SerializedObject
and returned multipliers 1, 0.7943282 and 0.630957365 at powers 15, 150 and 1500;
the existing HP controls remained 15 and 0.1. `console_status` reported zero errors
and eight warnings; warning attribution was not investigated. No combat playtest,
test suite or player build was run. The required location-content checker remains
absent, as recorded in BL-028; its checks were not run.

Source: `Assets/Scripts/Battle/EnemySystem/EnemyStatBudgetConfig.cs`,
`Assets/Scripts/Battle/EnemySystem/EnemyStatPackageBuilder.cs`,
`Assets/Scripts/Battle/EnemySystem/EnemySpawner.cs`.

## Death, wave clear and completion

PreviousButton and NextButton call `EnemySpawner.SelectPreviousLevel` and
`SelectNextLevel`. Both reset the player's combat state after selecting the stage:
health and barriers are restored, mystic health is reset, effects are cleared,
and attack cooldown is reset through `Unit.ResetCombatState`. Automatic progression
uses the same next-stage path; the completion-window branch resets separately,
so either path resets once. Added on 2026-10-13; button interaction still requires
Play Mode verification.

An active enemy death is handled once: remove it, unsubscribe and resolve gold.
Only the last active enemy clears the wave. Reaching the stage's wave quota records
completion; automatic progression resets combat and unlocks the next stage.
Normal continuation schedules a respawn using scaled `WaitForSeconds`.

The event named `OnLocationCompletedFirstTime` is raised for a **boss wave that
newly completes a stage**. It is not restricted to the final stage of the location.
That path suppresses automatic selection/respawn and opens the completion window,
which pauses battle ticks. Content with a mid-location boss must account for this
behavior; the event name should not be treated as a final-location-only contract.

Pending rewards match the completed absolute stage exactly and exclude already
claimed IDs. Each ID is derived from location ID, stage, item definition ID and
amount. Changing any of these can make an old reward appear unclaimed; duplicate
entries with the same values share an ID. Claiming records the ID in the selected
location's progress. For delivery and its current failure handling, read
[economy and loot](EconomyAndLoot.md).

As of 2026-10-08, entries can also select Gold instead of Item. Gold entries use
Amount as a wallet sum, require no item definition, and use a distinct gold claim
ID derived from location ID, stage and amount. Existing entries default to Item.
See [gold completion rewards](EconomyAndLoot.md#gold-completion-rewards-2026-10-08)
for authoring, display and immediate-credit behavior.

## Verification when changing this area

### Core-profile visuals (2026-10-13)

`EnemyCoreProfile` owns editable `visualShape` (Circle, Square, Triangle) and
`visualWeapon` (Random, Sword, Staff, Hammer) enum fields, exposed by its custom
Inspector. DamageDealer is authored as Triangle/Sword, Defensive as Square/Hammer,
and Normal and Utils as Circle/Random. Newly created profiles default to Circle/Random.
These are asset settings, not rules inferred from profile names.

Both ordinary generation and boss definitions resolve the weapon once per generated
enemy; Random gives Sword, Staff or Hammer with equal probability. Staff uses the
existing FireStaff weapon type for staff animation, hit visuals and audio; it does
not change damage stats. EnemyUnit.Initialize applies the profile shape to its
child UnitShapeView, including inactive children, so pooled enemies refresh their
shape on reuse. A missing profile falls back to Circle; a missing shape view is
ignored. Changes take effect on the next enemy initialization/generation.

Source review and Unity compilation are scoped separately from combat visual QA.

- Check first entry, replay of an earlier stage and return to the frontier.
- Check OR prerequisites, branching/overlapping ranges and restore after a catalog change.
- Check an ordinary clear, a mid-location boss and the final boss separately.
- Check pool capacity, forced boss count, pause/resume and leaving during respawn.
- Check reward delivery, repeat completion and save/reload around claiming.

These are recommended checks, not tests executed in this documentation pass.
Content validation requirements and the currently missing checker are recorded in
the [authoring guide](../Locations/LocationCreationGuide.md#verification).

## Source entry points

- `Assets/Scripts/Battle/Locations/LocationDefinition.cs`
- `Assets/Scripts/Battle/Locations/LocationFlowController.cs`
- `Assets/Scripts/Battle/EnemySystem/EnemyLocationProgressService.cs`
- `Assets/Scripts/Battle/EnemySystem/EnemySpawner.cs`
- `Assets/Scripts/Battle/EnemySystem/WaveFactory.cs`
- `Assets/Scripts/Battle/EnemySystem/EnemyFactory.cs`
- `Assets/Scripts/UI/LocationCompleteWindowController.cs`

Related: [combat](CombatAndEffects.md), [inventory](InventoryAndItems.md),
[economy and loot](EconomyAndLoot.md), [saves](SavesAndProfiles.md).

## Default enemy damage reduction (2026-10-30)

The six default damage budget rules now use 0.75 instead of 1.5, halving
budget-derived physical, fire, cold, lightning, light and darkness damage.
The shared EnemyStatBudgetConfig has an empty rules list and uses these defaults.
Damage growth reduction still applies afterwards. Explicit rule overrides and
direct modifiers retain their values. This affects newly generated enemies.
Verification: source diff only; Unity compilation and combat were not run.
