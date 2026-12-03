# Locations and generated enemies

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Content rules](../Locations/LocationCreationGuide.md)

Status: **source-reviewed, 2026-09-28**. Covers location progress, wave generation
and completion handoff. No Unity playtest or asset-by-asset balance audit was run.
The [authoring guide](../Locations/LocationCreationGuide.md) remains authoritative
for content; [content history](../Locations/ContentHistory.md) records older tuning.

## Terms and ownership

A location is a map node. A stage is an absolute difficulty level (usually named
`level` in code). A wave is one encounter inside that stage. A location can be a
battle or a shop. An optional challenge rule changes how a battle is completed.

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

## Battle challenges

The blue hourglass nodes use the existing Battle screen. Each has one stage
and one wave, with an authored lineup of enemy templates. The last template
uses boss scaling. Enemy generation skips random stat variance and affix
rolls. Author a fixed visual weapon in each template's core profile.
Number additional challenges within their mode using the same ID pattern.

| Location ID | Unlocks after | Stage | Objective | First-clear reward |
| --- | --- | --- | --- | --- |
| `timed-clear-1` | Level 5 | 26 | Defeat the scout and guard within 25 combat seconds | 125 gold |
| `survival-1` | Level 15 | 111 | Survive 30 combat seconds against one immortal sentinel with 1,350 maximum HP for combat calculations | 300 gold |

The timer starts when the entrance ends and the actors become active. Playback
speed scales combat time and the countdown together. Pausing, including a
Lethal Strike interruption, stops the countdown. A kill on the last tick
counts if the player survives that tick. A restart resets the attempt.

The immortal enemy receives hit and damage-over-time effects normally. The
HP damage taken is recorded before HP is restored to full in the same call.
The HUD shows `∞`, and the target has full HP between hits. The enemy
cannot trigger a death from HP loss or mystic absorption.

Enemies in either challenge grant zero XP and drop zero gold. A victory
records the current stage in regular per-location progress. The existing
reward claim IDs track the first-clear reward, and replays still show a result.
Attempt timing and active combat are session state.

## World-map presentation (2026-10-31)

The existing map Canvas and scroll content retain their authored node positions.
`LocationIconPrefab` and `ShopIconPrefab` were styled in place; boss and trial
prefab variants supply additional presentation styles without changing
`LocationDefinition.Kind` or assigning new gameplay categories. The shared
`LocationFrame.png` and symbol atlas live in `Assets/Sprites/UI/WorldMap`.
All types use the same neutral frame sprite. The pale contour is tinted ivory,
amber, red or blue for location, shop, boss or trial respectively. The frame's
dark center is opaque and hides connections underneath.

`LocationMapNodeVisual` controls serialized frame/icon references and the authored
completion/lock objects. `UI/World Map Frame` provides HDR contour brightness;
pointer hover and keyboard selection tween brightness from 1.4 to 3.2 and scale
to 1.06 using unscaled DOTween. A per-node runtime material also updates uGUI's
stencil material inside the viewport. Locked nodes dim RGB instead of opacity.
The shader clips exterior pixels and outputs alpha one for visible frame/symbol
pixels. No hover-halo object, radial progress ring or opacity fade remains.
Owned tweens are cancelled on retarget, disable and destruction. Static node
hierarchies, sprites and materials are authored in prefabs, not created at runtime.

The bottom-center pedestal is part of the frame sprite and remains visible empty.
Only its checkmark object activates when `EnemySpawner.IsLocationCompleted` is
true. Partial stage progress is not displayed on the frame. Shops do not acquire
a completion/visit contract from this presentation change.

