# Battle mini-games

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Screen flow](MenusAndScreenFlow.md)

Status: **source-reviewed, 2026-09-28**. Controller, rules, spawning, view result
paths and reward implementation inspected. Prefab wiring and gameplay were not tested.

## Definition, availability and spawning

BattleMiniGameEventDefinition supplies an ID, activator prefab, game prefab,
reward, base power, activation/game durations, placement, random intervals and
trigger cooldown. OnValidate keeps the maximum random interval at least the minimum.
Keep IDs unique for ID-based lookup. Modifier targeting uses definition references.

BattleMiniGameController associates a player with its active controller registry.
Available events combine initialEvents with reference-counted modifier unlocks,
deduplicated by definition reference. Unlock/Lock contributions allow several
modifiers to keep an event available independently.

RandomBattleMiniGameSpawner maintains a separate sampled base-interval timer for
each available random event. It reads the elapsed `BattleTickSystem.SimulationTime`
after combat and result callbacks, then applies the event's frequency multiplier.
Changing frequency affects an existing countdown. Timers advance only while a
live encounter can spawn activators and reset after a spawn attempt. The
controller's parameterless random selection picks uniformly from available
random-enabled definitions. Triggered spawning starts a per-definition cooldown
in simulation seconds after successful spawn. Both clocks follow battle speed.

The low-level TrySpawn requires a running encounter, a definition and an activator
prefab. Use the random, ID or triggered entry point for its respective availability
and cooldown rules.
There is no activator-count cap in this method. Spawn creates/binds an activator,
optionally randomizes its position and emits EventSpawned.

## Run lifecycle

1. Activator lifetimes use unscaled seconds while combat is running. Battle speed
   changes spawn frequency without shortening the click window. Pauses suspend
   the countdown and block activation.
2. Activation acquires the controller's battle pause lock, instantiates the game
   prefab and consumes the activator. The prefab must contain an IBattleMiniGameView; a missing
   implementation logs an error and tears down the failed instance.
