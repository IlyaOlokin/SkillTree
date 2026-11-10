# Interface UI kit

[Home](../Home.md) · [HUD and tooltips](../Systems/HudAndTooltips.md)

Status: **authored reference and source-reviewed, 2026-11-10**. The kit collects
the existing copper interface primitives and new Rubik text presets for reuse.
It is a focused authoring reference, not evidence that every older screen has
been migrated or every interaction has been playtested.

## Open the catalogue

Open [InterfaceUIKit.prefab](../../Assets/Prefabs/UI/InterfaceUIKit.prefab) in
Prefab Mode to inspect the typography samples, color swatches, reusable controls
and normal/hover/pressed/disabled artwork together. Its control examples are
nested instances of the existing InterfacePanel, InterfaceCompactButton,
InterfaceIconButton_Inventory and InterfaceActionButton prefabs. The state samples
show authored artwork; they are not a substitute for checking actual pointer and
keyboard interaction in the destination screen.

The catalogue is an Editor/reuse reference. It is not inserted into MainScene
and does not create a new player-facing menu. Reuse the individual prefabs in an
authored screen rather than adding the entire catalogue to gameplay.

## Typography

Use the project's [Rubik font asset](../../Assets/Sprites/Fonts/RubikFont.asset)
for ordinary text and numbers. The new text prefabs are authored TMP components
with serialized font, size and color references.

| Role | Size | Color | Reusable prefab |
| --- | --- | --- | --- |
| Window title | 28 | Cream `#F2E3C6` | [InterfaceText_Title](../../Assets/Prefabs/UI/InterfaceText_Title.prefab) |
| Section heading | 22 | Cream `#F2E3C6` | [InterfaceText_Heading](../../Assets/Prefabs/UI/InterfaceText_Heading.prefab) |
| Body | 18 | Cream `#F2E3C6` | [InterfaceText_Body](../../Assets/Prefabs/UI/InterfaceText_Body.prefab) |
| Control or row label | 16 | Cream `#F2E3C6` | [InterfaceText_Label](../../Assets/Prefabs/UI/InterfaceText_Label.prefab) |
| Secondary caption | 14 | Muted cream `#C9B89A` | [InterfaceText_Caption](../../Assets/Prefabs/UI/InterfaceText_Caption.prefab) |
| Numeric counter | 22 | Cream `#F2E3C6` | [InterfaceText_Counter](../../Assets/Prefabs/UI/InterfaceText_Counter.prefab) |

These sizes are reference-resolution UI units and starting points for new or
reworked screens. The completion window uses 24-unit action labels as a local
setting for its three actions. Existing dense statistics rows retain their older
sizes and layout; this task does not redesign that panel or globally replace its
type scale. Evaluate readability at the destination Canvas scale and supported
resolution before choosing a smaller size to fit a long label.

Keep intentional glyph fallbacks for symbols absent from Rubik, such as the
combat-log direction arrow. Ordinary labels and counters should retain Rubik.
Localize player-facing text through the existing localization flow; sample words
and numbers in the catalogue/text prefabs are authoring examples.

## Color and surface tokens

| Token | Color | Use |
| --- | --- | --- |
| Primary text | `#F2E3C6` | Labels, body text, titles and counters |
| Caption | `#C9B89A` | Secondary information |
| Statistics row | `#3A251C` | Existing warm umber row backgrounds |
| Tooltip body | `#4B2B20` | Shared tooltip description surface |
| Tooltip title | `#653B28` | Shared tooltip heading surface |
| Affordable | `#F2C97A` | Affordable shop prices and related positive emphasis |
| Unavailable | `#DC6E4F` | Unaffordable shop-price emphasis |

These values document inspected existing surfaces and the authored swatches.
They are not a new runtime theme service. Keep semantic resource and mechanic
colors where they carry gameplay meaning; a surface token does not replace the
colors of health, ailments or damage types. Pair important unavailable states
with the existing contextual feedback rather than relying solely on color.

Panels and buttons use two authored Image layers:

- `SkinFill` uses the repeatable 64 × 64 fill tile with **Tiled** rendering.
- `SkinFrame` uses the corresponding frame with **Sliced** rendering. Existing
  frame sprites have 8-pixel borders at 100 PPU and
  `pixelsPerUnitMultiplier = 1`.

Resize the RectTransform while keeping the fill/frame setup so texture density
and edge thickness stay consistent. Preserve the frame's transparent center.
Use the imported normal, hover, pressed and disabled frame sprites already
assigned by the reusable controls. Their Button uses Sprite Swap with the frame
Image as its target graphic. Keep those references when authoring a variant.