The map's opaque Background covers battle actors and effects underneath the map.
The RawImage uses `Assets/Sprites/ca85b137-68e1-4174-aa0e-a0bf29d10a01.png`,
the original background texture shared with the battle Background SpriteRenderer.
All zones use that texture, mirrored at tile edges. Edit
[World Map Background Palette](../../Assets/Resources/WorldMapBackgroundPalette.asset)
in the Unity Inspector. `Bottom Color` tints the map below all transitions. Each
entry in `Transitions` adds a `Color Above` at its `Distance From Top`, measured
down from the top of `MapRoot/Scroll View/Viewport/Content` in map units. `Height`
is the full blend height centered on that position. Set it to zero for a sharp
boundary. `Mask Offset` shifts the transition pattern horizontally. Entries blend
from bottom to top by position, using list order when positions are equal. A higher
transition blends over the result of earlier ones where their heights overlap.

The initial palette carries over the transitions between Level7 and Level8 and
between Level14 and Level15. The old boundary RectTransforms remain in the scene
as position references. `LocationMapBackground` keeps the texture and transitions
in scroll Content coordinates and previews palette edits on the visible map in
the Editor. The `WorldMapBackground` material controls the shared transition mask
and `Tint Texture Contrast`. Contrast varies tint strength with the source
texture's luminance to keep the grain visible, and black shows the source color.
The mask repeats horizontally, with its repeat interval proportional to the
transition height and the mask's aspect ratio.

Connections are authored `WorldMapPath.prefab` instances under the existing
scroll Content's `Paths` child. Each owns a native Unity `SplineContainer`,
explicit From/To node references and one native `LineRenderer` on the same object.
Their node-center endpoints put the path underneath the opaque markers.
The initial 23 connections follow the real unlock prerequisites, including the
four shop leaves. They do not invent additional gameplay links. The 374 separate
dash Image objects and unused `WorldMapDash.prefab` were removed.

To edit a connection, select its Spline Container and use Unity's spline knot and
tangent tools. `LocationMapPath` rebuilds the saved LineRenderer positions after
editor spline changes; samples per curve, dash length, gap, width and state colors
are serialized. Use its
**Snap Endpoints To Locations** context action after moving the linked nodes and
**Rebuild Line From Spline** to explicitly refresh its native geometry. The shared
`WorldMapPath.mat` / `World Map/Dashed Path` shader cuts a repeating dash pattern from
LineRenderer's tiled UVs. Local-space positions, width and UV repetition use the
same Canvas units; do not multiply width/texture scale by Canvas lossyScale again.
Runtime code changes properties and color, creating no path objects or custom UI
meshes. Per-path MaterialPropertyBlocks keep the shared material unchanged.

States are Completed when both endpoints are completed, Current when From is
completed and To is incomplete, and Incomplete otherwise. Completed paths are
statically brightest; Incomplete paths are dim. Current paths use a 1.6-second
unscaled DOTween RGB pulse, interpolating between the dim and bright colors at
14–82 percent, so their peak stays below Completed. All rendered dash pixels have
alpha one. Disabling/destroying a path kills its pulse;
refreshing unchanged state preserves the running tween.

In MainScene the map Background has a nested Canvas at sorting order 8, path
LineRenderers use order 9, and the existing BattleCanvas/nodes use order 10, on the
same sorting layer. Keep this order if changing Canvas sorting. A serialized
Viewport reference supplies shader clipping in viewport-local coordinates, because
native world Renderers do not inherit uGUI Mask clipping. Canvas render callbacks
refresh the clip matrix only when context changes; scrolling moves the existing
line transforms with Content. No extra camera or RenderTexture is used.
The map's ScrollRect is on `MapRoot/Scroll View`. Background retains an unrelated
legacy ScrollRect without Content; do not use that component to scroll the map.

When adding/removing an authored path, maintain the panel's Paths list and its
From/To references; the unlock prerequisites remain the gameplay authority.