3. The run context snapshots definition, player, calculated power and duration.
4. Context completion resolves the result and reward once. View completion tears
   down the UI and releases the mini-game's pause lock after result presentation.
   The view runs on its local clock while combat is paused. Other owners, including
   [tutorials](Tutorials.md#presentation-and-pause-ownership), retain their locks.
5. Player death, stage completion, challenge results, battle exit or controller
   disable clear activators without expiry events, failure effects or partial
   rewards. Unresolved games are cancelled, and results block new activators
   until the next live attempt.

The overlay snapshots and restores the blocked CanvasGroup's interactable and
blocksRaycasts values. A pending lethal-strike warning suspends ordinary spawning
and activator countdowns until the warning resolves.

The timing and lifecycle changes compiled in Unity on 2026-12-01 with zero
compiler errors. Runtime behavior was checked against the source.

## Audio feedback

Damage, Attack Speed, Critical Focus, Echo Runes, Onslaught and Lethal Strike
share a centered interface sound palette. The controller plays activator and
view arrival cues and uses context completion for audible results, which
coincides with the view's result presentation. Lethal Strike has its own
activator warning and also plays the failure cue on activator expiry.
Views play input feedback after their own acceptance checks. Echo Runes uses
one bank of three stone clicks for every rune in demonstration and recall.
Lethal Strike plays a sword block cue for every deflection and a quieter block
cue for an empty press that starts recovery. A miss or activator expiry plays
a heavy impact from Gore SFX.
The [combat volume](Audio.md#combat-volume-during-mini-games) drops to one
third while a game view is open. Lethal Strike starts this transition with
its activator overlay and releases it when the overlay exits.
See the [cue mapping](Audio.md#battle-mini-game-sounds).

## Views and timing

| View | Result behavior |
| --- | --- |
| ManualCompleteMiniGameView | Explicit success/failure methods; scaled timer fails on expiry |
| RapidClickMiniGameView | Reach the configured required press count before its local timeLimitSeconds; score decreases with elapsed time |
| TimingClickMiniGameView | Click inside the configured window around perfectTimeSeconds; perfect-window clicks score one, outer-window clicks scale down; early/late clicks fail |
| EchoRunesMiniGameView | Watch three different runes among four, then repeat their order; wrong input or recall timeout fails |
| DirectionalDragMiniGameView | Deliver the central orb to the lit cardinal target three times; early release returns it, wrong delivery or timeout fails |
| OnslaughtMiniGameView | Click to raise a continuously draining vertical meter; keep it at 80–100% for 1.5 uninterrupted seconds within the event's five-second duration |
| LethalStrikeMiniGameView | Deflect real incoming attacks by clicking the target circle; feints stop before it; empty clicks start a short recovery instead of immediately failing |

Rapid and Timing views use their own serialized timing parameters rather than
deriving them from `context.Duration`. Echo Runes, Critical Focus and Onslaught use the
authored event duration supplied through that context. Activation and game-time
bonuses were removed on 2026-11-07; authored timers remain configurable.

## Rules and rewards

Power is `BasePower * max(0, 1 + globalBonus + eventBonus)`. Global contributions
and contributions targeting this exact definition add before applying the factor.
`GetIgnoreRewardPercent(definition)` likewise adds global and exact-definition
contributions, then clamps their final sum to 0..1. Removing a binding subtracts
its original contribution. These are runtime rule contributions, not a separate
saved progression system.

A successful resolved run applies the reward with the captured power and multiplier
one. Expiry of an unactivated icon can apply a partial reward using the current
rules and that definition's ignore-reward fraction. Clearing icons on exit is not this expiry path.
ApplyPartial scales the reward multiplier and delegates to Apply.

The damage reward uses `moreDamage * power * rewardMultiplier`; the attack-speed
reward follows its corresponding stat. The reviewed damage reward does not scale
by result score. MiniGameMoreStatBuffEffect replaces same-type magnitude and resets
duration to the incoming value on reapplication; it does not accumulate copies.
Removal detaches and releases its runtime modifier. See [effect ownership](CombatAndEffects.md).

### Reward status icons, 2026-11-07

Reward effects expose separate `EffectVisualType` values for the existing
status-icon lookup:

| Reward effect | EffectVisualType | Serialized ID |
| --- | --- | --- |
| MiniGameDamageBuffEffect | MiniGameDamageBuff | 34 |
| MiniGameAttackSpeedBuffEffect | MiniGameAttackSpeedBuff | 35 |
| MiniGameCritChanceBuffEffect | MiniGameCritChanceBuff | 36 |
| MiniGameElementalDamageBuffEffect | MiniGameElementalDamageBuff | 37 |
| MiniGamePhysicalDamageBuffEffect | MiniGamePhysicalDamageBuff | 38 |

In [EffectIconsConfig](../../Assets/Scripts/Visual/EffectIconsConfig.asset), add an
`icons` entry for each required type and assign its sprite. This config is already
assigned on [Unit](../../Assets/Prefabs/Unit.prefab). Sprite assignments remain a
manual Editor step; until mapped, each reward uses the configured `defaultIcon`.
Before this change, all four effects inherited `EffectVisualType.None`, so their
icons could not be configured separately. Status visibility, grouping, timers and
reward behavior are unchanged; no localization or tooltip changes are required.

Onslaught's physical-damage reward was added on 2026-11-08. Its ID 38 entry is
unassigned pending dedicated generated buff artwork. The effect retains visual
type 38 and uses the existing configured `defaultIcon` until an icon is mapped.
The improvised native gauge status sprite was removed on 2026-11-09. Its tooltip
and English text are documented in the
[Onslaught implementation](#onslaught-2026-11-08).

Verification: `unity recompile --project-path C:/UnityProjects/SkillTree --timeout 60 --format json`
completed with no compiler errors or warnings. The CLI separately warned about old
Pipeline command names. No tests, player build or visual playtest were run.

## Modifier definitions, 2026-11-07

Each ordinary reward mini-game now has a set of three definitions under
`Assets/Scripts/SkillTree/Modifiers/MiniGames`. The owner-authored Echo Runes set
is the template: increased reward power 0.2, increased random-spawn frequency 0.2
and ignored-activator reward fraction 0.2. Every definition has `affectAllEvents=0`
and references its own event. The other sets were copied through AssetDatabase,
preserving the template values and PreAttribute priority with fresh asset GUIDs.

| Event | Reward power | Spawn frequency | Partial reward |
| --- | --- | --- | --- |
| EchoRunes | [Power](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/EchoRunesPowerModifier_0.2.asset) | [Frequency](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/EchoRunesSpawnFrequencyModifier_0.2.asset) | [Partial reward](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/IgnoredEchoRunesGrantPartialRewardModifier0.2.asset) |
| DamageBuff | [Power](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/DamageBuffPowerModifier_0.2.asset) | [Frequency](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/DamageBuffSpawnFrequencyModifier_0.2.asset) | [Partial reward](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/IgnoredDamageBuffGrantPartialRewardModifier0.2.asset) |
| AttackSpeedBuff | [Power](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/AttackSpeedBuffPowerModifier_0.2.asset) | [Frequency](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/AttackSpeedBuffSpawnFrequencyModifier_0.2.asset) | [Partial reward](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/IgnoredAttackSpeedBuffGrantPartialRewardModifier0.2.asset) |
| CriticalFocus | [Power](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/CriticalFocusPowerModifier_0.2.asset) | [Frequency](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/CriticalFocusSpawnFrequencyModifier_0.2.asset) | [Partial reward](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/IgnoredCriticalFocusGrantPartialRewardModifier0.2.asset) |

LethalStrike has no reward and disables random spawning; its activator expiry
resolves the pending enemy attack before the partial-reward path. These three
bonuses therefore do not affect it, so no matching set is authored for that event.

All four modifier types expose `affectAllEvents` and `eventDefinition`. For power,
frequency and partial rewards, enable the flag for a global contribution or disable
it and assign the exact event asset. A missing single-event reference contributes
nothing. Exact references distinguish DamageBuff from AttackSpeedBuff despite
their existing duplicate `damage` ID. ID-based spawning retains the separate
duplicate-ID risk recorded in the [backlog](../Backlog.md#combat-mini-games-effects-and-modal-flow).

`UnlockMiniGameEventModifier` preserves single-event mode by default. Its
definitions retain their selected event and serialize an
`allEventDefinitions` list containing DamageBuff, AttackSpeedBuff, EchoRunes,
CriticalFocus and Onslaught. Onslaught was added on 2026-11-08. In all-events mode,
each distinct non-null list entry receives its
own reference-counted unlock. LethalStrike is excluded from these authored lists
and remains on its special enemy-attack path. Add future reward events to this list
when authoring unlock definitions; there is no runtime scan for unloaded assets.

Each definition uses PreAttribute priority and the existing per-owner
`DelegateModifierRuntimeBinding` lifecycle. Scalar settings use
`ModifierPowerContext.Scale`; removing a binding removes only its own contribution.
The previous time-modifier script, definition and their metadata were removed,
together with time-bonus rule fields/APIs and lethal-view clock-factor scaling.
The controller now supplies authored activation/game durations directly.

### Spawn-frequency arithmetic

`frequencyMultiplier = 1 + max(0, globalFrequencyBonus + eventFrequencyBonus)`.
At a stable bonus, both random interval endpoints are divided by this multiplier.
The spawner implements this by advancing its sampled base countdown faster, so a
changed modifier also affects the remaining countdown immediately. Triggered-spawn
cooldowns, activator lifetimes and game durations are separate from this rule.

Bonuses sum rather than multiplying: +20% global, +30% global and +50% for DamageBuff
produce a factor of 2 for DamageBuff and 1.5 for AttackSpeedBuff. A base 60–120-second
DamageBuff interval becomes 30–60 seconds. Removing the specific contribution
restores factor 1.5; removing the global contributions restores factor 1.

### Localization

Added entries in the `Modifiers` collection and its English table:

| Key | English text |
| --- | --- |
| modifier.miniGamePower.description | [[0]]% increased battle mini-game reward power |
| modifier.miniGamePower.single.description | [[0]]% increased reward power for the selected battle mini-game |
| modifier.ignoredMiniGamesGrantPartialReward.description | Ignored battle mini-games grant [[0]]% of their reward |
| modifier.ignoredMiniGamesGrantPartialReward.single.description | Ignoring the selected battle mini-game grants [[0]]% of its reward |
| modifier.miniGameSpawnFrequency.description | Battle mini-games appear [[0]]% more frequently |
| modifier.miniGameSpawnFrequency.single.description | The selected battle mini-game appears [[0]]% more frequently |
| modifier.unlockAllMiniGameEvents.description | Adds all reward mini-games to the pool. |

Shared IDs are `11925959781519400` through `11925959781519406` in table order.
The existing `modifier.unlockMiniGameEvent.description` entry is preserved.
All seven new entries remain translator TODOs for Russian and German; no
translations or empty entries were added. No time-description entry existed to
remove. No new effect display name, status icon or glossary term is required.

### Icon Generation Prompts

These prompts follow the inspected `BarrierRegenerationSpeedIcon.png` reference:
centered faceted painterly cyan/blue magic on a near-black background, with a strong
silhouette readable at small skill-tree sizes. No new icon was generated or mapped.

- **Reward power:** Create a square fantasy RPG skill icon of a charged faceted
  cyan orb radiating three broad blue energy rays. Center the orb on a near-black
  background, with crisp painterly facets, a bright icy core and restrained magical
  rim light. Keep the silhouette bold and readable at 64 pixels. No text, letters,
  numbers, logos or watermark.
- **Spawn frequency:** Create a square fantasy RPG skill icon of a compact faceted
  cyan hourglass enclosed by two broad blue circular arrows. Use a centered
  painterly composition, icy highlights and a near-black background. Keep the
  hourglass and arrow silhouettes clearly separated and readable at 64 pixels.
  No text, letters, numbers, logos or watermark.
- **Partial reward:** Create a square fantasy RPG skill icon of a fading faceted
  blue rune seal handing off one small bright cyan mote. Center the large seal and
  offset the mote slightly to the lower right, with a short clear energy connection.
  Use painterly facets, icy rim light and a near-black background. Keep the forms
  bold and readable at 64 pixels. No text, letters, numbers, logos or watermark.
- **Unlock:** Create a square fantasy RPG skill icon of four glowing faceted cyan
  seals opening around one small blue magical core. Arrange the four distinct
  silhouettes symmetrically with generous spacing on a near-black background.
  Use painterly facets and focused icy light, readable at 64 pixels. No text,
  letters, numbers, logos or watermark.

### Manual Unity Editor Steps

Assign the definitions to the intended nodes. Set `affectAllEvents` or select an
`eventDefinition` on each definition; keep the unlock modifier's authored
`allEventDefinitions` list current when adding reward events. Node assignment and
icon mapping remain manual. These modifiers use their localized descriptions
and introduce no new glossary mechanic.

### Verification and limits

Unity CLI `recompile_status` completed with `failed=false`,
`compilationFailed=false` and an empty compiler-error list. Pipeline `run_script`
asset authoring completed with no script diagnostics. Filesystem inspection
confirmed removal of all four time-modifier files. The Console buffer retains
intermediate CS1061 errors from updating rules before their controller consumers,
plus compatibility messages for obsolete CLI commands. The source errors were
corrected before the final successful compilation; the Console message count is
not a claim about current compiler errors.

A scoped Editor numeric readback confirmed the frequency factors and 60–120 to
30–60 interval arithmetic above, including removal back to factors 1.5 and 1.
It also confirmed global reward power 0.2 plus DamageBuff power 0.3 yields factors
1.5 for DamageBuff and 1.2 for AttackSpeedBuff, and global partial reward 0.2 plus
DamageBuff partial reward 0.3 yields fractions 0.5 and 0.2 respectively.
These checks do not establish live battle spawning, pointer input or balance.
No test suite, player build or gameplay playtest was run.

The subsequent per-event asset-copy pass used Pipeline `run_script` with no
diagnostics. Editor readback confirmed all nine new definitions have value 0.2,
single-event targeting and the intended event reference. This asset-only pass
did not change runtime code or repeat compilation or gameplay verification.

## Echo Runes, 2026-11-01

The ordinary reward event `echoRunes` uses the same controller, activator lifecycle,
run context and reward pipeline as Damage and Attack Speed.
Its activator uses the controller's existing random placement. The game uses
`MiniGameSpawnPlacement.Default`, with a centered prefab root and zero offset;
MainScene's MiniGameManager is centered under BattleRoot, so the game opens in the
same central position independently of the clicked activator.

The authored game has four distinct rune buttons. A run samples three different
runes, waits 0.35 seconds, then shows each for 0.4 seconds with a 0.18-second gap.
Input is disabled throughout playback. The player then has three scaled seconds
to repeat the sequence. This recall deadline uses the authored event duration
through `context.Duration`. Correct presses light
their runes and one progress mark. A wrong rune or recall timeout fails immediately.
Showing a result takes 1.2 seconds; reward resolution occurs before that presentation,
following the existing views' completion contract. Disable cancels all owned tweens.

The reward grants base **0.3 More Elemental Damage for five seconds**, scaled by
mini-game power and the existing reward multiplier. `StatType.ElementalDamage`
feeds Fire, Cold and Lightning through StatCalculator. The effect subclasses
`MiniGameMoreStatBuffEffect`: another copy replaces its strength and refreshes its
duration rather than accumulating copies. Its status icon now uses
`EffectVisualType.MiniGameElementalDamageBuff`; see [reward status icons](#reward-status-icons-2026-11-07)
for manual sprite assignment. Its tooltip term is `miniGameElementalDamageBuff`;
its linked `elemental` term already exists.

### Content and authoring

- [Game prefab](../../Assets/Prefabs/UI/MiniGames/EchoRunesMiniGame.prefab)
  and [activator prefab](../../Assets/Prefabs/UI/MiniGames/EchoRunesActivator.prefab)
  contain the complete static UI, Rubik text, native Images and serialized references.
  New UI is not constructed at runtime and does not use a procedural Graphic.
- [Rune sheet](../../Assets/Sprites/UI/MiniGames/EchoRunes.png) is a built-in ImageGen
  output with one cleanup edit, sliced into four sprites. The game uses a charcoal
  circular board, bronze clockwise-disappearing timer, violet rune feedback and
  the same success/failure sprites as the damage game. Animation uses DOTween.
- [Event](../../Assets/Scripts/Battle/MiniGames/Events/EchoRunes.asset): four-second
  activator deadline, owner-edited 8–15-second random interval and one-second trigger cooldown,
  base power one and three-second recall duration. Its ID is unique.
- [Reward](../../Assets/Scripts/Battle/MiniGames/Rewards/ElementalDamageBuffReward.asset)
  serializes duration five and More Elemental Damage 0.3.
- [Unlock modifier](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/UnlockEchoRunesMiniGame.asset)
  reuses `UnlockMiniGameEventModifier` and references this event. Its runtime binding
  uses the existing reference-counted Unlock/Lock rules. No initial-event list or
  node was changed: assign this modifier to the intended node to enable the event.
- [Tooltip description](../../Assets/Scripts/TooltipSystem/Descriptions/MiniGameElementalDamageBuff.asset)
  is registered in [TooltipTerms](../../Assets/Scripts/TooltipSystem/TooltipTerms.asset).
- [Authoring tool](../../Tools/EchoRunes/Authoring.cs) exposes explicit `Apply` and
  `Preview` entry points through Pipeline `run_script`. Apply restores the original
  60–120-second interval, 30-second trigger cooldown, other authored defaults and
  English entries; it does not modify scenes or nodes. The current owner-edited
  spawn timing was inspected while adding Critical Focus and was preserved.

Added English localization entries:

| Table | Key | English text |
| --- | --- | --- |
| GameUI | minigame.echoRunes | ECHO RUNES |
| GameUI | minigame.echoWatch | WATCH THE ORDER |
| GameUI | minigame.echoRepeat | REPEAT THE ORDER |
| GameUI | minigame.echoWrong | WRONG RUNE |
| GameUI | minigame.elementalReward | ELEMENTAL DAMAGE BOOSTED |
| Descriptions | effect.miniGameElementalDamageBuff.name | Runic Echo |
| Descriptions | effect.miniGameElementalDamageBuff.description | Grants [[0]]% more {elemental\|Elemental Damage} for [[1]] seconds. |

Shared key IDs are registered in the corresponding Shared Data assets. No Russian
or German entries were added; all seven new keys remain translator TODOs. Existing
success, timeout and no-reward strings are reused. The unlock modifier reuses the
existing `Modifiers` key `modifier.unlockMiniGameEvent.description`, with English
text `Adds a battle mini-game to the pool.` No modifier-specific key is required.

### Icon Generation Prompt

Optional skill-tree icon for the unlock modifier; no node icon mapping was changed:

> Create a square dark-fantasy skill-tree icon showing three echoing violet runes
> surrounding one bright hollow diamond seal. Use a charcoal stone background,
> restrained bronze accents, pale ivory symbols and soft violet magical light.
> Strong centered composition, bold distinct silhouettes, subtle painterly material
> texture, readable at 64 pixels. Convey remembering and repeating a magical pattern.
> Keep the design simple with generous spacing. No text, letters, numbers, logos
> or watermark.

### Verification and limits

Unity CLI `recompile_status` reported `completed`, `failed=false`, no compiler
errors. Pipeline `run_script` authored the assets and rendered an isolated board
beside the two existing games; that render was inspected. A scoped Editor `eval`
on disposable prefab copies confirmed blocked playback input, success for the
recorded sequence, failure for a wrong rune and failure on recall timeout, with
one logical completion signal per case. The controller's random activator setting
and centered game parent were inspected. Serialized script GUIDs, reward settings,
unlock event reference and tooltip registration were checked.
The [saved visual board](../../Reports/Visuals/EchoRunesMiniGame.png) shows playback,
recall and both result presentations next to the existing games.

The checks did not enter Play Mode or run a player build, test suite or campaign.
End-to-end pointer input and reward arithmetic in a live battle remain unverified.
The in-memory authoring compiler emitted existing DOTween/mscorlib CS1701 reference
warnings. The captured Console also contains earlier unrelated Pipeline command
errors; these are not new game compilation failures.

## Critical Focus, 2026-11-01

The ordinary event `criticalFocus` uses `DirectionalDragMiniGameView` and the same
controller, run-context, reward and unlock contracts as the other reward games.
The activator uses existing random placement. The game uses Default placement,
a centered root and zero offset, so it opens at the center of MainScene's existing
MiniGameManager independently of the activator. No scene or node was modified.

The player grabs a small central orb with the left mouse button and drags it to
the highlighted target above, left, right or below. Reaching a target accepts the
delivery while the button is held. A wrong target immediately fails. After a correct
delivery, the orb shrinks and disappears into the socket, reappears in the center
and chooses another direction. Three correct deliveries succeed. Every direction
is an independent uniform roll, so consecutive repeats are intentional.

Releasing before reaching any target smoothly returns the orb to the center,
preserves the current direction and does not fail or reset the clock. Losing
application focus during a drag also returns the orb. A new press is required
for the next transfer; continuing to hold after a delivery cannot move the respawned
orb. Only the authored orb hit area starts a drag. Pointer position is converted
into the board's local coordinates while preserving the initial grab offset.
The orb is constrained to four authored cardinal rails. The direction most aligned
with the pointer is reconsidered throughout a held drag, outside a six-unit central
selection area. Motion is projected onto that rail and clamped between the center
and its socket. A request for a different rail retracts the orb along its current
rail to the junction over 0.07 seconds, then advances it along the newly requested
rail over 0.06 seconds. The pointer does not need to visit the center and the mouse
button remains held. The latest pointer intent is retained while retracting;
repeated mouse events do not restart the return tween. Changes during advancement
retarget from the displayed position. Releasing, delivery, failure or disable
cancels both owned movement tweens. The orb never cuts diagonally between rails.
Swept segment/circle checks operate on this constrained motion, so a fast flick
cannot skip the rail's socket. Targets are 114 UI units from the center, increased
from 76 by the owner's requested factor of 1.5.

The shared clock is four scaled seconds, including return/acceptance animations,
and receives the authored event duration through `context.Duration`. Three progress
marks show completed transfers; the lit ring and arrow show the current target.
The game uses Rubik, a charcoal cross-shaped backdrop with bronze edging, four
straight rail strips, a horizontal bronze timer below the cross, lime direction
feedback and the damage game's success/failure sprites. The active rail and its
destination light together. The large circular background and outer ring were
removed from the game field; the small orb, home ring and target sockets remain.
Static UI and
all references are authored in prefabs. Runtime DOTween transitions control values
and visibility; disable kills all owned tweens. The activator reuses the presentation
component `EchoRunesActivatorFeedback`. No procedural Graphic or runtime UI
construction was introduced. The circle and chevron were copied from existing Unity
package art into the project's MiniGames sprite folder for runtime references.

Each correct delivery also plays a 0.22-second acceptance cue on its socket.
An authored `FeedbackArtwork` child moves 3.5 UI units outward and scales to 1.12
over 0.055 seconds, then settles over 0.165 seconds. Its authored `AcceptFlash`
Image briefly shows a warm expanding ring. The logical socket position remains
fixed for rail projection and delivery checks. Independent pulse animation lets
the acceptance cue finish when the next target's ordinary colors change. A new
acceptance cancels an earlier pulse without completing it and retargets from the
displayed pose; hiding, failure, restart and disable cancel/reset the owned cue.
The final delivery keeps the board visible for the first 0.22 seconds of the result
presentation so its endpoint cue is not cut off. Reward resolution is still
immediate and total result presentation remains 1.2 seconds.

Success grants **0.3 More Crit Chance for five seconds** at base mini-game power one,
using `StatType.CritChance` and `MiniGameMoreStatBuffEffect`. Power and partial-reward
scaling follow the existing reward pipeline. Reapplication replaces magnitude and
refreshes duration rather than accumulating copies. Logical completion applies the
reward immediately; the result presentation delays view teardown by 1.2 seconds.
The effect uses `EffectVisualType.MiniGameCritChanceBuff` for its status icon; see
[reward status icons](#reward-status-icons-2026-11-07) for manual sprite assignment.
Its tooltip term is `miniGameCritChanceBuff`; the linked `crit` term is already registered.

### Content and localization

- [Game prefab](../../Assets/Prefabs/UI/MiniGames/CriticalFocusMiniGame.prefab)
  and [activator prefab](../../Assets/Prefabs/UI/MiniGames/CriticalFocusActivator.prefab).
- [Event](../../Assets/Scripts/Battle/MiniGames/Events/CriticalFocus.asset): unique
  ID `criticalFocus`, four-second activation deadline, four-second game, base power
  one, owner-edited random interval 4–10 seconds and trigger cooldown three seconds.
- [Reward](../../Assets/Scripts/Battle/MiniGames/Rewards/CritChanceBuffReward.asset)
  stores More Crit Chance 0.3 and duration five.
- [Unlock modifier](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/UnlockCriticalFocusMiniGame.asset)
  reuses `UnlockMiniGameEventModifier` and references this event. Assign it to the
  intended node; the existing runtime binding adds/removes its reference-counted
  pool contribution. No new modifier class or modifier localization key is needed.
- [Tooltip](../../Assets/Scripts/TooltipSystem/Descriptions/MiniGameCritChanceBuff.asset)
  is registered in [TooltipTerms](../../Assets/Scripts/TooltipSystem/TooltipTerms.asset).
- [Authoring tool](../../Tools/CriticalFocus/Authoring.cs) provides explicit Pipeline
  `run_script` entries `CriticalFocusAuthoring.Apply` and `CriticalFocusAuthoring.Preview`.
  `UpdateCrossLayout` edits only the existing game prefab, preserving gameplay
  settings, the activator and all event/reward assets. `UpdateTargetFeedback`
  only adds/wires the four socket artwork groups and flash Images in that prefab.
  Apply still restores the
  original 60–120-second interval and 30-second cooldown, other authored defaults
  and English entries; it does not edit nodes or scenes. The current owner-edited
  event timing was preserved during the cross revision.

Added English entries and shared key IDs:

| Table | Key | English text |
| --- | --- | --- |
| GameUI | minigame.criticalFocus | CRITICAL FOCUS |
| GameUI | minigame.dragToTarget | DRAG TO THE LIT TARGET |
| GameUI | minigame.wrongDirection | WRONG DIRECTION |
| GameUI | minigame.critChanceReward | CRIT CHANCE BOOSTED |
| Descriptions | effect.miniGameCritChanceBuff.name | Critical Focus |
| Descriptions | effect.miniGameCritChanceBuff.description | Grants [[0]]% more {crit\|Crit} Chance for [[1]] seconds. |

The English tables and their Shared Data assets were updated. No Russian/German
entries were added or changed; all six new keys remain translator TODOs. Success,
timeout and no-reward text use existing GameUI entries. The unlock modifier uses
the existing `Modifiers` key `modifier.unlockMiniGameEvent.description`, English
`Adds a battle mini-game to the pool.` Names and titles contain no keyword tokens.

### Icon Generation Prompt

Optional node icon; no new icon was generated or mapped:

> Create a square dark-fantasy skill icon showing a bright ivory orb sliding along
> one of four straight cardinal rails toward a glowing lime target. Use a charcoal
> cross-shaped stone backdrop, three dim targets, restrained bronze trim, clear silhouettes,
> subtle painterly texture and focused magical lighting. Readable at 64 pixels.
> No text, letters, numbers, logos or watermark.

### Verification and limits

Initial implementation: Unity CLI `recompile_status` completed with `failed=false`, no compiler errors.
Pipeline authored the assets without diagnostics. An isolated prefab render was
inspected and saved as the [visual board](../../Reports/Visuals/CriticalFocusMiniGame.png).
Scoped Edit Mode `eval` dispatched PointerEventData through the actual prefab's
handlers on a disposable world-space Canvas. It confirmed:

- Halfway release returns to zero, keeps the target, leaves progress at zero and
  preserves elapsed time without resolving a result.
- A fast wrong-target flick fails once; swept collision catches the destination.
- Five fast correct flicks succeed once. The observed direction sequence was
  Down, Left, Right, Down, Down, confirming an immediate repeat.
- Continuing the old held drag after respawn does not add progress.
- Timeout during a partial drag fails once.

These are scoped Editor checks, not live mouse input in Play Mode. No test files,
test suites, player build or campaign were created/run. End-to-end pointer routing
and reward arithmetic in a live battle remain unverified. Serialized reward values,
script GUID, event/unlock references and tooltip registration were inspected.

Initial cross/rail revision, before continuous branch switching: compilation again completed with `failed=false` and no compiler
errors. The existing game prefab was edited through `UpdateCrossLayout` and its
new cross layout, four strips and horizontal timer were rendered and inspected;
the visual board above now shows this revision. A scoped PointerEventData check
on a disposable prefab copy confirmed that diagonal movement stays on one axis,
lateral movement retains the selected rail, returning to the central junction
allows a different rail, and early release returns to zero without failure. The
checked socket distance was 114; a 76-unit drag no longer completes a transfer.
A fast wrong-rail delivery failed once and five correct rail deliveries succeeded
once. No new localization entries or gameplay configuration changes were needed.

Continuous held-drag switching revision: Unity CLI compilation completed with
`failed=false` and no errors. Scoped PointerEventData checks on disposable prefab
copies confirmed a Down-to-Right correction without releasing or another pointer
press: the displayed orb retracted on the vertical rail, reached zero and advanced
on the horizontal rail, then accepted a correct delivery. The drag stayed active
and elapsed time was preserved. Releasing during the turn cancelled both movement
tweens and returned to zero without resolving a failure. Completing a turn into a
wrong destination failed once. Static UI, event settings, rewards and localization
were not changed; no test files, suites, player build or Play Mode check was added.

Endpoint-feedback revision: Unity CLI compilation completed with `failed=false`
and no errors. The authored acceptance cue was rendered and inspected in the
updated visual board. Scoped disposable-prefab checks sampled the ordinary cue at
3.5 units outward, scale 1.12 and flash alpha 0.9, with unchanged logical socket
coordinates. Retargeting caused no instantaneous pose change; completion restored
zero offset, unit artwork scale and zero flash alpha. A simulated fifth delivery
kept its cue visible, resolved once, closed once and retained the 1.2-second result
duration. The standalone authoring compiler emitted the existing DOTween/mscorlib
CS1701 reference warnings. No localization, reward or event settings were changed.

Round-length tuning: the owner reduced the task to three deliveries; the overall
deadline was shortened from six to four seconds. The prefab now has three centered
progress marks, and runtime defaults, event duration and authoring/preview defaults
match. Earlier five-delivery verification records above describe the previous
configuration. Compilation completed without errors. A scoped disposable-prefab
check confirmed no completion after deliveries one/two and one success on delivery
three, with duration four and three progress references. The updated prefab render
was inspected. The five-second reward duration and owner-edited spawn intervals
were preserved. No new localization entries, tests or player build were needed.

## Visual presentation, 2026-10-15

The two game prefabs and the shared activator prefab now include `MiniGameFeedback`.
It creates a texture-free uGUI widget, instruction plaques and result text at runtime,
using the existing counter font. `MiniGameSigilGraphic` draws broad functional rings,
press segments, activator symbols and large result marks in one mesh. The owner-requested
simplification removes ornamental rims, ticks, runes, rotating blades and small sparks.
The previous child graphics are disabled at initialization; their serialized
references remain intact for the legacy view path. The existing Button and listener
are retained, with the hit area reparented beside the new visual to avoid legacy
Target movement. Decorative geometry and text do not receive raycasts.

- Damage shows one complete light ring shrinking toward a broad fixed amber band.
  Its center reaches the band's outer edge at success start, the band's middle at
  perfect time and its inner edge at success end. This piecewise mapping uses the
  view's actual timing fields. The center label changes from `WAIT` to `CLICK NOW`
  only during that same success window. The legacy approach-ring geometry is hidden.
- Attack speed uses the actual remaining time and press count. Each press lights a
  thick segment and produces a ring ripple. A large count occupies the center;
  the remaining time is a thin outer circle. Its disappearing gap starts at twelve
  o'clock and grows clockwise. The hit ripple stays inside the charge segments,
  away from that timer. Lit segments use an integer count, so one press lights one
  segment in the authored five-press game. A scoped Editor check reproduced the old
  fractional comparison lighting two segments for one registered press; the integer
  calculation removes that precision boundary. More than 32 required presses retain
  a bounded 32-segment grouped display.
- Activators choose the motif from the definition's game view type, rather than its
  ID. They show a plain sword or two broad speed chevrons, one lifetime arc, soft
  breathing glow and an entry fade.
- Success shows a large check, one expanding ring and the reward type. Timing can
  show `PERFECT`; rapid success does not imply a precision grade. Failure shows a
  large X and early/late/timeout text with `NO BONUS`.
- Rewards still resolve immediately through the context. The view's `Completed`
  event waits for the 1.2-second result presentation. Appearance, pulses, result
  hold and exit use scaled time, matching the game clock. View disable cancels the
  completion tween through the existing lifecycle.
- The visual and Button stay centered on the controller's authored spawn point.
  The feedback layer does not clamp or recenter them against Canvas bounds.
  Appearance uses alpha only, starting at zero. Hover and clicks smoothly enlarge
  the artwork through one `SmoothDamp` scale, while the sibling Button keeps a fixed
  hit area. Hover contributes 3%; each click adds 4% to a decaying envelope capped
  at 7%, so their combined target never exceeds 110%. Input never resets the current
  scale or smoothing velocity. Leaving hover and repeated presses blend into the
  existing motion. Rapid accepted presses, timing clicks and activator clicks feed
  this envelope; result hover releases smoothly. Ring ripples remain separate.

The root has no generated icon texture dependency. Icon prompts, localization keys,
authoring commands and verification limits are in the
[visual authoring reference](../Reference/BattleMiniGameVisuals.md).
BL-013 through BL-016 remain outside this presentation change.

Source observation: both currently inspected event assets use `id: damage`.
`FindAvailableEventById` returns the first matching available definition. This was
not changed in the visual task; motif selection deliberately avoids that ambiguous
ID. Reachability through authored ID-based calls was not investigated.

## Enemy lethal strikes, 2026-10-29

Status: **the generated curved energy-lance silhouette is implemented and
passed scoped shader/render verification on 2026-10-30**.
Earlier checks below describe superseded presentation revisions separately from
the current contract.

An eligible full enemy attack cycle rolls the controller's `lethalStrikeChance`
to become a lethal strike. The code default is **5%**. The current MainScene
override is **1**, preserved from the owner's edits during visual iteration.
The request defers the triggering enemy attack and displays an activator while
combat continues. Its click window is 2.5 unscaled seconds in the authored
event and runs only while combat is running. Opening the game acquires the
controller's combat pause. The view uses its unscaled local clock.
An existing active mini-game prevents a second request from taking over its UI.

If the activator expires or the game fails, the pending enemy attack goes through
the normal attack and defence pipeline with attack-local Damage `More = 4`.
The project's More arithmetic makes this an additional **x5** damage factor.
Success cancels that attack's damage and attack effects. Ordinary enemy damage
values are not rebalanced by this feature. Leaving battle or disabling the request
cancels it without applying delayed damage and releases only its owned pause.
The pause otherwise remains held through the result presentation and battlefield
dimmer fade. Logical context completion does not deliver the pending attack.
The view holds its short result text for at least 0.4 seconds. On a miss, this hold
also covers the 0.16-second impact fade after the final input deadline and a
0.12-second minimum impact presentation.
It then fades out over 0.18 seconds and is deactivated; the battlefield dimmer
fades out over 0.16 seconds.
Only afterward does the
controller deliver/cancel the attack, emit the result and release its pause.
Activator expiry acquires the same pause for the dimmer fade and delayed damage.
This ordering prevents a fatal hit and death-screen callbacks from resuming combat
while the mini-game is still visible. Battle exit/reset cancellation remains immediate.

The deflection game uses these base rules:

- Seven fixed spawn slots, starting at **0.05 seconds** and spaced **0.28 seconds**
  apart. Three to five different slots are occupied, with at least one of the
  first two occupied. Only one attack can spawn in a slot.
- Every occupied slot independently rolls **33%** feint chance. If all rolls are
  feints, one random attack becomes real. There is no fixed final real attack.
  The attack type never changes its spawn time.
- Incoming attacks travel for **1.15 seconds** toward one target from small angles
  above it. Real attacks and feints have the same approach appearance and speed.
  The authored target is lower at `(0, -150)`, the source is at `(0, 73)`, and the
  target radius is 56 authored units, a diameter of 112. These are editable prefab
  RectTransforms. Every real flight ends at the center. Feints stop one radius
  plus 34 units before the center, hold for 0.08 seconds and fade in place over
  0.36 seconds using SmoothStep opacity.
- The timing reference is the projectile head touching the **outer edge** of the
  circle. For a path of length `L` and target radius `R`, contact occurs at
  `LaunchAt + flightSeconds * (1 - R / L)`. The input opens 0.035 seconds before
  contact and remains open until `CenterAt + lateTolerance`, with an authored
  late tolerance of 0.07 seconds. The previous `contactWindow` field is removed.
  The head reaches the center and stays there fully opaque through the late
  allowance. Only an unreflected shot whose deadline expires fails and begins
  its 0.16-second impact fade. Input, readiness and failure share the same deadline.
  A reflected shot starts at its actual current position and travels outward
  over 0.6 seconds, toward the side it arrived from. `reflectedAngle` is authored
  at 65 degrees from vertical, separating reflected shots from incoming lanes.
  Existing trail history remains in place rather than turning around with the head.
- Only a left mouse click inside the target circle can deflect. Space, Submit and
  clicks elsewhere do not count. A click without an eligible real attack starts
  **0.45 seconds** of recovery; clicks during recovery do not extend it.
- A real attack whose after-center allowance expires without deflection fails
  the game. A feint or empty click alone does not fail it. Recovery is shown on
  the circle so the player can see why a following real attack was not deflected.
- Success waits for all remaining selected feints to finish after the real
  attacks have been deflected. The running HUD does not expose the real-attack
  total or announce success before the remaining attacks finish.

The authored event game-time value is 4 seconds. The view advances its unscaled
gameplay clock directly; spawn, flight, input-window and recovery use the authored
timings above. There is no independent timeout failure: only an unreflected real
attack landing can fail the game.

The lethal UI uses stock Images and TextMeshPro components authored in its prefab,
with serialized references on `LethalStrikeMiniGameView`. Its target uses
`Assets/Sprites/Hits/Ring.png` and the generated shield silhouette
`Assets/Sprites/UI/MiniGames/LethalStrikeShield.png`. The fill, ring, shield,
radial recovery arc, press ripple and instruction are visible and editable in the
Editor. Text uses `Assets/Sprites/Fonts/RubikFont.asset`. `Presentation` has an
authored uniform scale of 1.2, enlarging the circle, flight layout, viewport and
text together without changing rhythm timings. The layout has no surrounding
panel or bottom bar; `InstructionBackground` is a dark, non-interactive stock
Image behind only the instruction/result line. Hover, presses, readiness colors, results and fades
use owned unscaled DOTween transitions. Disabling the view cancels its tweens.
Recovery changes the ring to gray and shows a radial countdown. One short
instruction or result appears under the circle. The separate
`Assets/Prefabs/UI/MiniGames/LethalStrikeActivator.prefab` contains its authored
filled target, shield, deadline Image, Button and mouse-only pointer component.
It does not use the ordinary activator's procedural `MiniGameFeedback` presentation.
For a lethal request, `PositionLethalActivator` projects the triggering enemy's
active `UnitShapeView` center into the activator parent's Canvas, falling back to
the enemy Transform when no shape is present. `lethalActivatorCamera` references
MainScene's `BattleCamera`; `lethalActivatorJitter` adds a small independent offset
of up to 18 horizontal and 14 vertical UI units. MainScene renders battle directly
through its Screen Space Camera Canvas, so this projection needs no RenderTexture
viewport remapping. Ordinary random activator placement is unchanged.

`LethalStrikeBattleOverlay` darkens the battlefield from activator spawn through
the mini-game and exit. It is an authored inactive child of `BattleRoot`, assigned
to the controller's `lethalBattleOverlay` reference, with serialized `group` and
`overlayCanvas`. Its Canvas keeps the activator/game above the shade and intercepts
battlefield pointer input. There is no runtime dimmer construction, name-based
fallback search or component creation. Missing authored overlay configuration
prevents a lethal request from starting. The lethal prefabs contain their own
Canvas and GraphicRaycaster components.

Five pre-authored `LethalStrikeProjectileView` objects each contain one Quad with a
MeshRenderer for the animated red energy lance, an actual native TrailRenderer, and a
small backward-spark ParticleSystem. An authored orthographic Camera and
RenderTexture display these effects through a RawImage in the UI. Runtime code
changes positions, opacity, shader direction and effect playback; it does not build
the hierarchy or draw custom meshes. The TrailRenderer preserves its world-space
path samples during reflection. Its shader adds mild geometric and color
irregularity without rotating or rebuilding that history. Only the head's flow
direction and the backward spark emitter change direction. Real attacks and
feints share the same red effects. Shader clocks and sparks use unscaled time;
native TrailRenderer aging uses Unity time, which keeps advancing during the
combat-tick pause. Stable per-slot seeds avoid extra gameplay random rolls. See the
[native projectile rendering contract](../Reference/UnitShapeRendering.md#lethal-strike-ui-projectiles).
The effect stage compensates for its Canvas parent's scale, retaining a world
scale of one and a fixed `0.01` world-units-per-UI-unit mapping. The authored trail
width is 0.0825 world units, about 8.25 local UI units before the presentation's
1.2 scale, and its lifetime is 0.22 seconds. Each projectile has authored scale
1.5, enlarging its head and sparks relative to the overall layout; the native
trail width is authored separately because it uses world units. Shader geometry
irregularity is 0.006 before projectile scale. Layer 31, `MiniGameVfx`, is dedicated to
these renderers and the projectile Camera; MainScene's BattleCamera and
SkillTreeCamera exclude it. Only the authored effect Camera renders that layer
into the UI viewport. This prevents scene-camera leakage and thick world-space
trails under the Screen Space Camera Canvas.
No new status effect, modifier definition, EffectVisualType, tooltip description
or tooltip database entry is required.

These strings remain registered in **GameUI**, with IDs in
`Assets/Localization/GameUI Shared Data.asset` and text in
`Assets/Localization/GameUI_en.asset`:

| Key | English text |
| --- | --- |
| minigame.lethal | LETHAL STRIKE |
| minigame.lethalRule | CLICK WHEN THE SHOT TOUCHES THE RING |
| minigame.lethalReady | READY |
| minigame.lethalCooldown | RECOVERING |
| minigame.lethalReflected | STRIKE DEFLECTED |
| minigame.lethalMissed | STRIKE LANDED |
| minigame.lethalActivator | CLICK TO DEFLECT |

The current view uses `minigame.lethalRule`, `minigame.lethalReflected` and
`minigame.lethalMissed` for its single instruction/result line. Only the English
instruction value changed in this correction; the result strings were reused.
The other four keys remain registered but unused. No new keys, Russian/German
translations or empty locale entries were added; existing translations are preserved.
BL-013 through BL-016 are not closed by this record; ordinary reward-game timing,
rewards and broader modal
interactions retain their separate verification requirements.

Authored and connected in `Assets/Scenes/MainScene.unity`:

- `Assets/Prefabs/UI/MiniGames/LethalStrikeMiniGame.prefab`, containing the stock
  Image target, shield sprite, Rubik instruction/result, five native projectile
  objects, effect Camera and RenderTexture viewport.
- `Assets/Prefabs/UI/MiniGames/LethalStrikeActivator.prefab`, containing the authored
  lethal activation UI and mouse-only input target.
- `Assets/Scripts/Battle/MiniGames/Events/LethalStrike.asset`, ID `lethalStrike`,
  activation time 2.5 seconds, base game time 4 seconds, no reward or random spawn.
- MiniGameManager references the event, BattleTickSystem, the authored dimmer under
  `BattleRoot` and `BattleCamera` through `lethalActivatorCamera`. The current
  owner-edited chance 1 and attack-local More value 4 are preserved. Chance and
  the activator's local jitter are adjustable on that component.

Current generated-silhouette verification on 2026-10-30: the PNG was imported
with source alpha and assigned to both authored head and spark materials.
ShaderUtil reported no messages or errors before and after native rendering.
An edit-mode preview of the existing prefab used Screen Space Camera, the same
1920x1080 reference resolution and effect-stage world scale one. A camera capture
confirmed the curved red lance silhouette and rear cutout at incoming and
outgoing angles. The screen capture was blank outside Play Mode; the inspected
capture used the scene camera, which includes this camera-space Canvas.
The original MainScene was restored and temporary objects/capture assets removed.
No C# gameplay changes, tests, Play Mode session or player build were needed.


Historical size/deflection/readability verification on 2026-10-30: Unity
`recompile_status` completed without compiler errors. A scoped Screen Space Camera
preview confirmed presentation scale 1.2, projectile scale 1.5, world head width
0.45, native trail width 0.0825 and effect-stage world scale one. Left/right
reflection directions were `(-0.9063, 0.4226)` and `(0.9063, 0.4226)`.
The larger triangles, side paths and dark Rubik instruction backdrop were rendered
and inspected. Spawn delay 0.05, interval 0.28 and flight 1.15 remained unchanged.
The backdrop does not receive raycasts. The console contained earlier Pipeline
unknown-command errors, with no new gameplay exception from this preview.
Original MainScene/play-start/background settings were restored and temporary
preview assets removed. No test files, test suites or player build were added or run.

Historical triangle/deadline/scale verification on 2026-10-30: Unity
`recompile_status` completed with `failed=false` and no compiler errors. The saved
prefab has trail width 0.055, lifetime 0.22 and `lateTolerance` 0.07. Layer 31 is
named `MiniGameVfx`; after restoring MainScene, both BattleCamera and
SkillTreeCamera were confirmed to exclude it.

A scoped Play Mode scene used a Screen Space Camera Canvas with orthographic
camera size 5 and reference resolution 1920x1080, matching MainScene's actual
parent lossy scale of approximately 0.009259. The effect stage retained world
scale `(1, 1, 1)`, projected trail width was 5.5 UI units, and the directional
triangles/thin trails were rendered and inspected. ShaderUtil returned no messages
for either projectile shader. A real shot did not fail at `CenterAt - 0.01`;
a click at `CenterAt + 0.04` was accepted, and the head still had opacity 1 then.
Original MainScene, play-start scene and background settings were restored, and
the temporary preview asset was removed. No test files, test suites, full campaign
or player build were added or run. Future verification must retain the actual
Screen Space Camera configuration; an overlay-only preview does not reproduce it.

Historical MeshRenderer/TrailRenderer verification on 2026-10-30: Unity reported scripts up to date; after the
spawn-only trail fix, `recompile_status` completed with no compiler errors. The
saved prefab contains five MeshRenderer heads, five TrailRenderers and five spark
ParticleSystems, a diameter-112 target and the unchanged 1.15-second flight.
A scoped Play Mode check confirmed that a missed shot ends exactly at the center,
its mid-impact opacity is 0.5, and the result presentation covers that arrival.
Feints remained stationary 90 units from the center; opacity at one-quarter and
three-quarters of their fade was approximately 0.84375 and 0.15625.

An edge click was accepted. Across reflection, the existing 22 TrailRenderer
positions retained their coordinates while a new position was appended; sampled
history drift and renderer rotation change were zero. New paths are cleared and
seeded only after the emitter moves into place, preventing a segment from its
previous spawn. A final native render was inspected after that fix. ShaderUtil
returned no messages for the head or replacement trail shader.

A projection-only probe used an existing visible UnitShapeView with MainScene's
BattleCamera and the same activator-placement helper. Its local offset
`(-7.81, -6.02)` stayed within the authored `(+/-18, +/-14)` jitter. Source inspection
confirmed that the lethal request passes its triggering enemy to that helper;
this was not a complete battle/campaign playtest. Original scene, play-start scene
and background settings were restored, and the temporary preview was removed.
No test files, test suites or player build were added or run.

Historical edge-contact/native-particle/prefab verification on 2026-10-29: Unity CLI
`recompile_status` completed with `failed=false` and no compiler errors. The
authored prefab contained 29 transforms and five native projectile slots; the
instruction font's actual face family was `Rubik`. At the calculated contact time,
the projectile head was 47.999996 units from the target center against a radius of
48, and a mouse click at `ContactAt + 0.005` was accepted. The native world-space
trail retained 24 existing particles across reflection with maximum sampled
world-position drift of zero. A rendered capture after Canvas layout settled was
inspected and confirmed the red head and native trail through the authored
Camera/RenderTexture viewport. ShaderUtil returned no messages for either the
head shader or the WispGlow trail shader after native GPU rendering. MainScene's
saved `lethalBattleOverlay` references the configured authored dimmer prefab
instance, and the owner's chance value of 1 was preserved. The original scene,
play-start scene and background settings were restored; the temporary preview
scene and capture assets were removed. A guarded scene cleanup normalized only
byte-identical generated Texture2D IDs against the pre-authoring backup, retaining
the authored changes and owner edits. `git diff --check` passed. These checks do
not repeat the earlier fatal-hit scenario and do not claim a full campaign or
player build.

After the render check, the final view change prevents readiness coloring from
overwriting a resolved result. The Editor's subsequent recompile request remained
in `triggered` state and main-thread CLI commands timed out. The final view and
its internal tween helper were therefore compiled separately with Unity
6000.4.6f1's bundled Roslyn compiler and existing project references:
`dotnet.exe csc.dll @Temp/LethalPrefabCompile/compile.rsp`, exit code 0.
This does not claim that the final Editor domain reload completed. Automatic
opening of the prefab could not be confirmed; Computer Use also denied access
to the Unity window. The authored prefabs and scene references were already saved.

Historical center-timing correction verification on 2026-10-29: Unity CLI `recompile_status`
completed with `failed=false` and no compiler errors. A scoped Play Mode check of
the actual prefab confirmed that the late head stayed at the center at
`CenterAt + 0.07`, a center click at `CenterAt - 0.07` was accepted, the reflected
head had no position jump, and the return direction matched the incoming line
with a dot product of 1. The instruction text matched the current English value.
A Game View capture of the shield/contact cue, instruction and red fireballs was
inspected; a separate capture confirmed the filled shield-and-bolt activator.
ShaderUtil returned no messages after rendering. Temporary preview assets were
removed and the original scene/start-scene/background settings restored.
This check does not claim a full campaign or player build.

Earlier verification on 2026-10-29, before the center-timing correction: Unity CLI
`recompile` and `recompile_status` reported
`failed=false`, `compilationFailed=false` and no compiler errors. A scoped Play
Mode check used temporary production Unit/EnemyUnit, Attacker, BattleTickSystem,
controller, activator and view components with temporary chance 1. A base physical hit of 1 caused exactly
5 damage on activator expiry and on an actual missed mini-game strike; success
caused zero damage. The source damage stayed 1. The check confirmed immediate
same-tick action interruption, pause release, preservation of an independent pause
owner, circle-only input, nonfatal empty clicks and cooldown clicks not extending
recovery. Slot uniqueness, 3–5 attacks and early-slot occupancy were also checked.
A Game View capture of the then-current prefab was inspected. That visual revision
checked text/panel absence, shader/material binding, stationary feint fade, and
pause ownership during both the view and dimmer fades. A fatal 5-damage hit against
4 HP was delivered only after the view was inactive and the shade alpha was zero;
success and activator expiry followed the same exit ownership contract. ShaderUtil
reported no messages after rendering the fireballs. The temporary scene was removed
and the original editor scene/start-scene/background settings restored. No test
files, test suites, player build or location balance campaign were added or run.

### Projectile silhouette generation

`Assets/Sprites/UI/MiniGames/LethalStrikeProjectileMask.png` was generated with
the built-in image generator from the owner's black contour sketch, followed by
one cleanup edit. It is a downward-pointing white alpha mask with curved flanks,
a sharp nose and a deep open U-shaped rear cutout. The source has real alpha;
Unity imports it as an uncompressed single Sprite, with bilinear filtering, Clamp
wrap and no mipmaps. Both the head and spark materials serialize it in `_MainTex`.
The shader rotates sampling with `_Direction` and supplies animated red paint
inside the image alpha; it no longer computes a triangle contour. No C# drawing
or code-based image editing produced this asset.

Initial prompt:

```text
Use case: sketch-to-render. Asset type: a single tintable Unity VFX alpha-mask texture, not a finished illustration. The attached image is a shape reference only: follow the OUTER BLACK HAND-DRAWN CONTOUR, ignoring the red triangle and blue editor background completely. Create one solid pure white projectile silhouette on a genuinely transparent background. It points straight DOWN: one elongated sharp lower tip, gently convex curved outer flanks, two slender pointed rear horns at the upper left and upper right. Between the horns is a deep smooth U-shaped concave cutout, open to the transparent background above; its lowest point is roughly forty percent down from the top of the silhouette. The lower body is continuous solid fill, broad near the bottom of that U and narrowing smoothly to the single bottom tip. Approximate length-to-width ratio 1.9:1. This is a curved magical energy lance/flame dart, not a literal triangle, arrow shaft, crescent moon, shield emblem, or fork. Square canvas. Symmetric centered silhouette occupying about 76 percent of canvas height and 40 percent of canvas width, with generous clean transparent padding. Completely uniform opaque white fill inside the contour, crisp smoothly antialiased edges. No stroke or black outline, no inner artwork, no bevel, no shading, no glow, no gradient, no particles, no texture, no background color, no shadow, no text or watermark. Preserve true alpha transparency outside the silhouette and inside the open rear U-cutout. The game supplies animated red energy and trails separately.
```

Cleanup prompt:

```text
Use case: precise-object-edit. Clean this Unity VFX alpha-mask sprite while preserving its exact silhouette and square framing. Keep the long downward sharp tip, convex sides and two upper rear horns separated by the deep open U-shaped cutout. Make the entire interior uniformly opaque pure white. Remove every thin dark outline, internal thin line, edge scratch, detached speck and stray pixel. Replace the distressed perimeter with a perfectly smooth clean antialiased edge, keeping the same contour and proportions. Absolutely no gray shading, grain, texture, bevel or glow. Preserve genuine alpha transparency outside the silhouette and throughout the open U cutout. One single clean contiguous white shape on a genuinely transparent background.
```


### Shield sprite generation

`Assets/Sprites/UI/MiniGames/LethalStrikeShield.png` was generated with the built-in
image generator, then cleaned with one image edit. Preserve transparency and import
it as a tintable Sprite; the prefab owns its size and color. No C# drawing or
code-based image editing produced this silhouette.

Initial prompt:

```text
Use case: logo-brand. Asset type: tintable game HUD sprite, readable at 32 pixels. Primary request: one centered solid pure white classic shield silhouette on a genuinely transparent background. Broad flat top with subtly chamfered shoulders, smooth sides tapering to a pointed bottom. Clean bold symmetric shape, simple complete solid fill. Square composition with approximately 15 percent transparent padding on every side. No inner decorations, no cutouts, no border or outline, no lighting, shadow, gradients, texture, text, letters, logos or watermark. Preserve true transparent alpha outside the shield.
```

Cleanup edit prompt:

```text
Clean up this game HUD shield icon while preserving its exact centered shape and proportions: make the shield a completely uniform pure white solid silhouette with a perfectly smooth, crisp antialiased perimeter. Remove every stray pixel, speck, distressed edge, bump, grain and texture. Keep its broad straight top, chamfered shoulders, tapered sides and pointed bottom, and the existing square framing and transparent padding. Preserve a genuinely transparent background outside the shield. Absolutely no border, cutout, inner detail, gradient, shadow, glow, text or watermark. It must look like a clean flat vector silhouette suitable for tinting at 32px.
```

## Verification and sources

Suggested checks: unlock reference counts, random versus triggered entry points,
expired versus cleared icons, duplicate completion signals, leave during result
animation, scaled-time pause, missing view, frequency targeting and buff replacement.
No runtime tests were run in this documentation pass.

- `Assets/Scripts/Battle/MiniGames/BattleMiniGameController.cs`
- `Assets/Scripts/Battle/MiniGames/RandomBattleMiniGameSpawner.cs`
- `Assets/Scripts/Battle/MiniGames/BattleMiniGameRules.cs`
- `Assets/Scripts/Battle/MiniGames/BattleMiniGameEventDefinition.cs`
- `Assets/Scripts/Battle/MiniGames/BattleMiniGameRunContext.cs`
- `Assets/Scripts/Battle/MiniGames/BattleMiniGameReward.cs`
- `Assets/Scripts/SkillTree/Modifiers/MiniGames/MiniGamePowerModifier.cs`
- `Assets/Scripts/SkillTree/Modifiers/MiniGames/MiniGameSpawnFrequencyModifier.cs`
- `Assets/Scripts/SkillTree/Modifiers/MiniGames/IgnoredMiniGamesGrantPartialRewardModifier.cs`
- `Assets/Scripts/SkillTree/Modifiers/MiniGames/UnlockMiniGameEventModifier.cs`
- `Assets/Scripts/Battle/MiniGames/Views/ManualCompleteMiniGameView.cs`
- `Assets/Scripts/Battle/MiniGames/Views/RapidClickMiniGameView.cs`
- `Assets/Scripts/Battle/MiniGames/Views/TimingClickMiniGameView.cs`
- `Assets/Scripts/Battle/MiniGames/Views/EchoRunesMiniGameView.cs`
- `Assets/Scripts/Battle/MiniGames/Views/EchoRunesActivatorFeedback.cs`
- `Assets/Scripts/Battle/MiniGames/Views/DirectionalDragMiniGameView.cs`
- `Assets/Scripts/Battle/MiniGames/Views/LethalStrikeMiniGameView.cs`
- `Assets/Scripts/Battle/MiniGames/Views/LethalStrikeProjectileView.cs`
- `Assets/Scripts/Battle/MiniGames/Views/LethalStrikeBattleOverlay.cs`
- `Assets/Scripts/Battle/MiniGames/LethalStrikeActivatorPointerInput.cs`
- `Assets/Scripts/Battle/Attacker.cs`
- `Assets/Scripts/Battle/BattleTickSystem.cs`
- `Assets/Scripts/Battle/MiniGames/Rewards/MiniGameDamageBuffReward.cs`
- `Assets/Scripts/Battle/MiniGames/Rewards/MiniGameMoreStatBuffEffect.cs`
- `Assets/Scripts/Battle/MiniGames/Rewards/MiniGameElementalDamageBuffReward.cs`
- `Assets/Scripts/Battle/MiniGames/Rewards/MiniGameElementalDamageBuffEffect.cs`
- `Assets/Scripts/Battle/MiniGames/Rewards/MiniGameCritChanceBuffReward.cs`
- `Assets/Scripts/Battle/MiniGames/Rewards/MiniGameCritChanceBuffEffect.cs`

## Lethal Strike introduction

Lethal Strike cannot trigger in `level-1` or `level-2`. Its first warning reports
`lethalstrike.spawned`, independently of ordinary mini-games. The catalog topic
`lethal_strike` uses the existing profile-persisted tutorial completion and skip rules.
The warning countdown and activation pause while the tutorial sets time scale to zero.
Tutorial text uses `tutorial.lethalStrike.title` and `tutorial.lethalStrike.paragraph1` through `paragraph3` in the `Tutorial` table, with English entries only. Russian and German translations are not authored.

## Onslaught, 2026-11-08

Onslaught is the Strength reward mini-game, authored as an ordinary event with
the unique ID `onslaught`. It reuses the controller, activator lifecycle,
`IBattleMiniGameView` result contract and temporary stat-reward pipeline used by
Echo Runes and Critical Focus.
The new view and physical-damage reward/effect are runtime classes; the four
tree modifiers are configured `.asset` definitions of existing modifier classes.

### Interaction and timing

The vertical meter starts empty. Each separate button click adds 0.15 of its
capacity; it continuously loses 0.2 per scaled second. The fill is clamped to
0–1. Holding the button does not repeat clicks. The upper 0.8–1 range is the target
zone. Remaining in that zone for 1.5 consecutive seconds completes the game
immediately. Dropping below 0.8 resets the hold progress. The run fails if its
five-second duration expires before a successful hold.

`OnslaughtMiniGameView` takes the actual duration from `context.Duration`; its
serialized five-second value is a fallback for a missing context. The logical
meter, timer and hold-progress fill display their current values directly.
Elapsed drain is settled before accepting each click. A tick crossing the zone
boundary credits only the time actually spent above the threshold; a long frame
cannot extend the valid hold. Successful hold completion at the exact deadline
is resolved before timeout. These values implement the selected initial design;
they are not a playtested balance specification.

### Authored UI and result lifecycle

- [Game prefab](../../Assets/Prefabs/UI/MiniGames/OnslaughtMiniGame.prefab)
  contains an open 50-by-244 column with a thin warm-white outline, small gold
  side markers for the upper 20 percent, a circular press pad, timer,
  title/instruction text and success/failure presentations. The rectangular
  `Panel` and `PanelFrame` were removed in the 2026-11-09 visual revision.
  The target region has no filled gold slab; `zoneGlow` now references the thin
  threshold line. `holdProgressFill` is a radial ring around the press pad.
- [Activator prefab](../../Assets/Prefabs/UI/MiniGames/OnslaughtActivator.prefab)
  contains a miniature native UI gauge inside its expiry ring and an authored
  button, using the existing `BattleMiniGameActivator` contract. Its `Timer`
  uses the same ring sprite and radial-fill settings as
  [CriticalFocusActivator](../../Assets/Prefabs/UI/MiniGames/CriticalFocusActivator.prefab).
  Only the outer ring depletes; the central gauge and background remain static.
- Text uses the project Rubik TMP font. The press pad contains two native UI
  [DirectionChevron](../../Assets/Sprites/UI/MiniGames/DirectionChevron.png)
  glyphs. Onslaught's game and activator UI use no Strength, Physical or other
  skill-tree artwork.
- `Assets/Sprites/UI/MiniGames/OnslaughtPressRing.png` is a UI-only copy of the
  existing `Assets/Sprites/Hits/Ring.png` and is used for press feedback. The
  improvised `OnslaughtGauge.png` status sprite and its mapping were removed.
  `EffectVisualType.MiniGamePhysicalDamageBuff` remains ID 38; the
  [effect icon config](../../Assets/Scripts/Visual/EffectIconsConfig.asset)
  uses its existing default fallback until dedicated generated buff art is
  assigned. Native UI controls are separate from that artwork workflow.
- All static hierarchy, native uGUI Images, TMP labels and component references
  are serialized in the prefabs. No static UI is constructed at runtime and no
  custom procedural Graphic is introduced.
- The flat fill sprite, `Assets/Sprites/UI/MiniGames/MiniGameSquare.png`, is a
  project-local copy of Unity's existing native Square sprite, used by the meter,
  gauge details and timer. It is a UI primitive rather than generated icon art.
- Scaled DOTween transitions animate the entry fade, click recoil/flash, target
  threshold-line emphasis and result scale/fade. Retargeting kills the owned tween without
  completing it; disabling or destroying the view releases listeners and owned
  tweens. Onslaught has no sound trigger; the earlier `ui.click` call was removed
  on 2026-11-09.

The view resolves `context.Complete` once, applies the reward immediately on
success and then completes its result animation before emitting `Completed` for
controller teardown. Cancellation on battle exit retains the ordinary controller
behavior. The [visual board](../../Reports/Visuals/OnslaughtMiniGame.png) records
the authored presentation separately from live interaction verification.

### Event, reward and modifier assets

The [event](../../Assets/Scripts/Battle/MiniGames/Events/Onslaught.asset) references
both prefabs and
[PhysicalDamageBuffReward](../../Assets/Scripts/Battle/MiniGames/Rewards/PhysicalDamageBuffReward.asset).
Its activation lifetime is four seconds, game duration five seconds, base power
one, random interval 60–120 seconds and triggered-spawn cooldown 30 seconds.
The game uses default placement and zero offset. It becomes available through
the existing unlock modifier; it was not added to the controller's `initialEvents`
and no tree node was assigned by this implementation.

At power one, success grants 0.3 More Physical Damage for 15 seconds.
`MiniGamePhysicalDamageBuffReward` scales the magnitude by captured mini-game
power and reward multiplier. `MiniGamePhysicalDamageBuffEffect` derives from
`MiniGameMoreStatBuffEffect`, targeting `StatType.PhysicalDamage`. Reapplication
inherits same-type magnitude replacement and duration refresh, and removal
releases its runtime modifier. Score does not alter reward magnitude.

All four tree definitions live under
`Assets/Scripts/SkillTree/Modifiers/MiniGames` and were copied from the matching
Echo Runes assets with fresh GUIDs. They retain PreAttribute priority,
`affectAllEvents=0` and the exact Onslaught event reference:

| Asset | Existing modifier class | Setting |
| --- | --- | --- |
| [UnlockOnslaughtMiniGame.asset](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/UnlockOnslaughtMiniGame.asset) | UnlockMiniGameEventModifier | Unlock Onslaught |
| [OnslaughtPowerModifier_0.2.asset](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/OnslaughtPowerModifier_0.2.asset) | MiniGamePowerModifier | increasedPower = 0.2 |
| [OnslaughtSpawnFrequencyModifier_0.2.asset](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/OnslaughtSpawnFrequencyModifier_0.2.asset) | MiniGameSpawnFrequencyModifier | increasedFrequency = 0.2 |
| [IgnoredOnslaughtGrantPartialRewardModifier0.2.asset](../../Assets/Scripts/SkillTree/Modifiers/MiniGames/IgnoredOnslaughtGrantPartialRewardModifier0.2.asset) | IgnoredMiniGamesGrantPartialRewardModifier | rewardPercent = 0.2 |

The new event was also appended to `allEventDefinitions` on the existing unlock
assets and the new Onslaught unlock asset, preserving the other event references.
This keeps their existing all-events mode current without a runtime asset scan.
Power, frequency and partial-reward definitions use the existing runtime-binding
and node-power scaling behavior; no modifier class, timer modifier or new binding
contract was added.

### Localization and tooltip registration

Added Shared Data keys and English table entries:

| Table | Key | English text |
| --- | --- | --- |
| GameUI | minigame.onslaught | ONSLAUGHT |
| GameUI | minigame.onslaughtRule | CLICK AND KEEP THE METER IN THE TOP ZONE |
| GameUI | minigame.physicalDamageReward | PHYSICAL DAMAGE BOOSTED |
| Descriptions | effect.miniGamePhysicalDamageBuff.name | Onslaught |
| Descriptions | effect.miniGamePhysicalDamageBuff.description | Grants [[0]]% more {physical\|Physical Damage} for [[1]] seconds. |

The view reuses the existing `GameUI` result keys `minigame.success`,
`minigame.timeout`, `minigame.fail` and `minigame.noReward`, including their English
runtime fallbacks. The modifier assets reuse the existing `Modifiers` keys:

- `modifier.unlockMiniGameEvent.description`
- `modifier.miniGamePower.single.description`
- `modifier.miniGameSpawnFrequency.single.description`
- `modifier.ignoredMiniGamesGrantPartialReward.single.description`

No new `Modifiers` entries were needed. The five new keys above remain translator
TODOs for Russian and German; existing translations were preserved and no empty
`ru` or `de` entries were added.

The reused `Modifiers` English texts are respectively `Adds a battle mini-game to
the pool.`, `[[0]]% increased reward power for the selected battle mini-game`,
`The selected battle mini-game appears [[0]]% more frequently`, and `Ignoring the
selected battle mini-game grants [[0]]% of its reward`.

[MiniGamePhysicalDamageBuff](../../Assets/Scripts/TooltipSystem/Descriptions/MiniGamePhysicalDamageBuff.asset)
uses the two `Descriptions` keys above and is registered as
`miniGamePhysicalDamageBuff` in
[TooltipTerms](../../Assets/Scripts/TooltipSystem/TooltipTerms.asset). Its
`physical` keyword resolves to the existing Physical Damage description. Effect
names and tooltip titles remain plain text; keyword links belong in descriptions.

### Icon Generation Prompt

The reward icon should follow the existing dedicated mini-game buff artwork.
The inspected references are
[DamageMiniGameIcon](../../Assets/Sprites/Icons/DamageMiniGameIcon.png),
[AttackSpeedMiniGameIcon](../../Assets/Sprites/Icons/AttackSpeedMiniGameIcon.png),
[CritFocusMiniGameIcon](../../Assets/Sprites/Icons/CritFocusMiniGameIcon.png) and
[EchoRunesMiniGameIcon](../../Assets/Sprites/Icons/EchoRunesMiniGameIcon.png).
They use bold weapon or energy silhouettes, diagonal motion, angular painterly
facets, bright highlights and near-black backgrounds. The workflow calls for
dedicated generated buff art; it does not reuse generic Strength or Physical
tree artwork or substitute a diagram of the UI gauge. The folder name `Icons`
does not determine whether an asset belongs to this workflow.

Ready-to-copy English prompt:

```text
Create a square fantasy RPG buff icon showing one massive ivory-steel warhammer smashing into cracked dark stone. Make the hammer the dominant diagonal silhouette, with a broad heavy head, sharp metallic highlights and a concentrated crimson and amber impact burst beneath it. Match the existing mini-game reward icons: bold angular painterly facets, energetic diagonal brush strokes, deep near-black background and strong light-dark contrast. Keep the composition simple and readable at small status-icon sizes. No interface elements, gauges, frames, text, letters, numbers, logos or watermark.
```

Short subject for the existing Scenario **Icons** workflow:

> A massive steel warhammer smashing cracked stone with a crimson and amber impact burst.

Only the prompt was requested in this correction. No buff artwork was generated,
downloaded, imported or assigned.

The three generic bonus concepts retain the existing
[reward-power, spawn-frequency and partial-reward prompts](#icon-generation-prompts).
Those prompts also apply only to tree-node art; they are not mini-game UI asset
instructions. They remain prompt deliverables rather than generated assets.

### Manual Unity Editor Steps

Assign `UnlockOnslaughtMiniGame.asset` to the intended Strength tree node, and
assign the three optional bonus definitions to the chosen supporting nodes.
Node selection and balance placement were not specified. The event, prefabs,
reward and tooltip registration are configured. Generate dedicated buff artwork
through the existing icon workflow, import the chosen sprite when requested and
map it to `EffectVisualType.MiniGamePhysicalDamageBuff`, ID 38, in
`Assets/Scripts/Visual/EffectIconsConfig.asset`. Until then, the effect uses the
configured default icon. An optional custom tree-node icon remains a separate
tree-authoring task.

### Verification and limits

The initial UI-authoring and content-authoring Unity `run_script` calls completed without
script diagnostics. Their readback confirmed the event settings, four single-event
modifier definitions and values, updated unlock lists, five English entries,
registered tooltip links and ID 38 icon mapping. Scoped compilation and visual/
interaction checks on 2026-11-08 then established the following:

- `unity recompile --project-path C:/UnityProjects/SkillTree --timeout 60 --format json`
  completed with `compilationFailed=false`, zero compiler errors and zero compiler
  warnings. The CLI separately reported this project's old Pipeline command names.
- The authored prefab was rendered in an isolated preview scene and inspected in
  buildup, hold-progress and success states. The visual board is an illustrative
  prefab render, not a capture of a normal combat encounter.
- In Play Mode, the existing controller unlocked and spawned the event, and its
  activator opened the authored view. Discrete left-click UI events delivered to
  the authored Button completed the hold at 1.5 seconds, resolved success at about
  2.43 elapsed seconds and left `MiniGamePhysicalDamageBuffEffect` on the player.
  The advancing frame count confirmed an active player loop. No tree node was
  changed; the temporary unlock and controller state were discarded on Play exit.
- Native pointer simulation did not deliver input in the temporary screen state.
  The successful Button-event check covers the event-handler path after raycasting;
  mouse hit testing in a normal combat screen and manual balance remain unverified.
- Final preview cleanup detaches its render target before release. Earlier
  temporary-preview cleanup errors and CLI compatibility errors remain in Console
  history; they are not gameplay exceptions or current compiler errors. The Editor
  returned to Edit Mode with time scale one and the original background setting,
  and MainScene remained clean.

These 2026-11-08 results describe the original implementation and are historical
evidence for its gameplay path. They do not establish pointer input or appearance
for the revised presentation.

The earlier 2026-11-09 visual revision changed the two prefabs, their dedicated UI
sprites and the status-icon mapping. Gameplay values, reward, modifier assets,
localization keys and `OnslaughtMiniGameView.cs` were unchanged by that pass.
Verification for that asset-only revision consisted of scoped prefab readback and isolated
visual rendering. The final authoring calls completed without script diagnostics;
dependency readback confirmed neither prefab references `Assets/Sprites/Icons`,
and status mapping 38 then resolved to the temporary UI gauge sprite. That visual
board was rendered and inspected in buildup, hold-progress and activator states.
No compilation, new Play Mode check, test suite or player build was run for this
earlier visual change. Existing MainScene edits belong to the user and are outside this
revision's scope.

The subsequent 2026-11-09 owner correction removes the click sound, removes the
improvised status sprite and clears its mapping, and matches the activator timer
to Critical Focus's outer-ring presentation. The dedicated buff icon is a prompt
deliverable pending the manual artwork workflow above. Scoped compilation and
activator render/readback for this correction completed as follows:

- `unity recompile --project-path C:/UnityProjects/SkillTree --timeout 60 --format json`
  completed with no compiler errors or compiler warnings. The CLI separately
  reported its existing old-Pipeline-command compatibility warning.
- The final authoring call completed without script diagnostics. Readback
  confirmed the timer uses Critical Focus's exact ring sprite, radial fill method,
  origin and direction; the center is fully opaque and static.
- The [activator timer render](../../Reports/Visuals/OnslaughtActivatorTimer.png)
  was inspected at 100%, 50% and 20%. Only the outer ring changes between states.
- The improvised `OnslaughtGauge.png` and its metadata were removed, and the ID 38
  icon mapping was cleared. The Onslaught view and its two prefabs have no audio
  cue or audio-component references. MainScene and the owner's existing changes
  to the shared MiniGameActivator prefab were not edited by this correction.

The historical checks above do not establish current pointer input or balance;
neither was rechecked for these scoped presentation corrections.

No tests or player build were requested or run for this implementation.

Runtime sources:

- `Assets/Scripts/Battle/MiniGames/Views/OnslaughtMiniGameView.cs`
- `Assets/Scripts/Battle/MiniGames/Rewards/MiniGamePhysicalDamageBuffReward.cs`
- `Assets/Scripts/Battle/MiniGames/Rewards/MiniGamePhysicalDamageBuffEffect.cs`
