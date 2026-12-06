# Menus and screen flow

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Tutorials](Tutorials.md)

Status: **source-reviewed, 2026-09-28**. Covers menu-node actions, gameplay modes,
death/completion windows and modal boundaries. Scene event assignments, complete
HUD/tooltip rendering and visual effects remain outside this page's source pass.
Companion pages cover [HUD/tooltips](HudAndTooltips.md), [mini-games](BattleMiniGames.md),
[volume controls](Audio.md) and [language selection](Localization.md).
No Unity playtest or scene appearance check was performed.

## Escape window routing (2026-11-10)

MainScene and MainMenu each author one `EscapeWindowController`. Shown roots
register through `EscapeDismissibleWindow`; the router orders them by Canvas,
camera and hierarchy, and dispatches one close action per Escape frame. Existing
owner callbacks retain tooltip cleanup, menu/log fades and location-info ownership.
Focus returns to the authored opener, or previous selected object, when the root
actually disables. Repeated Escape during a closing fade cannot close a window
underneath it in the same frame.

Current roots cover statistics, inventory, the game-menu popup, location info,
combat log, tooltip instances, profile-clear confirmations and the
[skill-tree refund confirmation](SkillTree.md#paths-queues-and-refunds). Death, completion
and tutorial roots block dismissal underneath them. An active mini-game or pending
lethal strike also consumes Escape without cancelling the mechanic. Completion
has explicit Claim/Continue/Map actions; Escape cannot skip its rewards. The
existing pending-bridge Escape cancellation remains available when no window or
mandatory modal consumes the key. Right-click cancellation is unchanged.

This is a dismissal router, not a replacement for the existing combat pause and
tutorial ownership systems. Add shown roots/blockers through authored references;
do not create static window components at runtime. Source entry points are
`Assets/Scripts/UI/EscapeWindowController.cs` and `EscapeDismissibleWindow.cs`.

## Main menu graph

`MenuTreeController` owns a graph reachable from its root, caches nodes and forwards
node changes. Nodes reachable from another controller's graph produce a warning
and are not assigned to this controller. `RefreshGraph` rebuilds subscriptions and
ownership after graph changes.

This graph has its own `MenuNode` and actions, separate from the character's
[skill tree](SkillTree.md). Allocation requires an unallocated nonpersistent node,
an allocated path to the root, zone permission and any additional allocation
condition. Mouse input ignores clicks over EventSystem UI; left-click allocates
and right-click requests deallocation through the owning controller.
Successful clicks use the [skill-tree stone cues](Audio.md#ui-sounds). Node
actions retain their authored focus and zoom targets. Clicks during a camera
focus transition are ignored.

A state change emits node notifications before invoking its action. Each action
runs its override first and then its serialized UnityEvent. Inspect scene/prefab
event assignments before changing a transition: the C# subclass is not necessarily
the only configured behaviour.

| Action | Behaviour |
| --- | --- |
| MenuSceneNodeAction | Load the configured scene/mode on allocation; warn for an empty scene name |
| MenuSaveProfileNodeAction | Activate/create the selected profile slot, then optionally focus the camera before scene load |
| MenuFocusNodeAction | Focus a configured target, a node focus component or its transform; deallocation focus is optional |
| MenuBackNodeAction | Request ResetToRoot on the owning graph |
| MenuLanguageNodeAction | Resolve/select a locale and persist its code through CloudSettingsService; initial locale selection waits for localization initialization |

Profile slot numbers exposed by the action are one-based; its service receives
`max(0, slotNumber - 1)`. An unsuccessful activation prevents the scene transition.
An empty scene name can still leave a profile activated. Camera auto-resolution
only chooses a controller when exactly one exists. Profile lifetime and save
contracts are detailed in [saves and profiles](SavesAndProfiles.md).

## Deallocation and single-selection zones

`MenuLimitedZone` enforces a single selected member. Selecting another member
deallocates the previous one; direct deallocation of a member is refused. This
supports settings choices that must retain a selection.

The tree's ResetToRoot restores authored default allocation states for eligible
nodes, preserving persistent roots and zone-protected selections. Its name does
not mean every non-root node is always cleared.

**Implementation nuance:** TryDeallocateNode checks `node.CanDeallocate()` before
running optional dependent-branch collapse. That node check refuses disconnection
when allocated neighbours would lose their root path. The collapse option therefore
does not guarantee that right-clicking a parent can close an allocated branch.
Verify intended UX on the actual graph before changing this contract.

## Main-menu tree presentation and authoring

`MainMenu.unity` has the navigation tree and the settings tree, each with its
own `MenuConnectionRenderer`. Their nodes share the gameplay border sprites,
circular icon material and allocation palette. The connections use the gameplay
engraved material and animate their fill from the allocated endpoint.

The three volume zones reuse the gameplay Bonus Zone fill, animated contour and
source prefab. Each source shows the current percentage, with the per-node
volume rule in its hover tooltip. The labels and tooltip follow the selected
locale. The language nodes sit in a horizontal row with the limit counter in
the stone plate extension on the left. Volume and language membership comes
from the menu zones' serialized node lists.

The language and display limited zones use an authored `Outline` child with the
same SpriteShape contour workflow as [MainScene](SkillTree.md#limited-zone-presentation).
Select `Outline` and use **Edit Spline** in its SpriteShape Controller to adjust
individual points and tangents. Use the outline transform to resize the whole
shape. `LimitedZoneStoneVisual` fits the child `Stone Plate` render quad and
keeps the outline and both stone rims at their material widths in tree units.
Each of these zones reuses the MainScene `LimitedZoneCounter` prefab to show
the selected count, maximum and information icon. Hover over the counter to
see the localized limit rule. The display zones place their counters on the
right side of their option rows.
The 2026-12-05 Play Mode check confirmed all three counters in Settings,
hover activation on the language counter and an allocation-driven update to
the window-size count.
The 2026-12-04 Edit Mode check moved a spline point, scaled the outline and zone
on different axes, and verified the quad still used the same tree-unit metric
and material widths. The stock SpriteShape editor tool activated on `Outline`.

In Edit Mode, select `SettingsTree` or `Tree` and activate **Skill Tree Tool**
in the Scene view. Select a tree in Hierarchy, use the tool's dropdown, or click
a node in the other menu tree to switch to it. The dropdown lists trees in all
loaded scenes and includes the scene name when needed. Switching trees clears
the previous node selection. Left-click a node to select it, then click another
node in the same tree to add or remove a two-way link. Click
empty space to create a `MenuNode` linked to the selection, or Alt-click to snap
the new node to the half-unit grid. Ctrl-click copies the selected node's icon
and tooltip. Delete or Backspace removes the selected non-root node from its
links and zone membership lists. Set actions and add new nodes to volume or
language zone lists in the Inspector.

Use **Rebuild Connections Full Pipeline** in the Scene tool panel or on the
graph's **Lines** object in the Inspector. It synchronizes links with the graph,
cleans stale and duplicate entries, stores spline shapes, removes temporary spline
objects and rebuilds the mesh. Use **Force Create Spline Connection Objects** in
the Inspector to edit stored curves, then rebuild to save them.
**Construct Splines** synchronizes and keeps the editable spline objects. Save
MainMenu after editing or rebuilding.

On 2026-12-04 the full rebuild saved 6 navigation and 33 settings connections.
Play Mode confirmed the engraved material and generated meshes on both trees,
camera focus in Settings, the return transition and a volume change from 100%
to 90% with the matching source label. The original volume was restored within
the session. The initial menu and Settings were reviewed in Game view.
Edit Mode also checked that the tool resolves the settings graph and its
renderer. Temporary scenes verified node creation, snapping, link toggling,
zone membership cleanup on deletion and gameplay prefab creation.

### Display settings

The settings root links directly to the **Display Mode** limited zone. It allows
one selected node, **Windowed** or **Borderless**, using the same single-selection
rule as the language zone. The **Window Size** zone links through **Windowed**.
Its choices are 960 × 540, 1280 × 720, 1600 × 900 and 1920 × 1080. Borderless
clears the active size node and keeps the remembered window size for the next
switch to Windowed.
All settings nodes below the root use `MenuNode.prefab` at the same scale as
the language choices. The authored stone outlines fit the compact option rows.
Each option's hover tooltip shows its name or size and its usage description.

`MenuDisplaySettings` restores the selection from the local settings document.
New selections apply and save immediately. On Windows, Borderless uses the
display dimensions and Windowed uses the chosen size. Sizes that would exceed
the current work area are unavailable. The preset defaults to 1280 × 720
when it fits, then uses a smaller choice. The smallest choice scales down if
needed. Settings camera framing follows the window aspect while focused there.

`MenuLocalSettings` supplies one loaded local settings service to the screen
and volume controls. Each choice changes its own fields before saving that
shared document.

Play Mode verified both zone selections, restoration of the previous window
size, localized hover descriptions and alternating display and audio writes.
The original settings file was restored. The native Windows window switch was
source-reviewed. The Settings Game view was inspected after the rebuild.

## In-game menu (2026-10-28)

`Assets/Scripts/UI/GameMenuController.cs` owns the compact gameplay menu. Its
scene-owned 40 × 40 MenuButton is a direct child of
`BattleCanvas` at the top-right edge, retaining the shared 12-unit top
inset with anchors `(1,1)` and position `(-32,-32)`. The shop Map button is
immediately to its left at top-right position `(-84,-32)`. In battle, Map sits
at the top-left at `(32,-32)`. The 104 × 24 gold counter uses top-right anchors,
pivot `(0.5,1)` and position `(-58,-64)`.
The gold counter's empty parent `BattleCanvas/MainRoot/GameObject` stretches
across MainRoot without an offset.

MenuButton is ordered above MapRoot and below BattleRoot and ShopRoot. The map
viewport keeps its raycast target for dragging, and clicks over the menu button
reach the button when the map is open.
The 2026-11-13 Edit Mode raycast check with MapRoot active resolved a hit over
the button to MenuButton and a hit on empty map space to the Scroll View's drag
handler.

The GameMenu controller, popup and full-screen dimmer remain on an overlay Canvas
below the tutorial overlay. The scene instance references the external MenuButton
and BattleRoot's Combat Log window. The reusable GameMenu prefab owns the popup
rows. In battle, they are `Continue`, `Combat log` and `Main menu`, with a
192 × 160 panel that expands to 212 for a return error. In Map or Shop, the panel
shows `Continue` and `Main menu` at the compact heights of 112 and 164. The panel
uses anchors and pivot `(1,1)` and position `(-12,-100)`, placing its top-right
corner below the gold counter at the right inset.
Continue, the menu button, the outside dimmer and Escape dismiss the menu.
Escape returns focus to MenuButton when the menu or its Combat Log finishes closing.

Opening acquires the controller's own `BattleTickSystem` pause lock. Closing
retains that lock and raycast blocking through the 0.12-second unscaled DOTween
fade, then releases only this owner. Retargeting kills the owned fade without
completing it; disabling or destroying the controller hides the popup and releases
its pause. The component stays on an active object outside the popup root.
Choosing Combat Log closes the menu with the same fade and opens the log after
the menu releases its pause lock. Other modal pauses and active mini-games still
block log inspection.

`ReturnToMainMenu` requires an active profile, calls `GameSaveCoordinator.SaveNow`
and loads `MainMenu` only after that synchronous save succeeds. The return action
is guarded against duplicate clicks. If saving or loading throws, the popup stays
open, the action becomes available again and a local error is shown. This flow
does not create, clear or activate a different profile.

The `GameUI` English table contains:

| Key | English text |
| --- | --- |
| `ui.gameMenu.continue` | Continue |
| `ui.combatLog.title` | Combat log |
| `ui.gameMenu.mainMenu` | Main menu |
| `ui.gameMenu.returnFailed` | Could not return to the main menu. Try again. |

Labels refresh on locale change while the component is enabled. These keys retain
their English fallback; Russian and German translations are TODOs. Existing
translations were not replaced.

Verification, 2026-10-28: the runtime controller and localization entries were
source-reviewed. Unity compilation completed with zero errors and warnings.
Play Mode frame counters advanced. Opening the menu set `IsOpen` and acquired
its pause owner with both injected services present; closing cleared both menu
flags while the map's existing pause remained. Invoking `ReturnToMainMenu`
reached the `MainMenu` scene and destroyed the gameplay menu without a gameplay
exception. An initial missing-target `DOScale` warning prompted inspection of
`SkillPointVisual`: its `OnDestroy` now kills its four owned tweens. This was the
likely source; the warning did not recur during the repeated menu transition or
Play Mode shutdown. Compilation after this cleanup again completed with zero
errors and warnings. After the check, Play Mode was stopped, MainScene was
restored without unsaved scene changes and `runInBackground` was restored to
false. These checks do not constitute a combat playtest or a full screen-flow audit.

Historical follow-up to the 2026-10-28 verification: top-control alignment and
below-menu gold placement changed MainScene
and the GameMenu prefab without changing runtime scripts. At 2560 × 1440, live
UI geometry confirmed matching right edges at screen X 2544 for gold and menu,
and a 16-pixel gap between the menu's bottom and the gold counter's top,
equivalent to 12 UI units. The circular skill-point badge was visually checked
on the map in paused Play Mode, then map UI was restored and Play Mode stopped.
The battle presenters correctly kept battle-only controls hidden while the flow
remained in Map mode; no battle transition or combat check was performed. No new
screenshot was retained. The menu function checks above predate this layout-only
adjustment.

The 2026-11-10 layout update changes UI geometry and opening-button ownership
while preserving existing callbacks and runtime scripts. The saved hierarchy,
anchors, offsets and scene controller's external button reference were checked
in the Editor. No refreshed visual verification is claimed. See the
[current top HUD layout](HudAndTooltips.md#top-hud-layout-2026-11-13).

## Gameplay modes and transitions

`LocationFlowController` switches the configured Map/Battle/Shop roots and publishes
OnModeChanged. Its startup path enters the selected location for a fresh profile;
with start-in-map enabled, an existing profile returns to the map. Location
selection and entering the selected location are separate operations.

| Destination | Combat work |
| --- | --- |
| Battle | Activate player, request stat recalculation, reset combat resources, resume ordinary ticks, enter battle |
| Shop | Pause ticks, exit battle, activate/recalculate/reset player, show shop mode, publish OnShopEntered |
| Map | Pause ticks, exit battle, activate/recalculate/reset player, show map mode; report map tutorial after first-location completion |

`ShopWindowPresenter` rebuilds slots from OnShopEntered and delegates purchases to
ShopService. Screens display state; [economy and loot](EconomyAndLoot.md) owns
purchase validation, stock and reward-delivery rules. Location unlocks, stage
progress and wave generation are described in [locations](LocationsAndEnemies.md).

## Death, completion and tutorials

The death window subscribes to player death and pauses battle ticks before showing.
Restart closes it, activates/resets the player, restarts the current stage and
resumes ordinary ticks. Exit returns to the map, or exits battle and leaves ticks
paused if no location flow controller exists. Map entry and battle deactivation
also close the window. Its animation uses an ordinary DOTween sequence, whereas
the tutorial animation explicitly uses unscaled time.

The death window uses the completion window's title position and the same top
edge and spacing for its vertical stack of Resurrect and Combat log buttons.

When a timed clear expires, the same window shows **Time is up** and **Try again**.
The challenge owns a combat pause while its result is open. Retrying starts a
fresh encounter and resets the timer. A challenge victory opens the completion
window with its pending first-clear reward when available.

Death, stage completion and challenge results clear
[battle mini-game activators](BattleMiniGames.md#run-lifecycle) without expiry
events or rewards. The next live attempt can spawn activators again.

The death and completion windows each offer **Combat log**. It opens above the
current result with a backdrop that blocks clicks on the battle panel. Closing it with X or Escape
returns focus to the result's log button. Inspection preserves the battle pause,
pending rewards and available actions.

The result windows use `InterfaceActionButton` for their action controls. It
dims the fill, frame and label when the button is non-interactable and retains
the authored frame sprites for hover, press and selection.

The completion window listens to the spawner's first-completion event and pauses
ticks. A translucent black overlay dims the battle panel behind its controls.
That event may represent a newly completed boss stage inside a location,
not only its final stage. As of 2026-11-10 it says **Stage N complete** for an
intermediate milestone and names the completed location only at its final stage.
**Next stage** appears only on the reward window for a stage below the
location's final stage. Both **Next stage** and **Exit to map** wait for
all pending claims and flights. A vertical layout stacks Claim, Next stage,
Combat log and Exit to map. Hiding Next stage collapses its row.
Next stage closes the window, selects the next
stage through `SelectNextLevel` and resumes ordinary ticks. Context and
claim-version guards reject double clicks and stale animation callbacks.
Delivery and the remaining failed-insertion issue are documented in
[economy and loot](EconomyAndLoot.md).

New English GameUI entries are `ui.locationComplete.stageTitle` = `Stage [[0]] complete`,
`ui.locationComplete.locationTitle` = `[[0]] complete` and
`ui.locationComplete.continue` = `Next stage`. Locale changes refresh the
new labels; missing translations use the same English fallbacks. Russian/German
translations remain TODOs, with existing translations preserved.

Tutorials use a distinct owner-based combat pause plus time-scale/input handling.
Death/completion/map/shop use ordinary Pause/Resume calls. A Resume cannot remove
the tutorial's owner lock. Add competing window roots to TutorialWindow blockers;
there is no general modal stack automatically coordinating all these controllers.
See [tutorial presentation](Tutorials.md#presentation-and-pause-ownership) for chain
behaviour and cleanup.

## Verification and source entry points

Recommended checks: overlapping graph ownership; root connectivity; branch close
with allocated children; switching zone choices; default reset; profile activation
failure; camera callback before scene load; fresh/existing profile startup; death
restart/exit; completion rewards; overlapping tutorial/death/completion windows.
These are suggested scenarios, not executed tests for this documentation pass.

- `Assets/Scripts/MenuTree/MenuTreeController.cs`
- `Assets/Scripts/MenuTree/MenuNode.cs`
- `Assets/Scripts/MenuTree/MenuNodeInputHandler.cs`
- `Assets/Scripts/MenuTree/MenuLimitedZone.cs`
- `Assets/Scripts/MenuTree/MenuNodeAction.cs`
- `Assets/Scripts/MenuTree/MenuSceneNodeAction.cs`
- `Assets/Scripts/MenuTree/MenuSaveProfileNodeAction.cs`
- `Assets/Scripts/MenuTree/MenuFocusNodeAction.cs`
- `Assets/Scripts/MenuTree/MenuBackNodeAction.cs`
- `Assets/Scripts/MenuTree/MenuLanguageNodeAction.cs`
- `Assets/Scripts/Battle/Locations/LocationFlowController.cs`
- `Assets/Scripts/UI/PlayerDeathWindowController.cs`
- `Assets/Scripts/UI/LocationCompleteWindowController.cs`
- `Assets/Scripts/UI/ShopWindowPresenter.cs`
- `Assets/Scripts/UI/GameMenuController.cs`
