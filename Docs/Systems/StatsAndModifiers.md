# Stats and Modifiers

For tree nodes that grant enemies a base stat, increase their individual power
or change their rarity chances, see [enemy difficulty modifiers on tree nodes](LocationsAndEnemies.md#enemy-difficulty-modifiers-on-tree-nodes).

## Player experience and enemy gold gain

The [experience gain](../../Assets/Scripts/SkillTree/Modifiers/SpecialMods/IncreasedPlayerExperienceGain_0.1.asset)
and [enemy gold gain](../../Assets/Scripts/SkillTree/Modifiers/SpecialMods/IncreasedEnemyGoldGain_0.1.asset)
definitions each grant 10% at base node Power. Each copy scales with its own node
Power. Active copies of the same bonus add together on the player. Removing a
copy removes its contribution from future rewards.

`UnitLevel.AddExperience` multiplies the incoming XP by one plus the player's
total experience gain bonus before checking for level-ups. An enemy's stored XP
already includes its own reward modifiers. The player's bonus applies even if
the enemy spawned before the player took the node.

The [gold drop roll](EconomyAndLoot.md#enemy-gold) reads the player's active gold
bonus when the enemy dies. The English `Modifiers` descriptions use
`modifier.playerExperienceGain.description` and `modifier.enemyGoldGain.description`.

Unity compiled the scripts successfully. An isolated Editor check started from
20 XP and 20 gold. With a 10% copy and a second copy at +100% node Power for
each reward, the player received 26 XP and 26 gold. Unbinding all four restored
both rewards to 20.

## Added damage shift between Light and Darkness

`ShiftMysticDamageToHigherType` compares the owner's resolved Light and Darkness
damage during the unit stat rebuild. It runs after the Special modifiers and
damage-group expansion, so the comparison includes conversions and the Damage
and Mystic Damage groups. All copies use the same comparison before their own
contributions. Equal values grant no shift.

The higher type gains the full configured Added amount. The penalty is capped
at the lower type's available Added damage before Increased and More are applied.
Each source scales its amount by its own node Power. Attack snapshots inherit
the resulting unit stats and use the selected direction for the whole attack.

The [modifier script](../../Assets/Scripts/SkillTree/Modifiers/SpecialMods/ShiftMysticDamageToHigherType.cs)
and [definition](../../Assets/Scripts/SkillTree/Modifiers/SpecialMods/ShiftMysticDamageToHigherType_5.asset)
use `Added Damage = 5`. Assign the definition and node icon in Unity. The
English `Modifiers` entry `modifier.shiftMysticDamageToHigherType.description`
uses the existing `mystic` term. The `ru` and `de` translations remain authoring
work.

Unity CLI `recompile` completed with zero C# errors or warnings. Editor readback
confirmed the asset's script GUID, Added Damage value and English entry. A
scoped Editor evaluation of the shift changed 30 Darkness and 10 Light to 35
and 5. After the penalty cap was added, recompilation succeeded and an Editor
evaluation with 30 Darkness and 2 Added Light plus 200% Increased Light
confirmed 35 Darkness and 0 Light. In-combat behavior remains unverified.

## Temporary barriers at combat start

`CombatStartGrantsTemporaryBarriers` follows the attempt-start binding used by
`LevelStartGrantsFortification`. It grants
`floor(max(0, barrierCount) * max(0, 1 + Power))` temporary charges to the owner
at the first-wave spawn of each battle attempt. See the
[stage-start contract](LocationsAndEnemies.md#whole-stage-farming-cycle-2026-11-09)
and [barrier rules](DefencesAndResources.md#barrier-charges).

The [modifier script](../../Assets/Scripts/SkillTree/Modifiers/ReactMods/CombatStartGrantsTemporaryBarriers.cs)
and [definition](../../Assets/Scripts/SkillTree/Modifiers/ReactMods/CombatStartGrantsTemporaryBarriers_1.asset)
are in `ReactMods`. The definition starts with `barrierCount = 1`.
The English `Modifiers` collection uses two entries.

- `modifier.combatStartGrantsTemporaryBarriers.single` — `At the start of combat, gain [[0]] temporary {barrier|barrier}.`
- `modifier.combatStartGrantsTemporaryBarriers.description` — `At the start of combat, gain [[0]] temporary {barrier|barriers}.`

The existing Barrier tooltip explains the shared rules in the English
`Descriptions` entry `description.barrier4`. The `ru` and `de` translations and
node assignment remain authoring work.

Unity CLI `recompile` reported zero C# errors and warnings. Editor readback
confirmed the definition's script GUID and serialized count. Shader diagnostics
for `BarrierRingsSdf` were empty. In-combat presentation remains unverified.

## Modifier until the first hit taken (2026-11-12)

`UntilFirstHitTakenModifier` applies its configured stat through the ordinary
conditional stat path used by `LowLifeModifier`. The container uses normal node
Power scaling. `PlayerUnit` owns the condition for the current level attempt.
`EnemySpawner` opens it at first-wave spawn alongside `OnBattleAttemptStarted`.
The first `OnGettingHit` closes it after the hit resolves. Blocked and absorbed
hits count, including hits that remove zero HP. Evades and damage over time
leave it open. Completing a level cycle, navigating to another level or leaving
battle closes the condition.
Intermediate waves, allocating the modifier and rebuilding stats never reopen
it. A new attempt can reopen it.

The runtime binding refreshes the conditional stat when the condition changes.
On a received hit, the refresh runs after the current attack. The player sees
the condition in the modifier description.

The [modifier script](../../Assets/Scripts/SkillTree/Modifiers/SpecialMods/UntilFirstHitTakenModifier.cs)
and [definition](../../Assets/Scripts/SkillTree/Modifiers/SpecialMods/UntilFirstHitTakenModifier.asset)
are in `SpecialMods`. The definition starts with Added Damage `0` and
`PreAttribute` priority. Set the desired modifier type, stat and value before
assigning the asset to a node.

The `Modifiers` collection contains these English strings.

- `modifier.untilFirstHitTaken.withModifier` — `From the start of each level until you take a hit, [[0]]`
- `modifier.untilFirstHitTaken.noModifier` — `Requires a stat modifier`

Both keys are translator TODOs for `ru` and `de`.

`unity recompile --project-path C:/UnityProjects/SkillTree --timeout 60 --format json`
reported zero compilation errors and warnings. Editor readback verified the asset's
script GUID, priority and serialized container. Gameplay verification is pending.

## Fortification at level start (2026-11-10)

`LevelStartGrantsFortification` is a reactive modifier that grants its owner
independent `FortificationEffect` stacks immediately before the first wave of
each level attempt. Its per-owner `DelegateModifierRuntimeBinding` resolves
`EnemySpawner.For(unit)` and subscribes only to `OnBattleAttemptStarted`.
Initial entry, explicit restart, automatic level progression and whole-level
farming wraps grant stacks; intermediate waves and selecting a level without
actually starting it do not. See the [stage-start contract](LocationsAndEnemies.md#whole-stage-farming-cycle-2026-11-09).

The authored count is scaled by normal node Power and rounded down:
`floor(max(0, stacks) * max(0, 1 + Power))`. Each grant respects the owner's live
maximum and counts existing Fortification stacks before adding the available
amount. Binding or rebinding during stat recalculation never grants stacks.
Unbinding removes the listener; previously granted stacks retain the ordinary
Fortification lifecycle. The implementation follows `CombatStartGrantsArmorPlates`
for powered counts, `BarrierRestorationGrantsFortification` for independent
stack grants, and the enemy modifiers' per-owner spawner lookup.

Code: `Assets/Scripts/SkillTree/Modifiers/ReactMods/LevelStartGrantsFortification.cs`.
Definition: `Assets/Scripts/SkillTree/Modifiers/ReactMods/LevelStartGrantsFortification_5.asset`,
with `stacks = 5` and `PreAttribute` priority.

Added English entry in the `Modifiers` collection:

- `modifier.levelStartGrantsFortification.description`: `At the start of a level, gain [[0]] stacks of {fortification|Fortification}.`

`ru` and `de` remain translator TODOs; no empty entries are added. The existing
Fortification display name, `EffectVisualType.Fortification`, grouped status icon
and registered `fortification` glossary term are reused. No new effect, enum,
tooltip asset or database registration is required. Node assignment and modifier
icon mapping remain manual.

Verification: scoped event/lifecycle and analogue source review completed.
`unity recompile --project-path C:/UnityProjects/SkillTree --timeout 60 --format json`
completed with `compilationFailed: false`, zero compiler errors and zero compiler
warnings. The CLI separately reported old Pipeline command names. After the
Editor returned to ready, CLI `eval` created the definition and read back its
script GUID, `stacks = 5`, `PreAttribute` priority and formatted English description.
The existing `fortification` term resolves to `Descriptions/Fortification.asset`.
No tests or gameplay playtest have been run.

## Modifiers that count temporary barriers

`ModifierPerBarrierCount` uses the integer `BarrierCount` stat plus current
temporary charges. Its runtime binding requests stat recalculation when the
temporary count changes. `ModifierContainerPerActiveBarrier` and
`HasBarrierModifier` count current charges of either kind.

## Modifier container per missing Barrier (2026-11-10)

`ModifierContainerPerMissingBarrier` grants its owner the authored container
multiplied by `max(0, MaxBarrierCount - RegularBarrierCount)`. Thus 2/4 regular
charges grant two contributions, 1/7 grants six, and 0/0 grants none.
At 0/7 it grants seven.
The container value uses normal node Power scaling before count multiplication,
following `ModifierContainerPerActiveBarrier`; More uses one scaled factor,
rather than a separate factor for each missing charge.

The per-owner `DelegateModifierRuntimeBinding` caches the missing count and
requests recalculation only when it changes. `Barrier.OnBarrierCountChanged`
covers spending, damage loss, regeneration, restoration and stat-driven maximum
changes after clamping. Existing Unit recalculation/removal/destruction unbinds
the listener. A maximum change is observed after stats have been cached, so it
can request one follow-up rebuild through the existing recalculation path.
No separate effect, duration, status icon, new event or battle-flow change is used.

The definition is
`Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerPerMissingBarrier.asset`.
Its initial container is Added Damage `0`, with `PreAttribute` priority, because
the owner specified the count rule but no bonus stat/type/value. Configure the
container and suitable priority, then assign it to a node manually. Do not
configure it to grant `BarrierCount`: that introduces self-feedback through its
own maximum and can cause repeated or recursive recalculation. Existing type-mask
arithmetic limitations remain outside this modifier's scope; see BL-040 in the
[backlog](../Backlog.md).

Added English entries in the `Modifiers` collection:

- `modifier.modifierContainerPerMissingBarrier.description`: `Gain '[[0]]' per missing {barrier|Barrier}`
- `modifier.modifierContainerPerMissingBarrier.noModifier`: `Applies a modifier per missing {barrier|Barrier}`

`[[0]]` resolves to the powered container description. Both keys are translator
TODOs for `ru` and `de`; existing translations are preserved and no empty entries
are added. The existing `barrier` glossary term is reused, with no new tooltip
asset or database registration. Node assignment and icon mapping remain manual.

Sources: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerPerMissingBarrier.cs`,
the two `Assets/Localization/Modifiers` shared/English assets,
`Assets/Scripts/Battle/Barrier.cs` and `Assets/Scripts/Battle/Unit.cs`.
Verification, 2026-11-10: targeted Unity CLI `recompile` and `recompile_status`
reported `up_to_date`, `failed: false` and `compilationFailed: false`. A
`run_script` AssetDatabase creation/readback resolved the compiled type and
confirmed the script GUID `f6ed98d6140f6ab498ce6256fb5579ab`, Added Damage `0`,
`PreAttribute` priority and asset GUID `81e1803e114017244982e193b616f75c`.
The existing `barrier` glossary entry resolves to `Descriptions/Barrier.asset`.
Scoped diff and relative-link/source-path checks passed. Current Console retained
one unsupported `editor status` error from CLI/Pipeline compatibility and 23
warnings; compilation had not failed. No tests, player build or gameplay playtest
were performed.

Source review, 2026-10-17: [StatType consumers, correctness findings and optimization
priorities](../Reference/StatTypeReview20261017.md). The subsequent
[fix record](../Reference/StatTypeFixes20261017.md) documents the implemented
corrections, collection/storage optimizations, Poison removal and successful Unity
compilation. Mask semantics remain unchanged; gameplay/performance checks are pending.

## Ailment Chance and Power baseline (2026-11-05)

Bleed, Ignite, Chill and Overcharge now consume full final Chance and Power stats,
without adding one in their effect formulas. Every unit receives Added
`AilmentChance = 1` and `AilmentPower = 1` in `Unit.ResetUnit`, immediately after
clearing `BaseUnitModifiers` and before applying shared/individual innate
configuration. `BaseUnitModifiers.AddBaseAilmentMultipliers()` owns these two
contributions; `Assets/Editor/EnemyGenerationEditors.cs` also calls it for enemy
stat previews. Aggregate expansion supplies that base to each individual ailment. With no content bonuses,
each final Chance and Power stat is therefore one. Existing damage-derived
application chance, protection, duration, stacking and consumption rules remain
as described in [ailments](AilmentsAndDebuffs.md).

Content contributions to `AilmentChance`, `AilmentPower`, and the individual
Bleed/Ignite/Chill/Overcharge Chance and Power stats use Increased or More.
Existing Added content contributions migrate to Increased with the same raw
values, including conditional, per-stack, per-Wisp and attack-only containers.
Added is reserved for the unit baseline rather than a player-tree reward. See the
[authoring override](../SkillTree/SkillTreeFillingGuide.md#ailment-chance-and-power-owner-override-2026-11-05)
for permissions and transferred small-node standards.

For a baseline of one, Increased 0.5 produces 1.5; a further More 1 produces 3.
A 100% More modifier alone produces 2 even without any Increased investment.
These full values are used directly by the effect. Group and specific Increased
bonuses add, while each More factor multiplies. This is a stat-semantics migration,
not a rebalance of the four ailments' base coefficients or a new special node.
Sunder, Distract and Expose are outside these ten migrated stats.
The [statistics presentation](HudAndTooltips.md#ailment-chance-and-power-bonus-display-2026-11-05)
subtracts the baseline for display: runtime 1 is shown as 0% bonus, and runtime 2
as +100% bonus. The subtraction is not applied to combat calculations.

Related consumers follow the same contract: Freeze retaliation scales its base
chance by the full final Chill Chance; Vengeance contributes Increased
AilmentChance to the attack snapshot. Chill repeat/Freeze-return snapshots retain
their already-resolved full power and do not apply the baseline again.

The Editor serialized-property migration changed 39 containers in 39 assets,
including nested modifier containers. Of these definitions, 37 were renamed
through AssetDatabase from Added to Increased names; two already had neutral
names. GUIDs and serialized references were preserved. The old misleading
`SpecialMods/AddedPhysicalDamageForBleedStacks_2.asset` is now
`SpecialMods/IncreasedBleedPowerForBleedStacks_0.02.asset`: its actual contribution
is Bleed Power 0.02, not Physical Damage 2. The separate neutral-named
`SpecialMods/BleedPowerForBleedStacks_0.02.asset` remains a distinct definition.
These paths are relative to `Assets/Scripts/SkillTree/Modifiers`.

Two names already existed, so Unity's numeric suffix preserves both definitions:
`BaseModifiers/IncreasedAilmentPower_0.1 1.asset` and
`BaseModifiers/IncreasedChillChance_0.25 1.asset`. Do not merge or delete either
definition based only on its display name; the existing GUID references were
deliberately retained.

English migration entries:

| Table | Key | English text | Change |
| --- | --- | --- | --- |
| Modifiers | `modifier.cyclicAilmentChance.description` | Attacks cycle between [[0]]% increased {ignite\|Ignite}, {chill\|Chill}, and {overcharge\|Overcharge} Chance. | Revised |
| Descriptions | `effect.vengeance.description` | Your next attack consumes all stacks. Each stack grants [[0]]% more {damage\|Damage} and [[1]]% increased {ailment\|Ailment} Chance. | Added |
| Descriptions | `description.vengeance1` | Your next attack consumes all stacks. Each stack grants 5% more {damage\|Damage} and 10% increased {ailment\|Ailment} Chance. | Revised |
| Descriptions | `effect.cyclicAilmentChance.description` | Next attack has [[0]]% increased chance to apply [[1]]. | Revised |

The existing `Modifiers` and `Descriptions` Shared Data/English assets were
updated. Russian and German translations are preserved. Translator TODO:
translate or revise the four keys above. Existing ailment,
damage and Vengeance glossary registrations and status visuals are reused.

Primary runtime sources are `Assets/Scripts/Battle/Unit.cs`,
`Assets/Scripts/Battle/BaseUnitModifiers.cs` and
`Assets/Scripts/Battle/Effects/Bleed.cs`, `Ignite.cs`, `Chill.cs`, `Overcharge.cs`.
`Vengeance.cs`, `BleedPowerForBleedStacks`, and `CyclicAilmentChanceModifier`
produce Increased bonuses. The target-without-Bleed bonus uses the
[shared target-effect modifier](#target-effect-condition).
`Assets/Scripts/SkillTree/Modifiers/ReactMods/FreezeAttackerOnHitTaken.cs` consumes
the full Chill Chance. `Assets/Scripts/StatTypeDisplayRules.cs`,
`Assets/Scripts/UI/PlayerStatsWindow.cs` and
`Assets/Scripts/TooltipSystem/StatFormulaTooltipDescriptionProvider.cs` own bonus
presentation. The enemy preview baseline is in
`Assets/Editor/EnemyGenerationEditors.cs`; fallback enemy-budget rules in
`Assets/Scripts/Battle/EnemySystem/EnemyStatBudgetConfig.cs` now emit Increased
ailment Chance/Power with their existing coefficients.

External balance helpers were kept consistent:
`Tools/BalanceSimulation/Runtime/DecisionPolicy.cs` uses full ailment multipliers,
and `Tools/BalanceSimulation/Runtime/ParityFixture.cs` suppresses Bleed/Ignite with
Increased Chance -1. These runners were not executed during this migration.

Verification, 2026-11-05: Unity CLI targeted `C:/UnityProjects/SkillTree` for
compilation and an AssetDatabase forced refresh. The final compiled Editor
reported `compiling: false`, `compilationFailed: false`, zero current Console
errors and nine existing warnings. A subsequent Unity `run_script` readback
completed without diagnostics and verified all eight individual Chance/Power
stats at baseline 1/display 0%, and at 2/display +100% after a 100% More modifier.
The five English entries above were resolved through their actual collections.
The serialized-content check found no remaining Added ailment Chance/Power
containers under Assets; all 39 migrated values remained unchanged and the 37
renamed definitions retained their GUIDs. Scoped diff checks passed.

No tests, player build, combat playtest or visual capture were performed. No new
icon, effect, tooltip asset or manual Unity wiring is required; existing references
are retained.

## Modifier while free of ailments (2026-11-05)

`ModifierContainerIfNoAilments` applies one authored `ModifierContainer` to its
owner while that owner has none of Bleed, Ignite, Chill, Freeze or Overcharge.
These are the same ailment types inspected by
`ModifierContainerPerUniqueAilmentOnTarget`; Sunder, Distract, Expose, buffs and absorption
effects do not disable the bonus. An owner without an initialized effect
controller is ineligible.

The implementation follows `ModifierContainerIfAbsorptionState` and
`FullLifeModifier`. Its per-owner `DelegateModifierRuntimeBinding` listens to
`EffectController.OnEffectsChanged` and requests stat recalculation only when
eligibility changes. Stacking or changing unrelated effects does not request an
extra rebuild. Normal Unit recalculation and destruction release the subscription.
During registered combat, changes follow the existing deferred Mods-phase
recalculation; this does not add synchronous changes inside the attack pipeline.
The bonus uses the ordinary `ModifierPowerContext.Scale` rules. There is no new
effect, timer, status icon, event or battle-flow change.

The definition is
`Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerIfNoAilments.asset`.
Its initial container is Added Damage with value `0`: the requested condition is
implemented, but the owner has not specified a bonus stat/type/value. Configure
that container and the relevant calculation priority in the Inspector, then
assign the definition to the intended node manually. Node assignment and icon
mapping are not performed by this implementation.

Added English strings in the `Modifiers` collection:

- `modifier.modifierContainerIfNoAilments.description`: `While you have no {ailment|Ailments}, [[0]]`
- `modifier.modifierContainerIfNoAilments.noModifier`: `While you have no {ailment|Ailments}, applies modifier`

`[[0]]` is the powered container description. The noModifier string is a generic
fallback for a missing container rather than a class-name fallback. Both keys
remain translator TODOs for `ru` and `de`; existing translations are preserved
and no empty entries are required. The existing `ailment` glossary registration
is reused; no tooltip asset or database entry is added.

Source files: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerIfNoAilments.cs`,
the two `Assets/Localization/Modifiers` shared/English assets and
`Assets/Scripts/Battle/Effects/EffectController.cs`. `unity recompile --project-path
C:/UnityProjects/SkillTree --format json` completed with `compilationFailed: false`,
zero errors and zero compiler warnings on 2026-11-05. The CLI separately warned
that this Pipeline version uses old command names; no package upgrade was made.
The definition was created through Unity AssetDatabase and read back as Added
Damage `0`, priority PreAttribute. Its script GUID is
`4f3faa9962f4a314795c23ae131d1e6e`; the definition GUID is
`48ac1cbb3de563d4a9d90074fafe01c2`. Live Editor readback resolved both new English
modifier entries and the registered Ailment/Freeze glossary assets and bodies.
No tests or combat playtest were run.

Icon Generation Prompt, based on the inspected `AilmentGuardIcon.png` style:

> Fantasy RPG skill icon, a pristine faceted pale-blue crystal suspended inside a
> complete golden protective halo. Fading red embers, icy shards, violet sparks
> and crimson droplets remain outside the halo, leaving its center clear. Strong
> central silhouette, angular painterly brushwork, bright cyan and warm gold
> highlights against a dark navy textured background, dramatic magical lighting,
> square composition readable at small skill-tree icon sizes. No text, letters,
> numbers, logos or watermarks.

Manual Unity Editor Steps: configure the definition's Modifier Container stat,
modifier type and value, and choose the calculation priority appropriate to that
stat. Assign this definition to the intended node's Modifiers list. Import and
assign an icon through the existing node icon mapping when artwork is available.
The prompt is supplied only; no artwork was generated or mapped. No new effect
icon or tooltip registration is required.

## Modifier per unique target ailment (2026-11-09)

`ModifierContainerPerUniqueAilmentOnTarget` replaces the hardcoded
`MoreDamagePerUniqueAilmentOnTarget` implementation with an authored
`ModifierContainer`. It follows `ModifierContainerPerTargetAbsorptionStack` and
changes only the current attack's stat snapshot. It counts four ailment families
already present on the target: Bleed, Ignite, Chill or Freeze as one family, and
Overcharge. Multiple instances or stacks of one family count once; Sunder,
Distract, Expose, buffs and absorption effects do not count. The attack applies
its own ailments later in the existing pipeline.

The modifier runs at `OnAttack` and reads the pinned `AttackContext.Defender`.
Accuracy containers run once before evasion; other containers run in the normal
attack-modifier phase. `ModifierPowerContext.Scale` scales the authored container
before multiplying its value by the unique count. More contributes one factor
of `1 + poweredValue * count`, rather than one compounded factor per family.
No runtime binding, separate effect, status icon, new event or battle-flow change
is required. The container affects stats consumed from the attack snapshot;
selecting owner stats such as AttackSpeed, MaximumHealth or defence does not
create a persistent conditional bonus.

The renamed source is
`Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerPerUniqueAilmentOnTarget.cs`,
retaining script GUID `7d4bd21bcec647afb7f0ad482ca88a56`.
The replacement definition is
`Assets/Scripts/SkillTree/Modifiers/SpecialMods/MoreDamagePerUniqueAilmentOnTarget_0.05.asset`,
configured as More Damage `0.05` with `OnAttack` priority and asset GUID
`0597898fe077f6b43a5f9381527d7f19`. The live Editor migration replaced the old
definition on MainScene BigNode save ID `2f5e0468e85d47019314f6ffc52daa17`,
retained its authored icon and removed the obsolete definition and meta.
Existing unsaved MainScene edits were saved alongside the node replacement.

English entries added to the `Modifiers` collection, in
`Assets/Localization/Modifiers Shared Data.asset` and
`Assets/Localization/Modifiers_en.asset`:

- `modifier.modifierContainerPerUniqueAilmentOnTarget.description`: `For this attack, gain '[[0]]' per unique {ailment|Ailment} on the target`
- `modifier.modifierContainerPerUniqueAilmentOnTarget.unconfigured`: `Requires a stat modifier`

`[[0]]` is the powered container description. Both keys are translator TODOs for
`ru` and `de`; no empty entries are required and existing translations remain
unchanged. Existing `ailment` and `damage` glossary registrations are reused;
no tooltip description asset or database entry is needed. No separate effect
display-name key is required.

Verification on 2026-11-09: `unity recompile --project-path C:/UnityProjects/SkillTree
--format json` completed with no compiler errors or warnings. After Editor
readiness, a scoped `run_script` created the definition and English entries,
replaced the one live node assignment and removed the old definition. Readback
confirmed the script GUID, More/Damage/0.05 settings, OnAttack priority, English
description/fallback and saved node reference. Existing glossary registration
and scoped diff/whitespace checks were inspected. No tests, player build or
combat playtest were run. No manual Unity Editor setup remains for this node;
Russian and German translations remain TODOs.

Icon Generation Prompt, based on the retained
`Assets/Sprites/Icons/DamagePerUniqueAilmentIcon.png`:

> Square fantasy RPG skill icon showing a spectral blue hand gathering four
> distinct affliction streams into one concentrated strike: crimson blood,
> orange flame, icy cyan crystals and golden lightning. Bold centered silhouette,
> sharp angular painterly strokes, intense magical lighting, dark navy background,
> vivid separated colors and strong contrast readable at small skill-tree sizes.
> No text, letters, numbers, logos or watermarks.

## Freeze retaliation (2026-11-04)

`FreezeAttackerOnHitTaken` is a reactive modifier using the per-owner
`DelegateModifierRuntimeBinding` pattern from `HitTakenGrantsVengeance` and the
powered-chance pattern from `RepeatAppliedOverchargeChance`. It subscribes to
`Unit.OnGettingHit`, so blocked and fully absorbed hits qualify, but evasion and
DoT do not. The attacker is `DamageInfo.Owner`; the current attack still finishes.
No attack-flow change, new event, effect class or enum value was introduced.

Each binding rolls independently with
`clamp01(0.05 * max(0, 1 + sourcePower) * max(0, ownerChillChance))`.
The full Chill Chance multiplier follows the 2026-11-05 baseline migration above;
source/node power keeps its separate `1 + sourcePower` scaling.
The authored base chance is configurable. Chill Chance is read from the recipient
of the hit's current final stats for each roll, including aggregate ailment chance.
It does not use the attacker's Chill Chance, incoming damage or cold damage.
Recalculation and destruction unbind the old subscription through Unit's existing
runtime lifecycle. Removing the modifier leaves already applied Freeze intact.

A successful roll checks the attacker's `AilmentAbsorption`, then adds attributed
standard `Freeze` and emits the owner's ailment-applied notification. The existing
two-second duration, attack suppression, status icon and VFX are reused. Direct
Freeze has no saved Chill to apply afterward. Refreshing a Freeze created from
Chill preserves that prior Chill snapshot; normal Chill upgrades still replace it.
See [Chill and Freeze](AilmentsAndDebuffs.md#chill-and-freeze).

Definitions created through Unity AssetDatabase:

- Modifier: `Assets/Scripts/SkillTree/Modifiers/ReactMods/FreezeAttackerOnHitTaken_0.05.asset`, chance `0.05`.
- Gem: `Assets/Resources/Items/Gems/ModifierGems/FreezeRetaliationGem.asset`,
  LocalModifiers, maxStack `99`, one reference to that modifier. See
  [gem identity](Gems.md#freeze-retaliation-gem-2026-11-04).

English localization entries added or revised:

| Table | Key | English text | Change |
| --- | --- | --- | --- |
| Modifiers | `modifier.freezeAttackerOnHitTaken.description` | When you receive a hit, [[0]]% chance to {freeze\|Freeze} the attacker. This chance scales with {chill\|Chill} Chance. | Added |
| Descriptions | `Freeze Retaliation Gem` | Freeze Retaliation Gem | Added |
| Descriptions | `description.freeze1` | A hit that applies {chill\|Chill} and deals more than 40% of the target's Maximum Health replaces {chill\|Chill} with Freeze. This {chill\|Chill} returns when Freeze ends. | Revised |
| Descriptions | `description.freeze2` | Frozen units cannot attack for 2 seconds. | Revised |

The English tables and their Shared Data assets were saved; no ru/de text or empty
entries were added. Translator TODO: translate the two new entries and update
`description.freeze1`/`description.freeze2` in ru/de. Existing translations remain
unchanged. Modifier and Freeze runtime text have English fallbacks; the gem's
literal name remains readable if its localized entry is missing. Existing `freeze`
and `chill` terms resolve through `TooltipTerms.asset` to their registered assets;
no new TooltipDescriptionData or glossary entry is required.

Manual Unity Editor Steps: assign an imported sprite to the gem's `icon` field,
which is currently empty. For a tree node, assign the modifier and its NodeVisual
icon only when that content is requested. For distribution, add the gem to the
intended shop, drop or reward configuration. No such configuration was changed.

Icon Generation Prompt, matching the inspected `ColdDamageGemIcon.png` style:

> A faceted icy blue diamond gemstone containing a dark attacking blade caught
> halfway into a thick shell of crystalline frost, sharp ice shards radiating back
> toward the blade to suggest freezing retaliation. Centered single focal symbol,
> bold readable silhouette, pale cyan and white edge lighting, deep navy painterly
> background, angular layered brush strokes and high contrast matching a fantasy
> skill-tree gem icon. Keep details legible at small sizes. No text, letters,
> numbers, logos or watermarks.

Verification: Unity loaded and compiled the new runtime type; the AssetDatabase
creation script executed without diagnostics and confirmed chance, script GUID,
the gem's modifier reference, glossary links and save-catalog resolution.
`unity recompile --project-path C:/UnityProjects/SkillTree --format json` reported
`up_to_date`, `compiling: false`, `failed: false`, zero compilation errors and
warnings in that command's result. The Console separately retained nine analyzer
warnings in unrelated existing scripts, a legacy Pipeline-settings notice and two
CLI compatibility errors for unsupported modern command names (`editor status`
and `script recompile`) against this project's older Pipeline package. Its
`compilationFailed` flag was false. These are not errors in the new modifier.
No tests, player build, gameplay or visual playtest was run.

## Freeze immunity (2026-11-12)

`FreezeImmunity` is a passive special modifier that follows the collected-source
check used by `BleedHealsInsteadOfDamage`. A single applicable copy grants its
owner immunity to incoming Freeze, including refreshes and repeated applications.
The immunity is binary and independent of node power. The check runs at
application time and uses the existing effect application contract. See
[Chill and Freeze](AilmentsAndDebuffs.md#chill-and-freeze) for absorption and
existing-effect behavior.

The **Modifiers** table and the English fallback use
`modifier.freezeImmunity.description` with `You are immune to {freeze|Freeze}.`
The description uses the registered `freeze` glossary term. Translate this key
into `ru` and `de` through the normal localization workflow.

Assign [FreezeImmunity.asset](../../Assets/Scripts/SkillTree/Modifiers/SpecialMods/FreezeImmunity.asset)
to the intended ordinary node's modifier list and set that node's icon using its
existing visual configuration. The modifier has no numeric settings.

Unity CLI `recompile` completed with zero compiler errors and warnings. The
asset's script GUID matches the script metadata. Play Mode verification is pending.

## Cold Forging and shared Armor Plates (2026-10-31)

ColdForging grants the reusable, untimed ArmorPlates effect on attributed Chill
applications. One shared pool has no gameplay maximum; each plate supplies 6 Added
Armor, and loses one plate after each received attack. Source power scales the
integer grant count, not armor per plate. See the
[effect contract, localization and manual wiring](ReactiveCombatEffects.md#armor-plates-and-cold-forging-2026-10-31).

CombatStartGrantsArmorPlates adds a separate starting reserve, default 3, through
the same combat-reset event as Rime. It never grants on ordinary binding or stat
recalculation. It reuses the shared effect and registered tooltip; see
[starting Armor Plates](ReactiveCombatEffects.md#starting-armor-plates-2026-10-31).

EnemyKillGrantsArmorPlates adds another source, default 1 per enemy kill, using
the same kill notification and powered count pattern as EnemyKillGrantsEmbers.
It reuses the shared plate pool and glossary; see
[Armor Plates on enemy kill](ReactiveCombatEffects.md#armor-plates-on-enemy-kill-2026-10-31).

`BarrierLossGrantsArmorPlateChance` rolls independently for every lost Barrier
charge, granting exactly one shared Armor Plate on each success. Its supplied
asset has a 10% base chance; modifier power scales the chance, clamped to 0–100%,
without changing the one-plate reward. It reuses `Barrier.OnBarriersLost` and the
existing plate effect; see [Armor Plates on Barrier loss](ReactiveCombatEffects.md#armor-plates-on-barrier-loss-2026-11-08).

## Attack Progress descriptions and Crit migration (2026-10-17)

Added attack-progress descriptions now use `On <trigger>: gain [[0]] Attack Progress`.
The existing argument already includes its sign and percent suffix, so 0.1 displays
as +10% without another percent sign in the template. Signed totals and gameplay
arithmetic remain unchanged, including negative values.

`StatType.AttackProgressOnCrit = 103` follows AttackProgressOnEvade and the other
ordinary progress stats. `Unit.OnCritLanded` applies the owner's final cached value
once before OnCrit listeners. AttackProcessor emits this notification after damage
receipt for each critical attack, including blocked critical hits, once regardless
of critical layers. Misses, noncritical hits and DoT do not trigger it. Ordinary
node power, Added/Increased/More arithmetic and external progress locks apply.
No runtime binding, effect, status icon or glossary term is required.

The new BaseModifier definition is
`Assets/Scripts/SkillTree/Modifiers/BaseModifiers/AddedAttackProgressOnCrit_0.1.asset`,
with Added AttackProgressOnCrit = 0.1 and the old PreAttribute priority retained.
The live Editor migration replaced the single effective MainScene node assignment
and the other stale out-of-range prefab override reference. The latter node's
modifier list remains empty. No node IDs, allocation rules, values or icons changed.
Removed the obsolete GainAttackProgressOnCrit class, definition and their metas.
The unused legacy localization key is retained for historical compatibility.

Updated English entries in Modifiers:

| Key | English text |
| --- | --- |
| modifier.container.added.AttackProgressOnHitTaken | On Hit Taken: gain [[0]] Attack Progress |
| modifier.container.added.AttackProgressOnMiss | On Miss: gain [[0]] Attack Progress |
| modifier.container.added.AttackProgressOnAilmentApplied | On Ailment Applied: gain [[0]] Attack Progress |
| modifier.container.added.AttackProgressOnEvade | On Evade: gain [[0]] Attack Progress |

Added shared/English entries:

| Table | Key | English text |
| --- | --- | --- |
| Descriptions | enum.StatType.AttackProgressOnCrit | Attack Progress on Crit |
| Modifiers | modifier.container.added.AttackProgressOnCrit | On Crit: gain [[0]] Attack Progress |
| Modifiers | modifier.container.increased.AttackProgressOnCrit | [[0]]% increased Attack Progress gained on Crit. |
| Modifiers | modifier.container.decreased.AttackProgressOnCrit | [[0]]% decreased Attack Progress gained on Crit. |
| Modifiers | modifier.container.more.AttackProgressOnCrit | [[0]]% more Attack Progress gained on Crit. |
| Modifiers | modifier.container.less.AttackProgressOnCrit | [[0]]% less Attack Progress gained on Crit. |
| Modifiers | modifier.container.none.AttackProgressOnCrit | You gain no Attack Progress on Crit. |

ru/de translations are TODO for new and revised entries; no existing translations
were overwritten and no empty locale entries were added. There is no effect-name key.
Manual Unity Editor Steps: none required for migration; the replacement is already
assigned. Existing node icons remain; an optional new icon can be assigned manually.

Icon Generation Prompt, proposed style without an inspected visual reference:
Create a square painterly dark-fantasy RPG skill icon of a silver dagger striking
a brilliant golden weak-point spark, with a short crimson motion arc curling
forward into a second strike. Bold centered dagger silhouette, silver, gold and
crimson palette, dramatic rim lighting, dark smoky background, simple high-contrast
shapes readable at small skill-tree sizes. No text, letters, numbers, logos or
watermarks.

Verification: live run_script checked the replacement value, BaseModifier script
GUID, effective node assignment, serialized overrides and localization shared IDs.
Source review confirmed the critical event timing and one reward per critical
attack. Final Unity CLI recompile/recompile_status targeting
`C:/UnityProjects/SkillTree` completed after obsolete class removal with
failed=false, compilationFailed=false and no compiler errors. The saved scene
contains both replacement GUID references and no old asset or script references
remain under Assets. Scoped source/localization/document diff checks passed;
the scene diff retains Unity-authored trailing spaces on empty YAML values.
No tests, player build or combat playtest were performed.

## Attack Progress on Kill

`StatType.AttackProgressOnKill = 105` is a percentage stat with a default of zero.
It uses ordinary stat aggregation and node Power scaling. `Unit.NotifyEnemyKilled`
applies the final value once to the active living player through
`Attacker.ModifyAttackProgress` before dispatching `OnEnemyKilled`. Direct hits
and damage over time use the same death notification. The usual external
progress lock applies. Ordinary wave transitions retain the bonus. Automatic
stage advancement suspends attack progress and resets the cooldown offscreen
before the player enters the next stage.

The [BaseModifier definition](../../Assets/Scripts/SkillTree/Modifiers/BaseModifiers/AddedAttackProgressOnKill_0.1.asset)
uses Added, 0.10 and PreAttribute, granting +10% of one attack cycle per kill at
base Power. Assign it to the intended node or gem in the Editor. The English
name and templates are in `Descriptions` and `Modifiers`. The `ru` and `de`
translations are pending.

Editor readback confirmed the script reference, stat ID, type, value, priority
and formatted English description. Unity CLI compilation after the stage-reset
change completed with zero compiler errors or warnings. Combat behavior was
reviewed in source.

## Attack Progress on Evade (2026-10-17)

`StatType.AttackProgressOnEvade = 102` adds an ordinary signed scalar stat,
following AttackProgressOnMiss. `Unit.OnHitEvaded` applies the owner's cached
total once through `Attacker.ModifyAttackProgress`, before notifying OnEvade.
One attack cycle is 1, so the supplied Added value 0.1 grants 10% progress per
successful evade. Existing enum IDs are unchanged. Block, damage receipt and
DoT do not grant this stat's reward.

Ordinary BaseModifier/container arithmetic and node power apply: Added values
sum, then Increased and More scale the total. The default is zero; negative
totals reduce progress through the same API. The existing external progress lock
prevents the change, the progress floor remains zero and existing extra-attack
threshold handling is reused. There is no extra runtime binding, persistent
effect, duration, stacking counter, EffectVisualType or status icon.

Definition created through the live Editor:
`Assets/Scripts/SkillTree/Modifiers/BaseModifiers/AddedAttackProgressOnEvade_0.1.asset`.
It uses BaseModifier script GUID `4ae2ce54539276c4fa2012760a983831`, Added,
AttackProgressOnEvade, Value 0.1 and the ordinary PreAttribute priority.
The stat displays as a percentage. Its name remains plain text in tooltips,
following the other attack-progress stats, so no unresolved glossary link is emitted.

Added shared/English localization entries:

| Table | Key | English text |
| --- | --- | --- |
| Descriptions | enum.StatType.AttackProgressOnEvade | Attack Progress on Evade |
| Modifiers | modifier.container.added.AttackProgressOnEvade | On Evade: gain [[0]] Attack Progress |
| Modifiers | modifier.container.increased.AttackProgressOnEvade | [[0]]% increased Attack Progress gained on Evade. |
| Modifiers | modifier.container.decreased.AttackProgressOnEvade | [[0]]% decreased Attack Progress gained on Evade. |
| Modifiers | modifier.container.more.AttackProgressOnEvade | [[0]]% more Attack Progress gained on Evade. |
| Modifiers | modifier.container.less.AttackProgressOnEvade | [[0]]% less Attack Progress gained on Evade. |
| Modifiers | modifier.container.none.AttackProgressOnEvade | You gain no Attack Progress on Evade. |

No effect-display-name entry is needed. ru/de translations of these seven keys
remain translator TODOs; existing translations are preserved and no empty entries
were added. The Added fallback matches the English template; generic localized
stat-name fallbacks cover the other modifier types.

Manual Unity Editor Steps: assign the supplied definition to the intended node's
modifier list and choose its node icon. Nodes, icon mappings and TooltipTerms
were not changed; no new glossary term is required by this plain-text description.
The supplied asset is not yet assigned to gameplay content.

Icon Generation Prompt, proposed style without an inspected image reference:
Create a square painterly dark-fantasy RPG skill icon of a silver dagger sweeping
forward as a ghostly teal silhouette slips past an incoming crimson blade. Use
one bold centered silhouette and a short curved teal motion trail to communicate
an avoided strike accelerating a counterattack. Silver, teal and muted crimson
palette, sharp rim lighting, dark smoky background, strong contrast and simple
shapes readable at small skill-tree sizes. No text, letters, numbers, logos or
watermarks.

Verification: Unity CLI recompile/recompile_status targeting
`C:/UnityProjects/SkillTree` completed with failed=false,
compilationFailed=false and no compiler errors. Live run_script created the asset
and English entries and checked settings, script GUID and shared key/ID pairing.
Source review covered event timing, ordinary stat caching, arithmetic, percentage
formatting and external progress locks. No tests, player build or gameplay
playtest were performed.

## Fortification limits as stats (2026-10-13)

`StatType.MinimumFortificationStacks = 95` and
`StatType.MaximumFortificationStacks = 96` replace the two dedicated modifier
classes. Existing serialized enum IDs remain unchanged. `Unit.ResetUnit` supplies
Added MaximumFortificationStacks = 30 before innate and collected modifiers;
MinimumFortificationStacks starts at zero. Ordinary `BaseModifier` / containers
can contribute Added, Increased or More and use normal node-power scaling.
The usual Added × (1 + Increased) × product(More factors) formula applies to the
whole maximum, including its base 30. For example Added +5 and -4 give 31; 20%
Increased without Added bonuses gives 36.

Both final stat values are floored after all arithmetic (in `StatCalculator` and
cached-value setters), never per contribution. Two contributions of 2.7 produce
5, not 4. `FortificationController` clamps the effective maximum to a nonnegative
integer and the effective minimum to 0–maximum. New stats display as counts with
zero decimal places; modifier descriptions may show fractional contributions
because those combine before flooring. They are not implicitly part of Defence
or attack-snapshot stat groups.

The plain C# `FortificationController` is constructed/disposed by `Unit`, without
new prefab components or Inspector wiring. It observes OnStatsRecalculated and
OnEffectsChanged, trims stacks above the maximum, fills missing minimum stacks
and reestablishes the minimum after combat reset/ordinary effect clearing.
Reentrant notifications during its own changes are guarded. `FortificationEffect`
uses generic `BaseEffect.CanApply` / `CanRemove` hooks to enforce upper/lower
bounds in every effect insertion/removal path. ClearAllEffects bypasses removal
restrictions; controller destruction clears change listeners before teardown.
`EffectController` contains no Fortification-specific formulas or registrations.
Barrier/Evade/Bleed producers read `unit.Fortification.Maximum`. Each stack grants
1% Damage Mitigation through one controller-owned runtime BaseModifier: 30 stacks
contribute one Added DamageMitigation value of 0.30. This aggregate expands to
per-type mitigation and combines with other contributions through ordinary stat arithmetic.
Stack changes queue the ordinary deferred stat recalculation; the controller
removes its modifier at zero stacks and disposes it on owner destruction.
AttackProcessor applies the resulting mitigation before ailments, block and damage
receipt, clamped to 0–100%. Existing DoT pools are not recalculated or reduced on each tick.
Receiving an attack with positive incoming damage consumes up to five stacks;
DoT does not consume Fortification stacks. Consumption respects the minimum
above the minimum. Existing status visuals/name/glossary are reused. Stat-name tooltip links map to the existing registered fortification term through StatTypeTooltipFormatter.

Removed `SpecialMods/MinimumFortificationStacks.cs` and
`SpecialMods/MaximumFortificationStacks.cs` with their script metas. Their old
assets, including MaximumFortificationStacks_1/_3, and assignments are intentionally
left for the owner's manual replacement with BaseModifier; they will have missing
scripts until replaced. No replacement BaseModifier assets or node changes were
made. Old modifier-description localization keys are retained for migration.

New shared/English localization entries (ru/de translator TODOs; no empty entries):

| Table | Key | English text |
| --- | --- | --- |
| Descriptions | enum.StatType.MinimumFortificationStacks | Minimum Fortification Stacks |
| Descriptions | enum.StatType.MaximumFortificationStacks | Maximum Fortification Stacks |
| Modifiers | modifier.container.added.MinimumFortificationStacks | [[0]] to minimum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.increased.MinimumFortificationStacks | [[0]]% increased minimum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.decreased.MinimumFortificationStacks | [[0]]% decreased minimum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.more.MinimumFortificationStacks | [[0]]% more minimum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.less.MinimumFortificationStacks | [[0]]% less minimum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.none.MinimumFortificationStacks | Your minimum number of {fortification\|Fortification} stacks is 0. |
| Modifiers | modifier.container.added.MaximumFortificationStacks | [[0]] to maximum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.increased.MaximumFortificationStacks | [[0]]% increased maximum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.decreased.MaximumFortificationStacks | [[0]]% decreased maximum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.more.MaximumFortificationStacks | [[0]]% more maximum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.less.MaximumFortificationStacks | [[0]]% less maximum {fortification\|Fortification} stacks. |
| Modifiers | modifier.container.none.MaximumFortificationStacks | Your maximum number of {fortification\|Fortification} stacks is 0. |

Manual Unity Editor Steps: replace old definitions/assignments with BaseModifier
assets, Modifier Type Added, desired Stat Type MinimumFortificationStacks or
MaximumFortificationStacks, and signed Value. Keep the ordinary PreAttribute
priority. Do not manually add another base maximum of 30. Configure node icons
manually. The registered fortification glossary remains valid; its static text
states the base maximum 30 and does not dynamically show a particular owner's
modified limits. A tooltip asset/configuration change remains manual.

Bonus update (2026-10-16): restored 1% Added DamageMitigation per stack,
replacing the 2026-10-14 More Defence bonus. English Descriptions entries
`effect.fortification.reduction` and `effect.fortification.description` now use
`Each stack grants 1% Damage Mitigation.` as their first paragraph. The full
description and `effect.fortification.consumption` describe consumption up to the minimum floor.
Existing ru/de translations need updating. The registered tooltip asset, keys,
effect display name and status icon are reused without serialized wiring changes.
Verification for the bonus update: Unity CLI `recompile` / `recompile_status`
targeting C:/UnityProjects/SkillTree completed with no compilation errors.
Source review checked one aggregate contribution, zero-stack removal and disposal.
No tests, player build or runtime playtest were performed.

Verification for the 2026-10-16 mitigation restoration: Unity CLI `recompile` /
`recompile_status` targeting C:/UnityProjects/SkillTree completed without compiler
errors. `run_script` updated both existing English keys and verified that the
`fortification` glossary term resolves to the existing description asset. Scoped
diff checks passed. No new definitions, localization keys, enum values, runtime
bindings or manual Editor configuration are needed. ru/de text remains a
translator TODO. No tests, player build or runtime playtest were performed.

Icon Generation Prompt (proposed style, minimum): Create a square painterly
fantasy RPG icon of a steel shield anchored by interlocking luminous cyan plates.
Bold centered silhouette, silver and deep blue palette, cold rim lighting, dark
smoky background, strong contrast readable at small sizes. No text, letters,
numbers, logos or watermarks.

Icon Generation Prompt (proposed style, maximum): Create a square painterly
fantasy RPG icon of a steel shield encircled by adjustable cyan armor segments,
with one segment sliding into place. Bold centered silhouette, silver and deep
blue palette, cold rim lighting, dark smoky background, strong contrast readable
at small sizes. No text, letters, numbers, logos or watermarks.

Verification: Unity CLI recompile/recompile_status targeting
C:/UnityProjects/SkillTree completed without compilation errors. Source review
covered final flooring, signed Added stacking, default initialization, cap/floor
hooks and lifecycle cleanup. New localization entries were authored through the
live Editor. No tests, player build or runtime playtest were performed.

## Fortification on Evade (2026-10-13)

`EvadeToMitigationCharges` retains its class, script GUID and existing definition
`Assets/Scripts/SkillTree/Modifiers/ReactMods/EvadeToMitigationCharges.asset` so
node references remain valid. Its Inspector now exposes `stacksPerEvade` (default
1, nonnegative integer), replacing the obsolete BaseModifier reference. Each
owner `OnEvade` grants that many Fortification stacks, limited by the shared thirty
active-stack cap. The amount is fixed rather than scaled by node power. Multiple
copies grant in subscription order and share the cap. Zero grants nothing.

The existing per-owner delegate binding unsubscribes on removal/recalculation;
earned Fortification remains under its own lifecycle. The grant pattern follows
`BarrierRestorationGrantsFortification`: direct independent effects, without a
repeat factory or source-side effect attribution. Fortification supplies its
existing status icon, display name and glossary description.

Updated English table `Modifiers`, key
`modifier.evadeToMitigationCharges.description`:
`On Evade: gain [[0]] stacks of {fortification|Fortification}.`
The existing registered Fortification term is reused. No new glossary asset,
description-name key or empty ru/de entries were added; ru/de translation is TODO.
The Editor creation menu is `Modifiers/Reactive/Evade Grants Fortification`.

Removed unused `NextHitDamageMitigation.cs`/`.meta`, its icon-config entry and
`BaseModifiers/DamageMitigation_0.1.asset`/`.meta` after checking references.
EffectVisualType ID 5 is retired; remaining serialized IDs are unchanged. The
icon sprite itself was retained. Manual Unity Editor Steps: adjust Stacks Per
Evade on the existing definition if a different grant amount is desired.

Icon Generation Prompt (proposed style; existing mappings retained):
Create a square painterly dark-fantasy RPG skill icon showing a silver shield
forming from luminous cyan armor plates as a blurred incoming blade passes beside
it. Centered bold shield silhouette, clear sense of an avoided strike becoming
protection, cold azure glow, dramatic rim lighting, dark smoky background, strong
contrast readable at small sizes. No text, letters, numbers, logos or watermark.

Verification: Unity CLI recompile/recompile_status targeting
`C:/UnityProjects/SkillTree` reported up_to_date with no compilation errors after
the Editor compiled the changes. Scoped diff whitespace checks passed. Serialized stacksPerEvade=1,
preserved script GUID, English localization and obsolete-reference removal were
checked. No tests, player build or runtime playtest requested or performed.

## Unblocked hits build Block Power Momentum (2026-10-12)

`UnblockedHitGrantsBlockPower` uses the `HitTakenGrantsVengeance` per-owner
delegate binding pattern and the `RelentlessMomentum` merged outer-modifier
pattern. Each copy grants one stack when the owner receives an unblocked attack,
including attacks fully absorbed by Barrier or mystic absorption. Evasion and DoT
do not emit the receipt event. `DamageInfo.IsBlocked` is reset with the attack
payload and set before block callbacks, so a partially damaging blocked hit does
not grant a new stack after consuming the old buff.

`BlockPowerMomentum` grants fixed 0.1 Increased BlockPower per stack, capped in
the effect at ten total stacks across all copies. Neither strength nor cap scales
with node power. There is no timer. Its own OnBlock subscription removes all
stacks after Block captures/applies the boosted flat power; Parry uses that captured
power too. A zero-power successful block also consumes the buff. Effect removal
unsubscribes the block listener, detaches the outer modifier and releases the owned
runtime ScriptableObject. Combat reset/ordinary effect clearing remove all stacks;
modifier rebinding preserves earned stacks. Removing the producer stops new gains
but earned stacks remain until a block or combat reset. Self-buff insertion has no
repeat factory or source attribution. Stat changes use the existing deferred Mods
phase contract. Multiple attacks in one Actions phase may precede recalculation.

Code:
- `Assets/Scripts/SkillTree/Modifiers/ReactMods/UnblockedHitGrantsBlockPower.cs`
- `Assets/Scripts/Battle/Effects/BlockPowerMomentum.cs`
- `Assets/Scripts/Battle/DamageInfo.cs`, `AttackProcessor.cs` and
  `Effects/EffectVisualType.cs` (new appended ID 29).

Definition: `Assets/Scripts/SkillTree/Modifiers/ReactMods/UnblockedHitGrantsBlockPower.asset`.
All settings are fixed in code; no Inspector tuning fields are needed.
`Assets/Scripts/Visual/EffectIconsConfig.asset` maps the status icon to the owner's
requested `Assets/Sprites/Icons/BlockPowerIcon.png` sliced sprite. The icon shows
the stack count, including one. The modifier links `blockPowerMomentum` to its
registered description asset. The combat icon uses the same asset through
BaseEffect.GetTooltipDescriptions. The existing `blockPower` link resolves through
TooltipTerms to BlockPower.

Added shared/English localization entries (existing ru/de translations preserved;
these three keys remain translator TODOs, no empty locale entries added):

| Table | Key | English text |
| --- | --- | --- |
| Modifiers | `modifier.unblockedHitGrantsBlockPower.description` | When you receive an unblocked hit, gain 1 stack of {blockPowerMomentum\|Block Power Momentum}. |
| Descriptions | `effect.blockPowerMomentum.name` | Block Power Momentum |
| Descriptions | `effect.blockPowerMomentum.description` | Each stack grants 10% increased {blockPower\|Block Power}. Maximum 10 stacks. Blocking a hit removes all stacks. No time limit. |

Manual Unity Editor steps: assign the supplied modifier asset to the intended node;
use BlockPowerIcon for that node's NodeVisual.nodeImage. The 2026-10-26 localization
update created and registered `Descriptions/BlockPowerMomentum.asset`; no manual
glossary setup remains. Node assignments were not changed.

Icon Generation Prompt (optional alternative; existing BlockPowerIcon was reused):
"A sturdy angular steel shield accumulating layered icy-blue energy along its
rim, releasing a bright blue-white impact burst as it blocks an incoming strike.
Centered shield with a clear silhouette, three-quarter view, dark charcoal and
brown textured background, silver metal and cool blue palette, strong highlights,
faceted painterly fantasy game icon matching BlockPowerIcon, readable at small
skill-tree sizes. No text, letters, numbers, logos, or watermark."

Verification: `dotnet build Assembly-CSharp.csproj --no-restore -v:minimal -m:1
-p:CustomBeforeMicrosoftCommonTargets=C:\UnityProjects\SkillTree\Temp\BlockPowerMomentumCompile.targets`
completed with zero errors and 19 existing dependency-resolution/TutorialEventAdapter
warnings. The temporary target includes both new sources and the existing untracked
BleedGrantsFortificationChance source without changing generated project files.
Script GUID/asset reference, localization ID pairing, existing blockPower term,
icon sliced-sprite fileID and scoped diff whitespace were checked. No tests, player
build or runtime playtest requested or performed. Status-icon appearance in live
combat remains unverified.

## Bleed applications can grant Fortification (2026-10-12)

`BleedGrantsFortificationChance` uses `DelegateModifierRuntimeBinding` and the
accepted source-side `Unit.OnEffectApplied` event, following
`RepeatAppliedOverchargeChance`. It filters for `Bleed` and rolls independently
per modifier copy. Chance is `clamp01(powerContext.Scale(chance))`; the authored
asset has base chance 0.2. A success grants the owner exactly one existing
`FortificationEffect`, using the producer-side cap pattern from
`BarrierRestorationGrantsFortification`. No stack is added or refreshed at thirty
active stacks. Each stack reduces all incoming damage by 1%, has no time limit and is consumed
five at a time on positive damage receipt. Power scales chance, not stack strength,
duration or stack count. Binding removal unsubscribes the handler.

Rejected/absorbed effects and unattributed applications do not trigger this
modifier. `AddRepeatedEffect` is deliberately silent and does not trigger it.
Bleed ticks do not count as applications. Normal attack applications occur before
block, so a blocked attack can grant a stack if its Bleed was accepted. Redirected
Bleed still credits its source. The granted self-buff has no source attribution
and cannot feed back into source-side effect reactions.

When the controller accepts the Fortification stack, the owner gets a
[floating proc icon](HudAndTooltips.md#floating-proc-icons-2026-10-07).
The modifier asset's **Proc Icon** uses `BleedGrantsFortificationIcon.png`.

Code: `Assets/Scripts/SkillTree/Modifiers/ReactMods/BleedGrantsFortificationChance.cs`.
Asset: `Assets/Scripts/SkillTree/Modifiers/ReactMods/BleedGrantsFortificationChance_0.2.asset`.
Added shared/English key in table `Modifiers`:
`modifier.bleedGrantsFortificationChance.description` =
`When you apply {bleed|Bleed}, you have a [[0]]% chance to gain 1 stack of {fortification|Fortification}.`
Russian/German translations remain translator TODOs; neither table was changed.
No new effect display-name entry is needed: existing `Descriptions` key
`effect.fortification.name` and `EffectVisualType.Fortification` are reused.
Existing registered `bleed` and `fortification` terms resolve to their description
assets; no tooltip assets or database entries were changed. The modifier description
has an English fallback. Existing Fortification status presentation is reused;
configure node assignment and node artwork in the Unity Editor.

Verification: `dotnet build Assembly-CSharp.csproj --no-restore -v:minimal -m:1
-p:CustomBeforeMicrosoftCommonTargets=C:\UnityProjects\SkillTree\Temp\BleedFortificationCompile.targets`
passed with zero errors and 19 existing dependency-resolution/TutorialEventAdapter
warnings. The temporary target explicitly includes the new source in gameplay
compilation without editing the generated project file. Script GUID/asset reference,
chance, localization ID pairing and existing term references were checked.
Scoped `git diff --check` passed. No tests, player build or runtime playtest ran.

## Attack modifier container per target Absorption stack (2026-11-08)

`ModifierContainerPerTargetAbsorptionStack` grants an authored inline
`ModifierContainer` to the current attack for each stack of the selected
`MysticAbsorptionType.Light` or `MysticAbsorptionType.Darkness` on its defender.
It follows `BleedPowerForBleedStacks` for scalar stack scaling and
`TargetHasEffectModifier` for pinned attack targets and pre-evasion Accuracy.
The modifier always participates in `OnAttack`; Accuracy containers run before
the evasion check, while other stats use the ordinary post-evasion modifier pass.
Each contribution is applied once to `DamageInfo.BaseUnitModifiers`, never the
attacker's persistent stats or the target's stats.

The stack count comes from `LightAbsorption.Stacks` or `DarknessAbsorption.Stacks`
inside the target's active effects, not the number of effect instances. Absorption
normally has one instance of its current type. Zeroed effects awaiting removal
contribute zero. The underlying stack generation, opposite-type cancellation and
cleanse rules remain owned by [mystic absorption](DefencesAndResources.md#health-and-mystic-absorption).
The current attack reads the existing stacks; absorption generated by its damage
can affect subsequent attacks. The `AttackContext` overload uses its pinned
`Defender`; direct `DamageInfo` calls resolve that payload's target provider.

The ordinary scalar contribution is container value times source Power multiplier
times stack count. More is one contribution with a linearly scaled value, not a
separate multiplicative factor per stack. Multiple modifier copies retain normal
Added/Increased/More arithmetic. Missing target/controller/container, an Empty stat,
an unsupported absorption type including None, or zero matching stacks adds nothing.
Only stats consumed by the attack snapshot are useful here. Maximum Health,
AttackSpeed and attributes do not grant persistent benefits or rerun attribute
conversion. No runtime binding, timer, new effect, `EffectVisualType`, status icon,
effect-display-name key or battle-flow change is required.

Source: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerPerTargetAbsorptionStack.cs`.
Definition: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerPerTargetAbsorptionStack.asset`.
The definition starts with Light, OnAttack and Added Damage `0`, because no bonus
stat/type/value was specified. The script GUID is `3a1f3065cae614d4dae3578e1ec6a512`;
the definition GUID is `67179b5d51fd9dc408c63ed3c830d4f9`.

English entries added to the `Modifiers` table, in
`Assets/Localization/Modifiers Shared Data.asset` and `Assets/Localization/Modifiers_en.asset`:

| Key | English text |
| --- | --- |
| `modifier.modifierContainerPerTargetAbsorptionStack.description` | For this attack, gain '[[0]]' per stack of [[1]] on the target |
| `modifier.modifierContainerPerTargetAbsorptionStack.unconfigured` | Requires an Absorption type and a stat modifier |
| `effect.LightAbsorptionDebuff.linkedName` | {lightAbsorption\|Light Absorption} |
| `effect.DarknessAbsorptionDebuff.linkedName` | {darknessAbsorption\|Darkness Absorption} |

`[[0]]` is the powered per-stack container description; `[[1]]` is the selected
linked Absorption name. Existing English fallbacks avoid exposing class names if
translations or configuration are missing. Russian and German translations are
TODOs for all four keys; existing translations are preserved and no empty entries
were added. The existing `lightAbsorption` and `darknessAbsorption` glossary IDs
resolve to their registered LightAbsorption/DarknessAbsorption description assets.
No TooltipDescriptionData or tooltip database edits are needed.

Manual Unity Editor Steps: select the definition, choose Absorption Type Light or
Darkness and set the Modifier Container's stat, modifier type and per-stack value.
Assign the definition to the intended node's Modifiers list and map an icon through
the existing node icon configuration. The default zero-value asset grants no
numeric bonus until configured. No node, prefab, scene or icon mapping was changed.

Icon Generation Prompt, based on the inspected `Assets/Sprites/Icons/MysticDamage.png`:

> Fantasy RPG skill icon: nested luminous absorption crescents surrounding a dark
> target silhouette, their stored energy converging into one empowered blade.
> Centered bold symbol, clear layered silhouette readable at small skill-tree
> sizes. Pale cyan and ivory glow with violet shadows, angular painterly brushwork,
> dramatic magical lighting, dark charcoal-purple textured background, square
> composition. No text, letters, numbers, logos or watermarks.

Verification performed on 2026-11-08: Unity CLI `unity command recompile` targeted
`C:/UnityProjects/SkillTree`; `recompile_status` returned completed, `failed: false`,
`compilationFailed: false` and no compiler errors. After Editor readiness, a scoped
`run_script` created the definition and four English entries through AssetDatabase,
with no diagnostics. Its readback confirmed the script GUID, Light / Added Damage
0 / OnAttack settings, all four English entries and both existing glossary targets.
Scoped diff/whitespace checks passed. No tests, player build or combat playtest
were run; gameplay wiring and translations remain manual work.

## Attack modifier container per target Bleed (2026-10-12)

`BleedPowerForBleedStacks` now exposes an inline `ModifierContainer`, following
the container scaling/description pattern of `ModifierContainerPerWisp` while
retaining the existing class and script GUID. It always runs in `OnAttack`, after
evasion and OnHit callbacks, before critical calculation and new ailment application.
It counts the target's existing Bleed instances and adds one contribution to the
current attack snapshot: container value times source power multiplier times count.
More is one scaled factor, not one independent factor per Bleed. Copies add their
own contributions; the owner and shared container are not mutated. There is no
persistent buff, duration, runtime binding, new event or status icon. Missing
configuration/target or zero Bleeds adds nothing.

Asset: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/BleedPowerForBleedStacks_0.02.asset`.
Its container now grants Increased BleedPower = 0.02 after the 2026-11-05
Chance/Power migration; the earlier Added contribution used the same raw value
and asset identity. New assets use the Increased default. The Editor creation menu is
`Modifiers/Special/Modifier Container Per Target Bleed`.
Only stats consumed by the attack snapshot affect that attack (damage groups,
critical/ailment stats and other supported attack stats). Choosing AttackSpeed,
Maximum Health or attributes here does not grant persistent stats or rerun
attribute conversion. Configure the container accordingly.

Added shared and English entries in the `Modifiers` table:
- `modifier.modifierContainerPerTargetBleed.description`: `For this attack, gain '[[0]]' per {bleed|Bleed} on the target`
- `modifier.modifierContainerPerTargetBleed.unconfigured`: `Requires a stat modifier`

Russian/German translations are translator TODOs; existing translations are
preserved. No effect display-name key is needed. The existing `bleed` glossary
term is reused; no tooltip asset or database configuration was changed. Configure
containers, node assignments and icon mapping manually in Unity. Icon prompt
uses the inspected `Assets/Sprites/Icons/BleedIcon.png` style: painterly glowing
crimson wounds and drops on a dark burgundy background.

Verification: `dotnet build Assembly-CSharp.csproj --no-restore -v:diag -m:1`
passed with zero errors and 19 warnings in dependency resolution and existing
`TutorialEventAdapter` code. The initial default parallel build returned failure
without diagnostics; serial compilation completed. Scoped `git diff --check`
passed. Script GUID, enum values and shared/English localization IDs were checked.
No tests, player build or Unity runtime playtest were performed.

## Enemy kills restore Barrier (2026-10-04)

`EnemyKillRestoresBarrier` follows `BlockRestoresBarrier` and binds to the owner's
`Unit.OnEnemyKilled` with symmetric delegate subscription cleanup. Each copy
restores exactly one charge through `Barrier.Restore(1)`, bounded by the maximum,
without power scaling or resetting regeneration progress. Normal restoration
reactions can grant additional charges. No charge is gained at zero capacity.

`EnemyUnit.Death` notifies its injected player target after the normal death
notification/deactivation and before experience delivery. This credits enemy deaths
to the player, including DoT, rather than tracking the final damage source. Health's
existing death guard prevents repeated notifications until combat state reset.
Inactive owners do not restore charges. Removing/recalculating the modifier
unsubscribes its runtime binding. No persistent effect or new status icon is used.

Asset: `Assets/Scripts/SkillTree/Modifiers/ReactMods/EnemyKillRestoresBarrier.asset`.
Modifiers table key: `modifier.enemyKillRestoresBarrier.description`.
English: `Killing an enemy restores 1 {barrier|Barrier}`.
Russian/German translations remain translator TODOs; no entries were overwritten
or added to those locale tables. Node assignment, icon mapping and optional glossary
configuration remain manual Editor steps. Source inspected; gameplay not playtested.
Verification: Visual Studio Roslyn `csc.exe @Temp/EnemyKillModifierCompile.rsp`
compiled gameplay sources against installed Unity/project DLL references with zero
errors. Existing field-assignment warnings were emitted; no warning pointed to the
new modifier. Script GUID/asset reference and shared/English localization ID pairing
were checked. No tests, player build or runtime playtest were performed.

## Enemy kills restore Health (2026-11-08)

`StatType.HealthRestoredOnKill = 104` is an ordinary percent stat, following the
stat-before-event pattern of the Attack Progress triggers. Its default is zero;
no innate value is added. The final scalar uses normal Added sum times
`(1 + Increased sum)` times the product of More factors. Multiple Added 0.05
sources therefore contribute to one 0.10 fraction before further scaling.

`Unit.NotifyEnemyKilled` reads the final stat and heals an active living owner
once through `ReceiveHeal(MaxHealth * max(0, finalStat))`, before invoking
`OnEnemyKilled`. The shared enemy-death notification includes DoT kills and credits
the injected player target as described above. Ordinary HealingReceived scaling
and health clamping apply. There is no artificial cap on the stat's fraction.
The normal HP notification reports the aggregate heal; there are no separate
per-copy runtime bindings or modifier-proc icon requests for this stat.

The supplied definition is
`Assets/Scripts/SkillTree/Modifiers/BaseModifiers/AddedHealthRestoredOnKill_0.05.asset`,
with Added, HealthRestoredOnKill, Value = 0.05 and PreAttribute priority. The former
reactive definition was converted and moved with GUID
`1b477a01cd4dbc5478ba7f2e34c68ae5` preserved, retaining existing references.
Node power scales each numeric contribution through the normal BaseModifier path.
The dedicated `EnemyKillRestoresHealth` class and its obsolete shared/English
`modifier.enemyKillRestoresHealth.description` entry were removed.

Added shared/English localization:

| Table | Key | English text |
| --- | --- | --- |
| Descriptions | enum.StatType.HealthRestoredOnKill | Health Restored on Kill |
| Modifiers | modifier.container.added.HealthRestoredOnKill | On Kill: restore [[0]] of Maximum Health. |
| Modifiers | modifier.container.increased.HealthRestoredOnKill | [[0]]% increased Health Restored on Kill |
| Modifiers | modifier.container.decreased.HealthRestoredOnKill | [[0]]% decreased Health Restored on Kill |
| Modifiers | modifier.container.more.HealthRestoredOnKill | [[0]]% more Health Restored on Kill |
| Modifiers | modifier.container.less.HealthRestoredOnKill | [[0]]% less Health Restored on Kill |
| Modifiers | modifier.container.none.HealthRestoredOnKill | You restore no Health on Kill. |

Added descriptions receive the signed percent suffix from the existing numeric
formatter, so 0.05 displays as `+5%` without an extra `%` in the template.
`StatTypeTooltipFormatter` leaves this stat name plain text; no unregistered
glossary link or new TooltipDescriptionData is introduced. No effect name or
status icon is needed. ru/de translation of the seven new keys is TODO; existing
translations are preserved and no empty entries are added.

Manual Unity Editor Steps: assign the supplied BaseModifier to the intended node
or gem, retain Added / HealthRestoredOnKill / 0.05 for the requested base value,
and choose a node icon. Add an ordinary `statTexts` row manually if this stat
should be visible in a stats panel. There is no Proc Icon field on BaseModifier.
Gameplay assignment, stats-panel configuration and icon mapping are not part of
this implementation.

Icon Generation Prompt, following the inspected `ParryRestoresHealthIcon.png` and
`EnemyKillResoresBarrierIcon.png` references: Create a square painterly fantasy RPG
skill icon of a crumbling dark enemy skull releasing a bright ruby healing spark
into a glowing red heart in the foreground. Make the heart the clear focal subject,
with a compact broken skull behind it and one curved stream connecting them.
Bold centered silhouette, chunky angular brushwork, crimson and ruby light,
charcoal shadows, strong directional lighting, dark brown-black textured
background. Keep the shapes readable at small skill-tree icon sizes. No text,
letters, numbers, logos or watermarks.

Verification, 2026-11-08: source, localization key/ID pairing and the plain-text
glossary boundary were reviewed. `unity recompile --project-path
C:/UnityProjects/SkillTree --format json` completed after removal of the replaced
reactive class with `compilationFailed: false`, zero errors and zero compiler
warnings. The CLI separately warned about the project's old Pipeline command
names. An Editor `run_script` migrated and read back the BaseModifier definition:
Added, stat ID 104, value 0.05, PreAttribute priority, the existing BaseModifier
script GUID and the preserved definition GUID. Its description resolved to
`On Kill: restore +5% of Maximum Health.` No tests, gameplay or visual playtest
were run.

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Combat and effects](CombatAndEffects.md)

Status: **source-reviewed, 2026-09-27**. This page covers calculation and ownership
contracts, not an exhaustive catalog of every special modifier. No Unity playtest
was performed for this documentation pass.

## From a build to a stat

[Tree nodes](SkillTree.md) and [gems](Gems.md) contribute collected modifiers to
`PlayerUnit`. `Unit` combines them with innate and external modifiers, rebuilds its
stat buckets, evaluates calculation phases and caches the resulting values.
Combat reads those values and makes a separate snapshot for each attack.

| Type | Responsibility |
| --- | --- |
| `StatType` | Serialized identity of a stat; inspect the enum before interpreting asset numbers |
| `ModifierContainer` | One stat, modifier type and raw value; declared in `Modifier.cs` |
| `Modifier` / `BaseModifier` | Behavior asset / ordinary numeric modifier |
| `CollectedModifier` | A modifier paired with its source's power context |
| `BaseUnitModifiers` | Mutable modifier buckets and cached stat values |
| `StatCalculator` | Calculation phases, aggregate-stat expansion and final arithmetic |
| `Attributes` | Authored and runtime rules translating attributes into other modifiers |
| `IModifierRuntimeBinding` | Per-owner subscriptions and other reactive runtime setup |

## Numeric combination

For a scalar stat, `StatCalculator.GetStat` calculates:

```text
value = sum(Added) × (1 + sum(Increased)) × product(1 + each More)
```

The `Added` bucket includes the base contributions supplied by innate configuration.
For example, `Added = 100`, two `Increased` contributions of `0.20` and `0.30`,
and two `More` contributions of `0.10` and `0.20` produce `198`.
These numbers illustrate arithmetic, not approved balance values.

`ChangeModifierValue` accumulates contributions; `SetModifierValue` replaces the
selected bucket. Confusing these operations can erase another modifier's work.
Changing a bucket is also distinct from updating its cached value.

This formula is not a universal clamp or unit conversion. Individual mechanics
apply their own bounds. `WispStats.Normalize` floors the final nonnegative total
for Steel/Ash/Frost/Storm wisp counts, allowing fractional contributions to combine
before rounding. Type masks require their own interpretation and must not be
treated as scalar percentages.

## Full recalculation order

`Unit.RecalculateMods` first unbinds old runtimes, resets the stat/attribute state,
and applies its base and unit-specific innate configurations. It collects runtime
innate modifiers, player-tree modifiers when applicable, and outer modifiers.
`StatCalculator.RecalculateStats` then executes:

1. Applicable low-life-threshold modifiers.
2. `PreAttribute`, then `PreAttribute2` modifiers.
3. Expand `AllAttributes`, run `AttributeFinalization`, then apply attribute scaling rules.
4. `Secondary`, then `Special` modifiers.
5. Expand damage groups, apply the Added damage shift between Light and Darkness,
   then expand mitigation, defence and ailment groups.
6. Cache final values.

Finally the unit binds the collected runtime bindings and emits
`OnStatsRecalculated`. Phase order is explicit in the calculator: the numeric order
of `ModifierPriority` enum members is not the execution order.

AttributeFinalization (appended ID 8) is the redistribution boundary. The modifier
reads rounded final individual totals including AllAttributes, replaces their
scalar buckets with the distributed results and consumes the already-applied
multipliers. No serialized priority migration is needed for the existing definition.

StatType IDs 10 and 84 and EnemyIntelFeatureType ID 9 are retired after Poison
removal; do not reuse them. Other explicit IDs are preserved.

`RequestModRecalculation` normally defers work to the combat `Mods` phase. When the
unit is unregistered, has no tick system or combat is paused, it recalculates
immediately. Do not assume that every change event completes recalculation in its
own callback, or that recalculation always waits until another frame.

As of 2026-10-03, PlayerUnit listens to MainSkillTree.OnActiveModifiersChanged instead
of the broader persistence event. Normal tree operations consolidate that notification
at the end of the synchronous operation, including nested zone/power changes. Queue-only
edits do not request a stat rebuild. Paused combat still recalculates synchronously at
that boundary; registered running combat still consumes requests in Mods. Arithmetic,
phase order, runtime binding rebuilds and attack snapshots are unchanged. The
Battle.RecalculateUnitModifiers profiler scope measures the full rebuild including
its stat observers. See the [tree implementation](SkillTree.md#allocation-optimization-implementation-2026-10-03).

## Aggregate stats

Selected expansion rules in the current calculator:

| Group | Expanded into |
| --- | --- |
| `AllAttributes` | Strength, Dexterity, Intelligence |
| `Damage` | Corresponding stat for each damage type |
| `ElementalDamage` | Fire, Cold, Lightning damage |
| `MysticDamage` | Light and Darkness damage |
| `Defence` | Armor, Evasion, BarrierCapacity, BlockPower |
| `AilmentChance` / `AilmentPower` | Ignite, Chill, Overcharge and Bleed chance/power |
| `AilmentGuard` | IgniteMitigation, ChillDurationReduction, OverchargeAvoidanceChance, BleedMitigation |

The calculator clears these aggregate buckets after merging them. They are inputs
to concrete stats, not independent damage/defence resources. Adding a new enum
member alone does not wire it into these groups, display rules or combat.

As of 2026-11-10, Defence contributes to flat BlockPower instead of BlockChance.
The same Added, Increased and More contributions are merged into all four
concrete stats. Existing Defence definitions retain their authored values.
The existing `Descriptions` entry `description.defence2` now reads
`It feeds {armor|Armor}, {evasion|Evasion}, {barrierCapacity|Barrier Capacity}, and {blockPower|Block Power}.`
The `blockPower` term already resolves to `Descriptions/BlockPower.asset`;
no tooltip asset or database change is required. The missing `ru`/`de` entries
remain translator TODOs; no translations or empty entries were added.
Verification: `unity recompile --project-path C:/UnityProjects/SkillTree --timeout 60 --format json`
completed without compiler errors or warnings. The CLI separately warned about
old Pipeline command names. No tests or gameplay playtest were run.

For the formulas consuming these stats, read [defences and resources](DefencesAndResources.md)
and [ailments and debuffs](AilmentsAndDebuffs.md). In particular, ailment chance
stats and flat debuff chances have different meanings; modifier arithmetic alone
does not define the application probability.

## Power and reactive behavior

`CollectedModifier` carries `ModifierPowerContext` into application, runtime
binding and description code. Ordinary nodes scale by power; infinite nodes scale
by invested points. See [tree power](SkillTree.md) for the rules and exclusions.
When implementing a modifier, keep its gameplay value and description consistent.

[Tree-wide Power modifiers](SkillTree.md#tree-wide-power-modifiers) run before
modifier collection. They contribute to eligible nodes' Runtime Power, with
configured values independent of their source's Power.

As of 2026-11-01, `ModifierPowerContext.Scale(ModifierContainer)` returns
Steel/Ash/Frost/Storm Wisp containers unchanged, as it already does for type masks.
Permanent and runtime Power therefore do not change Wisp quantities or highlight
their descriptions as powered values. Added/Increased/More arithmetic and final
nonnegative flooring still apply. Bonuses to other stats per Wisp remain subject
to their own normal scaling. The [shared tree and battle visual](SkillTree.md#node-wisp-previews-2026-11-01)
displays these counts without a second Power multiplier.

Reactive modifiers return a binding with symmetric `Bind` and `Unbind` operations.
`Unit` unbinds old subscriptions before rebuilding and on destruction. Store
owner-specific callback state in the runtime binding rather than shared asset
fields. Otherwise shared definitions can leak state between owners or copies.

`RepeatAppliedOverchargeChance` demonstrates a powered chance captured per binding,
source-event filtering and a repeated effect without recursive application events.
Read the [effect event contract](../Reference/EffectApplicationEvents.md) for the exact API.
Runtime binding creation is separate from phase application; implement the
conditions needed by the binding itself rather than assuming the phase loop filters it.

## Conditional and Wisp content clarification (2026-10-07)

Updated 2026-11-07: `HasBarrierModifier.IsApplicable` requires at least one charged
barrier (`Barrier.BarrierCount > 0`). The earlier
[Big-node design inspection](../../Design/BigNodes50.md) found a capacity check;
that predicate was a bug and is superseded by the owner's current-charge rule.
The per-owner runtime binding follows `FullLifeModifier` and
`ModifierContainerPerActiveBarrier`: it listens to `OnBarrierCountChanged` and
requests stat recalculation only when eligibility changes between zero and
positive charges. Unit owns subscription cleanup. Registered combat uses the
existing deferred Mods phase; outside running combat recalculation is immediate.
`Barrier.HasBarrier` still means maximum charges greater than zero and remains
the capacity check used by the regeneration display.

The `Modifiers` Shared Data and English table now register the previously
fallback-only keys `modifier.hasBarrier.withModifier` and
`modifier.hasBarrier.noModifier`. Their English texts are
`While you have at least one charged {barrier|Barrier}, [[0]]` and
`While you have at least one charged {barrier|Barrier}, applies modifier`.
The C# fallback uses the same text. Russian and German translations remain TODO;
no existing translations or modifier definition assets were changed. Existing
modifier script GUID `8ef0ee9de60896c4db121f38e3db0d0a` is retained; no node or UI
wiring is required. Verification: `dotnet build Assembly-CSharp.csproj
--no-restore -v:q /clp:ErrorsOnly` succeeded with zero errors and 28 warnings.
No tests or gameplay playtest were run.

`FullLifeModifier` delegates to `Unit.IsOnFullLife`, which checks a current-health
fraction strictly greater than `0.999`. Its reversed condition means not Full Life,
not Low Life. New design copy uses the existing Full Life terminology.

The 2026-10-07 Big-node inspection also found `IgnitePowerPerAshWisp`,
`ChillPowerPerFrostWisp` and `OverchargePowerPerStormWisp` configured as Increased
power modifiers. At that time Increased power conflicted with the historical
spreadsheet permissions, and the historical proposals used Added power instead.
The [2026-11-05 owner override](../SkillTree/SkillTreeFillingGuide.md#ailment-chance-and-power-owner-override-2026-11-05)
supersedes that restriction: current ailment Chance/Power content uses Increased
or More, with Added reserved for the unit baseline. The older proposals are not
current authoring instructions. `ModifierContainerPerWisp` scales a configured
non-Wisp container by a normalized counter and has no inherent reward cap.

These statements distinguish inspected source and live serialized configuration
from gameplay verification. No playtest, test runner or build was performed.

## Attack-local modification

An attack modifier must change `DamageInfo.BaseUnitModifiers`, the attack snapshot,
rather than `DamageInfo.Owner.BaseUnitModifiers`. The attack processor includes an
Editor diagnostic hash check for unintended mutation of the attacker's persistent
buckets. Both hash computation and assertion calls are Editor-only; legitimate
synchronous stat rebuilds are excluded through a unit revision. Reused phase
buffers and the tree collection cache preserve independent snapshots and observe
changes between phases. See the [fix record](../Reference/StatTypeFixes20261017.md)
and [combat order](CombatAndEffects.md) before choosing a phase.

`LightRecalculateAttackStats` expands damage and ailment groups and refreshes damage
and its explicit list of attack stats. It does not rerun the full attribute/defence
pipeline. A new conditional modifier must target a stat actually consumed and
recalculated in that phase; merely adding a bucket value is insufficient.

### Defensive modifier container against incoming Crits (2026-11-10)

`ModifierContainerAgainstCriticalHits` applies its powered inline
`ModifierContainer` only when the defender receives an attack whose
`DamageInfo.IsCritical` is true. It runs in `IncomingPreMitigation`, after the
critical roll and damage calculation but before mitigation. Each copy contributes
once per critical attack, regardless of its critical layer count; copies combine
through ordinary Added/Increased/More arithmetic.

The implementation follows `CriticalHitModifierContainer` for the critical
condition and Power scaling, and `HallowedDamageTakenModifier` for the defender
phase. `AttackContext` lazily copies the defender's `BaseUnitModifiers` when the
first defensive contribution is added. Contributions accumulate in that snapshot,
then its stat values are recalculated before defence consumers read it. The
defender's persistent buckets and the attacker's snapshot remain unchanged.

Supported container stats are Armor; Elemental/Fire/Cold/Lightning Resistance and
their maximums; MysticNegation and ArmorAsMysticNegation; general, elemental,
mystic and typed DamageMitigation; ElementalDamageTakenAsPhysicalChance;
BlockChance, BlockPower, ParryChance and ParryPower. General mitigation groups
are expanded before the snapshot is cached. Armor also reaches the existing
ArmorAsMysticNegation calculation. Unsupported stats contribute nothing and show
the configuration fallback: this includes Evasion, Defence, barrier stats,
ailment guards, health and attack stats. Evasion is resolved before the critical
roll, and barrier/ailment consumers do not use this defensive snapshot.

There is no runtime binding, separate effect, duration, status icon,
`EffectVisualType`, new event or enum value. Noncritical attacks do not create a
snapshot through this modifier, and DoT does not enter this attack phase.

Source: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerAgainstCriticalHits.cs`.
Definition: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerAgainstCriticalHits.asset`.
The definition starts with Added Armor `0` and `IncomingPreMitigation` priority,
so it needs an authored value before granting a numeric bonus.

English entries in the `Modifiers` table, stored in
`Assets/Localization/Modifiers Shared Data.asset` and
`Assets/Localization/Modifiers_en.asset`:

| Key | English text |
| --- | --- |
| `modifier.modifierContainerAgainstCriticalHits.description` | Against incoming {crit\|Crits}, gain [[0]] |
| `modifier.modifierContainerAgainstCriticalHits.unconfigured` | Requires a supported defensive stat modifier |

`[[0]]` is the powered container description. Both keys remain translator TODOs
for Russian and German; no empty entries are added and existing translations are
preserved. English fallbacks avoid class-name or missing-key text. The existing
`crit` glossary term is reused; no `TooltipDescriptionData` or tooltip database
entry is created.

Manual Unity Editor Steps: configure the definition's supported stat, modifier
type and value, assign it to the intended node's Modifiers list, and map an icon
through the existing node icon configuration. Node, scene, prefab and tooltip
wiring remain manual.

Verification, 2026-11-10: `unity recompile --project-path C:/UnityProjects/SkillTree
--timeout 60 --format json` reported `up_to_date`, no compiler errors or warnings.
The CLI emitted a separate advisory about the installed Pipeline's old command
names; the package was not upgraded. Live `eval_file` loaded the new compiled
type, created its definition and read back Added Armor `0`,
`IncomingPreMitigation`, script GUID `a5b3b55e8516e4a4bae0532185a835cc` and the
English linked description. An initial helper-script syntax failure was corrected
before asset creation. No tests, player build or gameplay playtest were run.

Icon Generation Prompt: A heavy steel breastplate intercepting a jagged crimson
blade at the instant of a critical strike, reinforced plates flaring with a
blue-white protective glow around the impact. Center one bold silhouette in a
square composition, with silver facets, warm edge highlights and a dark brown
textured background. Match the existing ArmorIcon's angular painterly fantasy
style and strong contrast. Keep details readable at small skill-tree sizes.
No text, letters, numbers, logos or watermarks.

### Attack modifier container against enemy rarity (2026-11-09)

`ModifierContainerAgainstEnemyRarity` grants its authored inline `ModifierContainer`
to attacks against an `EnemyUnit` whose `SpawnData.Rarity` exactly matches the
configured `EnemyRarity`. Higher rarities do not also qualify. Missing enemy spawn
data, a non-enemy target, a missing container or an Empty stat contributes nothing.
The implementation follows `ModifierContainerIfTargetFullLife` and the pinned-target
and Accuracy handling in `ModifierContainerPerTargetAbsorptionStack`.

The modifier always participates in `OnAttack`. Accuracy containers run before
evasion; other stats run in the ordinary post-evasion pass. Each contribution is
applied once to `DamageInfo.BaseUnitModifiers` using the source Power context.
The `AttackContext` overload checks its pinned `Defender`; standalone `DamageInfo`
calls resolve that payload's target provider. Multiple copies use normal
Added/Increased/More arithmetic. Only stats recalculated and consumed by the attack
snapshot are useful; AttackSpeed, Armor, regeneration and attributes do not become
persistent bonuses. No runtime binding, event, effect, `EffectVisualType`, status
icon or effect-display-name key is added.

Source: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerAgainstEnemyRarity.cs`.
Definition: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerAgainstEnemyRarity.asset`.
The definition starts with Normal rarity and Added Damage `0`, so it grants no
numeric bonus until configured.

English entries added to the `Modifiers` table through
`Assets/Localization/Modifiers Shared Data.asset` and
`Assets/Localization/Modifiers_en.asset`:

| Key | English text |
| --- | --- |
| `modifier.modifierContainerAgainstEnemyRarity.description` | Attacks against [[0]] enemies have [[1]] |
| `modifier.modifierContainerAgainstEnemyRarity.unconfigured` | Requires a stat modifier |

`[[0]]` uses `GameLocalization.LocalizeEnum`, whose Content lookup resolves to
the `Descriptions` table. These English entries were added to
`Assets/Localization/Descriptions Shared Data.asset` and
`Assets/Localization/Descriptions_en.asset`:

| Key | English text |
| --- | --- |
| `enum.EnemyRarity.Normal` | Normal |
| `enum.EnemyRarity.Magic` | Magic |
| `enum.EnemyRarity.Rare` | Rare |
| `enum.EnemyRarity.Elite` | Elite |
| `enum.EnemyRarity.Boss` | Boss |

`[[1]]` is the powered container description. Russian and German translations
of all seven new keys remain translator TODOs;
no empty entries are added and existing translations are preserved. English
fallbacks avoid exposing class names if text or container configuration is missing.
No new glossary term, `TooltipDescriptionData` or tooltip database change is needed.

Manual Unity Editor Steps: select the definition, set Enemy Rarity and configure
the Modifier Container's stat, modifier type and value. Assign it to the intended
node's Modifiers list and map an icon through the existing node icon configuration.
Node, scene, prefab and icon wiring remain manual.

Icon Generation Prompt, based on the inspected `Assets/Sprites/Icons/DamageIcon.png`:

> Fantasy RPG skill icon, a glowing magenta crystal sword striking a dark armored
> enemy silhouette inside a gold diamond crest. Strong central silhouette,
> angular painterly facets, sharp violet energy shards, bright pink edge lighting
> and restrained golden accents against a dark purple textured background.
> Square composition with bold shapes readable at small skill-tree icon sizes.
> No text, letters, numbers, logos or watermarks.

Verification, 2026-11-09: `unity command recompile --project-path
C:/UnityProjects/SkillTree --caller plugin --skill unity-cli --format json`
completed; `recompile_status` reported `completed`, `failed: false`, no errors
and `compilationFailed: false`. Editor readiness was checked after domain reload.
Unity `run_script` created the definition through AssetDatabase and read it back
as Normal, Added Damage `0`, with OnAttack priority. The script GUID
`a14f17848dd2eb04c88e2ab142b01a29` resolves to the correct runtime class; the
definition GUID is `44f3273342c7e424aa851e1336fa590a`. The same readback confirmed
both modifier texts, matching Shared Data IDs, and all five English rarity names.
Scoped diff/source checks passed. No tests, player build or playtest were run.

### Accuracy against a target with an effect (2026-11-07)

`TargetHasEffectModifier` opts into `Modifier.RunsBeforeEvasion` only when its
container targets Accuracy. `AttackProcessor` applies these existing `OnAttack`
modifiers before the hit check, using the normal collected source Power and
`IsApplicable` checks. It recalculates only the snapshot's Accuracy and passes
that value to `Evasion`; the persistent attacker stats are unchanged. These
modifiers are skipped in the later `OnAttack` pass, so they contribute once.
Other container stats keep their existing timing, and no serialized priority
values or modifier definitions are migrated. Other declared priorities are
unaffected by the opt-in flag.

The attack-context overload checks the pinned `AttackContext.Defender`, preserving
the actual attack target if a target provider changes during callbacks. The
standalone `DamageInfo` overload retains its existing target-provider lookup.
An effect must already be present at the hit check: Bleed first applied by that
attack cannot improve its own hit chance. Multiple copies use ordinary
Added/Increased/More arithmetic and source Power scaling.

Author this with `OnAttack`, target effect `Bleed`, and a container whose stat is
`Accuracy` and type is `Increased`. No new localization keys, runtime binding,
effect, status icon or glossary term are required. The existing `Modifiers`
description key `modifier.modifierContainerIfTargetHasEffect.description`
remains `[[0]] if target has [[1]]`.

Modifier definition settings and node wiring remain manual Editor configuration.
Verification: Unity CLI `unity command recompile` with explicit project targeting
completed; `recompile_status` reported `failed: false` and
`compilationFailed: false`. The current Console had 0 errors and 21 warnings;
warnings were not triaged in this change. A request during domain reload returned
HTTP 400; readiness and the completed result were checked without repeating the
compile mutation. `git diff --check` and the affected relative links passed.
No tests, player build or playtest were run.

### Target effect condition

`TargetHasEffectModifier` checks the selected `EffectVisualType` on the attack
target. Enable **Invert Condition** to apply the container when the effect is
absent. Existing definitions default to requiring the effect. Select a concrete
effect type in the Inspector. Both modes use the attack phase and Power scaling
described above.

The `BigNode[1784]` node in `MainScene` uses
`Assets/Scripts/SkillTree/Modifiers/TargetHasEffectModifier/TargetHasNoBleedIncreasedBleedChance_0.5.asset`.
It applies Increased `BleedChance = 0.5` on `OnAttack` against targets without
Bleed. The attack checks the condition before its own ailment application.
The migration preserved the asset GUID and local file ID. Unity resolved the
node's existing reference to the replacement without saving the open scene.

The `Modifiers` key `modifier.modifierContainerIfTargetHasNoEffect.description`
replaces `modifier.bleedChanceIfTargetHasNoBleed.description`. English uses
`[[0]] against targets without [[1]]` with the container description and the
effect's existing linked name. Russian and German translations are pending.

Unity CLI `recompile_status` reported a completed compilation with no errors
after removal of the old script. Verification covered compilation and the node's
asset reference.

## Authoring and verification

For skill-tree content, the [filling guide](../SkillTree/SkillTreeFillingGuide.md)
remains authoritative for allowed pairs, small-node values and large-node budgets.
Runtime support does not itself authorize a stat for new content. In particular,
the presence of Freeze code does not change the guide's restriction on using it
as a tree-content stat.

When changing this system, check arithmetic with multiple contributions, powered
descriptions, repeated recalculation without duplicate subscriptions, removal of
temporary modifiers, and isolation between attacks and between units. Full Unity
compilation and the affected play scenario are separate from stub-based tests.

## Source entry points

Repository-relative paths, outside this vault:

- `Assets/Scripts/StatCalculator.cs`
- `Assets/Scripts/StatType.cs`
- `Assets/Scripts/ModifierPriority.cs`
- `Assets/Scripts/WispStats.cs`
- `Assets/Scripts/Battle/BaseUnitModifiers.cs`
- `Assets/Scripts/Battle/Attributes.cs`
- `Assets/Scripts/Battle/Unit.cs`
- `Assets/Scripts/SkillTree/Modifiers/Modifier.cs`
- `Assets/Scripts/SkillTree/Modifiers/BaseModifiers/BaseModifier.cs`
- `Assets/Scripts/SkillTree/Modifiers/ModifierRuntimeBinding.cs`
- `Assets/Scripts/SkillTree/Modifiers/ReactMods/RepeatAppliedOverchargeChance.cs`

## Barrier sacrifice attacks

Source change, 2026-10-03: BarrierSacrificeAttackModifier uses a per-binding
completion counter (default interval 3), a maximum barrier spend (default 3), and a
powered attack-only ModifierContainer (default More ElementalDamage 0.25).
The normal attacker emits Unit.OnAttackPrepared after snapshot creation and
before evasion. The modifier consumes min(maxBarriersConsumed, available charges)
through Barrier.TryConsume and modifies only that snapshot. It adds one container
whose powered value is multiplied by the number spent, rather than separate More
factors. Three charges at 0.25 grant one 0.75 More ElementalDamage contribution
(1.75 multiplier), not three 1.25 factors. Misses spend the charges and discard the bonus;
completed attacks, including extra attacks and misses, advance the counter.
Zero charges skip the reward without postponing the cycle; any positive count up to the limit is spent. Combat reset
and runtime rebinding restart the counter. Copies have independent counters and
pay separately in subscription order. Direct processor calls do not emit the
normal attacker preparation/completion events. No separate status effect is used.

Consumption emits OnBarrierCountChanged and OnBarriersLost(spent), enabling
Barrier Surge stacks, and preserves regeneration progress. There is no distinct enemy-destruction event
in the inspected Barrier API; reactions requiring damage receipt or enemy source
are not synthesized. The default modifier asset is supplied beside its script at
`Assets/Scripts/SkillTree/Modifiers/ReactMods/BarrierSacrificeAttackModifier.asset`.
Node assignment, icons and tooltips remain manual Unity Editor work.
Only attack-recalculated stats are supported by
the configurable container; its default elemental damage is supported.

The former serialized barrierCost field migrates to maxBarriersConsumed with
FormerlySerializedAs; other assets retain their previous numeric limit. The supplied
modifier asset is explicitly configured for a limit of 3. Modifiers localization
keys modifier.barrierSacrificeAttack.description and .unconfigured now have shared
ID records matching their existing English entries. ru/de translations remain TODO.

Verification of the revised sacrifice rule (2026-10-03): MSBuild.exe
Assembly-CSharp.csproj /t:Build /p:Configuration=Debug completed with exit code 0.
The generated source path for the previously renamed Barrier Surge producer was
temporarily adjusted and restored. Existing dependency/API/analyzer warnings
remain; no tests or Unity playtest were run.

## Offensive and defensive stance (2026-10-03)

OffensiveDefensiveStanceModifier uses the cyclic indicator pattern, with passive
Special-phase stat contributions and a persistent OffensiveDefensiveStanceEffect.
The supplied asset is Assets/Scripts/SkillTree/Modifiers/SpecialMods/OffensiveDefensiveStance.asset.
It defaults to 3 completed attacks, 3 received attacks, 0.15 Increased Damage and
0.20 Increased Armor/Evasion. Thresholds are configurable and clamped to at least
one; node power scales bonuses only. Offence and Defence bonuses are exclusive.

OnAttackCompleted advances Offence, including misses and extra attacks. OnGettingHit
advances Defence, including blocked, zero-HP-loss and absorbed attacks; evasion and
DoT do not advance it. This follows inspected Attacker, AttackProcessor and Unit
receipt code. Transition requests are deferred until after the current attack;
stat rebuilding follows the normal Mods scheduling contract. Effect counters persist
through stat/runtime rebinding. ResetCombatState clears the old effect and the reset
binding restores Offence with zero progress and requests a stat rebuild. Removing
the source removes its stat contribution at recalculation; its indicator unsubscribes
when the Effects phase removes it. Different assets have independent cycles; repeated
copies of the same asset share one counter and their powered bonuses add.

EffectVisualType.OffensiveStance (24) and DefensiveStance (25) use one changing
status icon per source asset. Text shows completed count/threshold, and the existing
border stays fully filled in both stances, independently of the counter. Until manual icon mapping, EffectIconsConfig
uses its default icon. Tooltip strings have explicit English fallbacks. No node,
scene, prefab, icon mapping or tooltip database configuration was changed.

### Localization added

Modifiers table, modifier.offensiveDefensiveStance.description:
> Start combat in Offence: [[0]]% increased Damage. After [[1]] completed attacks, including misses, switch to Defence: [[2]]% increased Armor and Evasion instead. After [[3]] incoming attacks that are not evaded, return to Offence. Blocked and fully absorbed attacks count.

Descriptions table (GameLocalization.ContentTable):
- effect.offensiveStance.name: Offence
- effect.defensiveStance.name: Defence
- effect.offensiveStance.description: [[0]]% increased Damage. Completed attacks: [[1]]/[[2]], including misses. At [[2]], switch to Defence.
- effect.defensiveStance.description: [[0]]% increased Armor and Evasion. Incoming attacks: [[1]]/[[2]]. Evades do not count; blocked and fully absorbed attacks count. At [[2]], return to Offence.

English entries and shared key/ID records were added. All five keys are translator
TODOs for ru/de; no translations or empty entries were added. These plain-text
status descriptions do not require tooltip term records; linked node glossary
entries, if desired, remain manual.
Verification: MSBuild.exe Assembly-CSharp.csproj /t:Build /p:Configuration=Debug
was attempted with temporary new-source includes and a correction for a stale
Barrier Surge source path; the generated project was restored afterward. Compilation
did not reach C#: generated ProjectReference metadata failed with MSB3107 for
Assembly-CSharp-firstpass and Zenject projects. Compilation and gameplay remain
unverified. No tests or player build were run. Script GUID/asset settings and
localization key/ID pairing were checked directly.

## Deferred attack damage (2026-10-03)

DeferredAttackDamageModifier uses the DamageTakenAsPain delegate-binding pattern
and a separate DamageDebtEffect through the new pre-HP damage stage. See the
[combat contract](CombatAndEffects.md#deferred-attack-hp-damage-2026-10-03)
for timing, power, multiple copies, payments and cleanup. Default settings:
`deferredFraction = 0.3`, `debtDuration = 5` seconds. Duration is configurable.

### Localization added

Modifiers table, `modifier.deferredAttackDamage.description`:
> [[0]]% of attack damage that would remove Health after defences becomes a debt, paid evenly over [[1]] seconds. Each hit has its own deadline. Damage over Time and mystic absorption are not deferred. Debt payments bypass defences and cannot create new debt.

Descriptions table (GameLocalization.ContentTable), `effect.damageDebt.name`:
> Damage Debt

Descriptions table, `effect.damageDebt.description`:
> Deferred attack damage is paid evenly as Health loss. Each debt has its own deadline; new hits do not extend it. Payments bypass defences and cannot create new debt. The icon shows total remaining damage.

English entries and corresponding shared key/ID records were added. All three
keys remain translator TODOs for ru/de. No translations or empty entries were
added. English fallbacks keep the modifier and effect readable without glossary
configuration. Effect descriptions contain no linked terms requiring database entries.

### Manual Unity Editor Steps

1. Use the supplied `Assets/Scripts/SkillTree/Modifiers/ReactMods/DeferredAttackDamage.asset`;
   its own definition is already created, configured and linked to the script GUID.
   Adjust Deferred Fraction or Debt Duration on this asset if desired.
2. Assign that asset to the intended ordinary node's modifier list. No node or
   other gameplay configuration was changed, and the mechanic is not yet wired into a build.
3. Assign a sprite for EffectVisualType.DamageDebt (26) in
   `Assets/Scripts/Visual/EffectIconsConfig.asset`, and assign the intended node icon
   through its existing visual configuration. Until mapping, the status uses the
   configured default icon, or no sprite when that default is absent; its number
   and English tooltip use the existing view.
4. Optional glossary entry: register `damageDebt` in the active tooltip database
   only if a linked glossary is desired; the plain effect tooltip already works.
   Translate the three exact keys above through the normal translation workflow.

### Icon Generation Prompt

Proposed style; no visual icon reference was inspected:

Create a square dark-fantasy RPG skill icon: a single cracked crimson heart held
inside an antique iron hourglass, with glowing red droplets falling steadily from
its upper chamber into the lower chamber. The heart and hourglass form one bold,
centered silhouette, showing injury paid gradually over time. Deep burgundy and
charcoal palette, restrained warm amber highlights on the iron frame, dramatic
rim lighting, subtle smoky dark background, painterly detail with clear shapes
and strong contrast readable at small skill-tree and status-icon sizes. No text,
letters, numbers, logos, borders, or watermarks.

No image was generated or imported. Compilation is recorded on the linked combat
page; runtime and visual verification are pending.

## Bleed heals instead of damage (2026-10-04)

`BleedHealsInsteadOfDamage` is a passive marker modifier in
`Assets/Scripts/SkillTree/Modifiers/SpecialMods`. It follows the collected-source
lookup used by `AilmentAbsorption`; there is no runtime binding, separate effect,
new event or enum. A collected applicable copy enables conversion for its owner.
Multiple copies and node power do not multiply the conversion.

When a Bleed is created on an owner with this modifier, `CalculateTotalDamage`
uses zero Bleed Mitigation, including payload-redirection recipients. The initial
pool remains a snapshot: acquiring or removing the modifier does not recalculate
existing pools. Each tick and burst checks the recipient's currently collected
modifiers and consumes the normal remaining pool, calling `Health.TakeHeal`
instead of `ReceiveDoT` while conversion is enabled. Existing healing-received
scaling and maximum Health apply; excess healing is consumed, not saved. Removing
the modifier makes subsequent payments deal damage from the same remaining pool.
Merge retains its existing sum, multiplier and refreshed duration. Ailment
absorption still prevents application before this conversion can operate.

Bleed keeps its current status icon and remaining-pool number; no extra status
icon or effect display-name key is introduced. The plain modifier description has
an English fallback and requires no new glossary record.

Localization added to **Modifiers** and its shared key table:
`modifier.bleedHealsInsteadOfDamage.description` =
`Bleed on you restores Health instead of dealing Damage.`
The description intentionally omits mitigation details. ru/de translations are
TODOs; no translated or empty entries were added.

### Manual Unity Editor Steps

Use the supplied
`Assets/Scripts/SkillTree/Modifiers/SpecialMods/BleedHealsInsteadOfDamage.asset`.
Its script GUID is configured and it has no numeric settings. Assign it to the
intended ordinary node's modifier list and configure the node icon through the
existing visual setup. Infinite nodes do not support this special mechanic.
No nodes, icons, tooltip databases, scenes or prefabs were edited for this change.
No new tooltip record is required by the plain description. Translate the exact
key above into ru/de through the normal translation workflow.

### Icon Generation Prompt

Proposed style; no visual icon reference was inspected:

Create a square dark-fantasy RPG skill icon showing three crimson blood droplets
flowing into a wounded heart and sealing its crack with soft emerald light. A
single bold heart silhouette at the center, droplets clearly entering from above,
a subtle warm glow where the wound closes. Deep burgundy, charcoal and restrained
emerald palette, dramatic rim lighting, dark smoky background, painterly detail
with strong contrast and simple shapes readable at small skill-tree icon sizes.
No text, letters, numbers, logos, borders or watermarks.

No image was generated or imported.

Verification: Visual Studio Roslyn
`csc.exe @Temp/BleedHealingModifierCompile.rsp` compiled gameplay sources against
the installed Unity/project references with exit code 0. Existing field-assignment
warnings remain. Script GUID/asset reference and shared/English key ID were
inspected. No tests, player build, gameplay or visual playtest were run.

## Fortification from restored Barrier (updated 2026-10-13)

`BarrierRestorationGrantsFortification` retains its restoration delegate binding.
Each actual restored charge, including bonus restoration, adds the configured
`stacksPerRestoration` independent Fortification stacks (default 1, nonnegative
integer). The grant count does not scale with node power. RestoreFull/combat reset
is not a restoration trigger.
Restoration, Evade and Bleed producers share the thirty-stack cap.

Fortification grants one aggregate Added DamageMitigation contribution of 1% per stack,
owned by FortificationController and updated through deferred stat recalculation.
The ordinary per-type mitigation stage reduces incoming attack damage before
ailment generation and block. Existing DoT pools are unchanged. In `Unit.ReceiveDamage`, its helper
reads live effects and removes up to five stacks on positive attack damage,
respecting the minimum stack floor. Zero-damage/fully blocked attacks and evasion
consume nothing; positive attack damage absorbed by Barrier consumes stacks.
`ReceiveDoT` and deferred damage-debt payments do not consume stacks.

Stacks have no time limit. Removing a producer leaves earned stacks; ordinary
combat reset/effect clearing removes them. Node power does not scale stack
strength or cap. EffectVisualType.Fortification = 27 and grouped stack text remain;
there is no expiry timer and no new status-icon configuration.

Existing definition (unchanged):
`Assets/Scripts/SkillTree/Modifiers/ReactMods/BarrierRestorationGrantsFortification.asset`.
Existing glossary registration points to `Descriptions/Fortification.asset` and
uses Descriptions keys. On 2026-10-13 the tooltip asset was split into three
separate `descriptions` entries so the UI creates separate paragraph blocks:
Current English text for `effect.fortification.reduction` = `Each stack grants 1% Damage Mitigation.`,
`effect.fortification.limit` = `Maximum 30 stacks.`, and
`effect.fortification.consumption` =
`Receiving an attack removes up to 5 stacks, without going below your minimum.`
The shared/English entries were saved through Unity API; ru/de are translator
TODOs. TooltipTerms' existing fortification registration was maintained and its
lookup was verified against the same tooltip asset. The full description key
remains available for code fallback. This asset-only change required no compilation.

Historical English `Descriptions` / `effect.fortification.description` from
2026-10-13, superseded by the split entries and current code fallback:

> Each stack reduces incoming damage by 1%.
>
> Maximum 30 stacks.
>
> Taking damage removes 5 stacks after applying their damage reduction.

`effect.fortification.name` remains `Fortification`. The restoration producer's
existing definition now serializes `stacksPerRestoration: 1`. English `Modifiers` /
`modifier.barrierRestorationGrantsFortification.description` is
`Each restored {barrier|Barrier} grants [[0]] stacks of {fortification|Fortification}.`
ru/de description translation remains a translator TODO;
no existing translations were overwritten and no empty entries were added.

Icon Generation Prompt (proposed style, existing icon unchanged):
Create a square dark-fantasy RPG icon showing a steel shield built from layered
armor plates, one outer plate breaking away under an incoming impact while the
remaining shield holds firm. Centered bold silhouette, silver steel and cold
azure protective glow, dramatic rim lighting, dark smoky background, painterly
detail and strong contrast readable at small sizes. No text, letters, numbers,
logos or watermark.

Manual Unity Editor Steps: set Stacks Per Restoration on the existing definition
to the desired count. Existing node links, glossary term and icon mappings remain usable.
Verification: `unity command recompile` and `recompile_status` targeting
`C:/UnityProjects/SkillTree` completed with no compilation errors on 2026-10-13.
The English table was saved through Unity API with the revised three-paragraph
description. Scoped source/diff and existing glossary registration were inspected.
No tests, player build or runtime playtest were performed.

## Lowest elemental damage penetration (2026-10-04)

`LowestElementalDamagePenetratesResistance` follows the attack-local payload pattern
of `DexterityElementalResistanceBypass`. OnAttack enables a boolean in the attack
payload; Resistance selects the two lowest amounts among Fire, Cold and Lightning
immediately before resistance mitigation, after attack damage calculation and
IncomingPreMitigation modifiers. Armor only changes Physical damage.
The selected elements fully bypass their own positive capped resistances, preserving
negative resistance bonuses. Shared Elemental Resistance and its ordinary penetration
remain unchanged. Exactly two elements are selected, including zero-damage elements.
Ties leave the first highest element in Fire, Cold, Lightning order unselected.
Multiple copies are idempotent; node power does not scale this binary rule.
The payload resets between attacks. No runtime binding, persistent effect, status
icon, new event or enum value is required. Direct DoT does not use this attack rule.

Asset: `Assets/Scripts/SkillTree/Modifiers/SpecialMods/LowestElementalDamagePenetratesResistance.asset`.
Modifiers key: `modifier.lowestElementalDamagePenetratesResistance.description`.
English: `The two lowest-damage elements in each attack fully penetrate their Resistances.`
Shared/English entries added; Russian/German translations remain translator TODOs.
Node assignment and node icon mapping remain manual Unity Editor steps; the modifier
has no numeric settings. The description has an explicit English fallback.

Icon Generation Prompt (proposed style; no icon reference inspected):
Create a square dark-fantasy RPG skill icon: two slender luminous spears, one icy
cyan and one electric violet, piercing matching translucent shields, beneath a
large amber flame. Centered compact composition, clear silhouettes, painterly
metal and crystal textures, dramatic rim lighting, dark charcoal background,
strong contrast readable at small sizes. No text, letters, numbers, logos or watermarks.

Verification: Visual Studio Roslyn `csc.exe @Temp/LowestElementalCompile.rsp`
compiled gameplay sources against installed Unity/project DLL references with exit
code 0. Existing field-assignment warnings remain; none reference the new modifier.
Script GUID matches the asset reference; shared and English localization IDs match.
No tests, player build or runtime playtest were performed.

## Modifier container per any Wisp (2026-10-04)

`ModifierContainerPerAnyWisp` follows `ModifierContainerPerWisp` in `PreAttribute2`,
reading current buckets through `StatCalculator.GetStat` rather than cached values.
It sums the individually normalized Steel, Ash, Frost and Storm Wisp counts and
adds the referenced `BaseModifier.modifierContainer`, scaled by source power and
that total. More is a single scaled contribution, not one factor per Wisp.
The referenced asset supplies the container only; its priorities are not executed.
Missing references, empty stats and Wisp reward stats disable the modifier and
show an explicit English configuration message. No runtime binding, persistent
effect, status icon, event or enum change is needed. Ordinary stat rebuilds update
this bonus. Copies contribute independently; the referenced asset is not mutated.

Script and initially unconfigured asset:
`Assets/Scripts/SkillTree/Modifiers/SpecialMods/ModifierContainerPerAnyWisp.cs` and
`ModifierContainerPerAnyWisp.asset` in the same directory. Select a Base Modifier,
assign to nodes, and configure node icons/optional tooltips manually in Unity.

Added shared and English entries in the `Modifiers` table:
- `modifier.modifierContainerPerAnyWisp.description`: `Adds '[[0]]' for each Wisp you have, counting all Wisp types`
- `modifier.modifierContainerPerAnyWisp.unconfigured`: `Requires a Base Modifier with a non-Wisp stat`

Russian/German translations are translator TODOs; their tables were not changed.
No separate effect name is required. Icon style is proposed, without inspected art
references: four differently colored Wisps converging into one luminous core.
Source inspected; no tests, player build or gameplay playtest performed.

Verification: Visual Studio Roslyn `csc.exe @Temp/AnyWispCompile.rsp` completed
with exit code 0 against installed Unity/project references. Existing field-assignment
warnings remain; no compiler error. Unity runtime behavior remains unverified.

## Block restores Barrier proc notification (2026-10-07)

`BlockRestoresBarrier` retains its per-owner OnBlock delegate binding. After
`Barrier.Restore(1)` returns a positive restored count, it calls
`Unit.NotifyModifierProc(procIcon)`. Full or zero-capacity barriers do not notify.
Power scaling, restoration reactions and subscription cleanup remain unchanged.
Multiple copies can each notify if their own restoration succeeds.

`Unit.OnModifierProc(Sprite)` forwards the request to UnitVisual's existing
[floating icon notification](HudAndTooltips.md#floating-proc-icons-2026-10-07).
UnitVisual subscribes in Awake, unsubscribes on destruction, and queues requests
while disabled, resuming display when enabled. A missing sprite suppresses the visual without affecting restoration.
No separate effect or status icon is created.

The asset `Assets/Scripts/SkillTree/Modifiers/ReactMods/BlockRestoresBarrier.asset`
now assigns `Assets/Sprites/Icons/BlockrestoresBarrier.png` to Proc Icon. Change
this field on the modifier asset to customize the flying sprite; no node wiring
or tooltip changes are required for existing users of this modifier.
The existing Modifiers key `modifier.blockRestoresBarrier.description` retains
its English text: `After {block|Block}: restore 1 {barrier|Barrier}`.
No localization entries or translations were added or changed.
Source and sprite GUID/fileID inspected; Unity runtime appearance is unverified.

Verification: dotnet build Assembly-CSharp.csproj --no-restore -v:q /clp:ErrorsOnly
passed with zero errors and 13 dependency warnings. No tests or Unity playtest run.

## Additional queued modifier proc icons (2026-10-07)

Six reactive modifiers now follow BlockRestoresBarrier's serialized procIcon and
per-owner delegate-binding pattern. Each accepted visual request joins UnitVisual's
FIFO queue with at least 0.2 seconds between icon spawns. No new effects, enum
values, runtime components, combat rules, localization entries or node wiring.
Missing sprites suppress only the visual. Sprite choices are reusable existing art,
not newly generated mechanic-specific illustrations.

| Modifier / asset basename in Assets/Scripts/SkillTree/Modifiers/ReactMods | Notification gate | Assigned sprite in Assets/Sprites/Icons |
| --- | --- | --- |
| EnemyKillRestoresBarrier.asset | active owner and Restore(1) returns positive | BarrierCountIcon.png |
| BarrierRestorationGrantsAdditionalBarrierChance_0.1.asset | chance succeeds and RestoreAdditional(1) returns positive | BarrierRegenerationSpeedIcon.png |
| EvadeRestoresHealth_0.05.asset | HP increases after its ReceiveHeal call | RegenerationIcon.png |
| ParryRestoresHealth_0.1.asset | HP increases after its ReceiveHeal call | HealthIcon.png |
| ReduceTargetAttackProgressOnHit_0.05_0.2.asset | chance succeeds and target AttackProgress decreases | AttackSpeedIcon.png |
| RepeatReceivedEffectChance.asset | chance succeeds and AddRepeatedEffect accepts the copy | RepeatEffectIcon.png |

RepeatReceivedEffectChance does not filter beneficial effects; the proc indicates
successful repetition, including debuffs. Attack progress checks suppress icons
when progress is zero or externally locked. The progress-reduction icon appears on
the modifier owner, matching the shared notification path. Restoration/healing
notification gates preserve the existing event timing and scaling.

Existing Modifiers English keys/text are unchanged (ru/de also unchanged):

| Key | English text |
| --- | --- |
| modifier.enemyKillRestoresBarrier.description | Killing an enemy restores 1 {barrier\|Barrier} |
| modifier.barrierRestorationGrantsAdditionalBarrierChance.description | Each restored {barrier\|Barrier} has a [[0]]% chance to restore 1 additional Barrier, up to your maximum. Additional Barriers cannot trigger this bonus. |
| modifier.evadeRestoresHealth.description | On {evade\|Evade}: restore [[0]]% of Maximum Health. |
| modifier.parryRestoresHealth.description | On {parryChance\|Parry}: restore [[0]]% of Maximum Health. |
| modifier.reduceTargetAttackProgressOnHit.description | On Hit: [[0]]% chance to reduce target Attack Progress by [[1]]% |
| modifier.repeatReceivedEffectChance.description | [[0]]% chance when you receive an {effect\|Effect} to receive it again |

Manual customization: change Proc Icon on each listed modifier asset. Existing
modifier users need no new node, tooltip or status-icon configuration.

Verification: dotnet build Assembly-CSharp.csproj --no-restore -v:q /clp:ErrorsOnly
passed with zero errors and 13 dependency warnings. All six saved procIcon references
and script GUIDs were checked against their metadata. No tests or Unity playtest run.

## Pain received conversion (2026-10-12)

`PainReceived` (ID 94, renamed from PainReceivedMultiplier) is a percent stat
using ordinary Added/Increased/More arithmetic. Added 0.05 means 5% of actual
attack HP loss converted to Pain. Two such contributions with Increased 0.2 yield
0.12. No default base is injected. The owner will remove the previous innate
Added 1 manually; leaving it configured means 100% base conversion.
DamageTakenAsPain definitions were migrated to ordinary Added BaseModifiers with
preserved GUIDs, so node references now supply this stat. Unit.ReceiveDamage
calculates gain once after positive HP loss, retaining low-life doubling and DoT
exclusion. Pain stacking does not scale again. See
[reactive effects](ReactiveCombatEffects.md#pain-received-stat-2026-10-12).
