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

`PlayerInventory` has a serialized slot count, with a code default of 24. Scene
configuration and restored save data can differ. It captures default inventory
state during `Awake` for fresh-profile/reset restoration.

- Stack compatibility requires the same item type and the same definition asset,
  a stackable definition, nonempty entries and spare capacity in the destination.
- `TryAddItem` first looks for one compatible stack that can hold the **entire**
  incoming quantity. Otherwise it uses one empty slot. It does not distribute a
  quantity over multiple partially filled stacks.
- `TryMoveItem` moves or swaps entries; it is not a stack-merge operation.
- Removal, movement, replacement and loading compact nonempty entries toward the
  start. A slot index is a current position, not a stable item identity.
- Shrinking the configured slot count removes excess slots in `EnsureSlotCount`.
  Capacity changes therefore need explicit handling of existing contents.

Example: two stacks with two free spaces each do not accept an incoming stack of
four through `TryAddItem` when there is no empty slot. This is current behavior,
not a proposed redesign.

### New-item indicators (2026-11-06)

Each runtime entry carries `InventoryItem.IsNew`. A successful acquisition through
`TryAddItem` marks a new entry only when its definition asset is absent from the
current inventory. This compares current contents, not a lifetime collection
history: acquiring the definition again after all its entries have left the
inventory can mark it again. Gems returned from sockets use the same definition
check before the exchange commits. Failed additions do not create a marker.

Adding quantity to an existing stack preserves that stack's current marker.
Creating another stack while the same definition is already present does not
mark the extra stack. Copying, moving, swapping and compaction preserve the entry's
marker; `TrySetItem` preserves the supplied entry state rather than treating it as
an acquisition.

`InventorySlotUI.OnPointerEnter` asks the presenter to call
`PlayerInventory.MarkItemSeen`; hovering clears only that entry's marker.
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

Verification on 2026-11-06: Unity CLI `recompile` completed with `failed: false`;
the current Console had zero errors and 21 warnings in unrelated files. Live
Editor authoring wired the prefab and button; an isolated rendered
[visual preview](../../Reports/InventoryNewItemIndicators.png) was inspected.
Hover/event and persistence paths were source-reviewed. No Play Mode interaction,
disk save round-trip, test suite or player build was run; no player profile changed.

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

## Gem exchange boundary

`PlayerInventory.TryExchangeGem` builds a candidate inventory first: consume one
source unit if required, fit the returned gem into a stack or free slot, then
compact the candidate list. If it cannot fit, it returns before committing this
exchange. On success it writes inventory slots, invokes the socket commit callback,
and then raises `OnInventoryChanged`.

The callback is expected to complete normally; this helper does not implement
rollback after an exception in that callback. Socket notifications follow in the
socket service. Keep observers from seeing a half-applied exchange.

A pending bridge reserves an inventory entry by reference. Ordinary remove, move,
set and consume operations reject reserved slots. Bridge completion/cancellation
uses its dedicated path. Read [gems and sockets](Gems.md) for connection checks,
displaced contents and pending-placement semantics.

## Persistence and definition identity

Capture stores slot count and nonempty entries with slot indices. Restore clears
the bridge reservation, resolves entries through item/gem catalogs, skips invalid
slots or unresolved/empty entries, then compacts and publishes an inventory change.

`ItemDefinition.SaveDefinitionId` uses its explicit ID, with `name:<asset name>` as
a fallback. Renaming a definition that depends on that fallback can break old
references. Preserve explicit IDs; distinguish definition identity from gem instance
identity. Catalog loading and failure behavior are described in
[saves and profiles](SavesAndProfiles.md).

## Checks when changing this system

- Add into a compatible stack, an empty slot and a full inventory.
- Test quantities that fit only across several partial stacks.
- Remove/move entries while another item is selected; verify selection follows or clears.
- Apply valid and invalid node-use items; check quantities and node state together.
- Exchange socket contents with full inventory and a reserved bridge entry.
- Save/reload quantity, capacity and equipped gems; verify the whole profile agrees.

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