Scoped verification, 2026-10-31: Unity compilation passed with zero errors/warnings.
The initial integration covered real UI raycasting and saved progress. The frame
revision verified brightness hover, three path states, RGB pulse and completion
slots. The 25 authored nodes and 23 prerequisite paths were retained. See the
[initial check record](../../output/world-map-implementation-2026-10-31/verification.md)
and [frame revision checks](../../output/world-map-implementation-2026-10-31/revision-verification.md).
The subsequent [native path check record](../../output/world-map-implementation-2026-10-31/native-paths-verification.md)
covers removal of dash objects, state brightness, scrolling and viewport clipping.

### LocationInfo card (2026-10-31)

`MainScene/BattleCanvas/MapRoot/LocationInfo` is an authored 380 × 276 card at 0.7
scale. It uses the existing tiled interface fill, sliced frame and Rubik font.
The header shows the same location number as the battle HUD, including any
configured branch suffix such as `12.2`. Locations without a number use
their display name. Rewards sit below the header and display framed item and gold
icons, amounts and claimed checks. The progress strip below rewards shows one
horizontal 22 × 7 tick per local stage, with a small skull above each boss stage.
Completed ticks are amber and remaining ticks are muted brown.
Between the rewards and the progress strip, the card lists regular descriptions
of `EnemyConfigDatabase.GlobalModifiers` under `ENEMIES HAVE:`. The heading matches
`REWARDS`, the descriptions use 20-point Rubik, and the upper divider uses the
same color as the other dividers with a thicker line. These modifiers apply
to every generated enemy, including bosses. The card expands to fit wrapped
descriptions and omits the section and its divider when there are none.
The full-width Enter button occupies the footer. Existing map selection, bounded
popup positioning, reward tooltips and unscaled DOTween visibility behavior remain
owned by `LocationInfoWindow` and `LocationMapPanelController`.

Shop locations use the same Header and footer in a 380 × 116 mini card at the same
0.7 scale. `LocationInfoWindow` selects this layout from `LocationDefinition.IsShop`:
only the configured location name, Enter and Close remain visible. Its serialized
Battle Only Content list hides both dividers, LevelProgress and Rewards, and no
stage or reward views are generated for shops. Switching back to a battle location
restores the authored battle-card size and sections before popup positioning.
The four existing shop locations have explicit display names Shop 1 through Shop 4
instead of falling back to their asset file names.

The 2026-11-29 isolated Edit Mode preview checked the numeric header for
`12` and a configured `12.2` branch, the stage and boss markers, reward
icons, and the 380 × 116 shop variant. The old range label is removed from
the authored card.

Historical verification of the 2026-10-31 card: Unity script import and `CompilationPipeline.RequestScriptCompilation`
completed with `scriptCompilationFailed = false`. An isolated native Canvas preview
confirmed the mini-card appearance, zero visible battle sections for a shop, and
restoration of all four sections and the 380 × 300 size for the battle layout.
The Console retained an older Pipeline command-resolution error unrelated to this
change. No Play Mode run, test suite or player build was performed for this revision.

The inactive Templates child contains serialized tick, skull and reward templates;
runtime content clones these authored objects. The reward template uses Rubik and
an optional `LocationRewardIconView.goldIconOverride` pointing to
`InterfaceCoinIcon.png`. Other reward views without an override continue to obtain
their gold icon from `EnemyItemDropSpawner`.

Sources: `Assets/Scripts/Battle/Locations/LocationInfoWindow.cs`,
`Assets/Scripts/Battle/Locations/LocationRewardIconView.cs`, `Assets/Scenes/MainScene.unity`.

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