See the [integrated skin record](../Systems/HudAndTooltips.md#integrated-interface-skin-2026-10-28)
for asset ownership and historical integration evidence.

## Controls and spacing

| Control | Reference size | Source |
| --- | --- | --- |
| Utility icon button | 40 × 40 | [Inventory](../../Assets/Prefabs/UI/InterfaceIconButton_Inventory.prefab), [Map](../../Assets/Prefabs/UI/InterfaceIconButton_Map.prefab), [Menu](../../Assets/Prefabs/UI/InterfaceIconButton_Menu.prefab), [Stats](../../Assets/Prefabs/UI/InterfaceIconButton_Stats.prefab) |
| Compact close control | 32 × 32 | Current authored close-control convention |
| Compact text action | 160 × 40 | [InterfaceCompactButton](../../Assets/Prefabs/UI/InterfaceCompactButton.prefab) |
| Large result action | 224 × 80 | [InterfaceActionButton](../../Assets/Prefabs/UI/InterfaceActionButton.prefab) |
| Panel | Resize to content | [InterfacePanel](../../Assets/Prefabs/UI/InterfacePanel.prefab) |

Use **8, 12, 16 and 24** as preferred spacing steps. Choose one step for a
repeated relationship, such as row gaps or panel insets, and apply it consistently
within that screen. Preserve established screen-specific geometry when a task
does not request a layout change. The current top HUD already uses a 12-unit
edge/gap convention, documented in the [HUD layout](../Systems/HudAndTooltips.md#top-hud-layout-2026-11-10).

Utility icons should have clear silhouettes and consistent stroke/outline weight.
Painted mechanic artwork used by skill-tree nodes, items and effects can retain
its richer color and detail. These are different roles within the same game;
do not flatten mechanic illustrations into utility glyphs or add detailed
paintings where a small navigation symbol must read immediately.

## Attention and motion

Use the existing DOTween pattern for feedback. The current shop attention pulse
has a **0.28-second** unscaled duration and a default peak of **1.1 times** the
authored child target scale. Treat 1.1 as the preferred maximum for this compact
attention treatment. Price and stock feedback targets their owned child
RectTransforms, keeping the slot's existing hover-scale owner independent.
The shared tooltip uses a quieter **1.06-times** attention scale.

Retarget an owned tween from its current displayed value; kill the previous tween
without completing it. Restore an owned target when it is replaced or its owner
is disabled/destroyed. Keep feedback on the existing authored object and preserve
unscaled timing where UI must respond while combat is paused. Do not add a
parallel Update/coroutine interpolation for the same property.

Sources: [ShopSlotUI](../../Assets/Scripts/UI/ShopSlotUI.cs),
[TooltipWindow](../../Assets/Scripts/TooltipSystem/TooltipWindow.cs) and the
[existing shop-slot prefab](../../Assets/Prefabs/UI/ShopSlot.prefab).

## Author a screen with the kit

1. Inspect the closest existing screen and choose the appropriate primitive.
   Place or nest that prefab in the destination scene/prefab in the Editor.
2. Author its hierarchy, anchors, dimensions, layout groups, fill/frame layers and
   Rubik labels before entering Play Mode. Use the individual text preset that
   matches the label's role.
3. Assign Button, TMP_Text, Image and animation-target references through serialized
   fields. Keep references inspectable in the saved hierarchy.
4. Configure localization and the existing normal/hover/pressed/disabled artwork.
   Runtime code should update visibility, values, gameplay state and animation.
5. Inspect the resulting authored screen and the relevant runtime state at its
   intended scale. Check only the states affected by the change.

Use existing prefab instances and explicit overrides deliberately. Updating a
source prefab propagates only through inherited values; manually authored copies
and overridden values do not become globally synchronized by this catalogue.
Static UI objects and components should not be reconstructed in runtime code
when they can be authored once.

## Scope and verification

This kit adds the reusable catalogue and six text presets around the established
Interface primitives. It does not reskin MainMenu, health/cooldown bars, profile
deletion controls or Enemy Intel artwork, and it does not redesign statistics.
The [2026-11-10 audit](../../Reports/UIAudit20261110/Audit.md) remains a dated
design assessment rather than a list of changes all completed by this kit.

This documentation pass checked the current prefab text sizes/font references,
color swatches, nested primitive references, frame rendering and attention source.
Unity compilation completed with **zero errors and zero compiler warnings**.
The [catalogue capture](../../Reports/UIPolish20261110/UIKit.png) was inspected,
including a real shop-entry specimen used only in the temporary preview scene.
Its action label fits on one line. An isolated Play Mode session confirmed frame
advancement, the shop's price/stock feedback targets and reset/retarget behavior,
and the Escape router's single-window, fade and mandatory-blocker boundaries.
See [exact evidence and limits](../../Reports/UIPolish20261110/Verification.md).
This is not a full combat, locale/resolution, modal-overlap or performance pass.
