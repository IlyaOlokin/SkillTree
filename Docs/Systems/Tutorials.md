# Tutorial progression and presentation

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Authoring and setup](../Tutorials/README.md)

Status: **source-reviewed, 2026-09-28**. Runtime code and the tutorial catalog were
inspected. Scene wiring, visual layout and gameplay were not tested in Unity.

## Responsibilities

| Owner | Responsibility |
| --- | --- |
| TutorialDefinition / TutorialCatalog | Stable IDs, localized content, triggers, prerequisites and catalog order |
| TutorialService | Pure queue/progress state, eligibility and current presentation |
| TutorialEventAdapter | Translate combat/progression events into reports |
| TutorialWindow | Show one topic, block input, own pause and acknowledge closing |
| GameSaveCoordinator | Restore, suspend and save tutorial progress with the profile |

`GameSceneInstaller` binds one service from its assigned catalog, or an empty
definition array if none is assigned, and installs the event adapter. The service
rejects missing definitions, empty/duplicate IDs, missing prerequisite IDs and
dependency cycles during construction.

## Remember first, display when eligible

`Report(eventId, value = 0, eventLocationId = null)` is ignored until the service
is ready, or when skip-all is active. Triggers use OR, exact event ID, `value >=
minimumValue` and an optional exact event-location filter. A match adds a pending
tutorial even when its display conditions are not satisfied yet. Duplicate reports
do not duplicate pending or completed topics.

Pending order follows event arrival; catalog order breaks ties within one event.
`TryBeginNext` scans for the first eligible pending ID, skipping blocked or unknown
IDs rather than letting them stall the whole queue. Eligibility uses current
player level, current excluded locations and **all** completed prerequisites.
Event-location filtering and current-location eligibility are different checks.

Beginning a topic leaves its ID pending. Closing marks it completed and removes
it from pending. Closing with skip-all clears the queue and suppresses future
topics too, including content added to the catalog later. Cancelling presentation
only clears `Current`; scene teardown does not acknowledge the topic.

## Current event producers

| Event | Value / source |
| --- | --- |
| `player.level` | New player level from UnitLevel |
| `location.level` | Selected absolute stage while battle is active; also reported once when the adapter observes a newly active battle |
| `wave.cleared` | Cleared wave number before automatic progression can reset it |
| `player.hit.elemental` | EnemyUnit hit with positive fire/cold/lightning remaining after barrier receipt |
| `player.hit.mystic` | EnemyUnit hit with positive light/darkness remaining after barrier receipt; not based on HP loss |
| `player.ailment.received` | Player `OnEffectAdded` reports Bleed, Ignite, Chill or Overcharge, including stack updates |
| `world_map.opened` | LocationFlowController returns to the map after `level-1` is completed; event location is explicitly `level-1` |
| `tree.travel.allocated` | TutorialEventAdapter observes an allocated Travel node through Node.OnAnyNodeAllocatedChanged; refunds and saved-state application are excluded |
| `tree.mystic.invested` | Node.OnAnyNodeInvested reports successful point investment; TutorialEventAdapter checks authored modifiers for Mystic damage or defence, including conditional containers and conversion modifiers |
| `minigame.spawned` | TutorialEventAdapter listens to the player's BattleMiniGameController.EventSpawned after an activator is created; controller subscriptions are refreshed on Tick and removed on disposal |

The ailment event does not require an EnemyUnit source. It listens to effect-list
notifications, not the source-side effect event. A fully barrier-absorbed elemental
or mystic hit does not trigger its corresponding hit topic. An evaded attack does
not reach the receipt callback. See [combat](CombatAndEffects.md) and
[effect events](../Reference/EffectApplicationEvents.md) for these distinct boundaries.

## Catalog snapshot

Added on 2026-10-13: `mini_games`, triggered by `minigame.spawned` without
prerequisites. `Definitions/MiniGames.asset` is registered in the catalog and
uses `tutorial.miniGames.title` and `tutorial.miniGames.paragraph1` through
`paragraph3` in the `Tutorial` table. English text explains periodic activators,
clicking their icons, success bonuses and skill-tree unlocks. Completion uses
the existing per-profile tutorial persistence; skip-all also suppresses this topic.
The existing window pauses scaled time, preserving activator lifetime while open.

The inspected `Assets/Scripts/Tutorials/TutorialCatalog.asset` references these
definitions in this order. This table records current authoring, not mandatory
rules for future content.