Enemy Chill Power has a base value of 1. The Chill utility module and the Freezing
affix each add `1 - exp(-0.035 * allocatedBudget)` increased Chill Power. Together
these sources can bring an enemy to 3 Chill Power, which applies 60% decreased
Attack Speed. See [Chill and Freeze](AilmentsAndDebuffs.md#chill-and-freeze).

The spawner initializes as many packages as its available unit pool can hold,
disposes unused packages, and supplies the active enemy set to the attack resolver.
Pool capacity is a runtime limit even if content requests a larger wave.
Before initializing each enemy, the spawner assigns `BattleSlotNumber` from its
one-based pool index. The combat log copies this number into Enemy 1 / Enemy 2 /
Enemy 3 labels; deaths do not renumber survivors, and later waves reuse the slots.

`EnemyPool` selects separate Inspector position lists for one, two and three
enemies before activation, using the spawn count after the pool capacity limit.
The former `spawnPositions` assignments are preserved as the three-enemy list.
Assign the new one- and two-enemy lists in the Inspector; missing entries fall
back to the corresponding three-enemy position for existing scene compatibility.
Enemies are not rearranged after deaths. This change was source-reviewed on
2026-09-30; no Unity playtest was run.

### Enemy attack damage types

Generated attacks use physical damage with up to one extra damage type. The
[stat-package builder](../../Assets/Scripts/Battle/EnemySystem/EnemyStatPackageBuilder.cs)
keeps the largest non-physical attack weight and transfers any other attack
weights to physical. A pure non-physical module splits its weight evenly with
physical. When attack weights tie, the builder prefers the element with more
offensive ailment weight in the utility module. Remaining ties are random for
ordinary generation and use module entry order for bosses or builds with variance
disabled.

The affix roll checks new damage types against the attack and each accepted
affix. An incompatible affix uses no slot and provides no stats or experience
bonus. The builder keeps looking for eligible affixes and uses the same rule
when a boss draws from its location fallback pool. Avatar currently adds three
elements, so it is ineligible when the enemy has an offence budget.

On 2026-11-26, Unity compiled the change and the regular factory generated 48
elites and four bosses across Level4, Level16, Level18 and Level20 in Edit Mode.
Each resulting damage mix contained physical damage and at most one other type.

### Stat affixes in Levels 8–20

Seven stat affixes were added to selected location and boss pools. Each uses a
weight of 0.20 for its primary stat. Names are registered in the Enemies table
for English, Russian and German.

| Affix | Stat and placement |
| --- | --- |
| Heavy Swing | Physical damage and 15% less attack speed. Guard pools. |
| Jagged Wound | Bleed Chance. Physical and Bleed pools. |
| Dense Barrier | Barrier Capacity. Level14, Level18 and Level20 guard pools. Requires an existing barrier when the affix rolls, including boss fallback. |
| Sundering | Sunder Chance. Physical pools. |
| Exposing | Expose Chance. Ailment-focused pools. |
| Distracting | Distract Chance. Evasion and skirmisher pools. |
| Cleansing | Mystic Cleanse per Second. Selected late-game pools with a defence budget. |

The three debuff chances scale with utility allocation at 5 times the affix
allocation ratio, capped at 20% each. Mystic Cleanse scales with defence
allocation at 0.25 times the affix allocation ratio, capped at 1% of Maximum
Health per second. These use the existing debuff and mystic health behavior.

On 2026-11-26, Unity compiled the changes and an Edit Mode readback verified
the seven stat contributions, the barrier eligibility check, 26 ordinary and
eight boss pool references, and all three locales. The historical location
checker reported the same findings before and after the edits.

### Enemy block

A defence module's authored block weight is split at generation time. The
builder uses 80% for Block Chance and 20% for Block Power. The default chance
rule multiplies the resulting allocation ratio by 1.5, up to 50% from that
budget contribution. Before that cap, the same authored module weight gives
20% more chance than the old conversion. For example, a normalized weight of
0.40 on a profile with 0.285 defence allocation gives 13.68% instead of 11.40%.
Block Power is twice its allocated stat budget, so it grows linearly with final
enemy power and is a flat amount absorbed on a successful block.

Shielded uses 0.16 Block Chance weight and 0.04 Block Power weight. It can
grant functional block in any of its existing pools with defence allocation.
Solid Block adds 0.12 Block Power weight to enemies with base Block Chance.
It is available in six pools with the Block module in Levels 13, 17, 19 and 20,
and to the Level17 and Level20 bosses. The eligibility check also applies
to boss fallback rolls.

On 2026-11-26, Unity compiled the changes and Edit Mode readback confirmed
the 0.40 weight example, linear Block Power growth, both affixes and eight pool
links. The location checker reported no errors or warnings for the four
affected locations.

### Enemy difficulty modifiers on tree nodes

Create a definition under `Create → Modifiers → Enemies` and assign it to a
node's `Modifiers` list. The stat, power and affix generation definitions share a `Target Rarity` dropdown
with All, Normal, Magic, Rare, Elite and Boss. An active node changes enemies
generated by its owner's spawner. Enemies already generated keep their bonuses.

| Create menu | Inspector setting | Starter definition |
| --- | --- | --- |
| Grant Base Modifier | Assign an existing `BaseModifier` asset. Its stat, operation, value and priorities determine the effect. | [10% increased Maximum Health](../../Assets/Scripts/SkillTree/Modifiers/Enemies/EnemyGrantIncreasedMaximumHealth_0.1.asset), targeting All |
| Increased Power | Set `Increased Power` as a fraction. A value of 0.10 grants 10% increased individual enemy power. | 10% increased enemy power, targeting All |
| [Affix Generation](../../Assets/Scripts/SkillTree/Modifiers/Enemies/EnemyAffixGenerationModifier.cs) | Set the minimum and maximum affix count bonuses and the added or increased chance to roll an additional affix. | New assets default to All. Existing assets retain their saved rarity. |

Each source uses its own node Power. Granted stats follow the usual Added,
Increased and More rules. Matching increased enemy power bonuses add together.
The factory applies the sum to the enemy's share of wave power before generating
its stats. This also scales its base XP. Wave composition and the wave-wide
power used for base accuracy and evasion still come from the location.

All-enemy affix generation bonuses add to the bonuses for the enemy's rarity
before the affix count roll. Location boss affix caps and affix eligibility
still apply.

The English [Modifiers table](../../Assets/Localization/Modifiers_en.asset)
uses the following entries in its [shared keys](<../../Assets/Localization/Modifiers Shared Data.asset>).
The stat grant uses the referenced modifier's existing localized description.
The entries need Russian and German translations.

| Key | English text |
| --- | --- |
| `modifier.enemyGeneration.enemies` | `Enemies` |
| `modifier.enemyGeneration.rarityEnemies` | `[[0]] enemies` |
| `modifier.enemyBaseModifierGrant.description` | `[[0]] — [[1]]` |
| `modifier.enemyPower.description` | `[[0]] have [[1]]% increased power.` |
| `modifier.enemyAffixGeneration.maxAffixes.description` | `[[1]] have [[0]] maximum affixes` |
| `modifier.enemyAffixGeneration.description` | `[[0]] have modified affix generation` |

The [target selector](../../Assets/Scripts/SkillTree/Modifiers/Enemies/TargetedEnemyGenerationModifier.cs)
supplies the target for each modifier's binding to the spawner's
[generation rules](../../Assets/Scripts/Battle/EnemySystem/EnemyAffixGenerationRules.cs).

On 2026-11-19, Unity compiled the changes and an Edit Mode check generated
Normal and Rare enemies with the same random seed. With one 10% source for All
and one for Rare, the power and XP multipliers were 1.10 and 1.20 respectively.
The Increased Maximum Health contributions were 0.10 and 0.20. Removing the
sources restored the original values on the next generation. Editor readback
also confirmed the descriptions for All and Rare.

#### Increased Rarity

The [10% definition](../../Assets/Scripts/SkillTree/Modifiers/Enemies/EnemyIncreasedRarity_0.1.asset)
has one field, `Increased Rarity`. Set it to 0.10 for a 10% relative increase.
The [modifier](../../Assets/Scripts/SkillTree/Modifiers/Enemies/EnemyRarityModifier.cs)
adds its node-Power-scaled value to the spawner while active.

For each random spawn, the [location rules](../../Assets/Scripts/Battle/EnemySystem/EnemyRarityBalanceConfig.cs)
first filter by stage, wave and remaining slots for each rarity. The
[rarity roll](../../Assets/Scripts/Battle/EnemySystem/EnemyRarityHelper.cs)
increases every eligible Magic-or-higher probability by the same relative amount
and takes the difference from Normal. When Normal reaches zero, the remaining
rarities keep their relative proportions. The same calculation applies to the
fallback distribution. The [wave factory](../../Assets/Scripts/Battle/EnemySystem/WaveFactory.cs)
fills scheduled boss slots directly.

In the [shared balance config](../../Assets/EnemyConfig/RarityBalance/BalanceConfig.asset),
the first random slot at stage 25 has weights 80 Normal, 13 Magic, 4 Rare and
2 Elite. At 10% increased rarity these become 78.1, 14.3, 4.4 and 2.2 out of
the same total of 99. Once the Rare slot is filled, that rarity is excluded
from subsequent rolls in the wave.

English `Modifiers` key `modifier.enemyRarity.description` reads
`[[0]]% increased enemy rarity`
Russian and German translations are pending.

Unity compiled the modifier. An Edit Mode check on 2026-11-19 confirmed picks
on either side of the three expected stage 25 thresholds at 78.889%, 93.333%
and 97.778%. It also exercised the stage 1 unlock, per-wave caps, saturation
and the fallback roll.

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

PreviousButton, NextButton and automatic stage progression use the same player
transition. The player runs out below the battle viewport, resets combat state
offscreen through `Unit.ResetCombatState` and runs back. The first entrance from
the map and the retry after death start offscreen. The completion window lets the
player continue into the next stage or return to the map.

An active enemy death is handled once: remove it, unsubscribe and resolve gold.
Only the last active enemy clears the wave. Reaching the stage's wave quota records
completion; automatic progression resets combat and unlocks the next stage.
After death and reward callbacks finish, the next wave enters from above. The
scaled entrance lasts 1.2 times the configured respawn delay, or 1.4 times that
delay when the player runs out and back. Current locations use a one-second
base delay. The enemies vary their start time, route and arrival time, then
enter combat together at their authored formation positions after any player
movement finishes. Leaving battle cancels the entrance and restores the
player's resting pose.

Entrance verification on 2026-11-13 compiled the gameplay assembly with Unity's
compiler and the project's Editor references. The live Editor timed out before
Play Mode verification.

### Whole-stage farming cycle (2026-11-09)

After the final wave, a stage that continues in farming mode resets its cleared-wave
counter to zero. Its next scheduled encounter is wave 1 of the same stage, rather
than another copy of the final wave. Normal wave-to-wave progression, the respawn
delay, automatic next-stage selection and the first-completion window retain their
existing rules. This farming wrap does not introduce a player combat-state reset.
`OnWaveClearedNumber` still reports the wave that was just completed; the ordinary
wave-clear notification refreshes the HUD to the next wave.

`OnBattleAttemptStarted` is emitted by `EnemySpawner` just before wave 1
enters combat. It covers initial entry, explicit restart, automatic progression and farming wraps;
intermediate waves do not emit it. Re-entering an already active battle also resets
the wave counter before staging its first wave. The [combat log](HudAndTooltips.md#current-level-damage-summary-2026-11-09)
clears both its attack list and aggregate summary at this actual stage start.
Selection changes and respawn delays alone do not clear the previous attempt.

Verification: the wave/reset branches and their event order were source-reviewed.
Unity CLI `recompile` / `recompile_status` completed with `failed: false` and no
compilation errors; scoped `git diff --check` passed. No Play Mode run, new tests,
test suite or player build was performed for this correction.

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
- `Assets/Scripts/Visual/UnitVisual/UnitVisual.cs`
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
