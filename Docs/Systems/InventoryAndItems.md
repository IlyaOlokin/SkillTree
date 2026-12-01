# Inventory and Items

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Gems](Gems.md) · [Saves and profiles](SavesAndProfiles.md)

Status: **source-reviewed, 2026-09-27**. Scope: item identity, slots, stacking,
selection, use and socket exchanges. Shop pricing, loot rolls and UI layout are
outside this pass. No Unity playtest was performed.

## Ownership

| Type | Responsibility |
| --- | --- |
| `ItemDefinition` | Shared asset: stable definition ID, name, description, icon, stack limit and use behavior |
| `InventoryItem` | Runtime entry: item type, definition, optional gem instance and quantity |
| `InventorySlot` | Holds an inventory entry |
| `PlayerInventory` | Slot operations, compaction, inventory events and capture/restore |
| `InventorySelectionState` | Tracks the selected gem or node-targeted item |
| `InventoryItemUseService` | Direct item use |
| `NodeItemUseService` | Applies a selected item to a node |
| `InventorySocketService` | Coordinates inventory/socket exchanges |

Generic items and gems share the inventory model. `FromItemDefinition` creates a
gem entry when given a `GemDefinition`; other definitions create generic entries.
Creation clamps the requested quantity to the definition's stack limit. It does
not create multiple stacks for an oversized amount.

`InventoryItem.CreateCopy` copies the entry and quantity. For a gem it retains the
same `GemInstance` reference; it is not a deep clone with a new identity. Ordinary
socket insertion explicitly creates an instance from the definition in the socket
service. Do not infer identity semantics from a method name alone.

## Slots and stacking

As of 2026-11-06, `PlayerInventory` has no gameplay capacity limit. Its serialized
slot count, with a code default of 24, remains an internal storage hint for existing
scenes and saves. Additions and socket returns grow this storage when necessary;
`SlotCount` continues to expose its actual internal size for existing consumers.
It captures default inventory state during `Awake` for fresh-profile/reset restoration.

- Stack compatibility requires the same item type and the same definition asset,
  a stackable definition, nonempty entries and spare capacity in the destination.
- `TryAddItem` first looks for one compatible stack that can hold the **entire**
  incoming quantity. Otherwise it uses one empty internal slot, growing storage if
  needed. It does not distribute a quantity over multiple partially filled stacks.
- `TryMoveItem` moves or swaps entries; it is not a stack-merge operation.
- Removal, movement, replacement and loading compact nonempty entries toward the
  start. A slot index is a current position, not a stable item identity.
- Lowering a serialized slot count does not remove existing slots or their contents.
  Restore also grows storage for valid saved indices beyond the saved count before
  compaction. Negative indices and `int.MaxValue` are invalid.

Example: two stacks with two free spaces each accept an incoming stack of four as
a new stack; the insertion does not redistribute those four units between them.
The definition's per-stack limit and item-construction clamping remain unchanged.
Unity compilation passed. The isolated gallery preview added 52 definition
groups, growing internal storage beyond its original 24 entries. Socket-return
growth and saved-index recovery were source-reviewed; no disk save round-trip or
Play Mode exchange was run.

### New-item indicators (2026-11-06)

Each runtime entry carries `InventoryItem.IsNew`. Shop purchases and loot rewards
opt in through `TryAddItem` with `markAsNew: true`. A successful acquisition marks
the entry only when its definition asset is absent from the current inventory.
Acquiring that definition again after all its entries have left the inventory
can mark it again. General additions and gems returned from sockets enter unmarked.

Adding quantity to an existing stack preserves that stack's current marker.
Creating another stack while the same definition is already present does not
mark the extra stack. Copying, moving, swapping and compaction preserve the entry's
marker; `TrySetItem` preserves the supplied entry state rather than treating it as
an acquisition.

`InventorySlotUI` asks the presenter to call `PlayerInventory.MarkItemSeen` when
the player hovers an entry. In the grouped gallery below, one visible item can
represent several internal entries, and hovering it clears all their markers.
Opening the window alone does not clear markers. `SkillTreeUI` keeps the inventory
button indicator active while `PlayerInventory.HasNewItems` is true, including
while the inventory window is closed. Removing or consuming the last marked entry
also clears the aggregate indicator.

