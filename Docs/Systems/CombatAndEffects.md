# Combat and Effects

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Stats and modifiers](StatsAndModifiers.md)

Status: **source-reviewed, 2026-09-27**. Scope: combat scheduling, attack ordering,
damage-receipt boundaries and effect lifecycle. Companion pages now cover
[defences and resources](DefencesAndResources.md), [ailments](AilmentsAndDebuffs.md)
and [enemy generation](LocationsAndEnemies.md); navigation and receipt wording
were updated on 2026-09-28.
No Unity playtest was performed for this pass.

Companion references cover [reactive buffs and stored attack resources](ReactiveCombatEffects.md)
and [mini-game reward effects](BattleMiniGames.md).

## Combat clock

`BattleTickSystem` runs explicit phases for registered combat participants:

| Phase | `Unit` work |
| --- | --- |
| `Mods` | Process pending modifier recalculation |
| `Resources` | Tick health, barrier and mystic health |
| `Effects` | Tick active effects |
| `Actions` | Advance attacks |

Each phase visits the registered participants before the next phase begins.
Code defaults are a `1/60` second step, unscaled time, speed multiplier `1`, and
at most eight ticks per frame; serialized scene values can override these defaults.
Unprocessed time remains in the accumulator. Registration changes during a tick
are deferred until the tick finishes.