| ID | Trigger | Required completed topic |
| --- | --- | --- |
| `combat_basics` | `location.level >= 1`, event location `level-1` | None |
| `choose_class` | `location.level >= 1`, event location `level-1` | `combat_basics` |
| `experience` | `player.level >= 2`, any location | None |
| `damage_types` | `location.level >= 3`, event location `level-1` | None |
| `ailments` | `player.ailment.received >= 0`, event location `level-2` | `damage_types` |
| `world_map` | `world_map.opened >= 0`, event location `level-1` | None |
| `travel_nodes` | `tree.travel.allocated >= 0`, any location | None |
| `mini_games` | `minigame.spawned >= 0`, any location | None |
| `mystic` | `player.hit.mystic >= 0` OR `tree.mystic.invested >= 0`, any location | None |

Added 2026-10-14: `Definitions/Mystic.asset` briefly introduces Light/Darkness,
absorption that weakens and kills at the current-health threshold, opposing-type
cancellation, Mystic Negation and cleanse. Three concise paragraphs explain the
purpose of these mechanics; numerical formulas and specific penalties belong in
tooltips.
The `Tutorial` table uses `tutorial.mystic.title` and
`tutorial.mystic.paragraph1` through `paragraph3`.
Only English entries were added; Russian/German translations remain TODOs.
The existing queue, completed-topic persistence and skip-all rules apply.
No prerequisite or location restriction is imposed.

`Node.OnAnyNodeInvested` fires after successful point expenditure, including
additional Infinite-node investment. Loading saved allocations, refunds and
activation changes do not emit it. Mystic detection reads serialized stat
containers, stat selectors, nested modifier lists, Mystic barrier masks and the
existing fire-to-Light, cold-to-Darkness and armor-to-negation modifiers. It does
not apply modifiers or instantiate effects to inspect them. New custom modifiers
with implicit Mystic rules need explicit recognition if their serialized fields
do not expose a relevant stat.

Verification on 2026-10-14: `dotnet build Assembly-CSharp.csproj --no-restore
-v:q /clp:ErrorsOnly` succeeded with zero errors and 21 warnings. Definition
script GUID, both trigger IDs, single catalog registration and initially seven matching
Shared Data/English entry IDs were checked from serialized files. The live
Editor's main thread stopped responding during script refresh; its Pipeline
ground-truth snapshot remained stale with `compiling=true`. Consequently the
definition, catalog reference and localization entries were authored directly
using their existing serialization format. Unity import and in-game trigger/
presentation verification remain outstanding after the Editor recovers.

The owner's subsequent revisions condensed the tutorial to three short paragraphs
and removed paragraph4 through paragraph6 and their localization keys. The
definition now has four English entries including the title. Serialized references
were checked; these text-only revisions required no additional compilation.

The 2026-10-14 serialized catalog has no `location_structure` entry. The following
addition record is historical and does not establish current wiring; this Mystic
task did not restore or remove that topic.

Added 2026-10-13: `Definitions/LocationStructure.asset` introduces locations,
stages and waves on entry to the second location. It explains that clearing all
waves unlocks the next stage, and that the hero receives no full restoration
between waves; moving to another stage restores health and barriers. Ordinary
healing is not described as disabled. English entries in `Tutorial` use
`tutorial.locationStructure.title` and `tutorial.locationStructure.paragraph1`
through `paragraph3`; other locales are unchanged. The existing completed-topic
and skip-all rules apply. Verified through a Unity Editor script: asset creation,
single catalog registration, trigger location and all four English entries.
The script compiled without diagnostics; in-game presentation was not playtested.

Added 2026-10-08: `Definitions/TravelNodes.asset` explains variable skill-point
costs (most nodes cost 1, Travel nodes cost 0.5) and describes small Travel
nodes as routes through the tree to distant branches, without listing attribute
bonuses. The text uses four short paragraphs. English-only localization
uses `Tutorial` keys `tutorial.travelNodes.title`, `tutorial.travelNodes.paragraph1`
and `tutorial.travelNodes.paragraph2`. Other locales are left unchanged.
The existing queue, completed-topic persistence and skip-all rules apply. A newly
allocated Travel node reports immediately; the window presents it at its next
eligible LateUpdate, after any current tutorial or blocking modal. Existing Travel
allocations are not replayed on load.

