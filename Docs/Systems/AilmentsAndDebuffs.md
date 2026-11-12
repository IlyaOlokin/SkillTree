# Ailments and attack debuffs

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Combat pipeline](CombatAndEffects.md) · [Defences](DefencesAndResources.md)

Status: **source-reviewed, 2026-09-28**. Covers Bleed, Ignite, Chill/Freeze,
Overcharge, Sunder, Distract, Expose and incoming ailment absorption. This is not
an exhaustive catalog of buffs, reactive tree modifiers or mini-game effects.
No Unity playtest was run. Runtime support does not override the
[skill-tree authoring restrictions](../SkillTree/SkillTreeFillingGuide.md).

Presentation update, 2026-10-11: the shared Unit visual now renders application
and presence for Ignite, Chill, Freeze, Overcharge and per-instance Bleed sources.
See [ailment rendering](../Reference/AilmentVisualRendering.md) for geometry,
event ownership, authoring controls and scoped render/compilation evidence.
This does not change the gameplay rules below.

Classification clarification, 2026-11-05: Freeze counts as an ailment for the
[no-ailments conditional modifier](StatsAndModifiers.md#modifier-while-free-of-ailments-2026-11-05).
The existing unique-ailment attack modifier also recognizes Freeze, grouping it
with Chill as one family. The English glossary now lists Freeze among ailments
and identifies it explicitly in the Freeze tooltip. Its damage-based application
chance paragraph names only Bleed, Ignite, Chill and Overcharge, preserving
Freeze's separate application rules. See the
[localized text record](Localization.md#freeze-ailment-wording-2026-11-05).

Chance/Power migration, 2026-11-05: Bleed, Ignite, Chill and Overcharge consume
their full final Chance and Power stats directly. Every unit receives one Added
`AilmentChance` and one Added `AilmentPower` as its baseline; group expansion
supplies the corresponding baseline to each of the four ailments. Content bonuses
use Increased or More instead of Added. See the
[stat contract](StatsAndModifiers.md#ailment-chance-and-power-baseline-2026-11-05)
and [current authoring override](../SkillTree/SkillTreeFillingGuide.md#ailment-chance-and-power-owner-override-2026-11-05).
Sunder, Distract and Expose retain their separate flat-chance and power rules.

## Shared application boundary

The attack processor tries effects after armor, resistance, mystic negation and
per-type mitigation, but **before block, barrier and HP receipt**. Thus damage
used for their initial chance/power is not final HP lost. The Freeze check runs
after damage receipt and uses the recorded HP damage.

For ordinary Bleed/Ignite/Chill/Overcharge application, the matching physical,
fire, cold or lightning component must be positive. The chance comparison is:

`random(0, 1) < matchingDamage / defenderMaximumHealth * matchingChanceStat`

The chance stat defaults to one and scales a damage-derived ratio; it is not an independent flat
chance. These paths do not explicitly clamp that ratio. Suppression exits before
application. Payload redirection can put the effect on the attacker, but the
ratio still uses the original defender's HP. Overcharge avoidance also checks
the original defender before redirection.

The four ailments consult `AilmentAbsorption` on the eventual recipient after
their roll (and Overcharge avoidance). Bleed additionally has a guaranteed path,
which still requires positive physical damage and checks absorption. The inspected
Ignite, Chill and Overcharge application methods do not consult a guaranteed flag.

For source/recipient events, factories and safe bonus copies, use the
[effect application contract](../Reference/EffectApplicationEvents.md). Generic accepted-effect
events and semantic `OnAilmentApplied`/`OnBleedApplied` events are distinct.

## Damage-over-time pools

| Property | Bleed | Ignite |
| --- | --- | --- |
| Initial damage | `physicalDamage * 0.3 * BleedPower * (1 - min(1, BleedMitigation))`, bounded at zero | `baseDamage * 0.3 * IgnitePower * (1 - min(1, IgniteMitigation))` |
| Lifetime | Five seconds per instance | Until remaining damage is exhausted |
| Multiple applications | Separate instances (`IsStackable = false`) | Add damage to one existing pool (`IsStackable = true`) |
| Tick | Initial pool / five seconds, capped by remaining damage/lifetime | 40% of the remaining pool per second; below one remaining damage, requests one damage per second |
| Burst | Removes and deals a clamped fraction of remaining damage | Removes and deals a clamped fraction of remaining damage |

Ignite normally uses fire damage as its base. A payload option also includes
lightning in the damage pool, while the chance and positive-damage gate still use
fire only. Both mitigation stats have an upper bound of one here but no lower
bound: negative protection increases the pool.

Bleed settles any floating-point remainder on its last tick. A burst consumes
existing damage rather than adding a second copy. `TryMergeStacks` merges **all**
current Bleed instances once the count reaches the threshold, multiplies their
remaining sum by `1 + max(0, moreDamage)`, and starts a fresh five-second instance.
That internal merge does not supply a source for application events.

Ignite drains a fraction of its remaining pool, so its usual tick rate declines
over time; it is not uniform damage over a fixed duration. Bursts and ticks cannot
deal more than its positive remaining pool. Both effects call `ReceiveDoT`, whose
resource and event boundaries are described in [defences](DefencesAndResources.md).

## Chill and Freeze

Chill supplies an `Increased AttackSpeed` modifier of
`-0.2 * ChillPower`. Additional payload modifiers are scaled by the same
power. Duration is `max(0, 3 * (1 - recipientChillDurationReduction))` seconds.
Reapplication preserves the longer remaining duration but replaces modifier values
with the newest Chill, even when the new effect is weaker. Removal releases its
outer modifiers.

Duration reduction of 100% or more prevents Chill. `CanApply` also rejects
zero-duration repeat snapshots. AilmentGuard expansion contributes to this
protection. Negative protection extends Chill duration. See the original
[duration fix](../Reference/StatTypeFixes20261017.md).

A successful Chill roll can cause Freeze when the hit deals **more than 40%** of
the original defender's maximum HP as actual HP damage across all damage types.
Freeze applies to the stored effect target, including when the Chill payload was
redirected. With positive Chill duration, ailment absorption is checked before
block. A qualifying hit replaces the Chill it applied with Freeze and saves the
Chill snapshot. With zero Chill duration, the roll only records a Freeze
candidate. After damage receipt, a qualifying hit checks ailment absorption on
the effect target and applies Freeze without a Chill snapshot if the effect gets
through. Only that successful Freeze emits an ailment-applied notification on
the zero-duration path.

Freeze runs its own two-second timer, applies `More AttackSpeed = -1`, and is also
checked explicitly by the attacker suppression logic. Reapplication extends the
timer to at least the new timer. A new Chill upgrade replaces the stored Chill
factory. A Freeze application without a snapshot preserves any factory already
stored.
On natural expiry it reapplies the saved Chill snapshot, if any, without a source
argument. Forced removal does not reapply Chill. The saved snapshot uses its
original duration, not the remaining duration just before Freeze.

The [Freeze retaliation modifier](StatsAndModifiers.md#freeze-retaliation-2026-11-04)
can directly Freeze a received hit's attacker. It uses a base 5% chance scaled by
the hit recipient's Chill Chance and source power, independently of damage. It
checks the attacker's AilmentAbsorption and attributes application to the recipient
of the hit. Direct Freeze creates no Chill snapshot and does not require Chill or
its HP-damage threshold. Existing Freeze status visuals and timers are reused.
This path was compiled and its modifier/gem assets were inspected on 2026-11-04;
combat interactions were not playtested.

An applicable [Freeze Immunity modifier](StatsAndModifiers.md#freeze-immunity-2026-11-12)
rejects incoming Freeze, including refreshes and repeated applications. For
attack-driven Freeze, the immunity check uses the stored effect target and runs
before a Chill would be removed or an absorption charge would be spent on Freeze.
Chill can still apply and use Ailment Absorption as usual. A Freeze already on the
unit expires on its original timer.

## Overcharge

Overcharge lives on the **defender** and boosts the attack hitting that defender.
At the next attack that passes evasion, the processor applies every existing
Overcharge instance to the incoming attack snapshot:

- `More Damage = 0.1 * applicationOverchargePower`.
- `More CritDamageBonus = 0.2 * applicationOverchargePower`.

These are separate More modifiers per instance, with the stat arithmetic described
in [stats and modifiers](StatsAndModifiers.md). Instances are queued for consumption
at the attack's consumption boundary. They are not a periodic lightning DoT, nor
a buff to the afflicted unit's outgoing attack. New Overcharge applied later in
the same attack remains for a subsequent hit. An evaded attack never reaches this
consumption path. Independent instances share an icon count.

## Sunder, Distract and Expose

These use a flat `clamp01(matchingChance)` roll, or their payload's guaranteed path.
They do not require a positive matching damage component and do not consult
`AilmentAbsorption`. All last five seconds and merge by extending remaining time
to the larger duration while replacing strength with the newest application.

| Effect | Increased modifier | Base value |
| --- | --- | --- |
| Sunder | Armor | -0.2 |
| Distract | Accuracy | -0.2 |
| Expose | AilmentGuard | -0.3 |

The applied value is `base * max(0, 1 + matchingPower) * (1 - clamp01(recipientMitigation))`.
These change an Increased bucket; they are not independent final-stat multipliers.
Sunder and Expose also carry extra payload modifiers. Distract can reduce attack
progress by a payload value clamped to 0..1, but only when the effect remains on
the original defender. Repeated-effect factories alone do not reproduce that
separate application-side action.

Sunder does not retroactively change armor mitigation already calculated for its
triggering hit. Likewise Expose is attempted after the four main ailments; do not
assume it changes their already-resolved chance or protection on that hit.

## Ailment absorption

`AilmentAbsorption` is a rechargeable effect tied to a collected source modifier.
With a positive cooldown it starts uncharged, becomes charged through effect
ticks, absorbs one incoming ailment and starts its cooldown again. Zero cooldown
charges immediately, including immediately after absorption. Reapplication updates
the source/cooldown, preserves a charged state, and shortens an uncharged remaining
wait if needed. Its tick marks it for removal when its source is no longer collected.

The check lives in the four ailments' application methods, not in generic
`EffectController.AddEffect`. Direct additions and bonus copies therefore do not
automatically roll avoidance or consume absorption again. This differs from the
signed mystic damage resource described in [defences](DefencesAndResources.md).

## Verification and source entry points

Recommended checks: chance at low/high damage ratios; suppression/redirection;
pre-block application; repeated applications with weaker strength; expiry during
large ticks; Bleed burst/merge conservation; Ignite draining; Overcharge on miss,
hit and blocked hit; exactly 40% versus greater-than-40% Freeze; forced removal;
negative Chill duration; absorption charge, recharge and source removal.

The existing `Tests/CombatRegression/Program.cs` checks Bleed timing, burst/merge
and effect lifecycle cases with stubs. It is not full ailment integration coverage.
`dotnet run --project Tests/CombatRegression` was not run for this documentation pass.

- `Assets/Scripts/Battle/AttackProcessor.cs`
- `Assets/Scripts/Battle/AttackEffectPayload.cs`
- `Assets/Scripts/Battle/Effects/Bleed.cs`
- `Assets/Scripts/Battle/Effects/Ignite.cs`
- `Assets/Scripts/Battle/Effects/Chill.cs`
- `Assets/Scripts/Battle/Effects/Freeze.cs`
- `Assets/Scripts/Battle/Effects/Overcharge.cs`
- `Assets/Scripts/Battle/Effects/Sunder.cs`
- `Assets/Scripts/Battle/Effects/Distract.cs`
- `Assets/Scripts/Battle/Effects/Expose.cs`
- `Assets/Scripts/Battle/Effects/AilmentAbsorption.cs`
- `Assets/Scripts/Battle/Effects/EffectController.cs`

## Bleed healing conversion (2026-10-04)

With a collected `BleedHealsInsteadOfDamage` on the recipient, new Bleed pools
ignore Bleed Mitigation. Ticks and bursts consume the remaining pool as normal
but call `Health.TakeHeal` instead of `ReceiveDoT`. Healing Received and maximum
Health apply; over-healing still consumes the pool. The initial pool is a snapshot,
while conversion is checked at payment time; changes to collected modifiers do
not recalculate existing pools. Merge and incoming ailment absorption retain
existing behavior. Copies and node power do not amplify conversion. The existing
Bleed status icon remains; no separate healing status is added.
See [modifier implementation and manual setup](StatsAndModifiers.md#bleed-heals-instead-of-damage-2026-10-04)
for localization, the supplied asset and verification limits.
