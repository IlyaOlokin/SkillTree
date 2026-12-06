# HUD, tooltips and visual references

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Screen flow](MenusAndScreenFlow.md)

Status: **source-reviewed, 2026-09-28**. Core health display and tooltip ownership
paths inspected. This is a component map, not a scene-wide hierarchy, appearance
or performance audit. Existing specialized visual records retain their own limits.

## UI/UX sanity and style review (2026-11-10)

The [UI/UX audit](../../Reports/UIAudit20261110/Audit.md) records a bounded review
of current interface source, authored scenes/prefabs and selected static previews.
It identifies the grayscale MainMenu and ornate health/cooldown bars as different
art families from the copper Interface skin, remaining ordinary-label font drift,
ambiguous profile deletion, enemy-intelligence icon/meaning gaps and purchase and
completion feedback improvements. These are findings and proposals, not applied
UI changes. Existing inventory filters and statistics disclosure are preserved.

Temporary Editor presentation changes were discarded and the original clean
MainScene restored. No Play Mode session, gameplay/profile changes, tests or
build were performed. Camera previews establish authored appearance only; full
runtime layout, animation, modal overlap, locales and resolutions remain outside
this check. BL-032 remains open.

## Selected audit fixes and UI kit (2026-11-10)

Ordinary Liberation Sans labels and counters in the project-owned UI, node,
notification and enemy prefabs, MainScene and MainMenu now use Rubik with its
matching material. Existing sizes, content and artwork are preserved except
for the completion action labels, standardized to 24-point bold. The combat-log
direction arrow still uses its existing fallback glyph atlas.

The authored [Interface UI kit](../Reference/InterfaceUIKit.md) groups the existing
Interface panel/button primitives with six reusable text presets and a visual
catalogue. It defines text roles, colors, spacing, frame construction and button
states for future authoring. It is not placed over gameplay. MainMenu artwork,
resource-bar artwork, profile deletion, Enemy Intel and the statistics layout
are outside the selected implementation.

TooltipWindow has a serialized pin-hint reference. `GameUI/ui.tooltip.pinHint`
contains **Hold Alt to pin**; the consumer refreshes on enable and locale change
and uses that English fallback when a translation is missing. Russian/German
translations remain TODOs; no translations were invented. Tooltip attention and
visibility keep their unscaled DOTween behavior and are cancelled on disable.

