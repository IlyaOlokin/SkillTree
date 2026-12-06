# Audio cues and volume settings

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Menus](MenusAndScreenFlow.md)

Status: **UI, combat and mini-game cues wired, 2026-12-01**. Covers the project's cue
player, source pooling, cue triggers, music transitions and volume controls. See the
[audio production plan](../Reference/AudioProductionPlan.md) for the palette,
source libraries and authoring workflow.

## Production planning snapshot, 2026-11-04

A bounded read-only source/serialized-asset check found three definitions in
`Assets/Audio/AudioCueLibrary.asset`: `ui.click`, `ui.nodeAllocation` and
`combat.attack.sword`. `UnitVisual` and the Unit prefab also request hammer/staff
attack cues that are absent from this library. Attack audio runs with the visual
attack request; it does not establish confirmed-impact synchronization. Future
sound authoring should distinguish swing/cast initiation from actual hit/block
outcomes. Master/SFX/Music routing exists; separate UI/Combat/MiniGames/Ambience
groups in the production plan are proposed additions. No existing clip was
auditioned and no runtime behavior or asset wiring was changed by this check.

## Runtime ownership

GameAudio exposes a singleton Instance. Awake destroys a duplicate's GameObject;
the accepted instance optionally survives scene loads (default enabled), builds
its cue lookup, creates/configures sources and applies available saved volumes.
No claim is made here that every scene instantiates or correctly wires it.

As of 2026-10-03, `SubsystemRegistration` clears the static `Instance` before scene
startup, including when Domain Reload is disabled. `Awake` registers the current
instance and `OnDestroy` still clears its ownership. Compilation was checked;
repeated Play Mode entry without Domain Reload was not playtested.

AudioCueLibrary contains definitions with an ID, Sfx/Music bus, clip array, volume,
pitch range, minimum interval, spatial blend and an optional SFX repeat guard.
IDs use ordinal, case-sensitive
lookup. Empty IDs are skipped; later duplicate IDs overwrite earlier definitions.
The lookup is built in Awake, so editing a library is not itself a runtime rebuild.

## Cue resolution and sound effects