Verification for this addition: Unity compiled the adapter and temporary setup
script with no C# errors in the current compilation log. The Editor created the
definition, registered exactly one catalog entry, checked the event ID and English
entries, and validated catalog dependencies through TutorialService construction.
The temporary setup script was removed. In-game presentation was not playtested.

## Presentation and pause ownership

In `LateUpdate`, TutorialWindow refreshes context and checks readiness, its own
transition/pause state and configured active blocking windows. It then acquires
a BattleTickSystem pause lock, remembers `Time.timeScale`, sets it to zero and
disables only the explicitly configured enabled gameplay-input behaviours.
The fullscreen dimmer blocks pointer input; it does not intercept raw hotkeys.

Animations run on unscaled DOTween time. The dedicated tutorial Canvas scales all
fonts, controls and spacing together from `Reference Screen Height` (default 1440).
`Panel Width Pixels` is the authored width in reference UI units, rather than a
fixed physical width. The scale is the smaller of screen height / reference height
and screen width × `Max Screen Width Fraction` / panel width. The fraction defaults
to 0.3125. This preserves panel proportions on wide displays and fits narrower
displays within the width cap. The controller owns the dedicated root Canvas and
its CanvasScaler scale; do not place unrelated UI on this Canvas.
Layout updates while open, including screen resizing. The custom Inspector preview
uses the same calculation with the Game view size. Showing a topic rebuilds the
scroll content before resetting it to the top, preventing stale text bounds.
Text/localization is resolved on showing
each topic. Closing is disabled during transitions. Ready topics chain without
releasing pause between them. The chained path calls `TryBeginNext` directly and
does not recheck `blockingWindows`; those blockers gate the initial LateUpdate
entry, not every transition in an already-open chain.

Reset kills the tween, hides the view, releases its own combat lock, restores the
saved time scale and input components, cancels presentation, and restores the
previous EventSystem selection if still active. Disable, destruction and profile
reset use this cleanup. Other combat pause owners remain effective.

There is no shared time-scale ownership manager here. Another system changing
time scale during this modal can conflict with restoring the remembered value.
Check overlapping modals and systems using unscaled clocks when integrating a view.
See [menus and screen flow](MenusAndScreenFlow.md) for the other pause owners.

## Persistence and load boundary

The saved data contains `skipAll`, completed IDs and ordered pending IDs. Restore
deduplicates pending IDs, removes completed ones, clears context/current state and
raises ProfileReset before becoming ready. Unknown IDs are retained in progress;
unknown pending topics are skipped until a matching definition exists.

The save coordinator suspends reporting during load/reset. Restored player levels
do not themselves replay a level-up event, but the adapter explicitly catches an
already-active battle and reports its selected stage after readiness. Therefore
loading is not a blanket guarantee that no tutorial report can occur. Stable IDs
and the saved completed/pending sets prevent repeat completion topics.

## Verification and sources

Recommended checks: one event matching several topics; dependent topics queued
before prerequisites; excluded locations; duplicate reports; save while a topic
is visible; reload into an active battle; skip-all then add content; modal chains;
teardown during tweening; restoration of input and independent pause owners.
These were not run in this documentation-only pass.

- `Assets/Scripts/Tutorials/TutorialService.cs`
- `Assets/Scripts/Tutorials/TutorialProgress.cs`
- `Assets/Scripts/Tutorials/TutorialDefinition.cs`
- `Assets/Scripts/Tutorials/TutorialCatalog.cs`
- `Assets/Scripts/Tutorials/TutorialEventAdapter.cs`
- `Assets/Scripts/Tutorials/TutorialWindow.cs`
- `Assets/Scripts/Battle/Locations/LocationFlowController.cs`
- `Assets/Scripts/DI/GameSceneInstaller.cs`
- `Assets/Scripts/SaveSystem/GameSaveCoordinator.cs`

Related: [saves](SavesAndProfiles.md), [locations](LocationsAndEnemies.md),
[authoring/setup](../Tutorials/README.md).

## Lethal Strike introduction

Lethal Strike cannot trigger in `level-1` or `level-2`. Its first warning reports
`lethalstrike.spawned`, independently of ordinary mini-games. The catalog topic
`lethal_strike` uses the existing profile-persisted tutorial completion and skip rules.
The warning countdown and activation pause while the tutorial sets time scale to zero.
Tutorial text uses `tutorial.lethalStrike.title` and `tutorial.lethalStrike.paragraph1` through `paragraph3` in the `Tutorial` table, with English entries only. Russian and German translations are not authored.
