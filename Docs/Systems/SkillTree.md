# Skill Tree and Progression

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Gems and sockets](Gems.md)

Status: **source-reviewed, 2026-09-27**. Scope: runtime allocation, node state,
power and persistence boundaries. No Unity playtest was performed for this page.
Content requirements remain in the [filling guide](../SkillTree/SkillTreeFillingGuide.md).

## Purpose and ownership

Measured visual-performance evidence is recorded in the
[2026-10-01 Editor capture analysis](../Reference/PerformanceCapture20261001.md).
It identifies expensive CPU render preparation for SkillTreeCamera and repeated
settled-connection processing; the underlying rendering cause is not yet isolated.

### Node icon circular clipping

As of 2026-10-02, the SmallNode, BigNode, SpecialNode, SocketNode and InfiniteNode
prefabs use `Assets/Shaders/SkillTreeNodeIconCircle.shader` for their Circle sprite.
Their SpriteMask components are disabled and icon Mask Interaction is None.
The shader retains URP 17.4 sprite lighting, tint and normal rendering, and clips
pixels outside a circle centered at the icon transform origin with a hard edge.
There is no feathering; sprite texture alpha still applies inside the circle.

Adjust **Clip Radius (Local Units)** on the corresponding shared material under
`Assets/Materials/NodeIcons`. Increasing it reveals more of the icon; changing a
material affects all nodes using that material. Initial radii were derived from
the old mask bounds and relative transform scales. The clip coordinates are local
positions, not atlas UVs, so replacing an icon (including a socketed gem icon)
does not resize the clipping circle. Nonuniform transform scaling stretches the
circle together with the icon. Dynamic batching is disabled for this shader to
preserve object-space vertex coordinates; performance must still be measured.

Unity shader diagnostics reported no errors and the SkillTreeCamera capture was
visually inspected. All 2,812 NodeVisual instances in the open MainScene inherited
the new materials, with no enabled child SpriteMasks. No new performance capture,
player build or runtime socket-exchange check was run. Main-menu nodes were not
changed. See BL-033 in the [backlog](../Backlog.md).

As of 2026-10-25, the ten MainScene nodes with Added -5% Elemental Resistance
use `Assets/Prefabs/Nodes/HarmNode.prefab`. Prefab replacement preserved their
modifiers, costs, transforms and serialized Node settings. A live Editor comparison
confirmed that all 6,600 directed authored links across 2,828 nodes were unchanged.
The tree was not rebuilt.

The tree turns skill-point investment into active modifiers for the player.
`MainSkillTree` coordinates nodes, allocation queues, gem influence, fog discovery
and saving. `PlayerUnit` subscribes to `OnActiveModifiersChanged` and requests modifier
recalculation; editing a visual alone does not change the player's stats.
`OnSkillTreeChanged` remains the broader persistence notification, including queue edits.

| Owner | Responsibility |
| --- | --- |
| `Node` | Cost, allocation/activity, locking, power, modifiers and stable identity |
| `MainSkillTree` | Public tree operations, change notifications and coordination |
| `SkillTreeAllocationService` | Allocation queue and dependent refunds |
| `SkillTreeAllocationGraphService` | Allocation paths and dependency analysis |
| `UnitLevel` | Skill-point accounting and progression events |
| `LimitedZone` | Additional allocation and activation conditions |
| `BonusZone` | A collected modifier based on eligible nodes in the zone |
| `SkillTreeSaveService` | Capture and restore of tree state |

### Expandable Limited Zones

Place the zone under the player's `MainSkillTree`. Set **Limit Mode** to
**Expandable**, **Max Allocated Node** to the starting limit, and **Expansion ID**
to a unique stable ID for the zone. Keep the ID when renaming the GameObject.
The current limit is the starting limit plus the slots earned in this profile.

