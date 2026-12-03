# Economy and loot

[Home](../Home.md) · [Project map](../ProjectMap.md)

Status: **source-reviewed, 2026-09-28**. Covers wallet, shop purchases, gold drops
and location reward delivery. The initial source pass did not include a Unity
playtest or balance validation; later scoped updates record their own checks.

## Wallet and persistence

`PlayerWallet` owns authoritative gold separately from displayed gold. Adding or
spending updates the real balance and its event immediately; display interpolation
uses unscaled time. Purchases must use real gold, not the animated display value.
Nonpositive additions are ignored; spending a nonpositive or unaffordable amount
fails. Loading clamps gold to zero or higher and sets the display immediately.
Confirmed [paid skill tree refunds](SkillTree.md#paths-queues-and-refunds) reserve
gold while they are queued. Other purchases check the balance available after
reservations. Gold is deducted as paid nodes are removed, so the profile
snapshot records the cost of completed removals.

Wallet gold and shop purchase counts participate in the profile save through the
[save coordinator](SavesAndProfiles.md). Shop counts are keyed by shop and entry ID.
`ShopDefinition` falls back to its asset name for a placeholder shop ID and repairs
missing/duplicate entry IDs when validating its entries. Preserve authored IDs;
regenerating them can reset the apparent stock history.

**Implementation issue:** wallet `Tick` currently grants 1,000 gold on `KeyCode.Y`
without an editor-only guard. This is a debug input in the inspected source, not
an approved economy rule. This documentation pass does not change it.

## Elemental Charge Gem in Shop4 (2026-10-18)

Appended one entry to `Assets/EnemyConfig/Locations/Shops/Shop4Definition.asset`
(shop ID `4`) for
`Assets/Resources/Items/Gems/ModifierGems/PeriodicElementalChargesGem.asset`:
amount 1, price 250 gold, stock limit 3 purchases per profile, following the
existing Shop4 gem settings. Existing entry IDs and contents are preserved.
The existing shop-4 location already references this shop definition; its unlock
rules are unchanged. See [gem configuration](Gems.md#periodic-elemental-charge-gem-2026-10-18)
and [generator behavior](ReactiveCombatEffects.md#periodic-elemental-charge-generation-2026-10-18).
The live Editor authoring command verified the saved entry and gem catalog
resolution. No purchase, save/reload, balance or visual playtest was performed.

## Shop purchase and sale contracts

`ShopService.TryBuy` validates the entry, remaining stock, funds, item construction
and inventory availability before spending. Inventory has unlimited capacity as of
2026-11-06, so the preflight no longer rejects an otherwise valid item when existing
internal storage is occupied. It then adds the item. If insertion fails,
it refunds the price and returns failure; on success it records one purchase and
notifies listeners. This explicit failure rollback is not an exception-safe atomic
transaction: wallet/inventory listeners can observe intermediate changes.

| Entry field | Meaning |
| --- | --- |
| Amount | Units delivered per purchase, at least one |
| Price | Gold per purchase, zero or higher; free purchases skip spending |
| Stock limit | Number of purchases, not total item units; `-1` means unlimited, zero means sold out, positive values limit purchases |
| Remaining stock | `-1` means unlimited |

Stock authoring and UI update, 2026-10-13: `ShopEntry` accepts a minimum stock
limit of `-1`. `ShopSlotUI` displays unlimited stock as `∞` instead of hiding
the quantity label. Successful purchases still record purchase history, but this
history does not reduce unlimited stock. Existing entries authored with zero now
mean sold out; use `-1` for unlimited entries. No save-format migration is needed.

`TrySellInventorySlot` removes the whole inventory entry and credits the positive
gold amount supplied by its caller. It does not derive a unit price from the item
or multiply a price by stack size. See [inventory](InventoryAndItems.md) for stack
and slot behavior before adding a sale interface.

## Shop presentation (2026-10-28)

MainScene's shop uses the existing `ShopWindow` and content transform inside a
vertical ScrollRect. The window stretches horizontally with 20-unit side margins,
a 112-unit top inset and a height of 600. Its masked viewport has 8-unit insets.
Content uses a flexible GridLayoutGroup with 128 × 132 cells, 12-unit gaps and
4-unit padding, plus a ContentSizeFitter for its preferred height. This fits three
columns in the 480-unit battle viewport and fewer on narrower viewports. Scrolling
is vertical and clamped, with an automatically hidden scrollbar.
`ShopWindowPresenter` stops existing scroll movement and resets to the top after
rebuilding the entries on shop entry.

`Assets/Prefabs/UI/ShopSlot.prefab` retains its GUID and purchase/tooltip references.
Each 128 × 132 card separates its 84 × 84 item icon, top-right stock badge and
bottom price strip. Icons use Simple rendering with preserved aspect. The stock
badge is 30 × 22 with 17-point text; the 26-unit price strip sits 8 units above the
bottom and uses 22-point text with an 18-unit coin icon from
`Assets/Sprites/UI/InterfaceCoinIcon.png`. The whole card uses the existing hover
scale component with a 1.025 multiplier.

`ShopSlotUI` colors affordable prices warm gold and unaffordable prices coral
`#DC6E4F`, using the wallet's authoritative `Gold` value. Sold-out cards retain the
existing dimming, and unlimited stock still shows `∞`. Item definitions, prices,
stock history, transaction validation and save contracts are unchanged.
The [HUD page](HudAndTooltips.md#gold-counter-animation-2026-10-28) records the
counter animation fix, and [tooltip ordering](HudAndTooltips.md#tooltip-overlay-order-2026-10-28)
records the overlay used above the shop controls.

Verification: Unity compilation completed with zero errors and warnings. Play
Mode opened the already-selected `shop-1` without changing location selection or
making a purchase; frame counters advanced. All 12 cards fitted in three columns
inside the 424 × 584 viewport with 424 × 572 content. A temporary narrow-window
preview produced a 304 × 584 viewport and 304 × 860 content, with a 276-unit
vertical scroll range; the authored 440-unit window width was restored. The
actual shop and tooltip were captured in [ShopInterface.png](../../Reports/ShopInterface.png)
and [ShopTooltipLayer.png](../../Reports/ShopTooltipLayer.png). Wallet gold remained
9843 throughout. The scoped runtime Console had zero errors and warnings, and
Play Mode was stopped with MainScene saved clean. No test suite or player build
was run.

## Failed purchase attention (2026-11-10)

`ShopWindowPresenter` now retains the transaction result. Failure pulses the
existing price strip and coin for insufficient gold, the stock badge for sold-out
stock, or the item icon for other invalid transaction conditions. No explanatory
messages or new labels are added. Serialized child RectTransform targets on
ShopSlot keep this feedback separate from the card's existing hover-scale owner.

The two-stage unscaled DOTween pulse lasts 0.28 seconds and peaks at a 1.1 scale
multiplier. Repeated clicks retarget from the displayed scale. Changing reason,
successful purchase, reinitialization, hiding or destruction cancels owned motion
and restores the prior target. Price, stock, currency and inventory rules are
unchanged. The [scoped verification record](../../Reports/UIPolish20261110/Verification.md)
includes insufficient-gold and sold-out paths using an isolated temporary wallet.

## Shop list (2026-12-02)

The shop now displays one scrollable list in the battle-side viewport. The map
and menu controls stay above the list, with the player and health bar beneath it.
Each row shows the existing item icon, localized name, full description and
remaining stock. The row grows with wrapped text. Hovering the icon shows the
item tooltip, and linked terms in the description use the battle tooltip canvas.

The right column reuses the interface action button for the price and coin.
Only that button initiates a purchase. It is disabled for sold-out lots and when
the wallet cannot afford the price. The row shows the missing gold, and the footer
shows the last successful purchase. Unlimited stock is shown as `∞`. After each
stock update, sold-out rows appear at the end. Each group keeps its order from
the shop definition. Stock limits still count purchases, and bundled items show
the number of items delivered per purchase.

Verified in MainScene Play Mode with Shop 1 and temporary profile state.
The [top of the list](../../Reports/ShopConcepts/in-game-list.png) shows the
price-only buttons and wrapped item descriptions. Bridge Gem used eight lines
with room for the full text. Clicking the Physical Damage Gem name left gold
and stock unchanged. Clicking its price spent 100 gold and added one gem to
inventory. The exhausted lot moved to row 12 without reordering other items and
the unlimited Node Key still showed `∞` in the
[bottom of the list](../../Reports/ShopConcepts/in-game-list-sold-out.png).
Profile writes were disabled for the preview. No new Console errors were
reported in the final Play Mode pass.

### Shop title and item details

The localized title sits on a centered plaque directly above the shop window
and reuses its surface and frame sprites. The row header places the item icon
at the upper left, with the name and stock to its right and the purchase button
at the far right. Item names auto-size up to 20 points to fit on one line. The
linked description spans the row below that header and still wraps.

Verified the [updated shop in Game View](../../Reports/ShopConcepts/in-game-shop-header.png).
The description had 395 layout units of width compared with 207 for the name
and stock column. Bridge Gem wrapped to four lines and fit in its row. The
Play Mode check produced no new Console errors.

After enabling auto-sizing, all 12 Shop 1 item names rendered on one line in
Play Mode. Physical Damage Gem, Lightning Damage Gem and Barrier Capacity Gem
used smaller text to fit the available width.

## Enemy gold

The player's [enemy gold gain modifier](StatsAndModifiers.md#player-experience-and-enemy-gold-gain)
scales the rolled amount before the final whole-coin rounding. Drop chance is
rolled independently. The resolved amount is used for both the pickup label and
the wallet credit, even if the player changes nodes during the flight. Location
rewards and shop transactions use their own amounts.

`EnemySpawner` resolves gold on enemy death and emits `OnEnemyGoldResolved` for a
nonempty result. `GoldDropContext` carries source stage, rarity and enemy power,
with nonnegative chance and amount multipliers. `GoldDropConfig` calculates a roll
and amount; the resolver supplies fallback tuning when no config is assigned.

The fallback chance is clamped to 0..1:

`(0.7 + 0.2 * clamp01(power / 140)) * rarityChance * contextChanceMultiplier`

The fallback amount is rounded and at least one on a successful roll:

`(2 + power * 0.35) * (1 + max(0, stage - 1) * 0.035) * rarityAmount * contextAmountMultiplier * random(0.85, 1.15)`

Fallback rarity factors, in Normal/Magic/Rare/Elite/Boss order, are
`1 / 1.1 / 1.25 / 1.45 / 1` for chance and `1 / 1.35 / 1.75 / 2.4 / 5` for amount.
These are code fallbacks, not a claim about the currently assigned asset balance.

The shared `Assets/EnemyConfig/GoldDropConfig.asset` was tuned on 2026-10-08
to target approximately 30 gold from one clear of battle locations Level1–Level3:
`baseGold = 0`, `goldPerPower = 0.024`. The base drop chance remains 0.2;
existing power and rarity chance bonuses, amount multipliers and random range
are unchanged. Successful drops still award at least one gold. A numerical
expectation calculation using the inspected wave generation, rarity rules, boss
overrides and integer payout gives approximately 31 gold (3.5 / 10.2 / 17.5
per location), before spending. This is an estimate, not a Unity playtest.
The shared asset also lowers enemy gold amounts in later locations; code fallback
values remain unchanged.

`EnemyItemDropSpawner` listens to the gold event and animates automatic pickup.
Both spawners in `MainScene` use `Assets/Sprites/UI/InterfaceCoinIcon.png` for
gold and fly it to the coin on `GoldCounter`. The spawner credits the wallet in
the flight completion callback, or immediately when no flyout root can be
resolved. Gold resolution and wallet credit are different
moments; saving or leaving during a flight needs explicit verification.

## Items and location rewards

### Gold completion rewards (2026-10-08)

`LocationLevelRewardEntry` supports `rewardKind = Item` (0, the default for
existing assets) and `Gold` (1). For Gold, `amount` is the wallet sum and no
`itemDefinition` is required. Add an entry to the location's `levelRewards`, select
Gold, set the absolute `levelNumber` (usually the final boss stage), and set Amount.
No location reward amounts were assigned as part of the initial feature.

On 2026-10-09, Gold was added on the existing final reward stage only to battle
locations that had exactly one reward entry. Amounts by location number are:
1: 10, 3: 75, 5: 100, 6: 130, 7: 150, 9: 175, 11: 200, 13: 225,
14: 250, 15: 275, 17: 300, 18: 325, 19: 350. The later eligible locations
use a flat increment of 25 gold. Locations 2, 4, 8, 10, 12, 16 and 20 already
had multiple entries and were preserved, including Level2's existing 1-gold entry.
Serialized reward counts, final-stage placement and amounts were checked; the
intended location checker remains absent. No Unity playtest or build was run.

Both the location information window and the completion window show Gold using
the drop spawner's coin sprite (including its generated fallback). The quantity
label shows the full gold amount, even when it is one. If no drop spawner exists,
the icon view uses a gold-colored image fallback. The tooltip title uses GameUI
key `ui.locationReward.gold.title`, with English text/fallback `Gold`; Russian and
German translations remain TODOs. No tooltip description asset or term is needed.

Collecting Gold records its claim and credits `PlayerWallet` immediately, then
optionally plays a cosmetic flight to the wallet. The flight cannot credit it
again. Gold does not occupy inventory slots. A repeated claim is rejected by the
existing saved claim-ID set; claims from another selected location are rejected.
The ID is `<locationId>:gold_reward:<absoluteStage>:<amount>`; changing its amount
changes its identity. Existing item IDs and the save schema remain unchanged.
Wallet and claim state participate in the existing whole-profile snapshot.

Reward-flight counts are established before starting animations so synchronous
fallback delivery cannot finish collection prematurely for a mixed reward list.
The pre-existing item insertion failure gap below remains open (BL-001).

Verification: Unity CLI `eval` requested `CompilationPipeline.RequestScriptCompilation`;
`recompile_status` completed with `failed: false`, and current Console counts were
zero errors and one warning (warning content was not inspected). Scoped
`git diff --check` passed. No test suite, player build or visual playtest was run.

The generic `ItemDropResolver` rolls **each table entry independently**, so a table
can produce several items. Entry chance combines base chance, a power bonus and a
rarity multiplier, clamped to 0..1. A missing definition or nonpositive base chance
disables an entry even when it has a power bonus.

However, the inspected `Assets/Scripts` contains no caller of `ItemDropResolver`.
Do not infer that ordinary enemy deaths roll item tables: the inspected spawner
subscribes to gold, while completion rewards use explicit location entries.
`ItemDropPickup` only configures an icon and camera; its name does not establish
an inventory transfer path.

[Location completion](LocationsAndEnemies.md) builds a list of unclaimed rewards
for the completed stage. Collection either adds them directly or sends them through
`FlyItemFromRectToInventory`. Animated item transfer also adds to inventory on
flight completion, then calls the completion-window callback to record the claim.
The exit action waits until window rewards have finished claiming.

Prismatic Throne grants one [Dark Soul](InventoryAndItems.md#dark-soul)
as a claimable stage reward at absolute stage 160. Dark Soul keeps the former
Scout's Map reward identity and can also be assigned to additional stages.
On 2026-12-01 Unity resolved the replacement at stage 160. The recovered scoped
location checker reported the same three elemental affix routing errors.

**Implementation issue:** both direct and animated reward paths ignore the return
value of `TryAddItem`, then mark the reward claimed. Failed insertion can therefore
consume the claim without delivering the item. This is a failure-handling gap,
not a design rule. No gameplay fix was made during this documentation pass.

## Verification when changing this area

- Buy with exact funds, no funds, zero price and fully occupied internal inventory storage.
- Buy multi-unit stacks with limited stock; reload and confirm purchase counts.
- Check sale of an entire stack against the caller's intended price.
- Compare resolved gold, delayed credit and displayed balance, including paused time.
- Collect a reward with failed insertion; save/leave during item and gold flights.
- Confirm repeated completion does not duplicate a delivered reward.

These are recommended checks, not checks run in Unity during this pass.

## Source entry points

- `Assets/Scripts/Currency/PlayerWallet.cs`
- `Assets/Scripts/ShopSystem/ShopDefinition.cs`
- `Assets/Scripts/ShopSystem/ShopService.cs`
- `Assets/Scripts/DropSystem/GoldDropContext.cs`
- `Assets/Scripts/DropSystem/GoldDropConfig.cs`
- `Assets/Scripts/DropSystem/GoldDropResolver.cs`
- `Assets/Scripts/DropSystem/ItemDropEntry.cs`
- `Assets/Scripts/DropSystem/ItemDropResolver.cs`
- `Assets/Scripts/DropSystem/EnemyItemDropSpawner.cs`
- `Assets/Scripts/DropSystem/ItemDropPickup.cs`
- `Assets/Scripts/UI/LocationCompleteWindowController.cs`

Related: [locations](LocationsAndEnemies.md), [inventory](InventoryAndItems.md),
[saves and profiles](SavesAndProfiles.md).

## Tiered flat-stat gem shops (2026-10-08)

The 29 [ordinary flat-stat gems](Gems.md#ordinary-flat-stat-gem-content-2026-10-08)
are distributed exactly once across four ShopDefinition assets under
`Assets/EnemyConfig/Locations/Shops`. Each entry delivers one gem and permits three
purchases per profile (`amount = 1`, `stockLimit = 3`). Gem values are unchanged.

| Shop | Gem stats | Entries | Price per gem | Unlock prerequisite |
| --- | --- | --- | --- | --- |
| Shop1 | PhysicalDamage, FireDamage, ColdDamage, LightningDamage, BarrierCapacity, Armor, Evasion | 7 | 100 | Level3 (preserved) |
| Shop2 | MaximumHealth, HealthRegenerationPerSecond, FireResistance, ColdResistance, LightningResistance, ElementalResistance, BlockChance, BlockPower, ParryChance, ParryPower | 10 | 150 | Level6 |
| Shop3 | MysticNegation, MysticCleansePerSecond, LightDamage, DarknessDamage | 4 | 200 | Level9 |
| Shop4 | AilmentGuard, IgniteMitigation, ChillDurationReduction, OverchargeAvoidanceChance, BleedMitigation, SunderMitigation, DistractMitigation, ExposeMitigation | 8 | 250 | Level11 (preserved) |

Shop1 and Shop4 retain their asset GUIDs and shop IDs 1 and 4. New Shop2 and Shop3
definitions and location definitions have IDs 2 / 3 and shop-2 / shop-3, and are
registered in LocationCatalog. New locations reuse Shop1's map icon and shop
configuration. Pre-existing entry IDs were retained where the gem was already
listed; newly listed gems received unique IDs. Purchase history is keyed by both
shop ID and entry ID, so moving a gem to another shop gives it fresh stock there
on an existing profile; no saved purchase records were migrated.

Verification: Unity Editor asset operations checked all 29 gems for unique coverage,
entry counts, prices, amounts and stock limits. Serialized assets and catalog
references were checked after saving. The intended location checker
`Tools/Locations/check_locations.py` is still absent; that check was not run.
No runtime code changed; no compilation, test suite, build or Unity playtest was run.