Allocation-specific evidence, 2026-10-03: the
[allocationTest2 recording](../Reference/PerformanceCaptureAllocationTest.md#first-use-hitch-is-distinct-from-steady-allocation-cost)
contains a 4.976 ms SoundManager.LoadFMODSound sample under the first allocation.
The inspected cue library maps ui.nodeAllocation to NodeAllocation.wav; its import
metadata disables both preloadAudioData and loadInBackground. Preloading before
interaction is proposed, not implemented. This is a first-use CPU observation,
not a measured sustained audio bottleneck or an audible verification.

PlaySfx and PlaySfxAt only accept Sfx cues; PlayMusic only accepts Music cues.
Missing IDs, bus mismatch and calls inside the cue's minimum interval return
without playback. The interval uses unscaled time and is shared per cue ID across
callers. Selection skips empty clip slots. SFX record the interval and selected
clip after starting playback. With `avoidImmediateRepeat` enabled, a cue excludes
its last clip whenever another valid clip exists. Clip and pitch selection use a
random generator owned by `GameAudio`.

In the Editor and development builds, each started clip logs its cue ID and
clip name with the `[Audio]` prefix.

`PlaySfx` plays centered. The two-argument `PlaySfxAt` sets the source world
position and uses Unity's spatial blend. The camera-aware overload projects a
world position into the camera's visible on-screen area when the sound starts.
It pans by horizontal offset and scales volume by distance from the center of
that area. Both effects use 125% of the cue's `Spatial Blend`, capped at one.
A missing or disabled camera falls back to centered playback at the cue volume.
Both camera-relative mixes share the single `AudioListener` on `BattleCamera`.
One-shot SFX use pitch `1 + random(-range, range)`. A loop reserves its
pooled SFX source until its owner stops playback and releases it.

A dedicated 2D source is preferred while idle. Other simultaneous sounds use a
pool, initially 12 sources by code default. The pool searches for an idle source
and creates another when all are busy. **The configured pool size is not a hard
concurrency limit**, and this implementation does not shrink the pool afterward.
Minimum cue intervals are the explicit throttling mechanism in this layer.

AudioCuePlayer exposes Play for event wiring and can use its transform position.
SfxPointerAudio plays configured cues on pointer enter/click. `UiAudio.PlayAtNode`
uses the affected node's position and the tree camera tagged `MainCamera` for
clicks, confirmed allocations, accepted refunds and queue cancellations.
For the gameplay camera it applies a quadratic volume curve over the orthographic
zoom range. At maximum zoom-out, the clip plays at 45% of its position-adjusted volume.
Beyond either horizontal edge, the volume decreases further and halves at one
visible viewport width past the edge. This scales with the zoom curve.
These callers tolerate a missing
singleton by skipping playback. Inspect serialized UnityEvents for additional
callers; a C# call search alone does not establish complete audio usage.

## UI sounds

`UiAudio` plays SFX through the shared cue library and mixer. MainMenu has
a listener on MainCamera. Gameplay continues to use the listener on BattleCamera.
The UI library uses Ultimate Medieval Fantasy UI Sounds.

| Cue | Trigger | Pack clip |
| --- | --- | --- |
| `ui.click` | Location entry, changed inventory filter, stats or combat log detail, battle speed or pause | Wood 9 and 12 |
| `ui.nodeClick` | Accepted main-menu allocation or left mouse button pressed on a discovered, unlocked skill-tree node during ordinary allocation input | Stone 9 and 10, with immediate repeat avoidance |
| `ui.nodeDeallocation` | Accepted main-menu deallocation or skill-tree refund, or successful cancellation of a queued allocation | Stone 2 |
| `ui.panel.open` | Open inventory, stats, in-game menu, combat log, map or a location card, or show a confirmation | Wood 1 |
| `ui.panel.close` | Dismiss a window or confirmation, or cancel a selection | Wood 11 |
| `ui.select` | Select an inventory item, pick the first end of a bridge, or change the map location shown in the card | Wood 22 |
| `ui.confirm` | Other successful item use, profile reset, or confirmed scene or stage action | Magic and Processed 28 |
| `ui.item.skillPoint` | A skill-point book is successfully used from inventory | Paper and Pages 1 |
| `ui.item.nodePower` | A Power stone successfully increases a node's permanent Power | Stone 5 |
| `ui.reject` | Allocation attempt on a locked node, failed purchase, socket or item action, or insufficient funds on the refund dialog | Stone 8 |
| `ui.gem.socket` | Commit a socket placement or complete a bridge | Magic and Processed 33 |
| `ui.gem.remove` | Successfully return a gem from its socket to inventory | Stone 10 |
| `ui.shop.purchase` | Shop purchase succeeds | Coins and Transactions 14 |
| `ui.reward.claim` | A claim batch reduces the number of unclaimed rewards | Coins and Transactions 10 |
| `ui.result.victory` | The first-clear result window appears | Stinger 15 |
| `ui.result.defeat` | The player's death window appears | Stinger 16 |
| `ui.progression.levelUp` | The player earns a level through experience | Stinger 6 |

Window feedback comes from user actions and the explicit result presentation.
The game-menu transition to the combat log plays the destination's open cue.
The level-up cue listens to the player's `UnitLevel.OnLevelUp`. Its brief
cooldown prevents overlapping stingers when one experience grant earns several levels.
Ordinary tooltips on hover, scroll movement, initialization and automatic
inventory refreshes are silent.

## Combat sounds

`AttackProcessor` publishes the attack's pre-defence damage composition once,
including the prepared composition for an evaded attack. `UnitVisual` requests
the weapon's `combat.attack.*` and `combat.swing.*` cues in that callback, using
the casting hand's staff tip when available. A staff uses the largest of the
attack's Fire, Cold and Lightning components for both cue IDs, even when
Physical, Light or Darkness dominates the attack. Ties follow the order Fire,
Cold, Lightning, so a staff with no elemental damage uses the Fire cue.
Positive Fire, Cold, Lightning, Light and Darkness components add their own
`combat.attack.element.*` layers in the same callback. Light and Darkness have
empty clip lists until suitable assets are available. Unarmed attacks can play
elemental accents and have no weapon sound banks. `OnBlockResolved` plays
`combat.defence.block` for both block and parry. Both results share the cue's
clip bank and cooldown. Defender hit presentation continues to drive hit VFX.
Combat sounds pan and attenuate relative to the visible battle viewport.

The recipient's `EffectController.OnEffectAdded` triggers Bleed, Ignite, Chill,
Freeze and Overcharge sounds during combat. The event covers accepted
applications and refreshes, including accepted repeats. During an attack,
playback waits for damage resolution and plays only if the recipient survives.
Cue intervals limit rapid application sounds. DoT ticks do not trigger them. The
[separate debuffs](AilmentsAndDebuffs.md#sunder-distract-and-expose) have no
application cue.

Ignite and Overcharge also have continuous sounds. `UnitVisual` reconciles
effect presence after combat updates and keeps one loop per effect type on each
living combatant. Refreshes and additional stacks share that loop.
`EffectController.OnEffectsChanged` stops playback immediately when the last
instance is removed, even mid-clip. Playback also ends when combat becomes
inactive or the unit visual is disabled. The loops use the combat viewport mix
sampled when playback starts.
The library uses untouched copies of `S_Fireball_Hold_02.WAV` for Ignite and
`S_Lightning_Hold_Loop_03.WAV` for Overcharge.

The shared library holds the layered attack, defence and ailment banks, with
repeat avoidance enabled for multi-clip combat cues. The edited purchased-pack
WAVs under `Assets/Audio/SFX` keep the source decay and trim near-silent edges.
Their AudioImporter metadata records the original filenames. These clips use
preloaded PCM. `ui.nodeAllocation` uses its original clip with a `0.24` spatial blend.

The November 27 Editor check confirmed compilation and resolved every combat
clip reference and import setting. In-game timing and mix still need listening.

## Battle mini-game sounds

The [six battle mini-games](BattleMiniGames.md#audio-feedback) share interface
sounds from Ultimate Medieval Fantasy UI Sounds. Echo Runes uses stone clicks
from the same pack. Lethal Strike uses Sword SFX Pack for defence and Gore SFX
for an incoming hit that lands. The [imported WAVs](../../Assets/Audio/MiniGames/)
retain their pack names and audio data. The library plays them through SFX with
no positional panning and at fixed pitch. Multi-clip cues avoid immediate repeats.
The shared tap has a 40 ms minimum interval.

| Cue | Trigger | Pack clip |
| --- | --- | --- |
| `minigame.activator` | An ordinary activator appears | Magic and Processed 29 |
| `minigame.lethal.activator` | The Lethal Strike activator appears | Magic and Processed 27 |
| `minigame.open` | A mini-game view opens | Unassigned |
| `minigame.input.tap` | A press advances the rapid-click counter or the Onslaught meter, or the player grabs the Critical Focus token | Unassigned |
| `minigame.input.accept` | A correct Critical Focus delivery advances play | Unassigned |
| `minigame.echo.rune` | Any rune lights during the demonstration or on a correct input | Stone 8, 9 and 10 |
| `minigame.lethal.deflect` | A Lethal Strike projectile is deflected, including the final one | Sword Parry & Block 1, 2 and 4 |
| `minigame.lethal.earlyDeflect` | An accepted empty press starts recovery | Sword Parry & Block 8 and 10, at lower volume |
| `minigame.lethal.result.fail` | A real strike lands after a miss or the activator expires | Bash_01 |
| `minigame.result.success` | A reward mini-game presents success | Magic and Processed 15 |
| `minigame.result.fail` | A reward mini-game presents failure | Magic and Processed 21 |

The shared result cue also provides input feedback for Damage's timing click
and for the final rapid click or delivery. Echo Runes plays a last stone click
before its result cue. In Lethal Strike the final deflection itself provides
success feedback. Ignored ordinary activators, cancelled games and Lethal
Strike feints have no separate cue.

### Combat volume during mini-games

The mini-game controller requests combat ducking while a game view is open.
Lethal Strike starts ducking with its activator overlay and releases it after
the overlay exits. Ordinary activator prompts do not start ducking.
Closing or cancelling the game releases its request.

`GameAudio` applies a multiplier to `combat.*` cues after their cue and
viewport gain. Active and newly started one-shots and loops fade to one third
of their normal volume over 60 ms and restore it over 200 ms when the last
request ends. The transitions use unscaled time. Mini-game sounds, UI,
music and saved volume controls are independent of this multiplier.

## Music transitions

Music uses one looping source at pitch one. A nonplaying source or a nonpositive
fade duration starts the selected clip immediately. Otherwise the old source
volume fades to zero, the clip switches, and another fade to cue volume is requested.
This is a sequential single-source transition, not an overlapping crossfade.
Fades use unscaled DOTween time and continue through a zero time scale.

**Implementation nuance:** StartMusicClip already sets source volume to the new
cue volume before the requested fade-in starts, so that second tween may have no
audible ramp. Also PlayMusic kills an existing fade before checking whether the
same clip is already playing; that early return can leave an interrupted volume.
These are source-observed boundaries to test, not verified listening results or
intentional sound-design rules. No audio code was changed in this pass.

StopMusic kills the current fade, then stops/clears the clip immediately or after
an unscaled fade-out. GameAudio does not subscribe to battle pause or tutorial
pause; combat pause should not be assumed to stop playback.

## Mixer and persistence boundary

Music and SFX sources are assigned their respective serialized mixer groups.
The mixer is expected to expose exactly MasterVolume, SfxVolume and MusicVolume.
Setters clamp linear values to 0..1 and convert them to `20 * log10(volume)` dB;
values at or below 0.0001 map to -80 dB. A missing mixer makes that operation a
no-op, and SetFloat's success result is not checked here.

The setters update an injected LocalSettingsService's in-memory fields but do not
save automatically. SaveVolumes explicitly saves that service. Initial values use
its Current object when available, otherwise all three volumes default to one;
GameAudio does not load a fallback settings service on its own. Initialization
order and injected settings readiness require a scene-level check.

Local settings are separate from character profiles and from the saved language
code. See [saves](SavesAndProfiles.md) and [localization](Localization.md).

## Menu volume nodes

MenuVolumeZone maps allocated nodes to volume in increments of 0.1, clamped to one.
Saved volume maps to `round(clamp01(volume) / 0.1)`, bounded to 0..10 nodes.
Synchronization deallocates from the end of its list and allocates from the start
through normal node/controller APIs, so graph and zone constraints can reject
changes. Startup then applies the **actual achieved node count**, not necessarily
the original saved value.

Node changes apply volume to GameAudio when present and update the settings
service; saving is controlled by saveOnAllocatedCountChanged (default true).
MainMenu's volume zones use the same scene-owned LocalSettingsService as
[display settings](MenusAndScreenFlow.md#display-settings). A zone without that
reference uses its injected service or loads its own fallback. Startup applies
values without requesting a save.

## Verification and sources

Recommended checks: missing/wrong-bus/duplicate cue; null clip; interval throttling;
many simultaneous SFX; positioned cue with zero spatial blend; scene persistence;
music switch/repeated request during a fade; mute/full-volume mixer parameters;
restart with saved volumes; node topology that prevents a desired count; tutorial
pause during music. No Unity playback or performance checks were run in this pass.

- `Assets/Scripts/AudioSystem/GameAudio.cs`
- `Assets/Scripts/AudioSystem/AudioCueLibrary.cs`
- `Assets/Scripts/AudioSystem/AudioCuePlayer.cs`
- `Assets/Scripts/AudioSystem/SfxPointerAudio.cs`
- `Assets/Scripts/AudioSystem/UiAudio.cs`
- `Assets/Scripts/AudioSystem/AudioBus.cs`
- `Assets/Scripts/MenuTree/MenuVolumeZone.cs`
- `Assets/Scripts/SaveSystem/SaveSettingsServices.cs`
- `Assets/Scripts/SaveSystem/SaveDataModels.cs`
- `Assets/Scripts/Visual/SkillTree/NodeAllocationEffectFactory.cs`
