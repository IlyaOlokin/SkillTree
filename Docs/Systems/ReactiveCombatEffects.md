# Reactive combat effects

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Combat lifecycle](CombatAndEffects.md)

Status: **source-reviewed, 2026-09-28**. Complements [ailments](AilmentsAndDebuffs.md)
with the remaining named combat effect families and their consumption boundaries.
This is not an audit of every modifier asset or an approval of its balance.

## Stored attack resources

Pain accumulates a nonnegative amount. A landed attack adds Increased Damage
equal to amount / attacker's maximum HP to the attack snapshot and queues
consumption. A miss consumes Pain before the evade and miss callbacks.
Consumption marks Pain used and raises PainConsumed in both cases.
Its gain helper multiplies positive health lost by a nonnegative conversion factor
and doubles that result while the owner is on low life. Unit.ReceiveDamage uses the cached PainReceived stat after actual attack HP loss; DoT grants no Pain.

Vengeance accumulates nonnegative stacks. Its attack bonus is one More Damage
contribution of `0.05 * stacks` plus Increased AilmentChance of `0.1 * stacks`, followed
by queued consumption. This is not one separate multiplicative factor per stack.
Vengeance is read from the attacker after evasion. A miss consumes it before
the evade and miss callbacks. The Increased contribution follows
the [2026-11-05 ailment Chance/Power migration](StatsAndModifiers.md#ailment-chance-and-power-baseline-2026-11-05);
the former Added value was migrated without changing its raw amount per stack.

Scar is a separate timed instance per application. It snapshots amount / maximum
HP on application and grants that value as Increased Armor and Added AilmentGuard,
while applying the negative value as Added HealingReceived. Removal detaches all
three modifiers. Changing maximum HP does not recalculate the stored fraction here.

## Armor Plates and Cold Forging (2026-10-31)

`Assets/Scripts/Battle/Effects/ArmorPlates.cs` is a shared, untimed defensive
effect. Every source grants the same plate type through
`unit.effectController.AddEffect(new ArmorPlates(count))`. One stackable effect
stores a shared plate count with no gameplay maximum, using the same long counter
pattern as elemental charges. Each plate supplies 6 Added Armor through one owned
runtime BaseModifier; ordinary Armor/Defence increases and Armor multipliers
then apply. Sources do not configure plate lifetime, armor or a private pool.

The effect subscribes to `Unit.OnGettingHit`, after attack damage receipt, and
removes exactly one plate per received attack. Blocked, parried and fully absorbed
attacks count, including receipts with zero HP loss. Evaded attacks and DoT do not
raise this event. The plate protects against its consuming attack; armor changes
use the ordinary requested stat recalculation, which can be deferred until the
next Mods phase. Multiple receipts before that phase can still read the preceding
cached armor. No new immediate recalculation or battle-flow stage was introduced.

Removing the final plate removes the effect, detaches its hit listener and releases
its runtime modifier. Combat reset and ordinary effect clearing remove all plates.
They have no time limit and are not saved. Removing a source stops its generation
without removing existing plates. New sources must reuse this effect to preserve
the shared pool and single consumption listener.

`Assets/Scripts/SkillTree/Modifiers/ReactMods/ColdForging.cs` follows
BleedGrantsFortificationChance's per-owner `OnEffectApplied` binding and the
elemental charge generators' powered grant count. Every accepted, attributed Chill
application or refresh grants plates to the source owner. The event also covers
Chill redirected to the source; it is not restricted to an enemy recipient.
Prevented/absorbed Chill, unattributed applications, generic bonus repeats and
Freeze do not grant plates. Receiving another unit's Chill does not trigger this
modifier. Direct plate grants have no repeat factory or source attribution, so
received-effect repeat reactions cannot multiply the self-buff.

The supplied definition is
`Assets/Scripts/SkillTree/Modifiers/ReactMods/ColdForging_1.asset`, with Plates = 1.
Its ColdForging script GUID is `88a272f3d0e130742ab0f883a9f832f8`.
The grant is `max(0, floor(max(0, Plates) * powerContext.Multiplier))`.
Power changes grant count only, not the fixed armor per plate;
fractional grant counts round down. Multiple collected copies grant independently
into the same pool. Rebinding preserves plates and symmetrically replaces the
application listeners. Cold Forging itself makes no automatic reset grant;
the starting-plate producer below can refill the shared reserve after reset.

Added English localization, with matching code fallbacks:

| Table | Key | English text |
| --- | --- | --- |
| Modifiers | modifier.coldForging.description | When you apply {chill\|Chill}, gain [[0]] {armorPlates\|Armor Plates}. |
| Descriptions | effect.armorPlates.name | Armor Plates |
| Descriptions | effect.armorPlates.description | Each plate grants +6 {armor\|Armor}. Receiving a hit removes 1 plate after damage is dealt. |

The modifier's only argument is the powered plate count. The effect description uses
the fixed armor value directly, so it also works in standalone glossary tooltips.
Names are plain text. The `chill`, `armor` and new `armorPlates` description links
resolve to registered assets. On the owner's follow-up request, created
`Assets/Scripts/TooltipSystem/Descriptions/ArmorPlates.asset` with GUID
`33c080699fead7540a0362db77c35183`, title `effect.armorPlates.name`, Show Tooltip
Title enabled and one description entry `effect.armorPlates.description`.
Registered it under `armorPlates` in
`Assets/Scripts/TooltipSystem/TooltipTerms.asset` in the same authoring operation.
The modifier now links to this dedicated tooltip instead of repeating its rules.
Player-facing text omits the absence of a stack limit or expiry; these remain
runtime facts documented above, rather than extra tooltip sentences. The
authoring rules in AGENTS.md explicitly preserve this distinction.
This text-only correction passed Unity CLI recompile with zero compiler errors
or warnings. Live `run_script` updated the existing English description entry
without changing its key/ID and confirmed that Cold Forging's English text
matches its concise linked fallback. No mechanics or translations changed.
Existing `linkedName` entries were preserved. ru/de
translations of these three keys are TODO; no empty locale entries were added.

`EffectVisualType.ArmorPlates = 33` appends a serialized identifier without
renumbering existing values. The effect shows one status icon with its live plate
count and no countdown. The current EffectIconsConfig maps ArmorPlates to
`Assets/Sprites/Icons/ArmorPlate.png`. Both the effect status and the modifier's
keyword link resolve to the
dedicated tooltip asset. The localized fallback description remains available
if the tooltip database is unavailable and does not expose the class name.

Manual Unity Editor Steps:

1. Assign ColdForging_1 to the intended node or gem. Its own asset already exists;
   keep Plates = 1 for the requested mechanic. Assign a node icon separately.

The ArmorPlates status icon is already mapped in
`Assets/Scripts/Visual/EffectIconsConfig.asset`.

Tooltip creation, description and term registration are completed; no manual
glossary step remains. No description arguments are required by its asset.

Icon Generation Prompt, guided by the inspected painterly steel cuirass icon
`Assets/Sprites/Icons/ArmorIcon.png`: Create a square painterly fantasy RPG skill
icon of three broad overlapping steel armor plates being cold-forged by a compact
blacksmith hammer. A crisp icy-blue glow shines from the newly joined seams,
with a few sharp frost sparks at the point of impact. Bold centered silhouette,
chunky angular brushwork, silver and charcoal steel with restrained pale-cyan
accents, strong directional highlights, dark brown-black textured background.
Keep the plate shapes large and clearly readable at small skill-tree icon sizes.
No text, letters, numbers, logos or watermarks.

Verification: Unity CLI `recompile --project-path C:/UnityProjects/SkillTree
--timeout 120 --format json` completed with failed=false,
compilationFailed=false and zero compiler errors or warnings. The CLI separately
reported that Pipeline uses old command names; no package upgrade was performed.
Live `run_script` authored the modifier definition and the three English entries;
the serialized Plates value, script GUID and shared localization key/ID pairing
were checked. Scoped source/document diffs passed whitespace checks.
Source review covered the shared pool, untimed lifecycle, post-receipt consumption,
deferred armor recalculation, power and listener cleanup. No tests, player build
or combat playtest were performed. Node and icon wiring remain manual.
The tooltip follow-up also passed Unity CLI recompile with zero compiler errors
or warnings. Live `run_script` created/configured the tooltip and registered its
term, resolved the actual title and description, and confirmed that every keyword
link in the modifier/effect description resolves through the database.

## Starting Armor Plates (2026-10-31)

`Assets/Scripts/SkillTree/Modifiers/ReactMods/CombatStartGrantsArmorPlates.cs`
follows CombatStartGrantsElementalCharges, including its Rime variant. It binds
one per-owner `OnCombatStateReset` callback through DelegateModifierRuntimeBinding.
It deliberately grants nothing on Bind: stat recalculation and tree changes
cannot refill spent plates. No new effect class, event, battle-flow stage,
EffectVisualType, display-name key or tooltip registration is required.

Each reset clears old effects before the callback directly adds
`new ArmorPlates(count)`. The supplied asset is
`Assets/Scripts/SkillTree/Modifiers/ReactMods/CombatStartGrantsArmorPlates_3.asset`,
with Stacks = 3 and script GUID `54d900993bcc4754883bdf82474c5a61`.
Count is `max(0, floor(max(0, Stacks) * powerContext.Multiplier))`, matching the
elemental charge producer. Power scales the grant only; each plate still grants
6 Added Armor and the shared pool has no duration or gameplay maximum. Multiple
copies add their grants to that pool, with one plate consumed per received hit.
Zero grants nothing. Unbinding stops future reset grants but preserves plates
already earned. Direct insertion has no repeat factory or source attribution,
so generic effect-receipt repeats cannot multiply the grant.

The existing reset boundary covers initial entry, level changes and restarts,
and map/shop transitions as well. Plates may appear outside battle, then be
cleared and granted again on entry, just like Rime. Allocating the modifier
mid-level waits for the next reset. This is reuse of the inspected existing
contract, not a new level-only event.

Added shared/English entry in Modifiers:

| Key | English text |
| --- | --- |
| modifier.combatStartGrantsArmorPlates.description | At the start of combat, gain [[0]] {armorPlates\|Armor Plates}. |

The same English text is the code fallback. The existing registered `armorPlates`
description resolves to `Assets/Scripts/TooltipSystem/Descriptions/ArmorPlates.asset`;
the existing ArmorPlates status count and icon mapping are
reused. No new effect-name entry is needed. ru/de translation of the modifier key
is TODO; existing translations were preserved and no empty entries were added.

Manual Unity Editor Steps: assign the supplied asset to the intended node or gem,
keep Stacks = 3 for the requested base grant, and select the node icon. The
definition exists but was not assigned to gameplay content. No additional
tooltip asset or database step remains.

Icon Generation Prompt, using the inspected ArmorIcon.png painterly steel style:
Create a square painterly fantasy RPG skill icon of three broad steel armor
plates arranged as a compact prepared reserve in front of a dim stone gateway.
A narrow shaft of cool dawn light catches their silver edges, suggesting armor
prepared before entering battle. Bold centered silhouette, chunky angular
brushwork, silver and charcoal steel with restrained pale-blue accents, strong
directional highlights, dark brown-black textured background. Keep the shapes
large and readable at small skill-tree icon sizes. No text, letters, numbers,
logos or watermarks.

Verification: Unity CLI `recompile --project-path C:/UnityProjects/SkillTree
--timeout 120 --format json` completed with failed=false,
compilationFailed=false and zero compiler errors or warnings. The CLI separately
reported old Pipeline command names. Live `run_script` authored the definition and
English entry and verified Stacks = 3, the script GUID, shared key/ID and registered
tooltip reference. Live description reads showed 3 at ordinary power and 4 at
power +0.5, matching integer rounding. Source review confirmed reset-only grants,
symmetric unbinding, shared accumulation and no repeat factory. No tests, player
build or combat playtest were performed.

## Armor Plates on enemy kill (2026-10-31)

`Assets/Scripts/SkillTree/Modifiers/ReactMods/EnemyKillGrantsArmorPlates.cs`
follows EnemyKillGrantsEmbers for its powered grant and per-owner
`Unit.OnEnemyKilled` delegate binding. The supplied definition is
`Assets/Scripts/SkillTree/Modifiers/ReactMods/EnemyKillGrantsArmorPlates_1.asset`,
with Stacks = 1 and script GUID `d67503f16f305c342b67e07bd52f7346`.

Each enemy-kill notification grants an active owner
`max(0, floor(max(0, Stacks) * powerContext.Multiplier))` plates through direct
`new ArmorPlates(count)` insertion. The existing EnemyUnit.Death event credits
the injected player target, including DoT deaths, without tracking the final damage
source. The existing health death guard prevents duplicate notifications until
reset. Inactive owners and zero grants do nothing. Each collected copy contributes
independently to the same shared plate pool. Source power changes grant count,
not armor per plate. No new event, battle-flow stage, stack limit or lifetime was
introduced.

The binding grants nothing on Bind, so stat recalculation does not generate
plates. Unbinding detaches the kill listener and preserves earned plates under
their existing received-hit consumption/reset lifecycle. Direct grants have no
repeat factory or source attribution, preventing generic received-effect reactions
from multiplying the self-buff. Existing ArmorPlates status visuals, effect name
and registered `armorPlates` description are reused.

Added shared/English entry in Modifiers:

| Key | English text |
| --- | --- |
| modifier.enemyKillGrantsArmorPlates.description | On Kill: gain [[0]] {armorPlates\|Armor Plates}. |

The code fallback matches this concise description. No new effect-name entry,
TooltipDescriptionData or database registration is needed. ru/de translation of
the modifier key is TODO; existing translations were preserved and no empty
entries were added.

Manual Unity Editor Steps: assign the supplied definition to the intended node or
gem, keep Stacks = 1 for the requested base grant, and select a node icon. The
asset is not assigned to gameplay content by this implementation. Existing plate
status-icon and tooltip configuration are ready for reuse.

Icon Generation Prompt, following the inspected painterly steel ArmorIcon style:
Create a square painterly fantasy RPG skill icon of a shattered enemy helmet
releasing one broad polished steel armor plate upward. Make the rising plate the
clear focal subject, with a compact broken helmet beneath it. Bold centered
silhouette, chunky angular brushwork, silver and charcoal steel, restrained
pale-blue highlights and a small crimson accent, strong directional lighting,
dark brown-black textured background. Keep the shapes readable at small skill-tree
icon sizes. No text, letters, numbers, logos or watermarks.

Verification: Unity CLI `recompile --project-path C:/UnityProjects/SkillTree
--timeout 120 --format json` completed with failed=false,
compilationFailed=false and zero compiler errors or warnings. The CLI separately
reported old Pipeline command names. Live `run_script` authored the definition
and English entry, checked Stacks = 1, script GUID and shared localization ID,
resolved the registered plate tooltip, and read the ordinary-power description
as a grant of 1. Source review confirmed kill attribution, inactive-owner gating,
powered count, symmetric listener cleanup and direct shared-effect insertion.
No tests, player build or combat playtest were performed.

## Sparks on critical hits (2026-10-18)

`CritGrantsSparks` in
`Assets/Scripts/SkillTree/Modifiers/ReactMods/CritGrantsSparks.cs` subscribes to
the owner's `Unit.OnCrit` with the symmetric per-owner delegate binding used by
CriticalRegenerationOnCrit. A successful roll directly adds the existing Sparks
effect, following CombatStartGrantsElementalCharges. It has no repeat factory or
source attribution, so generic received-effect repetition does not multiply grants.
No new effect, event, battle-flow change or EffectVisualType is required.

The supplied definition is
`Assets/Scripts/SkillTree/Modifiers/ReactMods/CritGrantsSparks_0.4_2.asset`, with
script GUID `3373e640491de7f4aba16d508a114385`, Chance 0.4 and Stacks 2. Chance is
clamped to 0..1 and does not scale with power. The grant count is
`max(0, floor(Stacks * powerContext.Multiplier))`, matching the existing elemental
charge generators. Zero chance/count creates no binding. Each collected copy
rolls independently; removing or rebuilding a binding unsubscribes its handler
without clearing already granted charges.

OnCrit fires once after damage receipt for a critical attack, including blocked
critical hits and regardless of critical-layer count. Misses, noncritical attacks
and DoT do not trigger it. Gained charges cannot change the current attack's
already prepared snapshot. A newly created Sparks effect starts consumption on
the next prepared attack; an existing prepared Sparks effect still consumes one
charge at current attack completion. Sparks retain their normal stacking, lack
of timed expiry, attack consumption and combat-reset clearing.

Added shared/English entry in **Modifiers**, key
`modifier.critGrantsSparks.description`:
`On Crit: [[0]]% chance to gain [[1]] {sparks|Sparks} charges.`
The default description displays 40% and 2. No new effect-name entry or empty
ru/de entries were added; ru/de translation of this key is a translator TODO.
The existing Sparks status icon/count, display name and registered `sparks`
glossary description are reused; no tooltip asset or database update is needed.

Manual Unity Editor Steps: assign the supplied definition to the intended node's
modifier list and choose its node icon. The definition is not assigned to content
by this change. Keep Chance 0.4 and Stacks 2 for the requested base behavior.

Icon Generation Prompt, proposed style without an inspected image reference:
Create a square painterly dark-fantasy RPG skill icon of a silver blade striking
a bright golden weak-point flash, releasing two distinct electric-blue sparks
that curl inward toward a small glowing core. Bold centered blade silhouette,
electric blue, silver and gold palette, dramatic rim lighting, dark smoky
background, simple high-contrast shapes readable at small skill-tree icon sizes.
No text, letters, numbers, logos or watermarks.

Verification: Unity CLI recompile/recompile_status targeting
`C:/UnityProjects/SkillTree` completed with failed=false,
compilationFailed=false and no compiler errors. Live run_script created the asset
and English/shared localization entry and checked the serialized values, script
GUID, shared key/ID pairing and default description. Source inspection covered
critical event timing, direct insertion, power/count agreement and unsubscription.
No tests, player build or combat playtest were performed.

## Periodic elemental charge generation (2026-10-18)

`PeriodicElementalCharges` in
`Assets/Scripts/SkillTree/Modifiers/ReactMods/PeriodicElementalCharges.cs` grants
an internal `PeriodicElementalChargesEffect`. It follows the timer/reset binding
pattern of AilmentAbsorptionCooldown and the direct self-buff insertion of
CombatStartGrantsElementalCharges. No battle-flow changes or new events are needed.

Inspector fields are Charge Type (Embers=0, Rime=1, Sparks=2, Random=3), Interval
(default 2 seconds, minimum 0.01), and Stacks (default 1, nonnegative integer).
The first grant occurs after one complete interval. Random independently chooses
one type with equal probability for each grant; the entire batch has that type.
Each contribution grants `max(0, floor(Stacks * powerContext.Multiplier))` charges;
power changes count only, not interval or the damage per charge. Zero count
creates no generator. Long combat ticks process every elapsed interval.

Each collected contribution has an independent timer, including repeated copies
of the same asset. The untimed, non-stackable generator uses controller effect
ticks, so it respects the normal combat pause. Rebinding after stat recalculation
reclaims an unbound effect with the same source modifier and source node and
updates its settings without restarting the remaining interval. Removal unbinds
the generator immediately; its next effect tick removes it without granting.
Already granted charges retain their ordinary consumption/reset lifecycle.
OnCombatStateReset clears the old generator and charges, then creates a fresh
timer through the binding's reset subscription. This is the existing reset
boundary, including map/shop transitions, rather than a new battle-start event.

The generator is hidden through `BaseEffect.ShowStatusIcon = false`; the existing
Embers/Rime/Sparks effects provide the visible icons, counts, names and glossary
links. `UnitVisualEffectsController` checks this flag, which defaults to true for
all other effects. VisualType.None alone is insufficient to hide an effect because
the icon resolver supplies a default sprite. No new EffectVisualType, effect-name
key, tooltip asset, tooltip database entry or serialized icon mapping is needed.
Direct insertions have no repeat factory/source attribution, so received-effect
repetition does not multiply the generator or charge grants.

Created modifier definition:
`Assets/Scripts/SkillTree/Modifiers/ReactMods/PeriodicElementalCharges_Random_2s_1.asset`.
Its script GUID is `32531ace296714a4782abb473c879da3`; settings are Random, 2, 1.
The [LocalModifiers gem](Gems.md#periodic-elemental-charge-gem-2026-10-18) references
it and is sold in [Shop4](EconomyAndLoot.md#elemental-charge-gem-in-shop4-2026-10-18).

Added shared/English entries in **Modifiers**:

| Key | English text |
| --- | --- |
| modifier.periodicElementalCharges.embers.description | Every [[0]] seconds, gain [[1]] {embers\|Embers} charges. |
| modifier.periodicElementalCharges.rime.description | Every [[0]] seconds, gain [[1]] {rime\|Rime} charges. |
| modifier.periodicElementalCharges.sparks.description | Every [[0]] seconds, gain [[1]] {sparks\|Sparks} charges. |
| modifier.periodicElementalCharges.random.description | Every [[0]] seconds, gain [[1]] charges of a random type: {embers\|Embers}, {rime\|Rime} or {sparks\|Sparks}. |

Added **Descriptions**, literal key `Elemental Charge Gem`, English value
`Elemental Charge Gem`. The literal key is also the gem's readable English
fallback when a locale has no translation. Modifier descriptions have matching
English code fallbacks. Existing charge display-name keys are reused. These five
new entries need ru/de translations; no empty entries or translations were added.

**Manual Unity Editor Steps:** none required for the supplied gem and Shop4 entry.
For another variant, create a Periodic Elemental Charges modifier and choose Charge
Type, Interval and Stacks; assign it to the desired node or gem manually. The
supplied gem uses the existing Steel Gem placeholder sprite
`Assets/Sprites/IconsDepricated/skill_316.png`; an optional dedicated icon can be
imported and assigned to its Icon field. No image was generated.

**Icon Generation Prompt** — proposed style; no image reference inspected:
Create a square painterly dark-fantasy RPG skill icon of a crystalline hourglass
releasing a glowing orange ember, a sharp icy-blue frost crystal and a golden
electric spark from its lower chamber. Use one bold centered hourglass silhouette
with three compact elemental accents to communicate a recurring supply of energy.
Deep violet crystal, orange, icy blue and gold palette, dramatic rim lighting,
dark charcoal background, simple high-contrast shapes readable at small skill-tree
icon sizes. No text, letters, numbers, logos or watermarks.

Verification: live Unity CLI run_script created the modifier/gem and appended one
Shop4 entry with amount 1, price 250 and stock limit 3. It verified the script
reference, modifier defaults, gem settings/save ID, existing shop entry IDs,
English/shared localization IDs, registered charge terms and GemDefinitionCatalog
resolution. Final Unity CLI recompile/recompile_status targeting
`C:/UnityProjects/SkillTree` completed after the status-icon filter was added:
status completed, failed=false, compilationFailed=false and no compiler errors.
Source review covered binding reuse, reset/removal, multiple copies, random batch
selection and tick catch-up. No tests, player build, combat or visual playtest.

## Elemental charges: Embers, Rime and Sparks (2026-10-18)

These three independent, untimed buffs use `ElementalChargeEffect`. By default,
every charge grants fixed Added 10 Fire, Cold or Lightning Damage respectively. There is no
gameplay stack cap. Same-type applications merge their charge counts; different
elements remain separate. Constructors accept an optional integer charge count,
default one: `new Embers(stacks)`, `new Rime(stacks)`, `new Sparks(stacks)`.
Nonpositive applications are rejected. The combat-start producer described below
grants these buffs after a combat reset; node assignment remains manual.

Like `RelentlessMomentum`, each element has a merged count. Like
`TimedNextAttackModifierEffect`, consumption happens at attack completion.
By default, `OnAttackPrepared` adds 10 times the current charge count to that attack's typed
Added bucket, preserving ordinary Increased/More/critical scaling without changing
the owner's persistent stats or waiting for the Mods phase. `OnAttackCompleted`
removes exactly one charge from each participating buff, including missed or
blocked attacks. All charges contribute before consumption. Each extra attack
prepares and spends independently. DoT does neither. A buff first granted after
preparation waits for the next attack. Replenishing an existing buff during an
attack does not alter the already-prepared damage.

The optional [critical-only modifier](#critical-only-elemental-charges-2026-10-27)
restricts both the damage bonus and charge consumption to critical hits. The
default behavior above still applies when the owner has no applicable copy.

Zero charges remove the effect immediately through EffectController. Removal and
combat reset unsubscribe both attack callbacks. There is no source lifetime,
timer, separate runtime modifier, runtime binding or new attack hook. Calling
AttackProcessor directly without the Unit preparation/completion lifecycle does
not use these buffs, matching other preparation-event mechanics.

Appended `EffectVisualType` IDs: Embers 30, Rime 31, Sparks 32. Each status icon
shows the charge count, including one. Each effect resolves its registered
TooltipDescriptionData through `embers`, `rime` or `sparks` in TooltipTerms.
The matching assets are `Assets/Scripts/TooltipSystem/Descriptions/Embers.asset`,
`Rime.asset` and `Sparks.asset`. Titles use the corresponding effect-name keys
and are enabled for linked tooltips. Descriptions use the effect-description keys
below. Literal 10 keeps separately opened glossary tooltips independent of runtime
formatting arguments. The English code fallback uses the same text. Descriptions
contain no nested glossary links.

Added shared/English entries in **Descriptions**:

| Key | English text |
| --- | --- |
| effect.embers.name | Embers |
| effect.embers.description | Each charge grants +10 Fire Damage. Attacks consume 1 charge. |
| effect.rime.name | Rime |
| effect.rime.description | Each charge grants +10 Cold Damage. Attacks consume 1 charge. |
| effect.sparks.name | Sparks |
| effect.sparks.description | Each charge grants +10 Lightning Damage. Attacks consume 1 charge. |

These effect classes need no Modifiers keys; the producer's keys are listed below.
ru/de translations of these six keys remain translator TODOs; existing translations
are preserved and no empty locale entries were added.

**Manual Unity Editor Steps:** assign sprites for the three new visual types in
`Assets/Scripts/Visual/EffectIconsConfig.asset`. Until then status slots have charge
text and tooltips but no sprite. The combat-start producer is described below.
There is no ScriptableObject effect definition to create or link to a node.
The tooltip assets and database registration are already configured.

**Icon Generation Prompts** — proposed style; no image reference inspected:

- Embers: Square painterly fantasy RPG icon of clustered glowing embers, centered
  bold silhouette, orange-red palette, hot core lighting, dark charcoal background,
  readable at small sizes. No text, letters, numbers, logos or watermarks.
- Rime: Square painterly fantasy RPG icon of clustered sharp frost crystals,
  centered bold silhouette, icy blue-white palette, cold rim lighting, dark navy
  background, readable at small sizes. No text, letters, numbers, logos or watermarks.
- Sparks: Square painterly fantasy RPG icon of clustered electric sparks around
  a bright core, centered bold silhouette, gold-violet palette, electric glow
  lighting, dark purple background, readable at small sizes. No text, letters,
  numbers, logos or watermarks.

Source: `Assets/Scripts/Battle/Effects/ElementalChargeEffect.cs`, `Embers.cs`,
`Rime.cs`, `Sparks.cs` and `EffectVisualType.cs`. Localization assets:
`Assets/Localization/Descriptions_en.asset` and `Descriptions Shared Data.asset`.
Verification: Unity CLI `recompile` / `recompile_status`, explicitly targeting
`C:/UnityProjects/SkillTree`, completed with `failed=false`,
`compilationFailed=false` and no compiler errors. Live `run_script` saved and
verified the six shared/English entries and matching shared IDs. Scoped diff
checks covered the sources, generated script metas, localization and this page.
The live authoring script also verified all three term IDs resolve to their
corresponding description assets.
No tests, player build or gameplay playtest were run. Attack lifecycle behavior
is source-reviewed; runtime behavior and status-icon appearance remain unverified.

### Critical-only elemental charges (2026-10-27)

`CriticalHitsConsumeElementalCharges` is a special modifier in
`Assets/Scripts/SkillTree/Modifiers/SpecialMods/CriticalHitsConsumeElementalCharges.cs`.
It follows `BleedHealsInsteadOfDamage` for the applicable collected-source check
and existing critical modifiers for the `AfterCriticalHit` phase. It changes the
owner's existing Embers, Rime and Sparks; it grants no charges itself. This is a
Boolean rule with no numeric settings or node-power scaling. Multiple applicable
copies enable the same rule without multiplying the bonus or consumption.

At `OnAttackPrepared`, each existing charge effect captures its current bonus
and whether the owner has an applicable copy. Restricted effects defer that bonus
until `AfterCriticalHit`, after the critical roll and before damage calculation.
A critical attack receives the captured Added damage and consumes exactly one
charge of each participating element at attack completion. Blocked critical hits
count; additional critical layers do not spend additional charges. Noncritical
attacks and misses receive no charge damage and preserve all three charge counts.
DoT does not use this lifecycle. Replenishing a prepared effect during the attack
does not change its captured damage, while a newly created charge effect waits
for the next prepared attack. Preparation and removal clear transient state;
clearing the pending snapshot before applying its bonus prevents duplicate copies
from applying it twice.

Eligibility is captured at preparation. If a reactive callback adds the modifier
later in that attack, an already applied ordinary bonus is retained. If a callback
removes its last applicable source before `AfterCriticalHit`, a deferred bonus
has no applicable modifier to apply it and those charges remain unused for that
attack. These source-change boundaries follow the existing per-phase collection
and preparation lifecycle; no new battle-flow hook is introduced.

The supplied definition is
`Assets/Scripts/SkillTree/Modifiers/SpecialMods/CriticalHitsConsumeElementalCharges.asset`.
There is no new effect class, runtime binding, event, effect-display-name key or
`EffectVisualType`. Existing status icons, counts, effect names and registered
`embers`, `rime`, `sparks` and `crit` tooltip terms are reused. Their description
assets and database registrations require no configuration change; the ordinary
charge tooltips continue to describe their base behavior, while the modifier
description states its restriction.

Added shared/English entry in **Modifiers**, key
`modifier.criticalHitsConsumeElementalCharges.description`:
`Only {crit|Critical} hits can consume {embers|Embers}, {rime|Rime} and {sparks|Sparks} charges.`
The code fallback uses exactly this English text. ru/de translation of this key
remains a translator TODO; existing translations are preserved and no empty
locale entries are added.

**Manual Unity Editor Steps:** assign the supplied modifier asset to the intended
node's modifier list and select its node icon. There are no modifier values to
configure. Existing charge-producing modifiers remain necessary to obtain
charges. Node wiring, icon generation/import and icon assignment are manual;
no tooltip or status-icon mapping change is required for this modifier.

**Icon Generation Prompt:** Create a square painterly dark-fantasy RPG skill icon
matching the faceted angular brushwork, glowing charcoal and strong contrast of
EmbersIcon.png. A sharp golden blade strikes a single brilliant central impact,
uniting three clearly distinct elemental forms: hot orange embers, icy cyan
crystals and violet-gold electric sparks. Use one bold centered blade-and-impact
silhouette, broad sculpted paint facets, warm golden impact lighting and cold
cyan rim light. Keep the orange, cyan and violet-gold accents separated and
readable against a dark charcoal smoky background. Simplify the composition so
the critical strike and three elements remain clear at small skill-tree icon
sizes. No text, letters, numbers, logos or watermarks.

Source review covers the modifier and shared `ElementalChargeEffect`, with
`Assets/Sprites/Icons/EmbersIcon.png` as the inspected icon-style reference.
Verification: Unity CLI `recompile --project-path C:/UnityProjects/SkillTree
--timeout 60 --format json` completed with `failed=false`,
`compilationFailed=false`, zero errors and zero warnings. After readiness,
`run_script Temp/AuthorCriticalElementalCharges.cs` succeeded with empty
diagnostics, created the modifier asset and checked script GUID
`7318772c5b9973c4b955dc26d86a506f`, serialized `AfterCriticalHit` priority and
the exact English Modifiers entry with shared ID `8691804637630464`. The same
read-only checks confirmed `crit`, `embers`, `rime` and `sparks` resolve to their
existing `Crit.asset`, `Embers.asset`, `Rime.asset` and `Sparks.asset` description
assets. Scoped documentation whitespace and section-link checks passed. No new
tests, player build or gameplay playtest were run; combat behavior remains
source-reviewed.

### Embers on enemy kill (2026-10-18)

`EnemyKillGrantsEmbers` is a reactive producer in
`Assets/Scripts/SkillTree/Modifiers/ReactMods/EnemyKillGrantsEmbers.cs`.
It follows `EnemyKillRestoresBarrier` for the per-owner `OnEnemyKilled`
delegate binding and `CombatStartGrantsElementalCharges` for powered charge
grants. Inspector `Stacks` is a nonnegative integer, default 1. Each notification
grants the active owner `max(0, floor(Stacks * powerContext.Multiplier))` Embers.
Zero grants nothing; rounding is per copy. Multiple copies add to the existing
Embers count without introducing a cap or changing damage per charge.

The existing `EnemyUnit.Death` notification credits enemy deaths to the injected
player target, including DoT deaths, without checking the final damage source.
The health death guard prevents duplicate notifications until reset. No new
battle event or flow change is introduced. Direct self-effect insertion supplies
no repeat factory/source attribution. Rebinding never grants charges; unbinding
stops future grants while earned charges retain their normal consumption/reset
lifecycle. A first grant during a killing attack waits for the next prepared
attack; a replenished existing Embers effect still consumes its usual one charge
at that attack's completion. No separate effect or visual type is needed.

Definition: `Assets/Scripts/SkillTree/Modifiers/ReactMods/EnemyKillGrantsEmbers_1.asset`,
with `stacks: 1`, ordinary PreAttribute priority and script GUID
`9d87cf2840135a64da44a18660aee6f5`. Added shared/English **Modifiers** entry
`modifier.enemyKillGrantsEmbers.description`:
`On Kill: gain [[0]] {embers|Embers} charges.`
The displayed count uses the same power scaling and rounding as the grant.
Existing `Descriptions` entries `effect.embers.name` = `Embers` and
`effect.embers.description` = `Each charge grants +10 Fire Damage. Attacks consume 1 charge.`
are reused without edits. The registered `embers` term resolves to the existing
Embers description asset. ru/de translation of the new modifier key remains a
translator TODO; no empty entries were added and existing translations remain.

**Manual Unity Editor Steps:** assign the supplied definition to the intended
node's modifier list; adjust Stacks if needed and choose a node icon. Existing
Embers status visuals, count and glossary are reused. No new effect-name key,
tooltip asset, database registration or effect-icon configuration is required.
The modifier is not assigned to gameplay content by this change.

**Icon Generation Prompt:** Create a square painterly dark-fantasy RPG skill
icon matching the angular brushwork and glowing charcoal of EmbersIcon.png.
Show a crumbling charcoal skull releasing a compact cluster of burning embers
upward, with one bold centered silhouette and a clear separation between the
fallen skull and rising coals. Use black charcoal, deep crimson and brilliant
orange-yellow cracks, intense hot-core lighting and a dark smoky background.
Keep the shapes simple and readable at small skill-tree icon sizes. No text,
letters, numbers, logos or watermarks.

Verification: Unity CLI `recompile` / `recompile_status`, targeting
`C:/UnityProjects/SkillTree`, completed with `failed=false`,
`compilationFailed=false` and no compiler errors. The Editor reported ready
before the authoring mutation. Live `run_script` created the definition and
English entry and verified stacks, script GUID, shared/English ID pairing and
the existing glossary reference. Source review covered binding cleanup, event
attribution, same-type stacking and killing-attack consumption boundaries.
No tests, player build or combat playtest were performed.

### Combat-start charge modifier (2026-10-18)

`CombatStartGrantsElementalCharges` is a reactive reset producer in
`Assets/Scripts/SkillTree/Modifiers/ReactMods/CombatStartGrantsElementalCharges.cs`.
It reuses the per-owner `DelegateModifierRuntimeBinding` and
`OnCombatStateReset` subscription pattern from `AilmentAbsorptionCooldown`, but
deliberately does not grant anything on Bind. Unit recalculation unbinds/rebinds
runtime subscriptions, so granting on Bind would refill charges during tree or
stat changes. There is no new effect class, battle event or combat-flow change.

Inspector fields select `ChargeType` (Embers=0, Rime=1, Sparks=2) and nonnegative
integer `Stacks`, default 1. Each reset grants the owner
`max(0, floor(Stacks * powerContext.Multiplier))` charges of the selected type.
Rounding happens per modifier copy. Multiple copies add through the existing
same-type charge merge; different types remain independent. Zero grants nothing.
Power scales the grant count, not the fixed 10 damage per charge. Description
formatting uses the same rounded count and powered-value highlighting.

`Unit.ResetCombatState` clears existing effects before emitting the event, so each
reset replaces the previous combat's reserves with fresh grants. PlayerUnit.Start
binds modifiers before its initial reset. Current level/location-entry and restart
paths reset combat, and map/shop transitions also reset it: charges can therefore
be visible outside battle, then be cleared and granted again on entry. This is
the existing reset boundary, not a new battle-start event. Allocating the modifier
mid-combat waits for the next reset; ordinary recalculation never refills spent
charges. Unbinding prevents future grants but leaves earned charges under their
normal attack-consumption/reset lifecycle. Direct self-effect insertion supplies
no repeat factory or source attribution, so generic effect-receipt repeats do not
multiply the grant.

Three definitions were created through the live Editor under
`Assets/Scripts/SkillTree/Modifiers/ReactMods/`, each with Stacks=1 and the matching
ChargeType:

- `CombatStartGrantsEmbers_1.asset`
- `CombatStartGrantsRime_1.asset`
- `CombatStartGrantsSparks_1.asset`

Their script GUID is `5125514bdb0058949bfeae0383167e6b`. No node is assigned.
Existing effect visual types, status icons/counts, display-name keys and registered
`embers`, `rime`, `sparks` tooltip descriptions are reused. No new tooltip asset,
database entry or effect-name key is required. Missing modifier translations use
the matching English code fallback through GameLocalization.

Added shared/English entries in **Modifiers**:

| Key | English text |
| --- | --- |
| modifier.combatStartGrantsEmbers.description | At the start of combat, gain [[0]] {embers\|Embers} charges. |
| modifier.combatStartGrantsRime.description | At the start of combat, gain [[0]] {rime\|Rime} charges. |
| modifier.combatStartGrantsSparks.description | At the start of combat, gain [[0]] {sparks\|Sparks} charges. |

Assets changed: `Assets/Localization/Modifiers Shared Data.asset` and
`Assets/Localization/Modifiers_en.asset`. ru/de translations of these three keys
are translator TODOs; no existing translations or empty locale entries were added.

**Manual Unity Editor Steps:** choose a supplied definition, set Stacks to the
desired starting amount and assign it to the intended node's modifier list. Choose
the node icon manually. To author another variant, use Create > Modifiers >
Reactive > Combat Start Grants Elemental Charges and select Charge Type/Stacks.
Existing effect-icon/glossary configuration is reused without changes by this task.

**Icon Generation Prompt** — proposed style, no image reference inspected:
Create a square painterly dark-fantasy RPG skill icon of an open silver reliquary
holding three compact clusters of stored elemental energy: glowing orange embers,
sharp icy blue frost crystals and golden electric sparks. Arrange them around one
bold centered silhouette to suggest a prepared reserve released as battle begins.
Use orange, icy blue and gold accents, dramatic rim lighting and a dark charcoal
background. Keep the composition simple, high contrast and readable at small
skill-tree icon sizes. No text, letters, numbers, logos or watermarks.

Verification: Unity CLI `recompile` / `recompile_status` targeting
`C:/UnityProjects/SkillTree` completed with `failed=false`,
`compilationFailed=false` and no compiler errors. Live `run_script` created and
checked all three definitions, their script GUID, selected type/count and the
shared/English key-ID pairs. Source review covered reset ordering, symmetric
binding cleanup, no Bind grant, stacking and matching description counts.
No tests, player build or combat playtest were performed. Actual gameplay timing
and UI appearance remain unverified.

## Temporary modifier families

| Effect | State and modifier contract |
| --- | --- |
| CriticalMomentum | Merges added stacks; applies More CritChance loss and More CritDamageBonus gain using the existing instance's per-stack coefficients |
| CriticalRegeneration | Independent timed instances adding PercentHealthRegeneration modifiers |
| BarrierSurge | Independent timed instances adding Increased BarrierRegenerationSpeed and Increased ElementalDamage; shared icon can show count and closest expiry |
| EvasiveMomentum | Independent timed instances with More Evasion loss and More CritChance gain; MaxStacks constant is three, but this effect class alone does not enforce insertion count |
| RelentlessMomentum | Merged count capped at ten; each stack adds 0.05 Increased AttackSpeed and 0.05 Increased Damage |
| BlockPowerMomentum | Unblocked received attacks grant merged stacks, capped at ten; each adds fixed 0.1 Increased BlockPower. The next successful block uses the bonus then removes every stack. No timer; cleared on combat reset. See [implementation and setup](StatsAndModifiers.md#unblocked-hits-build-block-power-momentum-2026-10-12) |
| BleedPhysicalDamageBuff | Independent timed instances adding nonnegative flat PhysicalDamage |
| Mini-game stat buffs | Replace same-type strength and refresh duration; see [mini-games](BattleMiniGames.md) |

The effect's mechanics and the trigger producing it are separate. Trace the
corresponding reactive modifier before changing gain frequency, stack caps or
removal conditions. Do not infer a complete trigger rule from a class or icon name.
All outer modifiers must be detached through the effect lifecycle; owned runtime
objects are released by the controller. See [modifier bindings](StatsAndModifiers.md).

## Next-attack and next-hit boundaries

NextAttackModifierEffect adds an outer modifier and listens to the owner's OnHit.
That marks it used; normal effect cleanup removes it. Evasion does not emit OnHit.
It can own its supplied modifier when explicitly requested by the caller.

TimedNextAttackModifierEffect keeps a source-linked rechargeable state and can
copy its charged container to an attack snapshot. It discharges on OnAttackCompleted,
not OnHit; that event also occurs for evaded attacks. Do not reuse the ordinary
next-hit consumption assumption for this class.

EvadeToMitigationCharges now grants configurable Fortification stacks on OnEvade,
using the restoration producer pattern and the shared thirty-stack cap. The old
NextHitDamageMitigation effect and its dedicated mitigation asset were removed
on 2026-10-13. See [current modifier behavior](StatsAndModifiers.md#fortification-on-evade-2026-10-13).

CyclicAilmentChanceIndicatorEffect tracks an Ignite/Chill/Overcharge chance cycle
and subscribes to OnAttackCompleted. Its source presence is checked on effect ticks.
Like other source-linked effects, runtime source removal and combat reset must
clean up subscriptions; use [effect events](../Reference/EffectApplicationEvents.md) when
building repeat reactions rather than recursively replaying generic notifications.

## Verification and sources

Suggested checks: hit versus miss consumption, several attacks between effect
ticks, source removal, same-type applications with different strengths, stack cap
enforcement in the producer, temporary modifier cleanup and maximum-HP changes.
No combat tests were run for this documentation-only pass.

Source files are under `Assets/Scripts/Battle/Effects`:

- `Assets/Scripts/Battle/Effects/Pain.cs`
- `Assets/Scripts/Battle/Effects/Vengeance.cs`
- `Assets/Scripts/Battle/Effects/Scar.cs`
- `Assets/Scripts/Battle/Effects/CriticalMomentum.cs`
- `Assets/Scripts/Battle/Effects/CriticalRegeneration.cs`
- `Assets/Scripts/Battle/Effects/BarrierSurge.cs`
- `Assets/Scripts/Battle/Effects/EvasiveMomentum.cs`
- `Assets/Scripts/Battle/Effects/RelentlessMomentum.cs`
- `Assets/Scripts/Battle/Effects/BleedPhysicalDamageBuff.cs`
- `Assets/Scripts/Battle/Effects/NextAttackModifierEffect.cs`
- `Assets/Scripts/Battle/Effects/TimedNextAttackModifierEffect.cs`
- `Assets/Scripts/Battle/Effects/FortificationEffect.cs`
- `Assets/Scripts/Battle/Effects/CyclicAilmentChanceIndicatorEffect.cs`

## Armor Plates on Barrier loss (2026-11-08)

`Assets/Scripts/SkillTree/Modifiers/ReactMods/BarrierLossGrantsArmorPlateChance.cs`
combines the per-owner `Barrier.OnBarriersLost(amount)` binding used by
`BarrierLossGrantsBarrierSurge`, the powered chance pattern used by
`BarrierRestorationGrantsAdditionalBarrierChance`, and direct `ArmorPlates(1)`
grants used by other plate sources. Its supplied definition is
`Assets/Scripts/SkillTree/Modifiers/ReactMods/BarrierLossGrantsArmorPlateChance_0.1.asset`,
with a 10% base chance. The effective chance is
`clamp01(powerContext.Scale(chance))`; power changes probability, while each
success always grants one plate.

Each lost charge receives an independent roll, so a notification for two lost
Barriers makes two rolls and can grant zero, one or two plates. Damage absorption
and successful `TryConsume` emit actual losses. Restoration, combat reset and
stat-driven maximum-count clamping do not emit this event. Each modifier copy
rolls independently. Binding or recalculation grants nothing; unbinding removes
the listener and preserves previously earned plates under their shared lifecycle.

The existing plate pool, armor per plate, received-hit consumption and combat-reset
rules remain authoritative. Damage-triggered loss is reported before
`Unit.OnGettingHit`, so the current received hit subsequently consumes one plate
from the shared pool, including newly earned plates. Direct insertion does not
provide a repeat factory or attributed source. No new event, battle-flow stage,
effect type, cap or lifetime is introduced.

Added shared/English entry in the `Modifiers` table:

| Key | English text |
| --- | --- |
| modifier.barrierLossGrantsArmorPlateChance.description | Each lost {barrier\|Barrier} has a [[0]]% chance to grant 1 {armorPlates\|Armor Plate}. |

The code fallback uses the same concise text. `barrier` and `armorPlates` already
resolve through `TooltipTerms.asset`; the existing Armor Plates display name,
status icon and tooltip are reused. No new effect-name key, tooltip description
or registration is needed. ru/de translation of the new modifier key is TODO;
existing translations are preserved and no empty entries are added.

Manual Unity Editor Steps: assign the supplied modifier definition to the intended
node or gem, adjust Chance if desired, and choose its node icon. Gameplay content
assignment and modifier-icon mapping are not part of this implementation.

Icon Generation Prompt, following the inspected `ArmorPlate.png` and
`BarrierLossGrantsBarrierSurgeIcon.png` references: Create a square painterly
fantasy RPG skill icon of a shattered cyan barrier shield releasing a single
broad silver steel armor plate into the foreground. Make the solid plate the
clear focal subject, with a compact cluster of angular blue shield shards behind
it. Bold centered silhouette, chunky angular brushwork, silver and charcoal steel,
cool cyan highlights and a restrained pale-gold spark, strong directional lighting,
dark brown-black textured background. Keep the shapes readable at small skill-tree
icon sizes. No text, letters, numbers, logos or watermarks.

Verification, 2026-11-08: source and localization/glossary references were reviewed.
`unity recompile --project-path C:/UnityProjects/SkillTree --format json` completed
with `compilationFailed: false`, zero errors and zero compiler warnings. The CLI
separately warned about the project's old Pipeline command names. After readiness,
an Editor `run_script` created the supplied definition and read back its compiled
type, Chance `0.1`, PreAttribute priority, matching script reference and 10%
description. No tests, gameplay or visual playtest were run.

## Barrier Surge on barrier loss (2026-10-03)

BarrierLossGrantsBarrierSurge subscribes through a per-owner runtime binding to
Barrier.OnBarriersLost(amount). Damage absorption and successful TryConsume emit
the actual spent count; losing N charges grants N independent stacks. Restoration,
combat reset and maximum-count clamping do not grant stacks. Default asset values
are 6 seconds, 10% increased Barrier Regeneration Speed and 15% increased
Elemental Damage per stack. Both bonuses scale with modifier power. Each stack
keeps its six-second duration and removes its own modifiers on expiry.
There is no stack cap.
Visual type BarrierSurge retains serialized ID 11 and the existing shared icon.
The modifier text describes the trigger. The linked Barrier Surge tooltip reads
the bonuses and duration from the modifier asset and applies the source node's
power when opened from its tooltip. The status icon shows the active stack's values.
Source and asset: Assets/Scripts/SkillTree/Modifiers/ReactMods/BarrierLossGrantsBarrierSurge.
Compilation verification is separate from a Unity playtest.

Verification for this change: MSBuild.exe Assembly-CSharp.csproj /t:Build /p:Configuration=Debug /v:minimal /nologo succeeded. The generated project source path was temporarily updated for the rename and restored afterward. Existing dependency conflicts, deprecated Unity APIs and unrelated analyzer warnings remain. No tests or Unity playtest were run.

Localization: Modifiers / modifier.barrierLossGrantsBarrierSurge.description; Descriptions / description.barrierSurge1, description.barrierSurge2 and effect.BarrierSurge.name. English entries are updated; existing ru/de translations are preserved and require translator updates for these keys. No empty locale entries were added.

## Critical Charge (2026-10-04)

`NonCriticalHitsGrantCriticalCharge` binds/unbinds `Unit.OnNonCrit`, granting one
`CriticalCharge` per landed non-critical attack per modifier copy. Blocked and
fully absorbed hits count; evasion returns before this event. The merged buff has
three charges maximum and a shared four-second combat timer. Every application,
including at the cap, refreshes that timer. Values are fixed and do not scale with
node power. Recalculation rebuilds the subscription without clearing earned charges;
normal effect expiry and combat reset clear the buff.

After the critical roll, `AttackProcessor` calls `CriticalCharge.ApplyCriticalCharge`
once, regardless of modifier copies. A critical hit gains Added CritDamageBonus of
0.15 per charge in its own attack snapshot. All charges are removed immediately,
before damage and reactive callbacks, preventing nested attacks from spending them
again. Damage calculation refreshes CritDamageBonus using normal stat arithmetic;
Increased/More modifiers and multi-critical layers retain their existing behavior.
Misses neither grant nor consume charges. DoT does not enter this attack hook.
Existing analogues are RelentlessMomentum (merged count and non-crit runtime event
pattern) and Vengeance (attack-snapshot resource spending).

`EffectVisualType.CriticalCharge = 28` preserves previous serialized enum values.
The effect exposes charge count and timer progress. Its Descriptions tooltip asset
is registered as `criticalCharge` in TooltipTerms, as explicitly requested by the
owner. The fallback uses the same English text when no active tooltip database is
available. The status sprite and modifier icon require manual Editor assignment;
node wiring is not included.

Localization added: Modifiers / `modifier.nonCriticalHitsGrantCriticalCharge.description`
= `Non-critical hits grant a charge of {criticalCharge|Critical Charge}.`
Descriptions / `effect.criticalCharge.name` = `Critical Charge`; and
`effect.criticalCharge.description` = `Critical hits consume all charges, gaining +15% Critical Damage Bonus per charge. Lasts 4 seconds. Maximum 3 charges. Gaining a charge refreshes the duration.`
Russian/German keys are translator TODOs; existing locale tables are unchanged.

Source: `Assets/Scripts/Battle/Effects/CriticalCharge.cs`,
`Assets/Scripts/Battle/AttackProcessor.cs` and
`Assets/Scripts/SkillTree/Modifiers/ReactMods/NonCriticalHitsGrantCriticalCharge.cs`.
Modifier asset is beside its script; tooltip asset is
`Assets/Scripts/TooltipSystem/Descriptions/CriticalCharge.asset`.
Verification: installed Visual Studio Roslyn `csc.exe @Temp/CriticalChargeCompile.rsp`
compiled gameplay sources against Unity/project references with exit 0. Existing
warnings remain; none named the new classes. Localization IDs and script/tooltip
GUID references were checked. No tests, player build or gameplay playtest ran.

## Pain received stat (2026-10-12)

`PainReceived` replaces PainReceivedMultiplier at the same stable ID 94.
It is the fraction of actual attack HP loss converted to Pain, using ordinary
Added/Increased/More arithmetic. Two Added 0.05 contributions and Increased 0.2
produce 0.12: losing 100 HP grants 12 Pain, or 24 while on low life. Negative
final conversion is floored at zero. No stat yields zero gain; the owner will
remove the old innate Added 1 manually (it now means 100% conversion).

Unit.ReceiveDamage grants Pain after OnGettingHit and before OnHealthDamageTaken,
only for positive actual HP loss. Pain.CalculateGainFromHealthLost preserves the
existing low-life doubling. No reactive producer bindings remain. Pain.OnApply
and OnStack receive already computed amounts and never multiply them again;
stored Pain is unaffected by stat changes. DoT still bypasses this receipt path.
Pain consumption continues to notify Scar producers with the full stored amount.

DamageTakenAsPain.cs and its metadata were removed. All five definitions migrated
to BaseModifier / Added / PainReceived under
`Assets/Scripts/SkillTree/Modifiers/BaseModifiers/AddedPainReceived_*.asset`,
retaining their GUIDs and authored values so every node reference still resolves.
Suffixes are 0.02, 0.04, 0.05, 0.1 and 0.12; the last historically stores 0.1,
which was preserved rather than retuned. IncreasedPainReceived_0.2 is unchanged.
The existing parity fixture now constructs an ordinary Added PainReceived modifier;
it was not run. Node links, icons and positions were not changed.

Shared/English Modifiers entries have prefix `modifier.container.` and suffix
`.PainReceived`:
- added: `[[0]] {pain|Pain} gained` (percent formatting produces +X%)
- increased: `[[0]]% increased {pain|Pain} gained`
- decreased: `[[0]]% decreased {pain|Pain} gained`
- more: `[[0]]% more {pain|Pain} gained`
- less: `[[0]]% less {pain|Pain} gained`
- none: `You cannot gain {pain|Pain}`

IDs were retained while renaming the keys. English fallbacks match these texts.
ru/de translations remain TODOs; no empty entries or new effect-name keys added.
Existing pain glossary term and status presentation are reused. Old translated
DamageTakenAsPain localization entries remain unused to preserve translations.

Verification: dotnet build Assembly-CSharp.csproj --no-restore -v:minimal -m:1
-p:BuildProjectReferences=false with CustomBeforeMicrosoftCommonTargets set to
Temp/MorePainCompile.targets passed with zero errors and five existing dependency/
TutorialEventAdapter warnings. The target excludes deleted sources still present
in the generated project. Asset GUID/value/reference checks and scoped whitespace
checks were performed. No tests, player build or runtime playtest performed.