During [battle entrances](LocationsAndEnemies.md#death-wave-clear-and-completion),
moving units still process pending modifier changes. Their resources, effects
and attacks wait for activation. The incoming enemies become selectable when
the wave is ready.

`Pause`/`Resume` control the ordinary pause flag. `AcquirePause(owner)` and
`ReleasePause(owner)` provide independent modal locks; `Resume` cannot remove
another owner's lock. Because the clock can use unscaled time, setting
`Time.timeScale = 0` alone is not a reliable combat pause. See the
[tutorial guide](../Tutorials/README.md) for its pause integration.

### Battle playback controls (2026-10-13)

MainScene's BattleRoot has speed and pause buttons below Map, authored in the
scene and bound by `BattlePlaybackControls`. The speed label and cream playback
icon sit over transparent raycast Images that preserve their full hit areas.
Speed cycles 1x → 2x → 4x → 1x
through `BattleTickSystem.SpeedMultiplier`; it does not change `Time.timeScale`,
the fixed tick duration or noncombat clocks. The existing eight-tick frame budget
still applies, so low frame rates can accumulate simulation backlog at 4x.
The speed is instance state, without profile persistence.

Pause toggles the clock's ordinary Pause/Resume flag, shared with the P shortcut.
The controller switches between authored sprites for the next action. Pause
bars appear while running and a play triangle appears while paused. Independent
pause owners disable this button so it cannot release tutorial/modal locks.
Map/shop/death/completion flow retains ownership
of its existing pause calls. The controller does not reset speed when hidden.

[Mini-game spawning and triggered cooldowns](BattleMiniGames.md#definition-availability-and-spawning)
use the simulation clock. Activator lifetimes keep their real-time duration at
every battle speed. Open mini-games hold their own combat pause.

In the initial playback verification on 2026-10-13, Unity CLI recompile completed
without compilation errors. Direct Edit Mode callback checks produced 2/4/1 speeds,
paused/running states and preserved a modal owner's pause and Time.timeScale. An
isolated render of the three authored buttons was inspected. Full combat interaction
in Play Mode was not exercised.

## Attack scheduling and target ownership


`Attacker` accumulates attack progress using calculated attack speed. One full
cycle requires progress `1`; extra attack moments can trigger within a cycle.
The loop is bounded to 128 cycles per tick and retains accumulated progress.
External progress locks block `ModifyAttackProgress`, not ordinary clock advancement.
`Unit.OnHitEvaded` applies the owner's final `AttackProgressOnEvade` value before
OnEvade listeners, using that same API. See [stat and asset details](StatsAndModifiers.md#attack-progress-on-evade-2026-10-17).
`Unit.OnCritLanded` likewise applies `AttackProgressOnCrit` before OnCrit listeners,
once per critical attack after damage receipt, including blocked critical hits.
See [Crit migration and description templates](StatsAndModifiers.md#attack-progress-descriptions-and-crit-migration-2026-10-17).
The existing enemy-death notification grants the active living player
`AttackProgressOnKill` through the same API, including damage-over-time kills.
The bonus carries across waves on the same stage. Automatic stage progression
disables the player during the transition and clears attack progress at the
offscreen reset. See [Attack Progress on Kill](StatsAndModifiers.md#attack-progress-on-kill).
The current suppression check prevents attacking while the owner has Freeze.

`AttackResolver` provides the player's current enemy target. `Attacker` resolves
that target before attack-start callbacks, so a selection change during those
callbacks affects subsequent attacks. The processor also resolves dynamic target
providers once when called directly.

The normal attacker path emits `OnAttack`, copies the owner's stat buckets into
a reusable attack snapshot, resets `DamageInfo`, processes the attack, and then
emits `OnAttackCompleted`. Do not retain the mutable `DamageInfo` object as a
permanent historical record: the attacker reuses it.

### Attack presentation notifications (2026-11-18)

`Attacker.OnAttackPresentation` supplies an immutable `AttackPresentation` with
the resolved target, hand and scheduled progress moment immediately before the
existing `Unit.OnAttack` notification. Ordinary attacks, including a deferred
lethal strike that actually resolves as an attack, use the main hand at `1.0`.
The existing Dual Wielding runtime binding tags its extra attack at `0.8` as
offhand; other extra attacks keep the main-hand default unless explicitly tagged.
This metadata does not change attack thresholds, damage timing, callback order
within the gameplay pipeline or the existing once-per-cycle extra-attack tracking.

`GetPreparationState()` is a read-only snapshot of progress, the next pending
moment for each hand, hard-reset version, suppression, lethal-strike deferral and
owner/target eligibility. Already-triggered extra moments are excluded, including
after a progress reduction; an absent offhand moment is `-1`. The ordinary main
moment remains `1.0` unless an earlier pending main-hand extra attack takes
precedence. Suppression and lethal-strike deferral are separate flags from
`CanPrepare`, which checks combat-active owner and target eligibility.

`OnAttackProgressChanged` distinguishes tick completion, external modification,
cycle consumption, hard reset and schedule changes. Tick notifications follow
the complete attacker tick; external-modification notifications follow any
synchronous extra attacks and their callbacks. Consumers read the current
snapshot and use the actual attack notification to identify a strike rather
than infer it from final progress. With a preparation window of `0.2`, ordinary
windup covers `0.8` to `1.0`; Dual Wielding adds offhand windup from `0.6` to `0.8`.
See [combat presentation](../Reference/CombatPresentation.md) for authored visuals,
animation ownership and integration details.

## Attack pipeline

The following order is taken from `AttackProcessor.HandleAttack`:

1. Resolve the defender and create `AttackContext`.
2. Apply `OnAttack` modifiers that opt into `RunsBeforeEvasion`, recalculate the
   attack snapshot's Accuracy, and use it to check evasion. On an evade, consume
   the attacker's Pain and Vengeance before notifying defender evade and attacker
   miss, then stop.
3. Notify attacker `OnHit`; apply Overcharge, Pain and Vengeance attack effects,
   then the remaining attacker `OnAttack`-priority modifiers.
4. Recalculate critical chance, roll critical layers, then apply attacker
   `AfterCriticalHit` modifiers.
5. Calculate damage from the attack snapshot, including critical damage.
6. Apply defender `IncomingPreMitigation` modifiers and recalculate any
   attack-local defensive snapshot they populate.
7. Apply elemental-to-physical conversion, armor, resistance, mystic negation
   and per-type damage mitigation using that snapshot when present.
8. Apply defender `OnGettingHit`-priority modifiers.
9. Attempt Bleed, Ignite, Chill, Overcharge, Sunder, Distract and Expose application.
10. Check block; a block notifies the defender and invokes parry handling.
11. Call defender `ReceiveDamage`.
12. Resolve the [Freeze candidate](AilmentsAndDebuffs.md#chill-and-freeze) against
    actual HP damage, resolve queued successful-hit actions, apply lifesteal and
    emit attacker crit/non-crit notification.
13. Call `DamageDealt` (currently an empty hook), consume queued effects and finish.

`RunAfterCurrentAttack` defers actions until the outermost processor invocation
finishes. This is distinct from `AttackContext`'s successful-hit actions and effect
consumption queues. Choose the boundary required by the mechanic.

The sequence is implementation behavior, not permission to enable unfinished
content. In particular, existing Freeze behavior does not override tree-authoring
restrictions in the [filling guide](../SkillTree/SkillTreeFillingGuide.md).

### Defence against incoming Crits (2026-11-10)

`ModifierContainerAgainstCriticalHits` uses the existing
`IncomingPreMitigation` phase to add one powered defensive contribution per
critical attack. `AttackContext` owns a lazy defender-stat copy; contributions
are combined and recalculated before mitigation. Armor, resistance, mystic
negation, damage conversion/mitigation, block and parry use this copy when
present, while persistent unit stats remain unchanged. The snapshot ends with
the attack and does not grant a subsequent buff.

Evasion precedes the critical roll; barrier absorption and ailment guards keep
their existing stat sources. Those stats and other unsupported containers are
rejected by this modifier. Multiple critical layers do not multiply its reward.
Noncritical attacks and DoT receive no bonus. See the
[supported stats and authoring details](StatsAndModifiers.md#defensive-modifier-container-against-incoming-crits-2026-11-10).
On 2026-11-10, Unity CLI `recompile` reported scripts up to date with no compiler
errors, and live `eval_file` loaded the new type and created/read back its
definition. No gameplay playtest was performed.

## Events that are easy to confuse

| Event or phase | Meaning |
| --- | --- |
| `Unit.OnAttack` | Attack-start callback, before the normal attacker copies the snapshot |
| `ModifierPriority.OnAttack` | Attack modifier phase after evasion has failed; `RunsBeforeEvasion` opt-ins run once before the hit check instead |
| `Unit.OnHit` | Evasion failed; damage has not yet been calculated or applied |
| `Unit.OnEvadePresentation` | Supplies the evaded attack and its casting hand to the defender's dodge animation and weapon effect |
| `ModifierPriority.OnGettingHit` | Defender modifier phase after mitigation, before ailments and block |
| `Unit.OnHitPresentation` | Starts hit visuals after the barrier and before mystic absorption and HP loss, with the attack's pre-defence damage available for the palette |
| `Unit.OnGettingHit` | Damage-receipt callback after barrier, mystic and health processing |
| `Unit.OnHealthDamageTaken` | Receipt caused positive actual HP loss |
| `Unit.OnAttackCompleted` | Normal attacker callback after the processor returns, including an evaded attack |

Do not equate a hit notification with positive HP loss. Effects are attempted
before block in the current pipeline, so blocking is not a blanket cancellation
of all on-hit or ailment behavior.

## Attack hit visuals (2026-11-05)

`UnitVisual` handles the defender's `OnHitPresentation` while the target is
still active. For an unblocked hit with positive damage after the barrier,
`UnitVisualHitEffectController` spawns the weapon effect at 70% of its prefab
scale. The impact samples a point in an ellipse centered on the defender, with
radii equal to 40% of the renderer's horizontal and vertical extents.
The weapon graphs simulate in local space so the scale applies to particle
size and travel. A killing blow still plays at its chosen point after the
defender disappears. The controller selects `SwordHit`, `StaffHit`
for all three elemental staves, or `HammerHit`, with the configured generic fallback.
The prefabs are under `Assets/Prefabs/Visual`; their graphs are under
`Assets/Shaders/AttacksVFX`. The sword's `Blink` particle lasts 0.28 seconds
on both hits and misses.

Blocks and parries use `OnBlockResolved` to queue the same weapon effect at the
raised shield's center when the shield begins its impact animation. Full blocks
and parries still show contact. Damage that gets through can still flash the
defender's body. The effect keeps the incoming damage palette, and a staff
tracer runs from its casting hand toward the shield.

On an evade, the same weapon prefab plays just beyond the side of the defender
opposite its dodge. The dodge animation supplies the world-space direction from
the displayed pose to its destination. The burst keeps the usual scale and
varies along the edge. Its damage layers and color come from the prepared
attack's recalculated damage stats. Evasion resolves before crit and
hit-dependent modifiers. A staff tracer follows the casting hand to the
displaced burst.

The staff impact also draws a directional streak from the casting hand. The
receipt carries the hand selected by the attacker, including Dual Wielding.
See [combat presentation](../Reference/CombatPresentation.md#weapon-motion-and-hit-reactions-2026-11-19)
for endpoints, sorting and timing.

Each positive component of the attack's pre-defence damage enables its
matching exposed VFX bool: `Physical`, `Fire`, `Cold`, `Lightning`, `Light` or
`Darkness`. For a hit, the processor takes the snapshot after attacker-side
modifiers and crit calculation and before defender-side modifiers, damage
conversion, mitigation, block and barrier absorption.
The independent elemental layers can coexist with the weapon hit. The
serialized name `DominantBaseDamageType` is retained for compatibility, but the
palette now compares all six positive damage components. Codes are 0 for no
positive damage, 1 Physical, 2 Fire, 3 Cold, 4 Lightning, 5 Light and 6 Darkness.
The largest component tints the base weapon hit and the hammer shockwave. Equal
values retain the earlier type in that order. Extra elemental layers still use
their own flags, so a smaller mystic component adds its layer without replacing
the dominant base tint. The initial Light/Darkness pass omitted those two types
from the selection, graph switches and shockwave palette; the follow-up corrected
all three parts rather than treating that omission as intended behavior.

The equipped weapon uses the same palette and ordering, skipping Physical.
Both hands show the strongest positive nonphysical damage stat of the owner
on equip and stat refresh. A purely physical weapon keeps its neutral, unlit engraving.
See [weapon inlays](../Reference/CombatPresentation.md#weapon-inlays) for art and color controls.

Light and Darkness are authored in each weapon graph and use the existing
`LightColor` and `DarknessColor` properties and painterly hit shader. Their burst
activation slots are linked to the corresponding bools:

- `Light Radiant Rays`: outward golden streaks using `SwordHit1`.
- `Light Expanding Halo`: a short expanding `LightHaloSoft` layer. Its radial
  alpha peaks at the middle of the ring's thickness and falls smoothly to zero
  toward both edges. The authored PNG uses a smoothstep feather, uncompressed
  alpha, bilinear filtering and mipmaps; `_PaintStrength` is zero for this output
  to preserve the continuous alpha gradient.
- `Darkness Inward Motes`: inward-moving `Smoke2` particles.
- `Darkness Contracting Aura`: a shrinking `MagicAura` layer.
- `Darkness Rift Shards`: five short outward streaks using `SwordHit2`, giving
  Darkness a sharp impact accent in addition to the smoke.

Light keeps the existing golden palette `(1, 0.68, 0.342)`. Darkness now uses the
brighter HDR violet `(1.15, 0.22, 2.2)` in all three graphs and the hammer shader.
The shader exposes matching `_LightColor` and `_DarknessColor` defaults; graph
switches connect codes 5 and 6 to the corresponding exposed color parameters.

Each output explicitly binds the shared color and alpha attribute readers to
`_ParticleTint` and `_ParticleOpacity`. Setting particle color/alpha blocks alone
does not supply those custom shader inputs. Keep these links when duplicating a
system. The added particles live for at most 0.6 seconds. The existing
`AutoDestroyVisualEffect` owns the complete hit instance, including the new
particle systems; its controller-configured one-second fallback remains in effect.
There is no new gameplay effect, status icon, tooltip or localization entry.

Verification on 2026-11-05: `unity command recompile` followed by
`recompile_status` reported completion with `failed: false`. The temporary
`run_script` refinement command reported successful compilation for all three
VFX graphs. A subsequent isolated empty Play Mode scene instantiated the actual
SwordHit, StaffHit and HammerHit prefabs in five variants: Physical, Physical
with a smaller Light/Darkness component, and dominant Light/Darkness. The current
controller's private selection and flag-transfer methods processed synthetic
receipt payloads. All fifteen selections matched the expected codes, including
5/6 on the VFX and the hammer's material property block; pure Light and Darkness
also selected 5 and 6. Two captured phases were inspected for the soft halo,
shards and golden/violet base tint. All instances reported live particles and
were not culled. This is prefab/payload evidence, not a full combat-event replay.
No player build, regression suite or target-device performance check was run.
The console contained a Pipeline `editor status` command-discovery error, with
no new changed-code, VFX or shader error during this capture. The capture helper
detached its render target before release; the earlier helper's cleanup diagnostic
did not recur. Temporary scenes and Play Mode settings were restored.

## Damage and resource boundaries

`DamageCalculator` reads typed damage values from the snapshot. Critical damage
uses `1 + CritDamageBonus × CriticalLayerCount`. Normal crits have zero or one
layer. When multi-crit is enabled, positive chance supplies whole guaranteed
layers plus a roll for the fractional remainder.

`Unit.ReceiveDamage` consumes up to five live Fortification stacks on a hit,
including a fully blocked or parried hit, down to the minimum stack floor. It
then processes barrier damage, converts mystic damage into
absorption, then applies health damage. It measures actual health lost for
`OnHealthDamageTaken`. More precisely, this is the positive HP delta, which can
include overkill because Health permits negative HP. It is not capped to remaining
living HP. These stages mutate the received damage object.

The implemented [combat log](../Reference/CombatLogPlan.md#implementation-record)
now observes actual stage outputs and publishes an immutable completed attack
through AttackProcessor.OnAttackResolved, including evasion. Its scene-owned
service retains ten player-involved attacks. Health receipt values are captured
before callbacks, so synchronous wave/reset cleanup does not overwrite the killing
record. Mystic components, deferral and overkill remain separate internally;
overkill and living HP removed are not shown in the UI. During processor execution,
accepted status-visible effect applications on either participant are captured
after application/stacking, including repeats and self-buffs. Nested attacks own
their own capture. Hidden service effects, rejected attempts and applications
outside that scope do not appear. Observation does not change gameplay
arithmetic/event ordering; DoT and debt ticks are not logged.

`ReceiveDoT` calls health damage with `displayDamage = false`, without consuming
Fortification stacks; it does not run
the normal attack pipeline, barrier receipt or hit callbacks. Inspect the specific
effect and `Health` implementation before extending DoT mitigation behavior.
See [resource formulas](DefencesAndResources.md) and
[ailment damage pools](AilmentsAndDebuffs.md#damage-over-time-pools) for details.

Fortification grants one aggregate Added DamageMitigation modifier (1% per stack)
through the normal deferred stat recalculation. AttackProcessor applies the
resulting per-type mitigation before ailments and block, before stack consumption
in ReceiveDamage. It does not reduce existing DoT pools on each tick.

## Effect lifecycle and stacking

### Deferred attack HP damage (2026-10-03)

`Unit.OnBeforeAttackHealthDamage` receives a mutable copy of the attack damage after
barrier receipt and mystic absorption, immediately before `Health.TakeDamage`.
It leaves the original post-defence attack payload intact for source-side reactions.
`HealthDamageTaken` and `OnHealthDamageTaken` measure immediate HP loss only.
`ReceiveDoT` does not enter this stage.

`DeferredAttackDamageModifier` follows the per-owner delegate-binding pattern of
DamageTakenAsPain, but uses this new pre-HP stage. It moves a powered fraction
(clamped to 0..1, default 0.30) of positive physical/fire/cold/lightning damage into
an independent `DamageDebtEffect`. Duration is configurable, at least 0.01 seconds,
default 5, and does not scale with node power. Light/darkness absorption is unchanged.
Multiple copies process remaining immediate damage in subscription order: two
unpowered 30% copies defer 51% in total, not 60%. Their deadlines stay independent.

Each debt pays at its original damage divided by its original duration. The existing
effect controller caps the final tick to remaining lifetime. Payments call
`Health.TakeDamage` directly with their original damage types: no repeat mitigation,
barrier consumption, new debt, attack hit events or Pain gain. Payments pass
`displayDamage: false`, so they do not emit floating damage numbers. Health-change/death
and mystic absorption death-threshold validation still run. Debt is a separate effect,
not an ailment, and receives no ailment mitigation. Adding it without a repeat factory
prevents generic received-effect reactions from copying the debt.

Effects are non-stackable with a no-op OnStack: every hit has a separate active entry
and new hits never refresh prior entries. Default icon grouping gives one DamageDebt
icon (enum value 26); its text is the ceiling of the sum of remaining damage. Its
timer border follows the nearest-expiring debt. Runtime rebinding or removing the
modifier stops future deferral but preserves existing debts. ResetCombatState and
ordinary effect clearing discard debts. They are not persisted across combat resets.

The supplied definition is
`Assets/Scripts/SkillTree/Modifiers/ReactMods/DeferredAttackDamage.asset`.
Node assignment and icon mapping remain manual. See
[localization and setup](StatsAndModifiers.md#deferred-attack-damage-2026-10-03).

Verification: direct Roslyn `csc.exe @Temp/DamageDebtCompile/compile.rsp` compiled
the gameplay C# sources against installed Unity references with exit code 0.
The response file adds the two new sources and references existing ScriptAssemblies
for generated project dependencies. MSBuild was unavailable because SDK discovery
could not access the local Microsoft SDKs directory. No tests, player build or Unity
playtest were run; visual integration and actual combat behavior remain unverified.

`BaseEffect` defines apply, stack, tick, consume and remove hooks. `ActiveEffect`
holds an effect and its remaining time. `EffectController` owns the active list.

- Matching is by exact runtime type. If an existing effect is found, its
  `OnStack` runs. If that existing effect is stackable, the incoming candidate is
  not added separately; otherwise a new active entry is added afterward.
- Tick iteration uses a snapshot and checks membership again after callbacks.
  A callback may remove effects, add replacements or clear the owner.
  As of 2026-10-17, snapshots use reusable per-invocation lists and membership
  uses a hash set synchronized by controller add/remove operations. Nested ticks
  retain separate snapshots, and buffers are returned in finally. Effect callbacks
  must mutate through the controller rather than editing Effects directly so
  membership and runtime-modifier cleanup remain consistent. See the
  [stat fix record](../Reference/StatTypeFixes20261017.md).
- Timed effects receive at most their remaining lifetime in the last tick.
  Negative remaining time denotes an untimed effect, still subject to its
  `IsReadyToBeRemoved` condition.
- Removal detaches the entry, invokes `OnRemove`, then releases owned runtime
  modifiers in a `finally` block.
- Clearing rejects newly added effects and releases their owned runtime modifiers,
  preventing removal callbacks from repopulating the list during cleanup.

`ResetCombatState` restores health and regular barriers, clears temporary
barriers, resets mystic health, clears effects and hard-resets attack progress.
The first wave of each attempt clears leftover temporary barriers before
`OnBattleAttemptStarted` grants new ones through its modifier bindings, including
farming wraps that skip the full combat reset. A temporary buff must clean up
its subscriptions and modifiers through the intended lifecycle.

## Attribution and repeated effects

Use the [effect application event contract](../Reference/EffectApplicationEvents.md) when
adding source-side or recipient-side reactions. Supplying a source to the factory
overload allows the accepted application to notify that source. Repeated effects
use `AddRepeatedEffect`, which suppresses both source application and recipient
received-effect events while retaining ordinary effect lifecycle/change callbacks.

Generic effect receipt and semantic ailment notifications are separate. Do not
call an effect factory just to discover its type: construction may allocate runtime
modifiers. The [modifier page](StatsAndModifiers.md) explains binding ownership.

## Verification when changing combat

From the repository root, the existing .NET 9 runner is:

```powershell
dotnet run --project Tests/CombatRegression
```

It links selected production files against stubs. It is not a full Unity build,
full-pipeline test, rendering check or performance measurement; consult
`Tests/CombatRegression/README.md` and the project file for its actual coverage.
This documentation-only pass did not run the combat suite.

For relevant changes, verify miss/hit/crit/block branches, target changes inside
callbacks, repeated attacks without persistent stat drift, expiry during a large
tick, effect removal during callbacks, reset cleanup and overlapping pause owners.
Use Unity Console and a targeted play scenario for lifecycle and scene integration.

## Source entry points

Repository-relative paths, outside this vault:

- `Assets/Scripts/Battle/BattleTickSystem.cs`
- `Assets/Scripts/Battle/Unit.cs`
- `Assets/Scripts/Battle/Attacker.cs`
- `Assets/Scripts/Battle/AttackPresentation.cs`
- `Assets/Scripts/Battle/AttackResolver.cs`
- `Assets/Scripts/Battle/AttackProcessor.cs`
- `Assets/Scripts/Battle/AttackContext.cs`
- `Assets/Scripts/Battle/DamageInfo.cs`
- `Assets/Scripts/Battle/DamageCalculator.cs`
- `Assets/Scripts/Battle/Effects/EffectController.cs`
- `Assets/Scripts/Battle/Effects/BaseEffect.cs`
- `Assets/Scripts/Battle/Effects/ActiveEffect.cs`

Unit.OnAttackPrepared receives the mutable attack snapshot after DamageInfo.Reset and before evasion in the normal Attacker path. It supports pre-paid attack-local modifiers; completion remains the counter-advance boundary. See [barrier sacrifice attacks](StatsAndModifiers.md#barrier-sacrifice-attacks).

## Parry block power and final notification (2026-10-08)

Block captures its flat BlockPower and absorbs it proportionally across damage
components, then emits existing OnBlock reactions. A successful Parry absorbs
the same captured amount again before its callbacks. OnBlockResolved is emitted
after the parry roll, preserving both gameplay reactions while allowing UnitVisual
to suppress Block text on parried hits. Parry Attack Progress remains deferred.


## Pain conversion on attack receipt (2026-10-12)

After OnGettingHit, positive actual attack HP loss is converted using the cached
PainReceived stat, with existing low-life doubling, before OnHealthDamageTaken.
No DamageTakenAsPain runtime bindings are used. DoT remains outside this path.
See [Pain stat](ReactiveCombatEffects.md#pain-received-stat-2026-10-12).

## Critical damage number context (2026-10-15)

ReceiveDamage forwards the attack's IsCritical flag into Health.TakeDamage solely
for notification styling. When displayDamage is enabled, Health emits the HP
delta and flag through OnHealthChangedNotification alongside the existing
OnHealthChangedDelta event. UnitVisual subscribes to the contextual event only.
Healing supplies a false flag; hidden DoT/debt payments emit neither notification.
Damage arithmetic and existing combat-event timing are unchanged. See
[critical number presentation](HudAndTooltips.md#critical-damage-numbers) for
prefab controls and verification limits.

## Enemy lethal-strike interception (2026-10-29)

Implemented and wired in MainScene; Unity compilation and scoped Play Mode
verification passed. An eligible enemy attack
at a full attack cycle can enter a lethal-strike request before applying
its attack. The mini-game controller owns a BattleTickSystem pause from the
activator through the mini-game result presentation and final battlefield-dimmer
fade. The code chance default is **5%**; the current owner-edited MainScene override
is 1. Its timers continue on an
unscaled clock. Other pause owners retain their locks when this one is released.
BattleTickSystem checks the pause between participants and before further ticks,
so subsequent actors do not finish their actions after the request acquires pause.

Success consumes the pending attack without damage or attack effects. Activator
expiry or mini-game failure resolves that pending attack through the ordinary
pipeline only after the view and battlefield shade have disappeared, including
evasion, mitigation and block, with attack-local Damage
`More = 4`, an additional x5 factor. Cancellation on battle exit or owner cleanup
does not deliver a delayed hit. Ordinary attack damage values are unchanged.
The [mini-game contract](BattleMiniGames.md#enemy-lethal-strikes-2026-10-29)
describes spawn slots, feints, mouse-only input and recovery after an empty click.
The scoped check measured 5 damage from a base physical hit of 1 on timeout and
failure, and zero damage on success. A fatal failure also kept the view inactive
and shade alpha at zero before delivering the hit; pause remained held during
both fades. It used temporary actors in an isolated
scene, not a campaign or location balance playtest.