Content changes still publish `OnInventoryChanged`. Clearing a marker publishes
the separate `OnNewItemsChanged` event, refreshing the authored slot and button
indicators without rebuilding slots or reporting an item-content change. The save
coordinator listens to both events. The `isNew` save field preserves markers across
reloads; older records without the field restore unmarked. See the
[save contract](SavesAndProfiles.md#inventory-new-item-state-2026-11-06).

The slot prefab and MainScene inventory button have serialized references to
authored 12-pixel gold dots with dark rims. Both use the existing WorldMap circle
sprite, disable image raycasts and start hidden. No runtime UI construction was
added for these indicators.

Initial indicator verification on 2026-11-06: Unity CLI `recompile` completed with `failed: false`;
the current Console had zero errors and 21 warnings in unrelated files. Live
Editor authoring wired the prefab and button; an isolated rendered
[visual preview](../../Reports/InventoryNewItemIndicators.png) was inspected.
Hover/event and persistence paths were source-reviewed. No Play Mode interaction,
disk save round-trip, test suite or player build was run; no player profile changed.

## Compact inventory gallery (2026-11-06)

MainScene's inventory is an authored 426-pixel-wide window anchored at the top
right with offset `(-12,-64)`. It displays existing items only: there are no empty
slot visuals, visible item-name labels or text beneath the window. Names and
descriptions remain in the existing tooltips. The close control hides the window
without clearing the selected tree item or its saved new-item state.

The grid has eight fixed columns of 44-pixel square items with 6-pixel gaps. Its
viewport stays 394 pixels wide, including when the authored 8-pixel scrollbar is
hidden. The fixed header/filter area and bottom inset total 92 pixels. The window
fits its natural row count up to six visible rows: 294 pixels of content and 386
pixels of total window height. An empty category reserves one 44-pixel row for its
empty-state label. Additional rows scroll vertically; they do not expand the
window. Content height is controlled by the presenter, without a competing
`ContentSizeFitter`. Reopening refreshes the current layout and item contents.

The three filters are **All**, **Gems** and **Items**. Every gem kind belongs to
the single Gems category; there are no gem subcategories. Filter changes return
the scroll position to the top. Header and filter counts describe visible item
groups, while a number on an icon is the total quantity held in that group.

`InventoryWindowPresenter` groups internal entries by definition asset and item
type, retaining the first occurrence's order. Current `GemInstance` properties
are definition plus instance identity, so grouping does not hide individually
rolled gameplay properties. The selected source entry takes priority as the
group's representative, followed by a pending bridge's reserved source; other
groups use their first entry. Existing selection, item-use and socket-placement
services still receive the underlying slot index. A pending bridge keeps its
reserved appearance and tooltip. Internal stack limits and gem identities are
not merged by this display grouping.

Each group shows a new-item dot while any source entry is marked. Hovering clears
the whole displayed group's markers without rebuilding or reordering its views.
When filtering or item removal retargets a view beneath a stationary pointer,
`InventorySlotUI` waits for pointer motion before marking the replacement item
as seen. Existing DOTween hover scaling remains unscaled; owned hover tweens are
killed and the base scale restored on disable, including filtering and closing.

The interface reuses `InterfaceCompactButton`, `InterfacePanelFill`,
`InterfacePanelFrame`, Rubik, existing item icons and the authored new-item badge.
Static images, labels, controls and their references are authored in the scene
and slot prefab. Runtime code creates only instances of that authored item
prefab for actual displayed groups.

The English `GameUI` entries used by the gallery are:

| Key | English text |
| --- | --- |
| `inventory.filter.all` | `All` |
| `inventory.filter.gems` | `Gems` |
| `inventory.filter.items` | `Items` |
| `inventory.empty` | `No items` |
| `inventory.filter.empty` | `No items of this type` |

Russian and German translations for these keys remain translator TODOs; existing
translations are preserved. No item-name or footer strings are added by the
gallery.

Verification on 2026-11-06: Unity CLI `recompile` / `recompile_status` completed
with `failed: false` and `compilationFailed: false`. Current Console status after
authoring and capture reported zero errors and ten warnings in unrelated combat
log, tutorial, stat-window and node-visual source. The scene and prefab were wired
through live Editor APIs; the five English table entries were saved.

An isolated Editor preview used the 44 available icon-bearing definitions plus
eight temporary definition copies to exercise a 52-group list without changing
a player profile. Internal storage grew to 52, the gallery remained 426 by 386,
and its 12-group Items filter shrank the window to 186 pixels high. The
[gallery](../../Reports/InventoryGallery.png),
[scrolled list](../../Reports/InventoryGalleryScroll.png) and
[filtered items](../../Reports/InventoryGalleryItems.png) captures were inspected.
The preview exercised the presenter's filtering/layout path; it was not a native
Play Mode pointer/selection session. Temporary objects and commands were removed.
No disk save round-trip, test suite or player build was run.

## Selection and node interaction

`InventorySelectionState` accepts gems and items with `CanBeUsedOnNode`; it is not
a universal selection model for every consumable. On inventory changes it searches
for the selected entry by reference, updates its slot index, or clears selection
when that entry no longer exists. Replacement with a copy can therefore require
explicit reselection by the owning service.

`NodeInputHandler` routes a selected node item before ordinary node allocation.
Gem selection on sockets routes to [gem placement](Gems.md). New item UI should
use the existing services rather than bypassing this interaction ordering.

## Using items

Direct use creates `ItemUseContext` and calls the item's use method. On success,
`InventoryItemUseService` consumes one unit when `ConsumeOnUse` is enabled.
Node-targeted use similarly calls `TryUseOnNode` before requesting consumption.

The effect is applied before consumption, and these paths do not provide a general
rollback of the effect. In particular, `NodeItemUseService` does not propagate a
failed `TryConsumeItem` result. Custom use implementations must account for
callbacks that mutate inventory or selection; do not describe all item use as an
atomic transaction merely because gem exchange stages its changes.

Existing node-targeted definitions include unlocking a node, increasing permanent
power and independent allocation. The power item checks `CanChangePower` and the
node's permanent-power cap; independent allocation delegates eligibility to the
node. See [skill-tree state and power](SkillTree.md) before extending these items.

### Authored non-gem items (2026-11-02)

Source inspection found six non-gem definitions under `Assets/Resources/Items`,
covering four behaviors:

| Definition | Current authored behavior | Assigned icon under `Assets/Sprites/Icons/ItemIcons` |
| --- | --- | --- |
| `GrantSkillPointsConsumable.asset` | Grants one available skill point through `UnitLevel.RefundSkillPoints` | `SkillPointIcon.png` |
| `UnlockNodeItem.asset` | Unlocks a locked node; allocation remains separate | `UnlockNodeIcon.png` |
| `IndependentNodeAllocationItem.asset` | Delegates permanent allocation without a root connection to `Node.TryAllocateIndependently` | `IndependantNodeAllocationIcon.png` |
| `IncreaseNodePowerItem_0.1.asset` | Adds +10% permanent Power, subject to node eligibility and the existing cap | `NodePowerSmallIcon.png` |
| `IncreaseNodePowerItem_0.2.asset` | Adds +20% permanent Power, subject to node eligibility and the existing cap | `NodePowerMediumIcon.png` |
| `IncreaseNodePowerItem_0.5.asset` | Adds +100% permanent Power, subject to node eligibility and the existing cap | `NodePowerBigIcon.png` |

The three power assets serialize `powerAmount` as `0.1`, `0.2` and `1`,
respectively. The `_0.5` filename therefore differs from its actual +100% setting;
it does not currently grant +50%. This is an observed naming/value discrepancy,
not a confirmed balance defect. No value or filename was changed during the icon
prompt review. These findings come from assets and item implementations, not a
new Unity playtest.

All six replacement icons were assigned through the live Editor on 2026-11-02.
Saved GUIDs and Sprite file IDs were checked against the imported sprites.
The assignment script compiled and ran without diagnostics; no gameplay settings
or importer settings changed.

### Dark Soul

`DarkSoulConsumable.asset` replaces Scout's Map as the direct-use item awarded
once for clearing stage 160 in
[location 20](EconomyAndLoot.md#items-and-location-rewards). The asset retains
its GUID and save definition ID, so copies held in inventory resolve to Dark Soul
and existing reward claims still apply.

The first successful use adds one slot to the target zone, reveals part of the
tree and moves the camera to the reveal destination. Each later use adds three
slots. The profile saves the first-use state for the target zone. A missing,
disabled or ambiguous zone rejects use and leaves the item in inventory. The
first use also requires a valid destination and an available fog controller and
camera. A previously discovered destination remains valid.

Set the new [Expandable zone](SkillTree.md#expandable-limited-zones) to
**Expansion ID** `dark-soul-zone` to match the item's **Target Zone Id**. To
change the reveal destination, lock the item's Inspector and drag a node from
MainScene into **Target Node**. The Inspector stores the node's explicit save
ID. Additional stage rewards can reference the same Dark Soul asset.

## Gem exchange boundary

`PlayerInventory.TryExchangeGem` builds a candidate inventory first: consume one
source unit if required, put the returned gem into a stack or internal slot, growing
the candidate list when necessary, then compact it. Invalid consumption still
returns before committing the exchange. Capacity is no longer a rejection reason.
On success it grows storage as needed, writes inventory slots, invokes the socket
commit callback, and then raises `OnInventoryChanged`.

The callback is expected to complete normally; this helper does not implement
rollback after an exception in that callback. Socket notifications follow in the
socket service. Keep observers from seeing a half-applied exchange.

A pending bridge reserves an inventory entry by reference. Ordinary remove, move,
set and consume operations reject reserved slots. Bridge completion/cancellation
uses its dedicated path. Read [gems and sockets](Gems.md) for connection checks,
displaced contents and pending-placement semantics.

## Persistence and definition identity

Capture stores the internal slot count and nonempty entries with slot indices.
Restore clears the bridge reservation, resolves entries through item/gem catalogs,
grows for valid nonempty saved indices, skips invalid indices or unresolved/empty
entries, then compacts and publishes an inventory change. A smaller saved count
does not discard entries whose indices exceed it.

`ItemDefinition.SaveDefinitionId` uses its explicit ID, with `name:<asset name>` as
a fallback. Renaming a definition that depends on that fallback can break old
references. Preserve explicit IDs; distinguish definition identity from gem instance
identity. Catalog loading and failure behavior are described in
[saves and profiles](SavesAndProfiles.md).

## Checks when changing this system

- Add into a compatible stack, an empty internal slot and beyond the existing storage.
- Check quantities that fit only across several partial stacks become a new stack.
- Remove/move entries while another item is selected; verify selection follows or clears.
- Apply valid and invalid node-use items; check quantities and node state together.
- Exchange socket contents beyond existing storage and with a reserved bridge entry.
- Save/reload quantity, expanded storage and equipped gems; verify the whole profile agrees.

These are verification scenarios, not completed tests from this pass. The save
regression harness uses gameplay stubs and does not replace tests of the real
inventory component and UI in Unity.

## Source entry points

Repository-relative paths, outside this vault:

- `Assets/Scripts/Inventory/PlayerInventory.cs`
- `Assets/Scripts/Inventory/InventoryItem.cs`
- `Assets/Scripts/Inventory/InventorySlot.cs`
- `Assets/Scripts/Inventory/InventorySelectionState.cs`
- `Assets/Scripts/Inventory/InventoryItemUseService.cs`
- `Assets/Scripts/Inventory/NodeItemUseService.cs`
- `Assets/Scripts/Inventory/InventorySocketService.cs`
- `Assets/Scripts/UI/InventorySlotUI.cs`
- `Assets/Scripts/UI/InventoryWindowPresenter.cs`
- `Assets/Scripts/UI/SkillTreeUI.cs`
- `Assets/Scripts/Items/ItemDefinition.cs`
- `Assets/Scripts/Items/GrantSkillPointsConsumableDefinition.cs`
- `Assets/Scripts/Items/UnlockNodeItemDefinition.cs`
- `Assets/Scripts/Items/IncreaseNodePowerItemDefinition.cs`
- `Assets/Scripts/Items/IndependentNodeAllocationItemDefinition.cs`
- `Assets/Scripts/SaveSystem/SaveDataModels.cs`