[Dark Soul](InventoryAndItems.md#dark-soul) adds one slot on its first use for
the target zone and three on later uses. Other gameplay triggers can call
`MainSkillTree.TryExpandZoneLimit` with the zone ID and a positive increment.
Successful expansion refreshes the count, zone visuals and node availability.
Saves store the earned slots and first-use state per zone ID and restore them
before allocations. A new profile or a save without expansion data starts at
the authored limit with the first Dark Soul use available.

#### Dark Soul zone content

The 60-node inverse tree in MainScene uses the `dark-soul-zone` expansion ID.
The branches filled on 2026-12-04 use enemy power, rarity and affix generation.
Big nodes pair these effects with increased gold from enemies or increased
experience gained by the player. The lower left Special grants enemies 25%
More maximum health. The lower right Special grants enemies 20% More attack
speed. These two stat grants apply after
[enemy generation](../../Assets/Scripts/Battle/EnemySystem/EnemyFactory.cs)
calculates the death experience. Power, rarity and affixes feed into that
calculation. Increased experience gained applies when
[UnitLevel](../../Assets/Scripts/Battle/UnitLevel.cs) credits the player.

### Limited Zone presentation

Limited Zones in MainScene use a flat double rim with fine stone grain. The
lighter inner band and wider, darker outer band follow the same outline. The
visual uses the authored closed SpriteShape spline or the bounds of a
rectangular SpriteRenderer. `LimitedZoneStoneVisual` supplies the outline in
tree units to an authored quad. The shared `LimitedZoneStone` material shades
both bands by distance from the outline and adds low-contrast grain to both.
The dark fill samples the broad strata of `LimitedZoneStoneFill.png` at a
fixed scale in tree units. The shader maps the texture luminance to a subdued
range so grey connections remain readable over the stone.
The material draws a separate thin HDR outline beyond the outer stone band
using the same contour. The SkillTreeCamera's existing URP Bloom provides
the light spill. **HDR Outline Width** sets the line width in tree units.
In Play Mode the line is cool when there is room and copper when
the active count reaches the current limit, including level-gated zones
with zero available slots. It updates on the zone's allocation-count event.
An optional authored `outlineSource` overrides the visual contour in the zone's
coordinate frame. The original root renderer remains separately owned and is
hidden while the stone visual is active. The visual owns its render quad's
position, rotation and scale. The authoring outline supplies the shape, and
resizing it keeps rim widths in tree units.

`LimitedZone` owns its serialized node membership and allocation limits.
`LimitedZoneVisual` displays the current count and, for a level-based limit,
the next required level when available. Editing the visual outline leaves the
member list, limit rules and counter values intact.

As of 2026-11-18, all eleven MainScene zones have the B1.1 counter extension.
Each uses a disabled `CounterOutline` SpriteShape renderer as its authored
outline source, preserving the original body source. The existing stone quad
draws the joined body and pocket with one continuous contour. The counter uses
`Assets/Prefabs/UI/LimitedZoneCounter.prefab` on the existing local Canvas.
Its single TMP row contains the count and a real U+24D8 glyph from the extended
Rubik font; the optional next-level row is vertically centered with it. Pocket
positions favor the right side and vertical center, with small offsets where
needed to clear nodes and connections. Whole-pocket tooltip input retains the
existing LimitedZone provider and has no separate hover styling.

See the [counter integration record](../Reference/LimitedZoneCounterVisualPlan.md#implementation-record-2026-11-18)
for font ownership, saved placements, scoped Edit Mode captures, live label/glyph
and pocket-raycast checks, and remaining tooltip-interaction verification limits.
For future zones, follow the [description pocket authoring guide](../Reference/LimitedZoneAuthoringGuide.md)
for source geometry, right-side placement, contour union, scale and tooltip wiring.

## Allocation flash variation

As of 2026-11-04, `NodeAllocationEffect` gives each playback a fresh `_Seed`
through its renderer's `MaterialPropertyBlock`, including pooled reuse. The
allocation shader uses that seed for angular rotation, individual ray placement,
length, width and brightness, spark placement and wisp phases with a small curl-speed
variation. The seed stays fixed throughout playback so the pattern animates smoothly.
The visual uses an independent `System.Random`, following the unit-death visual
pattern, and does not consume Unity's gameplay random stream or modify shared materials.

The authored effect remains `Assets/Prefabs/Visual/AllocationFlash.prefab` with
`Assets/Materials/M_NodeAllocation.mat` and
`Assets/Shaders/SkillTreeNodeAllocation.shader`. Its gold palette, scale, duration
and progress phases are preserved. `NodeAllocationEffectFactory` still suppresses
the flash for Small and Travel nodes and while applying saved state.

Verification on 2026-11-04: Unity CLI `recompile` / `recompile_status` completed
with `failed: false` and no compilation errors. Three randomized variants were
rendered and visually inspected at progress 0.36 and 0.72 in an isolated prefab
preview; shader diagnostics contained no errors. No gameplay allocation, player
build or test suite was run. Existing compiler warnings concern other scripts;
the CLI compatibility messages are recorded in the
[editor tools guide](../Reference/EditorAndBuildTools.md#cli-compatibility-note-2026-11-04).

## Visual transition scheduling

As of 2026-10-02, `NodeConnectionRenderer.Update` visits only an active list of
connection transitions. Completion finalizes the texture state once and removes
the entry; allocation/refund events can retarget an existing entry without adding
duplicates. Texture recreation and full state synchronization clear the active
list. The current renderer uses an incident-connection index for node changes and
uploads textures only when a connection changed. Animation timing still uses
`Time.deltaTime`.

`NodePowerVisual` disables its own component when power and allocation color have
settled. State setters wake it for another transition, while presentation visibility
can still update the managed renderer directly. Both values snap to their targets
when within an absolute tolerance of 0.0001, allowing fades towards zero to finish.
The component's enabled flag is therefore owned by transition scheduling; it is
not a persistent switch for hiding the aura. Use `SetPresentationVisible` for that.

These source changes were not playtested, profiled or checked with test suites;
the owner requested to perform verification separately. BL-035 and the power-visual
portion of BL-036 await that verification; fog scheduling is unchanged.

### Node Wisp previews (2026-11-01)

`Assets/Prefabs/Nodes/BigNode.prefab` owns a serialized `NodeWispVisual` and an
authored instance of `Assets/Prefabs/Visual/WispOrbit.prefab`. Other node prefabs
do not carry Wisp components. The adapter reads the node's own `BaseModifier`
Steel, Ash, Frost and Storm Wisp containers and combines their Added, Increased
and More contributions before flooring the nonnegative count. It does not execute
conditional modifiers or use the player's total Wisp count. A +1 Steel Wisp node
therefore displays one Steel Wisp before and after allocation.

Wisp containers are exempt from `ModifierPowerContext.Scale`: permanent and
runtime Power change neither their gameplay quantity nor their descriptions.
Other stats granted per Wisp still follow their ordinary Power rules.

Both tree previews and `UnitShapeView` use `WispOrbitVisual` and the same authored
WispOrbit prefab for motion, colors, shader properties and trails. Its initial
settings were migrated from the existing Unit prefab without retuning them. Edit
the shared prefab to change both presentations; the BigNode instance overrides
only its layer, sorting source and transform to fit the node's border. Each mote
instantiates the authored `WispMote.prefab`, referencing the saved
`Assets/Sprites/WispGlow.png` rather than generating textures at runtime.

`NodeWispVisual` refreshes on `Node.OnNodeChanged`; it does not scan modifiers per
frame. Empty and fog-hidden orbit components disable their animation callbacks.
Fog delegates visibility to the orbit owner, including renderers created after
its initial snapshot. Hiding clears trails; showing resumes the retained orbit.
Disabling the node or unit clears its cosmetic instances. The shared prefab keeps
the original scaled-time animation and separate cosmetic random generator.

Verification, 2026-11-01: Unity CLI compilation completed with zero compiler
errors and warnings. A bounded MainScene Play Mode inspection found all ten
Wisp-granting nodes configured through BigNode, each with one matching Wisp.
Frames and a sampled Wisp position advanced. Hide/show disabled and restored both
renderers; an actual node camera capture was inspected. Power contexts -1, 0 and
1 all preserved an Added Steel Wisp value of 1. The Editor was returned to Edit
Mode. No test suite, player build or performance capture was run.

### Damage-type node auras (2026-10-26)

Light and Darkness auras are manually enabled through Has Aura and Aura Type on
NodeDamageAuraVisual; modifiers never select or enable them. Both are moving
radial glows, with a smoky purple style and flying motes for allocated Darkness
nodes. Unallocated auras keep moving at reduced size and brightness. NodeVisual
forwards allocation changes; fog controls aura renderers and particles. See
[node damage auras](../Reference/NodeDamageAuras.md) for ownership, size controls
and scoped verification.

### Locked-node chain overlay (2026-10-28)

Locked nodes use the static crossed-chain sprite
`Assets/Sprites/NodeLockedChains.png`, created with the recorded
[generation prompt](../Reference/NodeLockedChainsPrompt.md). The existing `Locked` child renderer is
configured in the BigNode, SmallNode, SpecialNode, SocketNode, InfiniteNode,
HarmNode and TravelNode prefabs. Its size is fitted to each node's border and its
tint is near-white so the crossing chains remain visible against the dark tree.
The existing sorting order and fog-controlled renderer ownership are preserved;
the locked state remains a static sprite without an idle per-node update loop.

`NodeVisual.ApplyVisual` continues to toggle this child with `Node.IsLocked`.
That state means `startsLocked && !_isUnlocked && !IsAllocated`; insufficient
skill points, missing root connectivity and inactive allocated nodes do not
display the chains merely because they cannot currently be allocated or activated.
Clicking a discovered locked node to allocate it plays the UI rejection cue.
The visible lock overlay grows by 16% and returns to its authored scale over
0.25 seconds of unscaled time. Repeated clicks retarget from the current scale.

Successful live `Node.TryUnlock` calls raise `Node.OnUnlocked` before the ordinary
node-change notification. `Assets/Scripts/Visual/SkillTree/NodeVisual.cs` handles
that event after startup, only in Play Mode while the node and overlay renderer
are visible. Save restoration uses `SetUnlockedFromSave`, which does not raise
this event, so loading and ordinary visual refreshes do not replay the breakup.

`Assets/Scripts/Visual/SkillTree/NodeLockBreakVisual.cs` is created lazily for the
unlock effect. It crops the existing sprite texture into four chain arms and
two lock halves, then moves and rotates them slightly apart with unscaled
DOTween animation lasting 0.55 seconds. Fading starts after 0.14 seconds. The
Six moving groups use ten rectangular sprite crops so each arm can retain its
L-shaped cutout around the central lock. They share the source material and
sorting settings; their objects and runtime sprites are released when playback
finishes or is cancelled.
Fog hiding, relocking, tree unavailability, GameObject disabling and destruction
cancel the owned tween without completing it. Fog forwards visibility through
`SetLockPresentationVisible` for pieces created after its renderer snapshot;
the original overlay retains its existing generic fog ownership.

Verification on 2026-10-28: Unity `recompile_status` completed without compilation
errors; nine existing warnings remained in unrelated tutorial, HUD, aura and Editor
utility sources. An isolated Editor preview rendered all seven configured borders at close
and approximately 31-pixel node size. The actual DOTween sequence was manually
advanced through 19 rendered frames: ten temporary renderers were removed after
completion, and hiding a replayed effect removed them immediately. The preview
used a URP sprite-unlit material to inspect texture crops without scene lighting;
gameplay retains its existing materials. No player build, test suite or real-profile
Play Mode run was performed.

### Queued connection appearance (2026-10-22)

Queued allocation links use a muted lavender continuous thin line with periodic,
abrupt rectangular thick segments. The thin core remains visible between thick
segments. This is a distinct third state beside the existing dark unallocated and
light allocated connections; node frames and queue numbers keep their existing
presentation.

An authored edge is highlighted when its unallocated queued endpoint can follow
its own directed `ConnectedNodes` link to an allocated endpoint or to an earlier
queued endpoint. Both allocated endpoints retain the ordinary allocated visual.
This shows eligible planned links, not an independently saved route or new graph
connectivity. Runtime bridge lines retain their existing renderer.

`NodeConnectionRenderer` subscribes to the existing node-specific queue notifications
and batches changed incident edges into one progress-texture upload in `LateUpdate`.
Queue cancellation removes the highlight. Initialization and topology notifications
resynchronize restored/reset state. A connection that starts allocating retains the
queued pattern ahead of the existing travelling allocation front until completion.
This presentation does not change allocation, costs, active state or saved queue data.

The Inspector exposes `queuedColor`, `queuedWidthMultiplier` relative to allocated
width, `queuedCoreRatio`, `queuedDashLength` and `queuedGapLength`. The latter is the
length of the thin segment between thick segments, not a transparent gap. Defaults
are lavender `#A798C8`, width multiplier `0.85`, core ratio `0.30`, thick length
`0.09` and thin length `0.07` in world units. These lengths were halved after the
owner's preview feedback, doubling the number of segments over the same distance.
Settings initialize from code without requiring manual scene/material configuration.

The mesh carries continuous normalized position and accumulated distance along
each edge. `NodeConnectionShader` uses the progress texture's alpha channel for
queue state and draws the core/bar union with antialiased edges. Pattern spacing
does not depend on spline sampling density. No additional line objects or per-frame
geometry rebuilds are introduced; ordinary connections skip the pattern calculation.

Verification: Unity CLI `recompile --project-path C:/UnityProjects/SkillTree --timeout
60 --format json` completed with zero errors and warnings. A temporary material-only
preview rendered seven queued links and one allocated link through SkillTreeCamera;
the continuous core, thick bars and lavender color were visually inspected. Shader
diagnostics after rendering contained no messages. The generated mesh was rebuilt
once in Edit Mode to populate its new distance coordinates, without saving the scene.
See the [Unity preview](../../output/QueueConnectionConcepts/implemented-preview.png).
The temporary preview restored camera/material references and did not change node
allocation, the queue or player saves. The shorter final pattern was captured and
visually inspected after the owner's feedback. Current Console reported zero errors.
Queue notification, cancellation, restore and transition paths were source-reviewed; no automated tests,
player build, gameplay allocation scenario or performance capture was run.

### Engraved connection profile

Authored skill-tree links have a dark recess with brighter rims when unallocated
and a light insert with darker rims when allocated. The insert follows the existing
allocation and refund front. Queue bars retain their lavender color and silhouette,
including ahead of the allocation front. The profile fades into the solid line when
the ribbon is too thin on screen to resolve the rims.

`NodeConnectionRenderer` enables the fragment variant in
[`NodeConnectionShader`](../../Assets/Shaders/NodeConnectionShader.shader) on its
material. The shader shades within the existing ribbon and uses its current
cross-width coordinates and progress. Chunk meshes, triangle counts and shader pass
count stay the same. The [main-menu trees](MenusAndScreenFlow.md#main-menu-tree-presentation-and-authoring)
share the engraved material. Runtime bridge lines use their existing renderer.

Edit Mode verification on 2026-11-28 found 10 chunks, 565,664 vertices and
282,832 triangles before and after the change. The active shader variant
compiled without diagnostics. Allocation and refund were source-reviewed.

## Node state is not a single flag

| State | Meaning |
| --- | --- |
| Discovered | Visible/available to the node input flow through fog-of-war checks |
| Unlocked | A node that starts locked has been unlocked |
| Allocated | The node has been acquired; infinite nodes also track invested points |
| Active | The allocated node currently contributes effects under activation conditions |
| Independently allocated | Allocation follows the special independent-allocation rules |
| Queued | The tree is retaining an allocation request/path for processing |

Do not treat allocated and active as synonyms. Limited-zone conditions can make
an allocated node inactive. Save data must retain its allocation even when it is
not currently contributing effects. Independent allocation is also not ordinary
root-connected allocation and must keep its existing exceptions.

## Player interaction

A [fresh-profile playtest on 2026-10-04](../Reference/BalancePlaytest20261004.md)
compared three one-point starting choices and followed the Fire/barrier route
through the first boss. Before selecting a starting node, that session had zero
calculated attack damage. These observations cover initial progression only;
they do not approve the full tree's balance or test gems and later scaling.

`NodeInputHandler` first rejects pointer input over UI and input on undiscovered
nodes. Selection affects what a click means:

1. Left-click with a selected node-use item routes to `NodeItemUseService`.
2. Left-click a socket with a selected gem routes to [gem placement](Gems.md).
3. Otherwise pressing the left mouse button on an unlocked node plays the
   [stone click cue](Audio.md#ui-sounds) and immediately requests allocation
   or an allocation path through the tree.
4. Right-click on a filled socket attempts gem extraction before ordinary refunds.
5. Other right-click handling cancels a queued allocation, clears a selected item,
   or requests a dependent refund, depending on current state.
   A successful queue cancellation or accepted refund plays the same
   [node deallocation cue](Audio.md#ui-sounds).
   When a refund would remove more than 15 nodes, a modal on `SkillTreeUICanvas`
   shows the total, including the clicked node and its newly queued dependents.
   A refund with a gold cost uses the same modal to show the total price. If both
   confirmations are required, the node count comes first and the gold price
   comes second. Confirm rechecks the affected nodes and the available gold
   before scheduling the refund. If the balance is too low, the price modal
   explains the required amount and disables Confirm. The skill-tree viewport is
   dimmed while the modal is open. Cancel and Escape dismiss either prompt
   without scheduling the refund.

Pending bridge placement has its own cancellation handling. Test node input with
both an empty selection and a selected item; these are different interaction paths.

`SkillTreeCameraController` excludes the `Node` layer from its drag-block mask,
so dragging can start over a node as well as over empty tree space. UI and other
configured blocking layers still prevent drag initiation. A drag that starts on
an unlocked node can also request allocation on the initial press.

The same controller pans the camera with W/A/S/D on the world X/Y plane,
using `keyboardMoveSpeed` (default 10 world units per second) and scaled frame
time. Diagonal movement is normalized and uses the existing camera bounds.
Keyboard panning does not depend on pointer position. It pauses while dragging,
while a UI input field is selected, when the camera is disabled, or when the
application loses focus. The tutorial's configured input-behaviour list already
disables this controller while a tutorial is open.

The first successful [Dark Soul](InventoryAndItems.md#dark-soul) use for the
target zone resolves a node by its explicit save ID. Its authored target is
`InverseSpecialNode` at (0, -23.125) in MainScene. It uses the search camera tween
and stamps the node's regular fog reveal area. The profile snapshot captures
the fog source in `discoveredFogNodeIds` with the zone expansion and inventory
change. Later uses only expand the zone.

## Paths, queues and refunds

### Travel nodes and fractional skill points (2026-10-08)

The 2026-10-08 migration classified MainScene nodes with an Added +2 Strength,
Dexterity or Intelligence modifier as Travel, set their cost to 0.5 skill points,
and set their local scale to (0.3, 0.3, 0.3).
The owner's explicit travel-node rule overrides the ordinary small-node standards
for these connectors. Modifiers and authored connections are preserved.

`Node.nodeCost`, the UnitLevel point balance, spend/refund amounts and point-change
events use float. Player save data also stores a float balance; existing whole-number
JSON balances remain readable. Infinite-node investment counts remain integers and
each investment still costs one point. Ordinary refunds return the current authored
node cost; this change does not reimburse historical purchases in existing profiles.
The UI counter uses `0.#`, displaying at most one decimal place without trailing zeroes.
Verification: an Editor script updated and saved 238 matching nodes (78 Strength,
78 Dexterity, 82 Intelligence), then checked type, cost and scale with zero invalid
nodes. Unity's script compilation completed and the Editor reloaded the assemblies;
no C# errors were found in the current compilation log. The temporary script was
removed afterward. No gameplay balance playtest or visual capture was performed.

Prefab migration, 2026-10-25: the 238 MainScene nodes marked Travel that still
instanced SmallNode now instance `Assets/Prefabs/Nodes/TravelNode.prefab`.
Replacement retained their icons and icon transforms/materials, modifiers, costs,
root transforms and other serialized Node settings. A live Editor comparison
confirmed all 6,584 directed authored links across the current 2,824 nodes were
unchanged. The tree was not rebuilt; other node prefabs were not replaced.

The [2026-11-11 live analyzer snapshot](../SkillTree/TreeStatCoverage20261111.md#live-scene-and-method)
found 238 Travel nodes granting +1 Strength, Dexterity or Intelligence each.

`ConnectedNodes` is the authored graph. `AllocationNeighbors` additionally exposes
a valid reciprocal bridge partner. Allocation and dependent-refund logic must use
the appropriate graph; [gem influence](Gems.md) deliberately uses authored links.

`TryAllocateOrQueue` searches from the clicked node until it reaches an active
or queued node connected to the root through active or queued nodes. The search
continues past isolated active nodes, including those purchased independently.
If a route passes through one, the queue buys the missing connections first and
skips the node the player already owns. The allocation service retains queued
work and prunes requests invalidated by changes. `MainSkillTree.Update`
processes the queue one node at a time.

When the current skill-point balance covers the whole path and no visible queue
or pending refund precedes it, the path animates without queue numbers or dashed
connections. The affordability check uses the actual purchase costs in path order,
including fractional costs. A path that must wait shows the normal queue visuals.
If a funded step later cannot proceed, the remaining requests become visible.
Visible requests are numbered from one, excluding funded steps ahead of them.
Both use the same operation order, cancellation rules and save format. Restored
requests use the normal queue visuals.

For a funded multi-node path, the connection renderer moves one front at a time
along the links selected by pathfinding. Its travel speed increases as purchased
steps accumulate. The node frame, icon tint, power display, aura and allocation
effect update when the front reaches that node. Extra links to nodes already
shown as allocated fill at the same time. Runtime bridges keep their own visual
and the front resumes on the authored links beyond them. The purchase, point
spend and gameplay effects still occur on the normal allocation tick. A refund
that interrupts the front, a topology change or a tree reset releases the
affected visuals without replaying allocation effects. Unity compilation and
the scoped Console check completed without errors.

On 2026-11-19, the old planner returned an empty queue for a discovered SmallNode
beside an independently allocated BigNode with 95.5 skill points available.
On the same target, the corrected planner found a 45-node route costing 32.5
points. All 45 steps passed queue simulation in the Editor. The check used a
separate simulation and spent no player points.

Refunding a parent can schedule refunds for dependent nodes. Root nodes and
independently allocated nodes are excluded by the ordinary dependent-refund entry
point. Bridge exchanges wait while dependent refunds are pending.
Already queued refunds count as removed when checking alternate paths for a new
request. Their nodes are excluded from the new request's confirmation total.

Nodes with type Limited and members of a `LimitedZone` cost 100 gold each by
default to deallocate. Set **Deallocation Gold Cost** on a node to change its price.
Hold Alt over the node to see its price in the tooltip. A dependent refund adds the
prices of all newly queued paid nodes. Confirming reserves that amount in the
[wallet](EconomyAndLoot.md#wallet-and-persistence), and each paid node is charged
when its refund succeeds. Pending reservations are released when the tree is
destroyed or a profile is restored. The save snapshot records completed refunds
and actual gold.

### Refund confirmation teardown

The live Console and Editor log on 2026-11-28 showed a recurring
`MissingReferenceException` during Play Mode teardown.
[`NodeRefundConfirmation.OnDisable`](../../Assets/Scripts/UI/NodeRefundConfirmation.cs)
called `Hide` after Unity had destroyed the tooltip `CanvasGroup`. The exception
interrupted listener cleanup. `OnDisable` now removes listeners first and
updates only UI objects that still exist. `Hide` still restores tooltip alpha
and raycasts whenever the group is available.

Unity compiled the change successfully. In Play Mode, opening the dialog hid
the tooltips and blocked their raycasts, and cancelling restored both. Stopping
Play Mode restored the edit scene without another `MissingReferenceException`.

### Permanent allocations (2026-11-18)

The Node Inspector exposes **Prevent Deallocation**, disabled by default. Once
learned, a node with this flag cannot be refunded directly or by the refund queue.
An ancestor refund that would include a protected dependent is rejected as a whole,
before any skill points or gold change. Alternate root paths still allow refunds
that leave the protected node connected. This is an authored prefab/scene setting;
profile restoration and new-profile resets continue to restore allocation normally.

The inverse-tree prefabs `Assets/Prefabs/Nodes/InverseSmallNode.prefab`,
`InverseBigNode.prefab` and `InverseSpecialNode.prefab` have this flag enabled.
They retain the corresponding Small, Big and Special node types and inherited
visual behavior. Their petrified-root frames use the three sprites in
`Assets/Sprites/InverseNodeBorders.png`, with pivots centered on the icon openings.
The [frame generation record](../../Design/InverseNodeFrames/Generation.md)
preserves the approved art direction and extraction prompt.
All three use `Assets/Sprites/Icons/GearIcon.png` as a placeholder and are appended
to `Assets/Editor/SkillTreeToolConfig.asset`. Modifier lists and connections are
empty; enemy bonuses and meta rewards remain content to author separately.

Source review covered `Node.DeallocateInternal`, dependent refund planning and
queue insertion/execution. Unity compilation completed without errors. A scoped
isolated Editor preview verified the three frame/icon alignments and serialized
flags and tool-list references. No gameplay test or player build was run.

### Excluding nodes from allocation queues (2026-10-25)

The Node Inspector exposes **Exclude From Allocation Queue**, disabled by default.
Enable it on harmful nodes to prevent automatic path planning from purchasing them.
The search skips excluded unallocated nodes, including sockets reached through
bridges, and chooses the shortest remaining path by node count. If there is no
eligible route, no allocation request is added.

A direct click on an excluded node attempts an immediate purchase under the ordinary
allocation conditions and available skill points; it cannot create a queue to that
node. Active excluded nodes on a root-connected path remain valid connection
sources. The flag does not change modifiers, allocation eligibility, refunds or gem influence. It is authored
on the scene/prefab component, not stored as a player preference.

Queue insertion, save restoration and validation also reject excluded nodes. A queued
node newly marked as excluded is pruned with any later entries that lose their root
connection; these existing requests are not automatically rerouted. No nodes are
marked automatically: configure the flag on the intended scene nodes or prefabs.

Verification: Unity CLI `recompile --project-path C:/UnityProjects/SkillTree
--timeout 60 --format json` completed with zero errors and warnings. Queue entry,
restoration and pruning paths were source-reviewed; no tests, Play Mode scenario
or player build was run.

### Allocation queue performance investigation (2026-10-02)

### Allocation optimization implementation (2026-10-03)

Queue presentation subscribes by node. MainSkillTree dispatches only to listeners
of entries whose displayed state changed, rather than invoking every NodeVisual for
each entry. As of 2026-10-22, GetQueuedDisplayOrder uses the cached current one-based
position from GetQueuedAllocationOrder. Completing, cancelling or pruning earlier
entries shifts the remaining labels down without gaps. Appending continues from the
current queue length; save restoration reconstructs labels from saved queue order.
This corrects the stable display numbers introduced by the 2026-10-03 optimization:
after the first of ten queued nodes completes, the remaining labels must be 1–9.
The [funded-path rule](#paths-queues-and-refunds) now excludes funded steps from
the displayed positions while retaining them in the processing order.
Verification for this correction: `unity recompile --project-path C:/UnityProjects/SkillTree
--timeout 60 --format json` completed with zero errors and warnings. Notification
and text-refresh paths were source-reviewed; no Play Mode scenario or profiling was run.

Graph planning builds a reusable reverse-adjacency snapshot once per simulation pass,
including directed allocation links and bridge endpoints. Accepted queued nodes extend
reachability incrementally. Dependent refunds use one reachability pass with the source
excluded instead of a root search for each allocated candidate and repeated scans.
Only active, allocated, non-root, non-independent unreachable nodes become additional
refunds; inactive allocations retain their existing exemption. Independent nodes are
not new roots, but their active links may still participate in genuine root paths.
The existing reverse-distance refund ordering and per-operation validation remain.
Topology is rebuilt per planning pass, so no persistent graph cache requires a new
invalidation contract. Public operations still process at most one node per Tick with
the existing 0.01-second interval; there is no whole-path commit or combat delay.

MainSkillTree groups normal queue operations, node-change cascades and restoration
notifications until the current synchronous operation completes. OnActiveModifiersChanged
notifies PlayerUnit and the weapon provider once at that boundary. Queue-only edits
still notify saving through OnSkillTreeChanged but do not request modifier recalculation.
Individual node/zone events and synchronous gem-power application remain in place.
Direct node events outside a MainSkillTree operation retain their own notification
boundary; this is not a global suppression of all modifier requests from other systems.

Profiler scopes now expose SkillTree.PlanAllocationPath, SkillTree.EnqueuePath,
SkillTree.PlanDependentRefund, SkillTree.PruneQueue, SkillTree.ExecuteQueuedOperation,
SkillTree.RefreshAvailability, SkillTree.PublishQueuePresentation and
Battle.RecalculateUnitModifiers. Availability still has its conservative global refresh;
fog, gem-influence invalidation, save threading and audio/effect preparation are separate
remaining targets from the capture report.

Verification: the gameplay C# assembly compiled against the installed Unity references
with zero errors (27 warnings). The ordinary generated project initially failed because
its referenced-project output DLLs were absent; a temporary compilation project pointed
those references at Library/ScriptAssemblies. The active Play Mode was not restarted,
and no gameplay tests, player build or new performance recording were run. This confirms
compilation, not behavioral or performance verification; BL-038 remains open.

### Earlier investigation and implementation history

Follow-up evidence, 2026-10-03: [allocationTest2 analysis](../Reference/PerformanceCaptureAllocationTest.md)
shows that global NodeVisual LateUpdate activity was reduced, but long allocation
still spends 4.297 ms/frame on average in MainSkillTree.LateUpdate (7.725 ms maximum).
Queue-order notifications are filtered by each subscriber, not dispatched directly:
each changed queued node still invokes every subscribed NodeVisual. Availability
refresh also remains a global broadcast. Queue changes raise OnSkillTreeChanged even
without active-modifier changes; a normal node operation can raise it both inside
ProcessNodeAllocation and again after queue processing. Paused PlayerUnit recalculation
is synchronous, so these requests are not automatically coalesced in that state.
These are inspected source findings and proposed optimization targets, not new behavior.

Third implementation update: allocation queue pruning reuses the last successful
validation during ordinary active allocation progress. Each pass still scans live
queued-node state and allocation predicates; any invalid candidate triggers the
original full graph-based pruning. Enqueue/reinsert/restore, cancellation,
deactivation/refund and explicit topology notifications invalidate validation.
The queue head still runs CanBeAllocated/HasEnoughSkillPoints, and Allocate retains
its own checks and skill-point spending. Operation cadence and ordering are unchanged.

Gem influence now retains its calculated power map. Built-in distance rules do
not require a full-tree recalculation when an ordinary node changes; the changed
node still synchronously receives its cached runtime power before tree observers
run. Socket changes, topology changes and save restoration retain full recalculation.
Active custom influence rules conservatively retain full recalculation on every
node change. No tests, Editor checks or measurements were run for this update.

Second implementation update: MainSkillTree coalesces queue-order notifications
and sends them only for nodes whose published order changed. Allocation
availability uses one shared reverse-graph reachability pass per dirty frame,
including runtime bridges and independent allocation. NodeVisual compares
availability before enabling its LateUpdate; skill-point changes no longer
schedule every inactive visual. Limited-zone count changes refresh that zone's
visuals. Topology changes rebuild reverse adjacency. NodeVisual runs after
MainSkillTree in LateUpdate. Cached connectivity is used only for presentation.
No tests, Editor checks or measurements were run for this update, as requested.

The subsequent [NoAllocationEffect capture](../Reference/PerformanceCaptureNoAllocationEffect.md)
shows a 69-frame expensive segment with 2,812 NodeVisual.LateUpdate callbacks per
frame, costing 10.400 ms in aggregate, plus 10.429 ms in MainSkillTree.Update.
Coalescing alone did not remove full-tree refreshes during queue processing. The
allocation flash was disabled and the reported slowdown remained. EditorLoop also
contributes materially; these are Editor CPU measurements.

The owner reported lower FPS while a long allocation queue is processed. Source
inspection found that the service processes at most one node operation per Tick,
with a 0.01-second interval; it does not allocate the entire path in one frame.
Each ordinary allocation spends a skill point and raises the global node-allocation
event. Every NodeVisual subscribes to both notifications and refreshes its own
visual, including `CanBeAllocated` (which may traverse root connectivity) and a
linear queue-order lookup. Queue-change notifications also refresh queue labels
across all NodeVisual instances. These are repeated global work, not measured
attribution of the reported slowdown.

Other source candidates are full queue pruning before each allocation, complete
gem-power recalculation on node changes, fog-mask upload and all-node visibility
refresh when a node is first discovered, and a full connection-list scan on node
events. The active-transition optimization only removed the per-frame connection
scan; it did not remove the event-time scan. Proposed work is to coalesce redundant
visual refreshes, update relevant nodes/queue labels, index queue positions and
incident connections, and invalidate expensive graph/influence work only when its
inputs change. Custom allocation predicates and socket/zone dependencies require
care before replacing global invalidation with local invalidation. See BL-038 in
the [backlog](../Backlog.md). No runtime checks or code changes were made in this
investigation.


Implementation update, 2026-10-02: NodeVisual coalesces visual, power and queue
requests in LateUpdate and disables idle callbacks. Queue positions use a lazily
rebuilt dictionary; unchanged labels and colors are not rewritten. Active nodes
skip availability traversal and unrelated skill-point/allocation refreshes.
Global invalidation remains for inactive nodes to preserve custom predicates.
Connection event handling uses an index of incident connections built when state
textures are recreated. Queue pruning, gem influence and fog remain unchanged.
No tests, Unity checks or profiling were run, at the owner's request.

## Power and collected effects

For an ordinary node, `Power = PermanentPower + RuntimePower` and the modifier
power multiplier is `max(0, 1 + Power)`. For example, a scalar value of `0.10`
scaled by power `0.50` becomes `0.15`; this is an arithmetic example, not a content
balance recommendation. Type-mask stats and Steel/Ash/Frost/Storm Wisp containers
are not scaled. Wisp quantities remain independent of permanent and runtime Power.

Permanent power belongs to saved node state. Runtime Power adds the contributions
from gem influence and active tree Power modifiers. Nodes can forbid power
changes; sockets and infinite nodes do so.
Never change power merely to evade the content budget in the filling guide.

The tree collects modifiers from active nodes, active local-modifier gems and
bonus zones. Modifier implementations and `StatCalculator` determine actual
stat behavior; a tooltip or asset name is not a substitute for checking them.

As of 2026-10-17, active node/gem modifier collection is cached. Node notifications,
tree rebuilds/changes and player stat recalculation requests/resets invalidate it;
collection during a nested tree operation rebuilds immediately. BonusZone refreshes
remain live on every collection. Public collection methods return independent lists;
the attack path fills its own reusable snapshot for each phase, including nested
attacks. Runtime definition edits bypassing node notifications must request player
recalculation. See [implementation and limits](../Reference/StatTypeFixes20261017.md).

BonusZone membership is its serialized `nodes` list, not a polygon containment
query. The current count uses `Node.IsActive`, despite the `AllocatedNodesCount`
name. Editing the SpriteShape visual boundary does not update that list.
The [animated zone visual implementation](../Reference/BonusZoneVisualPlan.md)
preserves this separation. MainScene's BonusZone uses a transparent procedural
fill and a generated glowing contour driven by the same closed SpriteShape
spline, including native cubic curves. The 2026-11-07 material/shader refinement shares the other effects'
painterly shading: broad teal/cyan/mint bands, sparse motes and a quieter contour
with three moving crest regions. The existing two materials own the new controls;
the component property blocks retain the legacy settings. No C# or scene content
changed in that painterly refinement. The later corner refinement adds cubic
sampling to `BonusZoneAuraVisual`; the rounded 22-point spline is now saved in
MainScene. The saved `BonusZoneSource.prefab` scene instance replaces its old
always-visible paragraph with a compact movable copper source and actual total
bonus number. Hover uses the existing TooltipUI for the total, per-active-node
rule and active count. Source-relative energy is clipped by the existing fill,
and the source, fill and border share the aura Tint. Moving Source does not move
the zone boundary or change its 20 configured members or modifier.
`OnAllocatedCountChanged` now notifies only actual count changes after updating
the runtime modifier, including collection after silent profile restoration.
The current source check verified zero-bonus hover and a red near-edge placement;
nonzero live count transitions remain source-reviewed. Appearance controls and
dated verification limits are recorded in the linked implementation page.

Follow [stats and modifiers](StatsAndModifiers.md) for calculation phases and
[combat and effects](CombatAndEffects.md) for the attack snapshot and event order.

### Tree-wide Power modifiers

`NodePowerModifier` contributes while its source node or local-modifier gem is
active. Each copy contributes its configured values to every node with
`CanChangePower`, including unallocated nodes. Source-node Power does not
scale these values. The modifiers run in the tree's Power pass and are excluded
from the modifiers collected for the player.

| Rule | Contribution to each eligible node |
| --- | --- |
| Nearby Allocations | Power per other allocated node within the configured link radius |
| Total Allocations | Starting Power minus the configured loss per allocated node in the whole tree. The contribution may fall below zero. |
| Farther From Root | Power per link on the shortest path from the root |
| Closer To Root | Power per link by which the node is closer to the root than the farthest node in the tree |

Allocation rules count `IsAllocated`, including the root and allocated but
inactive nodes. An infinite node counts once regardless of investment. Distance
rules use authored `ConnectedNodes`, including unallocated nodes along the path.
Bridge gems only add edges for allocation. The tree refreshes derived Power on
node and socket changes, topology notifications and profile restore.

## Infinite nodes

An infinite node invests one point per allocation and refunds one point at a time.
Removing its final point follows dependency rules. Its effects scale with invested
points instead of power. Only ordinary `BaseModifier` scalar `Added`/`Increased`
containers are supported; masks, `More` and special modifiers are rejected.

See the [infinite node reference](../SkillTree/InfiniteNode.md) for setup,
backward-compatible save behavior and the dedicated validation command.

## Persistence boundary

`SkillTreeSaveData` records allocated and independent node IDs, unlocks, the
allocation queue, discovered nodes, socketed gems, bridge pairs, permanent-power
changes and infinite-node investments. Runtime power is derived again.

`Node` has explicit IDs and legacy aliases. Preserve them during content edits.
Restore migrates referenced aliases; ambiguous legacy ownership is an error,
not permission to arbitrarily choose a node. Loading notifies that the tree is
unavailable, cancelling transient gem placement before restored state is applied.

The tree data is part of the profile snapshot managed by `GameSaveCoordinator`;
do not introduce separate inventory/tree writes for an exchange without reviewing
the complete save transaction. See [saves and profiles](SavesAndProfiles.md) for
snapshot recovery and [inventory and items](InventoryAndItems.md) for exchange ownership.

## Checks when changing this system

- Allocate through a path, exhaust points, earn another point and inspect the queue.
- Refund a parent and check dependent refunds, returned points and alternate paths.
- Exercise allocated-but-inactive nodes in a limited zone.
- Verify stat changes and tooltips after allocation, power changes and gem removal.
- Save/reload a tree with queued nodes, gems and infinite investment.
- If bridges change, run the cases in the [bridge reference](../Reference/BridgeGem.md).

These are recommended verification scenarios, not results from this documentation
pass. For content edits, also follow the filling guide's visual and balance checks.

## Source entry points

Repository-relative paths (outside the Obsidian vault):

- `Assets/Scripts/SkillTree/MainSkillTree.cs`
- `Assets/Scripts/SkillTree/Node.cs`
- `Assets/Scripts/SkillTree/NodeInputHandler.cs`
- `Assets/Scripts/SkillTree/SkillTreeAllocationService.cs`
- `Assets/Scripts/SkillTree/SkillTreeAllocationGraphService.cs`
- `Assets/Scripts/SkillTree/LimitedZone.cs`
- `Assets/Scripts/Visual/SkillTree/LimitedZoneVisual.cs`
- `Assets/Scripts/Visual/SkillTree/LimitedZoneStoneVisual.cs`
- `Assets/Shaders/LimitedZoneStone.shader`
- `Assets/Sprites/LimitedZoneStoneFill.png`
- `Assets/Scripts/SkillTree/BonusZone.cs`
- `Assets/Scripts/SkillTree/Modifiers/Modifier.cs`
- `Assets/Scripts/SkillTree/SkillTreeSaveService.cs`
- `Assets/Scripts/SaveSystem/SaveDataModels.cs`
- `Assets/Scripts/Battle/PlayerUnit.cs`

## Weapon selection and root icon

`SkillTreeWeaponTypeProvider` selects from Hammer, Sword, FireStaff, ColdStaff and
LightningStaff using separate lists of active nodes. Conflicts log a warning and
use that priority order; no active weapon node selects Unarmed. The former
`staffNodes` list migrates to `fireStaffNodes`. Weapon enum values retain existing
serialized meanings: 0 Unarmed, 1 Sword, 2 FireStaff (formerly Staff), 3 Hammer;
ColdStaff and LightningStaff use 4 and 5.

On 2026-11-27, the two reversed staff node references in `MainScene` were
corrected. The node with `AddedColdDamage_10` selects `ColdStaff`, and the node
with `AddedLightningDamage_10` selects `LightningStaff`. The Editor verified both
assignments, and only those two scene references changed.

`RootNodeWeaponIcon` exposes five weapon/icon entries. Editor validation preserves
sprites by weapon type while adding missing entries. Assign existing sprites to
the three staff entries and configure the corresponding node lists in the
Inspector. Unarmed or an unassigned sprite uses the root's original icon. All
three staff types share the existing staff attack sprite and hit effect. Their
weapon sounds use separate banks described under [combat sounds](Audio.md#combat-sounds).
This change extends selection/presentation; it does not alter damage stats.

## Isolated adaptive-build search

The external [balance simulator](../../Tools/BalanceSimulation/README.md#adaptive-allocation-after-defeat)
can rebuild disposable numeric trees after a defeat. It refunds the point budget
in simulation bookkeeping and buys candidates through production allocation/zone
predicates. This does not exercise the runtime refund queue, change scene nodes or
alter profile persistence. Trial/normal trees are distinguished by allocation
revision and exact node order; free points can remain when supported routes end.