Escape uses the [window routing contract](MenusAndScreenFlow.md#escape-window-routing-2026-11-10).
See the [implementation and verification record](../../Reports/UIPolish20261110/Verification.md)
for scoped checks and remaining limits.

## Limited Zone counter and tooltip (2026-11-18)

All eleven MainScene Limited Zones use the authored
`Assets/Prefabs/UI/LimitedZoneCounter.prefab` inside a continuous stone counter
extension. The existing world-space local Canvas and its scale compensation
are retained. A single Rubik TMP row displays the count and muted ivory U+24D8
information glyph, with an optional smaller next-level row below it. The glyph
comes from the SkillTreeRubik derivative connected to the existing Rubik TMP
asset; its visible vertical center matches the numeric glyphs.

A transparent uGUI Image gives the whole pocket one TooltipPointerHandler;
the child labels have raycasts disabled. The handler points to its own
LimitedZone provider and the SkillTree Canvas. Existing tooltip rules, skin,
delay and pinning remain in use. The pocket has no hover artwork or animation.
LimitedZoneVisual refreshes the labels and its currently owned tooltip on zone
count/level events and locale changes, with subscription cleanup on disable.

Pocket positions favor the right side and vertical center, with offsets around
nearby nodes and connections. The prefab and scene authoring were saved before
Play Mode. Current checks cover compilation status, authored placement geometry,
scoped Edit Mode captures, all eleven live labels/glyphs and three successful
targeted GraphicRaycaster pocket samples. A full EventSystem raycast request
timed out; actual tooltip popup/pinning, pointer entry/exit and live transitions
remain unverified. The post-Play dirty scene was not saved again. See the
[implementation record and evidence](../Reference/LimitedZoneCounterVisualPlan.md#implementation-record-2026-11-18).
No new TooltipDescriptionData asset or TooltipTerms entry was needed.

## Bonus Zone source tooltip (2026-11-07)

MainScene now uses the saved `Assets/Prefabs/BonusZoneSource.prefab` for the compact
copper source inside its rounded Bonus Zone. Its static sprite renderers, circular
hover collider, Rubik world-space Canvas and numeric TMP label are authored in
the prefab. The old paragraph is inactive; only the summed bonus number remains
visible under Source. Move that authored Transform to reposition the source.
Its energy inherits the zone Tint and blends through source-relative energy in
the existing fill, so position and color do not depend on this zone being teal.

The existing TooltipHoverHandler points to the zone-root `BonusZoneVisual`, now
an `ITooltipDescriptionProvider`, and the existing TooltipUI. Hover presents the
current total modifier, per-active-node rule and active-node count with the
existing tooltip skin. Count and locale changes refresh the label and currently
owned tooltip. The source's own 0.16-second unscaled DOTween hover glow cancels
from its current value on retargeting and is cleaned up on disable/destruction.

New **GameUI** keys are `ui.bonusZone.tooltip.title`, `.current`,
`.perActiveNode` and `.activeNodes`; full English strings and Russian/German
translator TODOs are recorded in the
[source implementation](../Reference/BonusZoneVisualPlan.md#movable-source-and-hover-description-2026-11-07).
This dynamic provider needs no TooltipDescriptionData asset or glossary entry.

Unity compilation and all three shader-message checks passed. Advancing Play Mode
frames, simulated pointer entry/exit, actual zero-bonus tooltip text and a red
near-edge placement were checked and captured. No allocation changes were made;
nonzero live bonus transitions remain unverified. The prefab and cleanly authored
scene were saved. No tests, player build or profiling was performed.

## Combat log (2026-11-05)

MainScene's BattleRoot owns the authored CombatLog window prefab. During battle,
open it from the [in-game menu](MenusAndScreenFlow.md#in-game-menu-2026-10-28).
The menu releases its pause lock after fading out and then opens the log.
The window is centered in the battle viewport. Its anchors leave 20% of the
viewport height above and below, with 12-unit margins on both sides.
The 32-pixel X matches the location info close control. Escape closes the log
and restores focus to MenuButton. Map and shop transitions hide the window and
retain scene-owned history. The log uses the current combat playback state.
Modal pause owners and active mini-games block inspection.

Ten immutable attack records are displayed through ten authored reusable rows.
Outgoing attacks have green accents, incoming attacks red. Important amounts and
CRIT labels are bold. Enemy participants are named Enemy 1, Enemy 2 and Enemy 3 from their encounter
pool slot, independent of scene names and internal actor identities. Numbers stay
fixed when another enemy dies and restart from the same slots in each new wave.
The receipt copies the label so later pooling does not rename historical entries.
Newest attacks are first, and the displayed list always
follows the same live ten-entry history, including during scrolling or expansion.
There is no frozen inspection snapshot or To latest control. Refreshes anchor the
viewport to surviving entry IDs; an expanded entry closes when it is evicted.
An authored triangle Image points right when collapsed and down when expanded.
Expansion reveals spaced bold sections for changed damage stages and the final
receipt. A short unscaled DOTween scroll reveals the details, with manual wheel
or drag input cancelling it from its current position. A permanent 12-pixel
vertical scrollbar uses a 16-pixel viewport inset; its final interaction check
verified normalized scrolling and the authored pointer-down cancellation callback
in isolated Play Mode.

The headline sums all six damage types, so Light and Darkness appear alongside
the other types. Actual Health subtraction and signed mystic absorption remain
unchanged and are distinguished in the expanded receipt. Rows use a darker black
background at alpha 0.23. Stage summaries state prevented or increased damage and
the remainder, followed by its per-type breakdown for each changed defence.
Conversion and mystic negation retain per-type before/after values.
Expanded attacks also list accepted, status-visible effects and debuffs under
**Effects applied**, grouped by recipient. Names are bold; repeated applications
of the same effect type to the same recipient use a multiplication count. This
count describes applications during that attack, not the recipient's active stacks.
The section is omitted when nothing was applied. Hidden service effects and
failed or absorbed attempts are omitted. Overkill and living HP removed remain
internal receipt values and are no longer displayed.
The authored font assets also cache the log's middle dot and multiplication sign
in Rubik and the participant-direction arrow in the existing Liberation Sans
fallback atlas. Other labels continue to use Rubik.
The authored prefab uses the existing Interface skin, Rubik and damage-type
sprites. The attack list omits timestamps, waves and periodic effect ticks.

See the [implementation/verification record](../Reference/CombatLogPlan.md#implementation-record),
[updated compact capture](../../Reports/CombatLog.png) and
[updated expanded capture](../../Reports/CombatLogDetails.png).

### Current-level damage summary (2026-11-09)

Refinement, 2026-11-10: two authored one-unit white Images at alpha 0.18 match the
statistics-window dividers. The first follows the incoming section's top edge;
the second follows the summary's bottom edge, separating attacks even when Others
expands. Both occupy the existing 12-unit gaps and ignore raycasts. Others now
reserves 12 units beside its name for a centered, top-right-anchored disclosure
arrow. The view changes rotation only: right when closed and down when expanded,
matching attack rows; the old width-dependent position update was removed.
Compilation passed with zero errors/compiler warnings. The production Others
toggle callback and both divider/arrow states were inspected in isolated Edit
Mode [closed](../../Reports/CombatLogDividers20261110/Collapsed.png) and
[expanded](../../Reports/CombatLogDividers20261110/Expanded.png) captures.
MainScene's file hash and existing dirty state were preserved; no Play Mode,
test suite or player build was run for this refinement.

The saved CombatLog prefab places two segmented lanes above the existing attack
ScrollView. Player damage by type and average DPS appear first; damage taken and
the quantity and percentage prevented appear second. Segment quantities
are shown inside the bars, with a below-name fallback when too narrow. Category
names stay in one horizontal row beneath each bar, with percentages aligned
across it; there is no alternating lower label row. Cramped widths can use the localized `Resist.`
label, and the four headline metric values are bold. Defense segments share a
neutral palette; Others expands the actual contributions of Hallowed Health,
mystic negation, damage mitigation and other modifiers. The scope/time subtitle
from the design previews is omitted. The row prefab and attack-list interactions
remain unchanged.

`CombatLogService.Summary` accumulates the current level attempt independently
of the ten displayed attacks. Applied attack totals include all six types and
overkill, matching row headlines rather than HP lost. Light and Darkness count
as ordinary damage in these totals. Bleed, Ignite and paid damage debt also
contribute without creating list entries. Damage-over-time source ownership
follows the stored pools; uncredited external DoT cannot add outgoing player
damage. Healing Bleed is excluded.

The prevention balance uses taken plus actually prevented damage as one common
denominator. Unpaid debt, conversion and hypothetical evaded damage are not
prevention. DPS uses active-enemy combat simulation time, excluding pause and
respawn gaps. Starting wave 1 of a new level attempt clears both the summary and
the ten-entry attack history. This includes each full farming cycle after the
final wave, as well as initial entry, restart and automatic progression.
Intermediate waves, stage selection and merely leaving battle preserve the prior
log until the next attempt actually starts. A reset requested during an attack
waits for its final receipt, keeping the old finishing hit out of the new log.

The saved window has height 820 and retains its Y=180 anchor. Its serialized
native Images and Rubik labels are controlled by CombatLogSummaryView and
CombatLogSummaryBar; unscaled DOTween retargets from displayed values and is
killed on replacement, disable and destruction. No static UI is built at runtime.
Prefab propagation updated MainScene without saving its unrelated dirty edits.
Unity compilation passed, and the saved prefab's collapsed and Others-expanded
states were rendered and inspected in isolated Edit Mode. The production Others
Button callback showed its contributing values. Final saved-prefab renders
verified aligned single-row category labels, aligned percentages and four bold
headline values. The collapsed summary measured 302 high with a 440-high list
viewport; expanded height was 356 with a 386-high viewport, two active Others
entries and ten authored rows. MainScene's file
hash and dirty state, and the row prefab's hash, were preserved. No live combat
Play Mode session, player build or automated test suite was run. See the
[summary implementation and verification limits](../Reference/CombatLogPlan.md#level-summary-2026-11-09)
for exact accumulation, attribution and English localization contracts.

## Icon migration inventory (2026-11-04)

The [deprecated icon audit](../Reference/DeprecatedIconAudit.md) records the remaining
tree, effect and Enemy Intel artwork/mapping work, with exact node identities and
serialized-reference exports. Enemy Intel and effect `defaultIcon` now use
`Assets/Sprites/Icons/GearIcon.png`; the generic EffectIcon and MenuNode prefab
placeholders use the same sprite. Missing Enemy Intel category mappings therefore
show GearIcon until their existing category artwork is assigned.

After the owner imported approved artwork, a live Editor assignment pass updated
47 tree nodes and the CriticalRegeneration, Freeze and BleedPhysicalDamageBuff status
mappings. The owner's seven HealingReceived assignments were preserved. Enemy Intel
was unchanged because the new mechanic and hybrid icons do not match its generic
feature categories. The audit's current-status section records the three remaining
deprecated references and links the exact assignment plan and result. Saved-reference
comparisons and a scoped Scene View capture verified this pass; no project C# changes,
tests, build, recompilation or combat status playback were performed.

## Integrated interface skin (2026-10-28)

MainScene now uses the interface surfaces on its existing Canvas objects. The
tree, battle viewport, units, painted node/effect art and input roles are retained.
The original inventory and shop slot prefabs and `Assets/Prefabs/UI/TooltipWindow.prefab`
are styled in place, preserving their asset identities and existing references.

The surface assets live in the established folders:

- `Assets/Sprites/UI/Interface*.png`: repeatable fill tiles, sliced frames and
  the round skill-point badge.
- `Assets/Sprites/UI/Interface*Icon.png`: Stats, Map, Menu and the fantasy
  backpack used by the inventory button.
- `Assets/Prefabs/UI/Interface*.prefab`: reusable interface elements.

Panel and button surfaces separate a 64 × 64 `Image.Type.Tiled` fill from an
`Image.Type.Sliced` frame. Frames have 8-pixel borders at 100 PPU and
`pixelsPerUnitMultiplier = 1`; the repeatable fill keeps the same texture density
when the window changes size. A wide painted button image is not compressed into
square controls. Normal, hover, pressed and disabled frames are the actual
imported sprites assigned to the controls.

Similar utility and stage-arrow buttons use 40 × 40 rectangles; result actions
use 224 × 80 and compact text actions use 160 × 40. Statistics disclosure rows
retain their layout-controlled dimensions. Existing callbacks are kept. The small
Map control uses a folded-map icon and has no newly added tooltip. The inventory
button uses `InterfaceBackpackIcon.png`, with a rounded sack, flap, pocket and
bedroll rather than a rigid case.

The top utility and stage controls share a 12-unit top inset, with their centers
32 units below the top edge. The search field is also 40 units high and uses the
same top edge; the inventory button is separated from it by 12 units. These offsets
use the existing Canvas scaling.

The skill-tree search field uses the existing HUD frame and Rubik text. Ctrl+F
focuses the field and selects the query. A new query highlights matching nodes
and pans the tree camera to the first match in tree traversal order. The up and
down buttons wrap through the matches and show the current position as `15/42`.
Enter centers the camera on the current match at the existing zoom. Manual
panning or zooming interrupts the camera move. A completed search with no
matches shows `0/0`. The cross clears the query and its highlights immediately.
Only nodes visible through the fog of war count as results and receive search
highlights. As visibility changes, the active query updates its count and
navigation targets, keeping the current node selected while it remains visible.

### Top HUD layout (2026-11-10)

The 2026-11-10 Editor check covered the previous layout's saved hierarchy,
anchors, offsets and external menu-button reference. See the
[current layout](#top-hud-layout-2026-11-13) below.

### Top HUD layout (2026-11-13)

Battle Map, speed and pause form the left-hand column at top-left offsets
`(32,-32)`, `(32,-84)` and `(32,-136)`. The speed label and pause icon sit over
transparent 40 × 40 hit areas. The pause button swaps between generated cream
pause and resume sprites. The shop Map button shares the Battle Map button's
top-left offset `(32,-32)` and 40 × 40 hit area. MenuButton sits at top-right
`(-32,-32)`. The 104 × 24 gold counter uses
top-right anchors, a `(0.5,1)` pivot and position `(-65.6,-64)`. The right-aligned
amount sits beside a frameless 18 × 18 coin. The coin pulses with the amount and
serves as the destination for gold pickup flights.

The scene-owned 40 × 40 MenuButton is a direct child of `BattleCanvas`, above
MapRoot and below BattleRoot and ShopRoot. This lets the button receive clicks
over the world map's scroll viewport.
The GameMenu controller, popup and full-screen dimmer remain on their overlay
Canvas. The scene controller references the external button and the Combat Log
window. The reusable GameMenu prefab contains the Combat Log row.

### Battle stage strip (2026-11-29)

WaveUI keeps its 310-unit width and fits between the top and bottom edges of
the map and menu buttons. The left-aligned location number uses 14-point Rubik
in `#BB9D79` beside the centered localized wave counter. The authored `WaveStageCell` prefab
supplies each numbered button, its selected wave-progress track and its states.
A horizontal layout divides the same width equally among the location's stages.

Stage numbers start at one in each location. Clicking an unlocked stage selects
its absolute stage through the existing battle transition and starts its waves
from the beginning. The selected cell's fill reflects cleared waves in the
current attempt. Previously cleared stages use the completed color, and all
locked stages share a disabled appearance. The strip uses the configured
location range and the saved completion and unlock frontiers.

The HUD and [location card](LocationsAndEnemies.md#locationinfo-card-2026-10-31)
share a number that defaults to the numeric portion of a `level-N` location ID.
Set `Battle Hud Number` on the location definition to show a branch number such
as `12.2`. This field does not affect saves.

The 2026-11-29 isolated Edit Mode preview verified that five and ten cells share
the same 310-unit row, that an unlocked cell selects its stage and resets wave
progress, and that a locked cell cannot change the stage. The captured ten-cell
layout fit between the map and menu buttons.

The 2026-11-13 Edit Mode captures covered the earlier arrow-based HUD and the
playback glyphs. Calling its playback toggle in Edit Mode switched the battle
clock and assigned sprite together.

The skill-point badge is a full 100 × 100 circle with its center 70 units inward
from the skill-tree viewport's bottom-right corner. This leaves a nominal 20-unit
edge margin and at least 12 units during a 1.15-scale pulse. Its background has a
centered pivot and no positional offset. `InterfaceSkillPointFill.png` supplies
the gradient, tinted warm brown `#997657` by default and amber `#EFA74D` while
points remain; `InterfaceSkillPointFrame.png` supplies the copper rim. These round
Images use Simple rendering with preserved aspect, rather than tiled or sliced
rectangular surfaces. The original Background Image reference receives the
DOTween color animation, the previous rectangular fill is inactive, and the
count uses cream text.

The `BadgePulse` pivot scales the counter and the Rubik LEVEL UP arc around
their shared center. On `UnitLevel.OnLevelUp`, `SkillPointVisual` reveals the
cream-to-gold arc from behind the badge, holds it for 1.75 seconds and retracts
it. Two warm ray layers share the badge's center on a separate transform.
They extend, sweep in opposite directions and fade with staggered timing.
Both ray layers use `Assets/Materials/UI_LevelUpRays.mat`. Its HDR
`Emission Color` drives the halo through the skill-tree camera's Bloom.
The ray sprite and CanvasGroup opacity shape the emission.
`OnSkillPointsChanged` still drives the usual counter pulse for point refunds
and items that grant points. The existing `UnitVisual` subscription plays the
level-up sound.

All 78 authored statistics row backgrounds now use warm umber `#3A251C`, replacing
the grey-brown row color without changing their insets, row order or column layout.
The tooltip body uses `#4B2B20` and its title uses `#653B28`: these are warm colors
in the same surface family, rather than the earlier grey material or an exact copy
of the original palette. Tooltip content, keyword links, pinning and nesting rules
are unchanged. The death window's existing fade image list includes the new fill
and frame layers so its established transition timing still owns their opacity.

The [in-game menu](MenusAndScreenFlow.md#in-game-menu-2026-10-28) is a separate
small control at the battle viewport's top-left, beside Map and its gold counter.
It does not turn inventory or the map into top-level navigation destinations.

Verification, 2026-10-28: asset migration, source UI wiring and the serialized
surface values were inspected. `unity recompile --project-path C:/UnityProjects/SkillTree
--timeout 90 --format json` completed with zero errors and warnings. Play Mode
frame counters advanced, and the actual statistics window, node tooltip and menu
were captured in [InterfaceApplied.png](../../Reports/InterfaceApplied.png) and
[InterfaceMenu.png](../../Reports/InterfaceMenu.png). The scoped menu checks are
recorded in [screen flow](MenusAndScreenFlow.md#in-game-menu-2026-10-28). No combat
playtest was performed; the gold/menu spacing was checked from UI geometry rather
than visually during battle.

The subsequent alignment and circular-badge adjustment changed scene/prefab UI
and imported sprites without runtime script changes. Geometry inspection at
2560 × 1440 confirmed the same top edge at screen Y 1424 for Stats, inventory,
menu, Map, both stage arrows and search. The circle's gradient, rim and full
unclipped silhouette were visually checked in the actual Game view on the map
at paused Play Mode frame 1. This narrow visual check does not establish advancing
frames or battle presentation. Map UI was restored and Play Mode stopped. No new
screenshot was retained; the linked screenshots record the earlier integration.

## Values and presentation

During [wave entrances](LocationsAndEnemies.md#death-wave-clear-and-completion),
the enemy's world-space HUD is hidden. Its bars, intel, effect icons and target
indicator become available at wave activation. The player HUD stays visible
while the player body runs out and back.

Stat display fix, 2026-10-17: PlayerStatsWindow's simplified DPS clamps expected
ordinary critical layers to 0–1, and uses nonnegative uncapped chance when an
applicable OnAttack MultiCritModifier is collected. Nonpositive attack speed gives
zero estimated DPS. Zero/negative barrier regeneration displays an em dash, with
no seconds suffix, rather than an invalid interval. See the
[fix record](../Reference/StatTypeFixes20261017.md). Unity compilation passed;
no visual check or gameplay playtest was performed.

HealthBar subscribes to health, maximum-health, sacred-region and mystic absorption
changes, and removes those subscriptions on destruction. Its primary fill displays
CurrentHealth01; its text rounds current/maximum HP upward. Profaned and hallowed
overlays use their configured percentages and mirror according to the region side;
they are not additional health resources. Mystic fill displays absolute absorption
as a fraction of maximum HP. The procedural root chooses Light/Darkness appearance;
its graphic is tinted white when that shader supplies the color.

GSlider clamps incoming fill to 0..1. UpdateBar animates the primary Filled Image
after killing its old tween, while its optional secondary fill changes immediately.
MaskedWidth mode changes viewport width instead. SetBar is the immediate-set path.
Use [resource formulas](DefencesAndResources.md) for game rules rather than reading
mechanics back from animated bar widths. GSlider's normal fill tween does not
explicitly request unscaled time.

GoldCounterUI observes wallet DisplayedGold / OnGoldDisplayChanged, so it follows
the wallet's animated counter. EXPBar maps current experience to the next-level
threshold. These are displays; [economy](EconomyAndLoot.md) and [progression](SkillTree.md)
own the authoritative values.

### Gold counter animation (2026-10-28)

The scene's `GoldCounterUI.pulseRoot` references the text RectTransform itself,
so the pulse scales the counter and its coin in place. The unscaled DOTween
sequence grows from the current displayed scale and returns to the cached base
scale. Retargeting kills the previous sequence before it completes. Disabling
or destroying the component kills its pulse and restores the base scale.

Verification: Unity compilation completed with zero errors and warnings. The
existing pulse was invoked cosmetically in Play Mode without a wallet change.
Sampling its tween reached scale 1.08, retargeted from that same scale and returned
to 1.0; both world-pivot travel and anchored-position travel were zero. Wallet gold
remained 9843. The saved scene retains `pulseRoot == goldText.transform`.

Other UI entry points include PlayerStatsWindow, WaveUI, EnemyDataText,
EnemyIntelWindow, UnitEffectIconView and the inventory/shop presenters. Their
serialized references and prefabs require a targeted scene check when changing
layout. Their existence does not establish that every optional view is active.

### Ailment Chance and Power bonus display (2026-11-05)

The [ailment stat migration](StatsAndModifiers.md#ailment-chance-and-power-baseline-2026-11-05)
gives each individual Bleed, Ignite, Chill and Overcharge Chance/Power stat a
runtime baseline of one. Statistics show the bonus above that baseline:
`displayedPercent = (finalStat - 1) * 100`. Final 1 therefore shows 0%, final 2
shows +100%, and values below one show a negative bonus. Combat still consumes
the full stat; this subtraction is presentation only. The Chance value remains
a bonus to a damage-derived application ratio, not a target-independent chance.

`StatTypeDisplayRules` provides the shared display conversion. PlayerStatsWindow
uses the displayed zero for its ordinary zero-value
filter, so the hidden baseline does not make an otherwise empty ailment row
visible. Show all stats continues to reveal those zero-bonus rows. Generic
AilmentChance/AilmentPower aggregate rows remain excluded from the authored panel.

Numeric hover formulas retain the full Added/Increased/More arithmetic and then
subtract 100% to explain the displayed bonus. `StatFormulaTooltipDescriptionProvider`
therefore agrees with the corresponding row value instead of exposing 100% as
an unmodified character's bonus. This changes values and formula presentation;
the existing authored row hierarchy and label/tooltip references are reused.
Unity compilation completed on 2026-11-05 with `compilationFailed: false`, zero
current Console errors and nine existing warnings. A Unity `run_script` readback
verified all eight individual Chance/Power stats at baseline 1/display 0%, and
at 2/display +100% with a 100% More modifier. This verifies the runtime values and
display conversion; no visual capture, live UI interaction, tests, player build
or combat playtest was performed for this migration.

## Tooltip ownership and nesting

Armor Plates glossary setup, 2026-10-31: the registered `armorPlates` term points
to `Assets/Scripts/TooltipSystem/Descriptions/ArmorPlates.asset`. Its title and
description use `effect.armorPlates.name` and `effect.armorPlates.description` in
Descriptions. Cold Forging links to this asset from its concise modifier text;
the status effect uses the same registered description. See the
[effect contract and scoped verification](ReactiveCombatEffects.md#armor-plates-and-cold-forging-2026-10-31).

### Player stats defence layout (2026-10-12)

MainScene's authored PlayerStatsWindow contains a two-column, two-row defence layout,
including Block Power and its existing tooltip description. The earlier isolated
Edit Mode render verified this authored layout only.

The full PlayerStatsWindow layout is now authored and saved in MainScene. Runtime
code does not create, reparent or resize UI objects. Edit the RectTransforms, layout
groups, text components, separator Images and ContentSizeFitter directly in the
scene hierarchy. The Viewport leaves 10 units on the top, bottom and left and
20 units on the right for the frame and scrollbar. Content has 2-unit left/right
and 8-unit top/bottom padding. Its major sections use 8-unit spacing and
individual rows use 2-unit spacing. The permanent 8.2-unit-wide scrollbar is
inset 10 units from the top, bottom and right edges. ScrollRect scrollSensitivity
is 5.

Row presentation update, 2026-10-26: the scene contains 78 authored StatBackground
child Images, covering 72 statTexts entries and six separately bound label/value
pairs. Each background is the first sibling and stretches across its pair with a
one-unit inset on all sides. Its current fill is warm `#3A251C`, updated by the
2026-10-28 interface skin; the original grey-brown fill is superseded. Its LayoutElement
has ignoreLayout enabled and its Image has raycastTarget disabled. Section-wide
background edges sit 13 UI units from Background's left edge and 23 units from
its right edge, including the viewport, Content and one-unit Image insets.
Nested backgrounds share these outer edges.

Text margins are zero. Pair layout padding is three units on all sides, leaving
two units between text and the inset background. Text areas have a 17-unit minimum
height, giving single-line full-width rows a 23-unit height. MysticNegation no
longer has a forced 30-unit minimum. In horizontal label/value rows, labels use
flexibleWidth 1 and preferredWidth 0; values use flexibleWidth 0, minWidth 0 and
preferredWidth -1, taking their preferred width from TMP text instead of a fixed
76-unit field. Existing parent layouts and conditional visibility own these
backgrounds; no runtime background creation or separate visibility logic is required.

Vertical and horizontal layout groups control child width. The old Defences and
damage-type GridLayoutGroups are replaced by authored vertical roots with two
horizontal rows and equal flexible columns, avoiding fixed grid cell widths.
Parry retains its existing _parryGroup visibility root and uses the same columns
and two-unit row spacing as the defence cards. Its 12-point text has a 17-unit
minimum per label/value line, producing 40-unit-high cards including padding.

Text-fit follow-up, 2026-10-26: all 156 label/value TMP components use Auto Size
with NoWrap. Their maximum remains the authored 10 or 12 points, with an 8-point
minimum, so long labels shrink within the existing text area instead of making
the row taller. Light Label now has the same 17-unit minimum-height LayoutElement
as the other card texts. Mystic's horizontal group expands all three cards to
the same height. The LightDamage stat entry now correctly references Light Label;
previously both its label and value references pointed to Light Value.

An isolated render using Barrier Capacity 213 and Mystic/Light 9.2 verified the
fit: Barrier Capacity rendered on one line at 11.3 points, and all three Mystic
cards measured 84 by 40 units. All 78 pairs retained their inner clearance, with
no overflowing or multiline text for the representative preview values. These
are authored-layout checks, not a combat or locale-switching playtest.

Attributes, Health & Barrier, Defences, Attack and Mystic remain always visible
without dropdown headers, preserving their authored columns. Resistances
follow Mystic; separate maximum-resistance rows are omitted. Existing resistance
suffixes show uncapped resistance above the cap, not the cap itself. Health & Barrier
includes MysticNegation. The Parry pair is visible only when ParryChance > 0
(corrected on 2026-10-13), unless Show all stats is enabled. Recalculation changes
visibility and rebuilds layout only when that condition changes.

Ailments, Debuffs, Others and its five nested dropdowns have eight serialized
PlayerStatsSection entries, each with a persistent Button callback.
Their header Buttons have persistent ToggleSection(index) callbacks. Each entry
exposes its title, localization key/fallback, arrowGraphic reference, body and Expanded
state. PlayerStatsSectionArrow draws a right-pointing triangle when collapsed and a
down-pointing triangle when expanded. These geometric arrows replace the text glyphs
on 2026-10-26 because Rubik does not contain the previous Unicode triangle characters.
Ailments groups the rows under Ignite, Chill, Overcharge and Bleed. Debuffs
groups them under Sunder, Distract and Expose. Each effect group has a plain
subheading and three rows inside the existing foldout.
Others contains five simple
subsections: Recovery & Pain, Sacred Health, Damage Reduction, Resistance Penetration
and Wisps. Their title references/keys, roots and bodies are stored in sections.

Others subsections hide when all of their configured visibilityStats equal their
defaultValue (currently 0, compared with Mathf.Approximately). Nonzero negative values
also make a subsection visible. Others and its preceding divider hide when all five
subsection roots are hidden. Visibility uses root activeSelf, so collapsing a body
does not incorrectly make its parent empty. These conditions refresh with stats;
foldout state is preserved when a subsection temporarily hides.

A centered Show all stats Toggle is saved at the end of Content, outside Others.
Its persistent SetShowAllStats(bool) callback immediately disables/enables the
zero-value filter, including Parry. It does not override manually collapsed bodies.
The toggle defaults off and lasts for the window instance, without profile storage.
Its English Descriptions key is ui.playerStats.showAllStats = Show all stats;
Russian/German translations remain TODOs.

Preview All Sections on PlayerStatsWindow expands all eight dropdowns in Edit Mode
and exposes empty subsections for authoring independently of the gameplay toggle.
Turn it off to preview individual Expanded flags in the same Inspector. This preview
updates through a deferred OnValidate callback without entering Play Mode. Awake
applies the configured Expanded states for gameplay (all eight default to collapsed).
The runtime preserves toggles across disable/re-enable for that instance; no profile
save field is added. Normal Buttons invoke their persistent callbacks in Play Mode;
Edit Mode preview is controlled through the Inspector.

All 72 statTexts entries and their label/value references are saved in the scene.
The existing stat/locale subscriptions update values and headings. Existing tooltip
components remain attached; no new tooltip assets are created. Missing numeric
values display zero. Damage Reduction displays the six final physical/fire/cold/
lightning/light/darkness values: general/elemental/mystic modifiers merge before
calculation, and poison/aggregate rows are deliberately omitted. Earlier excluded
numeric aggregates, masks and generic ailment stats remain excluded.

Headings use Descriptions keys ui.playerStats.section.<id>. English entries were
added; newly introduced keys remain Russian/German translator TODOs. Existing
translations and unused older heading keys are preserved.

2026-10-26 layout follow-up verification: a disposable Edit Mode scene rendered
the top, attack, ailment and expanded nested sections with representative numeric
text. Measurements covered all 78 pairs: all nine section-wide background bounds
were 13 units from each side of Background, and text areas retained at least two
units of inner clearance. Evasion, Armor, Block, Block Power and both Parry cards
measured 127 by 40 units; MysticNegation measured 256 by 23 units. A direct
ScrollRect.OnScroll call with one downward scroll-delta unit moved Content by
30 units. The renders were inspected and the disposable scene was closed without
saving. This verifies authored layout and the scroll handler, not physical mouse
input, live combat refresh or locale switching. No tests, player build or new C#
compilation were needed for this scene-only follow-up.

Historical verification: the scene was authored/saved through Unity CLI in Edit Mode.
Scoped C# compilation passed; Unity reported no current Console errors. Top/bottom isolated
renders of the saved layout were inspected, including right scrollbar clearance.
Direct section toggling expanded/collapsed the saved body. The 2026-10-13 checks
covered all-zero hiding, one negative non-default value, positive Parry chance,
nested toggling and both Show all stats states using supplied stat-value delegates,
without changing gameplay stats. The saved nested dropdown/checkbox render was
inspected. Actual pointer-click
playback, combat updates and locale switching were not playtested.

### Player stats hover descriptions and formulas (2026-10-26)

The `Stat Tooltip` TextMesh Pro style appends the same muted ivory `ⓘ` glyph used
by the [Limited Zone counter](#limited-zone-counter-and-tooltip-2026-11-18). Assign
it to stat labels and headings with their own description tooltip and restore
`Normal` when removing that tooltip. A formula tooltip on a numeric value leaves
the name plain. The style is authored in MainScene and survives localized updates.
Resistances, Ailments and all seven effect subheadings carry the marker.

The 2026-10-26 wiring pass assigned existing registered `TooltipDescriptionData`
assets to 54 stat labels and to the Resistances and Ailments headings. Labels
with descriptions use `StaticTooltipDescriptionProvider` with an explicitly
assigned `TooltipPointerHandler` source. Each Ailments and Debuffs effect group
uses the effect's existing description on the subheading. Its 21 stat rows use
localized short labels and plain numeric values. Chill uses Duration Reduction
and Overcharge uses Avoidance for their third rows.

Outside these effect groups, numeric values use
`StatFormulaTooltipDescriptionProvider`, an explicit `TooltipPointerHandler`
source, raycastTarget enabled and the SkillTree tooltip canvas. Numeric tooltips
have an empty, hidden title and contain only numbers
and mathematical symbols, including percentage signs where appropriate. They
omit stat names, explanatory words and units.

The default formula shows Added multiplied by one plus Increased and each More
factor, including for attributes. Numeric arrows show any subsequent normalization
or displayed cap. Barrier recovery displays the interval as 4 divided by its rate
expression; a disabled rate ends in an em dash. Separate calculation modes show
the sum of physical, fire, cold and lightning hit damage, the panel's estimated
DPS calculation, and the absolute difference between Light and Darkness damage.
These derived modes use the same inputs and calculation rules as PlayerStatsWindow.

The English Expose description's first word is corrected from Distract to Expose
in Descriptions_en.asset, using the existing Descriptions key description.expose1.
That correction reused the same localization entry.

Verification, 2026-10-26: Unity `recompile_status` completed with no compilation
errors. Serialized inspection found 54 stat-label descriptions plus two heading
descriptions, and 78 numeric providers with explicit pointer sources and raycasts.
All 78 providers evaluated successfully against temporary Editor-only modifier
data; titles stayed hidden and no returned formula contained letters. Samples
covered attributes, Health, the barrier reciprocal and disabled rate, resistance
capping, hit damage, DPS and absolute Mystic damage. All temporary provider/player
fields were restored afterward. An attempted Play Mode inspection ended before
player initialization, so live pointer-hover rendering and combat refresh remain
unverified. No tests or player build were run.

`TooltipTermDatabase.ActiveDatabase` is cleared by `SubsystemRegistration` before
scene startup, including when Domain Reload is disabled (2026-10-03). `TooltipUI.Awake`
registers its configured database. This prevents a previous Play Mode session's
database from remaining selected. Compilation was checked; repeated Play Mode entry
without Domain Reload was not playtested.

TooltipUI tracks a current owner, provider and canvas target. HideTooltip and
RequestHideTooltip only accept the current owner, preventing an old hovered
object from hiding a newer object's tooltip. Ordinary hover exits retain the
window only while the pointer remains over its source. An unpinned tooltip's own
rectangle cannot retain it, and leaving the source starts hiding even if the
pointer has reached the window. HideTooltip forces cleanup for owner-disable
requests, deferred until Alt is released when pinned.
Scene teardown clears tooltip bookkeeping even if Unity has already destroyed
the tooltip window.

The first hover tooltip opens after 350 ms of unscaled time. Leaving or
disabling the trigger cancels its pending request. Another root tooltip opens
immediately while any tooltip is visible or within 250 ms after the last window
starts hiding. Skill-tree and menu-tree node tooltips open immediately on hover.

Holding either Alt key pins the current session and enables optional descriptions.
Limited nodes use an optional description line to show their gold deallocation
price while Alt is held, including before allocation. The line uses
`GameUI/ui.skillTree.refund.goldCost` and the node's current deallocation price.
Automatic exits, source disable and hovering another root trigger cannot close or
replace its windows. The root lock lasts until Alt is released, including after
the root or every window has been manually closed. The most recent blocked root
request is deferred; on release it opens only if its owner remains hovered. That
owner's exit/disable request cancels the deferred request.

Hovering a registered term inside a visible window while Alt is held adds an
independent linked window. Other terms can open alongside it; an already visible
term briefly scales up and back down instead of creating a duplicate. This pulse
starts at the current scale, returns to the authored scale and does not reopen or
reposition the window. `Attention Duration` and `Attention Scale Multiplier` are
authored on the window prefab; the upward tween uses its opening ease.
`Max Tooltip Windows` on TooltipUI
sets the simultaneous open-window limit, including the root, and defaults to 5.
At the limit, hovering another term leaves the existing windows unchanged; closing
any window frees one place. Windows have stable pool slots that can be reused.

While Alt is held, left-clicking anywhere on a tooltip closes only that window.
Closing the root or an intermediate window leaves all other pinned windows open
and interactive. Ordinary windows pass pointer input to the objects beneath them.
RefreshCurrentTooltip updates an existing root without reopening a dismissed one.
Releasing Alt closes linked windows and restores ordinary root-hover behavior and
the deferred-root handoff. DisplayLinkedTooltipAsRoot is a separate entry path for
a term as the main tooltip.

Registered term descriptions display their localized title, such as Chill. Their
title keys resolve through the Descriptions table; missing translations fall back
to the English title without changing the project's global fallback policy.
Existing suitable name keys are reused, and additional names use
`tooltip.term.<id>.title`. New entries are English-only pending translation.

### Tooltip overlay order (2026-10-28)

`Assets/Prefabs/UI/TooltipOverlay.prefab` supplies a Screen Space - Overlay Canvas
with sorting order 25000, above the gameplay menu at 20000 and below the tutorial
overlay at 30000. This replaces parenting tooltip windows directly under the
camera-space gameplay Canvases, whose sort order could not put them above the
overlay menu buttons.

Its nested SkillTree and Battle viewport Canvases cover the visible left 75% and
right 25% of the screen, each with a GraphicRaycaster. `TooltipUI.targetCanvas`
and `battleCanvas` reference these viewport Canvases; their explicit source world
cameras are retained for projecting world owners. The viewport RectTransforms
preserve the existing placement boundaries, while the overlay root supplies the
screen-space rendering plane. Tooltip content, pooling, pinning, nesting,
dismissal and hover ownership are unchanged.

Verification: the active Play Mode tooltip inherited `TooltipOverlay` at sorting
25000, above the menu at 20000 and below the unchanged tutorial overlay at 30000.
The actual tooltip over shop cards was captured in
[ShopTooltipLayer.png](../../Reports/ShopTooltipLayer.png); viewport bounds remained
the same 75%/25% split. Unity compilation and the scoped runtime Console each had
zero errors and warnings. Play Mode was stopped, `runInBackground` was restored
to false, and the saved MainScene overlay references were rechecked. No test suite
or player build was run.

### Tooltip placement and pointer stability (2026-10-22)

World-anchor fix, 2026-11-07: the Vector3 DisplayTooltip overload retains its
source world position instead of discarding it after the initial projection.
TooltipUI projects that anchor in LateUpdate, after the tree camera's Update,
and translates the canvas group's active windows by the projected screen delta.
Dragging the camera therefore moves the root, linked windows and fading windows
with the tree. The chosen placement, pixel offsets and window sizes are retained;
camera movement does not rerun placement, clamp windows back into the viewport or
restart their DOTween animations. Content refreshes and deferred pinned-root
requests preserve the anchor. Screen-position overloads retain their existing
behavior. The anchor remains available after closing a pinned root while linked
windows are still open, and is cleared when the group has no active windows.

Verification: scoped source review and
`unity recompile --project-path C:/UnityProjects/SkillTree --timeout 90 --format json`
completed with `compilationFailed: false`, zero compiler errors and warnings.
No Play Mode pointer-drag check, tests or player build were performed for this fix.

Each Canvas state owns its windows, viewport and world camera. Root placement uses
the owner's projected RectTransform or collider bounds, falling back to its position.
UI owners use their source root Canvas camera; world owners use the target's world
camera. Window bounds include the background and active children.

Placement uses screen pixels and converts the result onto the target Canvas plane.
`Trigger Gap` defaults to 12 pixels; `Viewport Padding` is also in pixels. Roots
prefer above, below, right, then left; nested windows prefer right, left, above,
then below their parent. Placement respects the Canvas/camera viewport, source,
cursor and every other visible window, including siblings and reused pool slots.
If those four positions are blocked, it searches viewport and obstacle edges,
choosing the nearest free position. If none
fits, it minimizes total overlap while prioritizing cursor clearance. Oversized
content can still extend beyond the viewport.

Pointer pass-through update, 2026-10-28: TooltipWindow's root CanvasGroup accepts
pointer rays only during an Alt-pinned session. Ordinary windows are non-blocking
from their first display, including layout preparation and refresh. They cannot
steal hover or clicks from an item beneath them, even while their show or hide
animation is visible. Alt retains interactive pinning, linked-term opening and
left-click dismissal. Hide disables raycasts immediately without restarting an
existing hide tween. Closing windows do not retain hover ownership. World hover
retries an initially UI-blocked entry until exit or successful display.

Source review identified two parts of the fast-pointer obstruction: ordinary
windows accepted raycasts, and their screen rectangles deferred a source's hide
request when the pointer landed inside them. The update changes both rules;
shortening the hide animation alone would not address retention before Hide is
called. Verification: `unity recompile --project-path C:/UnityProjects/SkillTree
--timeout 90 --format json` completed with zero errors and warnings. Source review
covered first display, layout refresh, Alt release, nested links and click dismissal.
Physical-pointer playback was not playtested; no tests or player build were run.

Pointer re-entry fix, 2026-10-26: TooltipPointerHandler ignores an enter when it
already owns the current tooltip, matching the world-hover and menu-node handlers.
The opening OutBack scale can temporarily cover the source near its upper edge;
when it uncovers the source, re-entry now retains the existing window instead of
restarting its opening animation. A genuine hide or root dismissal clears ownership
and permits the next enter to open a new tooltip.

Verification: Unity CLI `recompile` reported successful compilation. Its warning
list was empty, but the actual Console retained three unrelated UDR0004 warnings
in TutorialEventAdapter and PlayerStatsWindow, plus CLI/Pipeline command-name
compatibility errors. No TooltipPointerHandler compilation errors were reported.
Direct pointer-enter calls in a disposable Edit Mode preview scene kept the same opening
tween, scale and alpha on re-entry; hiding cleared ownership and the next enter
opened the tooltip again. The preview was closed without saving. Physical pointer
hover at the stat label's upper edge was not playtested.

New linked windows anchor to the source window's settled screen bounds. Surviving
linked windows keep their positions when another opens, closes or the root
refreshes, even after their original source window has been dismissed or its slot
reused. Placement settles visible show animations before measuring their bounds.

### Tooltip opacity transitions (2026-10-26)

`Assets/Prefabs/UI/TooltipWindow.prefab` authors the root CanvasGroup and its
reference on TooltipWindow. Opening fades alpha from 0 to 1 with OutSine easing;
closing fades from the current alpha to 0 with InSine easing, alongside the
existing scale animation. Both use unscaled time and the prefab's `Show Duration`
and `Hide Duration`, currently 0.16 and 0.08 seconds. The window deactivates only
after closing completes; raycasts stop immediately when hiding begins.

Preparing an already visible window for layout and starting an attention pulse
restore full opacity after cancelling the previous animation. Reused windows
restart their opening fade at zero. Zero-duration transitions set their final
opacity immediately. A missing serialized CanvasGroup reference falls back to
the component on the root, creating one only when necessary.

Verification: Unity CLI `recompile_status` reported completed with no compilation
errors. An isolated Edit Mode inspection of a temporary prefab copy sampled
opening alpha at 0, 0.707 and 1, and closing alpha at 0.707 and 0. Hide disabled
raycasts immediately and deactivated the copy on completion. Preparing the copy
and interrupting its opening with an attention pulse restored alpha to 1. This
was a direct tween inspection, not a gameplay hover or visual playtest.

### Tooltip readability (2026-10-22)

Readability settings are authored in `Assets/Prefabs/UI/TooltipWindow.prefab`.
Font sizes are title 16, description 18 and Alt hint 14, with auto-sizing off.

- Content padding is 14 horizontally and 12 vertically; separate description
  blocks have 10 units of spacing.
- Description text is TopLeft. TMP line spacing is 12 and paragraph spacing 28;
  at size 18 these add approximately 2.16 and 5.04 local units respectively.
- The title has a 34-unit minimum height. The Alt hint reserves an 18-unit text
  rectangle in a 28-unit footer.
- `Max Characters Per Line` is zero on this prefab, disabling the legacy manual
  wrapping. TMP wraps according to glyph width and preserves source paragraph breaks.
- `Max Description Width` is 420 local units. The authored Description LayoutElement
  receives the smaller of that cap and its unwrapped preferred text width when
  SetTexts runs. Cloned fields inherit this LayoutElement. Short tooltips retain
  their minimum-width behavior rather than expanding to the cap.

### Softer term links (2026-10-22)

Body text uses white `#FFFFFF`, authored on the Description text in
`Assets/Prefabs/UI/TooltipWindow.prefab`. The shared `TooltipTextLinkFormatter`
renders shorthand terms in `#E1BA78` with inline bold and underline.
The formatter also styles external linked text. Labels, term IDs, TMP link markup
and explicit source styles are preserved; hover and nesting follow the Alt rules
above. Width measurement includes the formatted bold text.

Verification: Unity compilation passed. An isolated Edit Mode diagnostic verified
all 50 term registrations and 49 English titles, the rendered Chill header and
English title fallback for Russian/German. Seeking the scale tween checked its
current-scale start, 1.06 peak, return without drift and interruption by dismissal;
the window was neither duplicated nor moved. Live pointer/Alt playback, arbitrary
viewports and full locale/font-fallback coverage remain unverified. No tests or
player build were run.

Descriptions come through provider interfaces and term lookup, rather than all
being hardcoded in the window. `{termId|label}` is formatted into a TMP link;
malformed shorthand remains visible. Localization and `[[n]]` argument substitution
are a separate stage, described in [localization](Localization.md). Do not create
effects solely to query their tooltip type or text when construction owns modifiers.

## Specialized visual guides

- [Bar contour](../UIBarContour.md): local mesh coordinates, fill edges, masks and HDR contour controls.
- [Procedural magic root](../Reference/ProceduralMagicRootUI.md): per-style settings,
  current-fill tapering, material ownership and historical render checks.

These are rendering/presentation references, not alternate definitions of health,
absorption or damage. Render-path and target-hardware checks remain necessary when
changing shaders, masks or Canvas composition.

## Floating proc icons (2026-10-07)

`UnitVisual.DisplayIconNotification(Sprite, Color?)` spawns the existing
`unitNotificationEffect` prefab at the unit position. Callers supply the sprite and optional tint.
Notifications share a 0.2-second minimum interval per UnitVisual, measured with
unscaled time. Valid requests enter a FIFO queue preserving their sprite and tint.
The first request displays immediately when allowed; Update displays subsequent
requests at least 0.2 seconds apart, without catch-up bursts or dropping requests.
Disabling the visual pauses draining while preserving queued/new requests; enabling
it resumes draining. Destroying the visual discards its owned queue. Modifier
gameplay and text notifications are unaffected.
BlockRestoresBarrier now requests a notification via Unit.OnModifierProc only when its block reaction restores a charge. Its modifier asset owns the sprite; other combat triggers remain unconnected.
AilmentAbsorptionCooldown also requests this floating UnitNotification icon when
its charged effect actually absorbs an incoming ailment (2026-10-13). Charging or
recharging alone does not emit a notification. The modifier's procIcon is passed
to its effect, and AilmentAbsorptionCooldown_5 uses AilmentAbsorbtionIcon. The
existing persistent status icon and shared notification queue remain in use.
Scoped verification: `dotnet build Assembly-CSharp.csproj --no-restore -v:minimal -m:1`
passed with zero errors and 20 dependency/other-source warnings. Notification
appearance in live combat was not previewed.
`UnitNotificationEffect.ShowIcon` configures a fresh instance before `Start`, hides
its TMP text and critical decoration, and enables the preconfigured non-interactive uGUI Image
under `objectToMove`. No components are created for icon notifications. The prefab's canvas, movement distance, position spread and
moving transform scale are reused.

DOTween grows the icon with OutBack easing, moves it along Icon Move Direction with OutCubic easing,
then shrinks and fades it to zero. The UnitNotification prefab exposes icon size
(48 x 48 local units), lifetime (0.9 s), growth (0.2 s), disappearance (0.25 s)
and peak scale (1.2 times the moving transform's initial scale).
Animation uses scaled time. Completion destroys the instance; disabling it kills
its sequence and destroys it. Text notifications use the separate animation below.
Icon timing and appearance have not been previewed in Unity.

## Floating text direction and impact (2026-10-15)

`UnitNotificationEffect` animates damage, healing and message text through the
existing TMP component. Its shared code also serves GoldNotification. Proc icons
retain their own direction, timing and DOTween sequence. No combat values or
critical-hit mechanics change; the retired critical decoration stays disabled.

Configure **Text flight** on `Assets/Prefabs/Visual/UnitNotification.prefab`:

- Text Move Direction is a normalized world XY vector: `0, 1` up, `1, 0` right,
  `-1, 0` left, `1, 1` diagonally up-right. Zero keeps the spawned text stationary.
- Text Direction Spread adds a random angle in either direction; the currently
  authored prefab uses 12 degrees and 10% Text Distance Variation. Its direction
  is `0.35, 1` and Move Distance is 1.5. Set spread to zero for an exact direction.
- Move Distance remains the total travel distance. Text Arc adds a random sideways
  bend as a fraction of that distance, default 0.12; zero makes the path straight.
- Life Time remains 0.8 seconds. Movement starts quickly and decelerates using
  elapsed scaled time, replacing the previous frame-dependent position Lerp.
- Text starts at 0.6 of its authored scale, reaches Scale Multiplier (1.4) in
  0.084 seconds, and settles to the authored scale by Effect Duration (0.3 seconds).
  Text Stretch controls the brief vertical stretch and horizontal squash;
  Text Tilt controls the initial random tilt, which settles to the authored rotation.
- Text Fade Portion fades alpha and slightly shrinks the text over the final 32%
  of its lifetime. Original damage/shield/heal/message colors are preserved.

Text animation now runs in a scaled-time DOTween Sequence, without a component
Update timer. A virtual movement tween uses OutCubic for ordinary text and InCubic
for critical text, including the sideways arc. Separate tweens drive OutCubic
growth, linear-phase sinusoidal stretch, InOutSine settling/rotation, and InOutSine
fade/shrink. Growth, stretch and fade scale compose independently, so changing the
fade window to overlap growth does not create competing transform writes.
Z position and scale are preserved. Sequence completion destroys the notification;
OnDisable kills the text and icon sequences, then destroys the disposable instance
during gameplay. The legacy InitTargetPos entry point
can supply an away-from-attacker direction before Start, without activating a
critical decoration; current health notifications use the prefab direction.

Verification on 2026-10-15: Unity CLI `recompile_status` reported completion with no
compilation errors. An isolated preview rendered the actual prefab at five times
for up, up-right and left, and the frames were inspected. The preview scene was
closed without saving the user's active scene. This verifies phase appearance and
direction changes, not live combat overlap, sustained burst readability or runtime
performance. No tests or player build were run.

### Critical damage numbers

The **Critical damage text** settings on UnitNotification configure critical
numbers: Critical Text Speed Multiplier defaults to 1.4, Critical Text Scale
Multiplier to 1.2, and Critical Text Color to golden orange (`#FFAD29`).
Speed shortens travel and the initial pop/settle animation, preserving the same
distance, direction, lifetime and fade window so numbers remain readable.
Critical movement uses InCubic easing: it starts slowly and accelerates toward
the destination. Ordinary text movement retains OutCubic easing. The size
multiplier applies to both the initial peak and settled text.

`Unit.ReceiveDamage` passes `DamageInfo.IsCritical` to the optional isCritical
parameter of `Health.TakeDamage`. Health emits OnHealthChangedNotification with
the actual HP delta and that flag when displayDamage is enabled. Healing emits
the same event with a false flag. UnitVisual uses this event instead of
OnHealthChangedDelta, producing one number per displayed nonzero delta; the old
event remains available for existing listeners. There is no pending critical
state that could carry over to another hit. Fully absorbed attacks display no HP
number, and DoT/debt paths retain their existing displayDamage=false behavior.
Crit styling takes priority over the optional shield tint in WriteDamage.
The old critical particle decoration remains disabled.

Scoped verification: Unity compilation completed without errors. The actual saved
prefab was rendered at five matching times for ordinary and critical text; size,
color and faster travel were visually inspected. Console had no current errors;
its retained historical entries concern the earlier preview cleanup and an
unrelated death visual. The event routing was source-reviewed, not playtested in
combat. No tests or player build were run.

DOTween refactor verification, 2026-10-15: Unity `recompile_status` completed
without errors. An isolated preview sought the actual text Sequence through five
times for normal and critical numbers, rendered both rows and inspected the
result. No current Console errors were reported. The preview compiler reported
CS1701 compatibility warnings for DOTween's older mscorlib reference; execution
succeeded. This is phase/render evidence, not live combat or completion/pause
playback. The active scene and serialized animation settings were not changed.

## Verification and sources

Suggested checks: resource changes during pause; immediate versus animated fill;
mirrored sacred regions; zero absorption/style changes; stale-owner hide; Alt
press/release; pointer travel into nested tooltips; overflow at all canvas edges;
locale changes with an open tooltip; disabled/destroyed owners and material cleanup.
No Unity visual checks were run in this documentation pass.

- `Assets/Scripts/UI/HealthBar.cs`
- `Assets/Scripts/UI/GSlider.cs`
- `Assets/Scripts/UI/GoldCounterUI.cs`
- `Assets/Scripts/UI/EXPBar.cs`
- `Assets/Scripts/TooltipSystem/TooltipUI.cs`
- `Assets/Scripts/TooltipSystem/TooltipTextLinkFormatter.cs`
- `Assets/Scripts/TooltipSystem/TooltipTextLinkHandler.cs`
- `Assets/Scripts/TooltipSystem/TooltipWindow.cs`
- `Assets/Scripts/TooltipSystem/TooltipHoverHandler.cs`
- `Assets/Scripts/MenuTree/MenuNodeInputHandler.cs`
- `Assets/Scripts/UI/UIBarContour.cs`
- `Assets/Scripts/UI/ProceduralMagicRootUI.cs`

## Stance status indicator (2026-10-03)

The [offensive/defensive modifier](StatsAndModifiers.md#offensive-and-defensive-stance-2026-10-03)
uses the existing UnitVisualEffectsController refresh path: its dynamic VisualType
selects a sword or shield mapping and GetIconText displays count/threshold. The
border stays fully filled in both stances; only the text reports counter progress. Each distinct
modifier asset gets its own indicator; copies of one asset share it. Actual sword
and shield sprites must be assigned manually in EffectIconsConfig. Without these
mappings, its configured default icon is used. No scene/UI visual check was run.

## Hidden service effects (2026-10-18)

Status visibility update, 2026-10-18: BaseEffect.ShowStatusIcon defaults to true.
UnitVisualEffectsController skips effects that opt out before icon grouping.
PeriodicElementalChargesEffect opts out to hide its internal generation timer;
the resulting Embers, Rime and Sparks retain their existing icons and counts.
No serialized UI settings or EffectVisualType IDs changed. See
[periodic charges](ReactiveCombatEffects.md#periodic-elemental-charge-generation-2026-10-18).
Compilation/source verification is recorded there; no visual playtest was run.

## Damage debt status (2026-10-03)

DamageDebtEffect entries share one default icon group while keeping independent
lifetimes. GetIconText sums RemainingDamage across that group and rounds upward;
the timer border tracks the nearest expiry using BaseEffect's existing behavior.
EffectVisualType.DamageDebt requires manual sprite mapping in EffectIconsConfig;
unmapped effects use its default icon. English name/description fallbacks are
provided. See the [combat contract](CombatAndEffects.md#deferred-attack-hp-damage-2026-10-03)
and [manual setup](StatsAndModifiers.md#deferred-attack-damage-2026-10-03).
No UI layout or serialized visual configuration was changed or visually verified.

Critical Charge (2026-10-04) adds the registered term `criticalCharge` and a static
Descriptions tooltip. Status text shows 1–3 charges and the border tracks its shared
four-second timer; assign the new visual type in EffectIconsConfig manually. See
[the effect contract](ReactiveCombatEffects.md#critical-charge-2026-10-04).

Scoped verification: dotnet build Assembly-CSharp.csproj --no-restore -v:q passed
with zero errors and assembly-reference conflict warnings; no Unity visual preview.

### Proc icon direction and circular fade (2026-10-07)

The notification prefab now exposes Icon Move Direction (world XY, normalized;
default -1, 1 for up-left) and Icon Move Distance (default 1.3 world units).
A zero direction keeps the icon stationary. Text movement settings are separate.

ProcIcon uses `Assets/Materials/UIProcIconCircle.mat` with the `UI/Proc Icon Circle`
shader. Circle Radius defaults to 0.5 of the shorter rendered side; Edge Fade Width
(default 0.08) fades alpha smoothly inward from its boundary. Image tint, sprite
alpha and the animation fade multiply the circular coverage. The existing
UIBarContour mesh effect is configured on ProcIcon in the prefab to supply UV1
coordinates and aspect ratio; no component is created at runtime. This keeps the
circle independent of sprite atlas UVs, transform scale and Canvas batching.
UI stencil masking and RectMask2D softness are supported. No icon artwork changes.
Shader compilation/rendering has not been verified in Unity.
Material assignment correction: ProcIcon Image's saved m_Material reference was
found empty and explicitly assigned to UIProcIconCircle (GUID cf5e5a5743ed4bd89db5fa7bf9ea4cec).
The saved reference and material/shader metadata were checked. Unity CLI found no
connected Pipeline Editor, so Editor import/rendering remains unverified.

The six additional modifier notification gates and configured assets are documented
in [Stats and modifiers](StatsAndModifiers.md#additional-queued-modifier-proc-icons-2026-10-07).

## Glossary and buff descriptions (2026-10-26)

`blockPowerMomentum` now resolves to
`Assets/Scripts/TooltipSystem/Descriptions/BlockPowerMomentum.asset`, using
Descriptions keys `effect.blockPowerMomentum.name` and
`effect.blockPowerMomentum.description`. The modifier describes only gaining a
stack after an unblocked hit. Its linked term and UnitEffectIconView both obtain
the full buff rules through BaseEffect.GetTooltipDescriptions; the existing
status icon and EffectVisualType are reused. No new battle event or icon mapping
is required.

The [localization update](Localization.md#tooltip-glossary-update-2026-10-26)
records the other new terms, intentional plain text and corrected body keys.

## Block Power tooltip (2026-10-07)

The registered `blockPower` term resolves to `Descriptions/BlockPower.asset`,
using Descriptions keys `description.blockPower1` and `description.blockPower2`.
English text explains flat subtraction, proportional reduction and the base value
of 10, confirmed in UnitInnateStats. `description.block1` links to this term,
and all six `modifier.container.<semantic>.BlockPower` English entries in Modifiers
use `{blockPower|Block Power}`. The Descriptions enum label is
`enum.StatType.BlockPower`. Russian and German tables were left unchanged; the new
keys remain translator TODOs. Serialized IDs, keys and GUID references were checked;
no Unity tooltip preview was performed.

## Parry text notification (2026-10-08)

UnitVisual now subscribes to Unit.OnBlockResolved for ordinary Block text. It
skips that text when AttackContext.IsParried is true; existing OnParry shows Parry.
Queued modifier proc icons remain independent. Parry tooltip uses Descriptions
keys combat.notification.parry, description.parry1 and description.parry2; both
parry and parryChance terms resolve to the existing Parry description asset.
The linked block and blockPower descriptions are registered in TooltipTerms.

