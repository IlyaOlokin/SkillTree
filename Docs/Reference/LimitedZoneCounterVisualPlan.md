# Limited Zone counter: B1.1 integration

[Home](../Home.md) · [Skill tree](../Systems/SkillTree.md#limited-zone-presentation) · [HUD and tooltips](../Systems/HudAndTooltips.md)

Status: **implemented and saved authoring**, 2026-11-18. The owner selected B1.1, requested vertically centered information lettering and no separate hover visual, then authorized integration. Current verification covers compilation status, scoped Edit Mode captures, live label/glyph initialization and targeted uGUI raycasts. Full tooltip popup/pinning interaction remains unverified. The original approved plan is retained below the implementation record.

## Approved visual

For adding this description pocket to another zone, use the reusable
[Limited Zone authoring guide](LimitedZoneAuthoringGuide.md). The record below
describes the original integration and retains its historical batch plan.

Use only the **NORMAL, left-hand half** of the [B1.1 reference](../../output/LimitedZone/TextConcepts-20261118/B1-Hover/B1-1-inline-info.png). The [full B1 reference](../../output/LimitedZone/TextConcepts-20261118/B1-contour-extension.png) defines the complete slab.

- A chamfered counter extension grows directly out of the stone slab. Fill strata, both rim bands and the outer luminous contour continue through its shoulders without an internal seam.
- The main line reads `current/max ⓘ`. The small thin-ring information mark is always visible beside the white digits. The optional next-level line is smaller and below it.
- The information mark's visible center matches the numeral row's visible center. Center the complete one- or two-row content group within the extension.
- Retain the current cool available/copper full contour states. Hover opens the existing tooltip; it does not change the slab, information mark, text tint, bloom or cursor.
- Match the approved normal image's proportions, spacing, restrained colors and line weight at actual game scale. The generated reference is a visual target; its example tooltip wording and `Lv. 12` are not a content specification.

## Implementation record (2026-11-18)

All **11** MainScene Limited Zones now have a saved counter extension and the authored [LimitedZoneCounter prefab](../../Assets/Prefabs/UI/LimitedZoneCounter.prefab). Each zone uses an identity child `CounterOutline` SpriteShape as its serialized `LimitedZoneStoneVisual.outlineSource`. This is used for both the eight rectangle bodies and three irregular bodies, preserving their original source authoring. The child SpriteShapeRenderer is disabled; the existing stone quad remains the only visible stone renderer. One sampled outline drives the fill, both rims and luminous contour, and the shader/material settings are retained.

The [SkillTreeRubik derivative](../../Assets/Sprites/Fonts/SkillTreeRubik-VariableFont_wght.ttf) contains U+24D8 as a real font glyph. The existing Rubik TMP asset now references that source and includes the glyph in its SDF atlas, preserving existing font-asset references. The new ring bounds are `(50, 50, 650, 650)` in the 1,000-unit em, its advance is 700 and its visible y-center is 350, matching the source digits `0` and `1`. The original 1,154 glyph IDs and metrics and variable-font data are preserved. [Font authoring instructions](../../Tools/Fonts/README.md) describe the reproducible script and included license.

The prefab places the counter and muted ivory information glyph in a single TMP row, with the optional smaller next-level row in a centered VerticalLayoutGroup. `LimitedZoneVisual.Refresh()` updates both rows, hides the next-level object when no next threshold exists, and refreshes its currently owned tooltip. It subscribes to allocation/level notifications and locale changes and removes the subscriptions on disable. The glyph aligns through its font metrics; no separate icon transform is involved. Existing local Canvases and their scale compensation are retained, and old label objects remain inactive.

A single transparent Image and `TooltipPointerHandler` cover each whole pocket. Child text does not receive raycasts. Each instance targets its own `LimitedZone` provider and the SkillTree tooltip Canvas, preserving the existing skin, rules, delay and pinning behavior. There is no pocket hover artwork, tint change or animation.

### Placement and clearance

The owner requested the right side, as close to the vertical center as practical, without node or connection overlap. [Saved placements](../../output/LimitedZone/B11Integration/placements.json) record the world-space outlines, pocket/text dimensions and clearance for all eleven instances. Placement used the actual node artwork/radii and connections from the scoped scene snapshot, covering 2,887 nodes and 3,362 links.

Seven pockets use the body's vertical center. The broad bottom rectangle is shifted down 0.1 tree units; the three irregular shapes use offsets of -0.475, +0.25 and +0.55 from their body bounds' vertical centers to clear nearby artwork/connections while staying on the right. The saved minimum text-face clearance is 0.237919 tree units to node artwork and 0.182386 to connection geometry. These are scene-authoring geometry measurements, not a runtime interaction check.

### Verification performed and limits

Current Unity compilation status reported `compilationFailed: false`; the 17:44 status reported zero current Console errors and warnings. Scoped Edit Mode camera captures were inspected for the [narrow rectangles](../../output/LimitedZone/B11Integration/rectangles.png), [broad rectangle](../../output/LimitedZone/B11Integration/broad-rectangle.png), [irregular zone](../../output/LimitedZone/B11Integration/irregular.png), [right irregular zone](../../output/LimitedZone/B11Integration/irregular-right.png), [center irregular zone](../../output/LimitedZone/B11Integration/irregular-center.png) and [large square](../../output/LimitedZone/B11Integration/large-square.png). The prefab and MainScene authoring were saved through the Editor before the runtime check. The original upstream Rubik TTF, shader/material, allocation/member rules and save IDs are unchanged in source.

Play Mode loaded all eleven counter labels with their real values, including the broad rectangle's `1/1` and large square's `3/4`; U+24D8 was present on all their fonts. Frame counts advanced from 175 to 4,674, establishing an advancing runtime rather than a frozen first frame. The automatic game ran briefly before `Time.timeScale` was set to zero for UI inspection; no allocation/refund actions were invoked for this check.

A targeted `GraphicRaycaster.Raycast` on the broad counter at horizontal offsets -0.2, 0 and +0.2 returned exactly one `LimitedZoneCounter` hit at each position. The saved handler/provider wiring was also inspected. This confirms the intended pocket hit target at those samples. A subsequent full `EventSystem.RaycastAll` request timed out and the Editor left Play Mode, so this pass does not establish an actual tooltip popup, pointer entry/exit lifecycle or pinning interaction. Live level/count transitions and runtime cool/copper appearance also remain unverified by the static captures.

The historical command buffer contains unsupported CLI `editor status`/timeout entries and an unrelated Play-stop `MissingReferenceException` in `UI.NodeRefundConfirmation.Cancel` at line 114. That untouched teardown observation is recorded under [BL-032](../Backlog.md); its cause was not investigated in this scoped visual task. After Play Mode the scene remained dirty and was not saved again, preserving ongoing Editor changes. No test suite, player build, broad audit or performance capture was run.

## Initial planning findings (historical)

The following findings and numbered sections retain the approved pre-implementation plan. The implementation record above states the final authored ownership, including the use of an override child contour on all eleven zones.

Read-only Unity inspection found **11** Limited Zones in the open MainScene: **8 SpriteRenderer rectangles and 3 SpriteShape contours**. MainScene was already dirty and was not saved or changed.

All eleven have a world-space `LocalSkillTreeCanvas`, Rubik counter and optional second TMP label. Each counter already has `TooltipPointerHandler` targeting SkillTree and its own `LimitedZone` provider; its Canvas already has a GraphicRaycaster. The counter's current vertical alignment is Bottom.

Canvas XY world scales differ: most are approximately 0.0552, the broad bottom rectangle uses 0.1, and the large square uses 0.07. Existing local scale compensates the zone's nonuniform parent scale. Reusing those Canvases preserves their rendering and input route.

[LimitedZoneStoneVisual](../../Assets/Scripts/Visual/SkillTree/LimitedZoneStoneVisual.cs) already passes one outline to the [stone shader](../../Assets/Shaders/LimitedZoneStone.shader). Fill, both rims and HDR line derive from the same boundary. The sampled contour supports concavity, with a maximum of 128 points. Fill texture span is currently 10 tree units.

[LimitedZone](../../Assets/Scripts/SkillTree/LimitedZone.cs) already supplies localized tooltip title/rules and count/level events. [LimitedZoneVisual](../../Assets/Scripts/Visual/SkillTree/LimitedZoneVisual.cs) updates the count and next-level text. Its current refresh does not explicitly refresh an already owned tooltip. [BonusZoneVisual](../../Assets/Scripts/Visual/SkillTree/BonusZoneVisual.cs) is the nearby event/locale/owned-tooltip refresh analogue.

## 1. Extend Rubik with a real information glyph

The owner requested extending the font itself. Use a real **U+24D8 ⓘ glyph**, rendered in the same TMP line as the counter.

The [current Rubik source](../../Assets/Sprites/Fonts/Rubik-VariableFont_wght.ttf) is TrueType with 1,154 glyphs and 1,000 units per em. It has a variable weight axis, default/minimum 300 and maximum 900. Neither U+24D8 nor U+2139 exists in its cmap. The [Rubik TMP asset](../../Assets/Sprites/Fonts/RubikFont.asset) uses a dynamic 1024×1024 atlas with no configured fallback font assets.

Implementation:

1. Make a derived font source, proposed path `Assets/Sprites/Fonts/SkillTreeRubik-VariableFont_wght.ttf`, using a reproducible font-authoring script and a proper font library such as fontTools. Give the derivative a distinct family/PostScript identity and preserve copyright/license records.
2. Append the new glyph while preserving existing glyph IDs, outlines, metrics, kerning and variation data. Build the mark from a thin ring and the source font's `i`, with diameter, stroke and advance matched to the approved normal reference.
3. Set its vertical center to **y=350 font units**: the source `0` and `1` both have that visible center; the slash center is 351. This aligns the ring with the numerals on one baseline without a separate icon Transform or a runtime vertical offset.
4. Preserve the variable-font structure. Update glyph tables and the new glyph's variation data: current `gvar` glyph count and explicit `HVAR` advance mapping both cover 1,154 glyphs. Add an explicit neutral advance mapping for the new glyph so it cannot inherit another glyph's variation.
5. Through the Unity Editor, connect the derivative source to the existing `RubikFont.asset`, retain its GUID/material references and current SDF settings, and explicitly populate U+24D8. Preserve existing character coverage.
6. Confirm the original digits/letters retain their appearance and metrics and the new glyph renders from Rubik. Keep font size fixed in the counter; choose the symbol's size through its glyph design. A rich-text color tag may supply the reference's quieter ivory mark without changing its alignment.

This adds the symbol to the font source and its SDF representation. No separate information sprite is needed.

## 2. Author a single stone contour with the extension

Use the existing shader and shared stone material. Author the new shoulders, short upper/lower ledges and chamfered outer corners as part of one closed outline.

- For the three existing SpriteShape zones, add the extension to an appropriate clear side segment, preserving the remainder of each hand-authored outline.
- For the eight rectangles, author an equivalent closed visual contour, retaining their current body bounds and corner cuts before adding the extension. Add an optional serialized visual-outline source to `LimitedZoneStoneVisual` so these zones can use an authored child SpriteShape without replacing their original root renderer.
- Keep the visual outline in the owning zone's coordinate frame, preferably with an identity child transform. Separate contour selection from hiding the original root renderer; an optional child source must not leave the old rectangle drawing underneath.
- Preserve the material-space origin and tree-unit texture scale. Let existing bounds calculation include the extension. Keep the current shader palette, band widths, grain and HDR outline settings.
- Place each extension manually against a clear right-facing boundary segment. Preserve the shape of irregular zones and leave node art and connections readable.
- Keep shoulders wide enough for both rim bands and stay below the sampled 128-point limit. Use an authored, stable pocket size that accommodates the longest actual counter/level values.

The existing stone quad remains the only visible stone surface. No extra separately framed plaque, runtime UI artwork or independent luminous border is required.

## 3. Author the counter layout

Create a reusable authored counter-content prefab, proposed path `Assets/Prefabs/UI/LimitedZoneCounter.prefab`, under each existing local Canvas:

```text
CounterArea — fixed pocket hit rectangle, TooltipPointerHandler
└── Content — vertically centered layout
    ├── CountRow — TMP: current/max ⓘ
    └── NextLevelRow — smaller TMP: Lv. N, optional
```

Use Rubik and serialized references. Center `CountRow` horizontally; use TMP vertical Geometry alignment with symmetric margins so its visible glyph geometry is centered in the row. The new glyph's own metrics align its circle with the digits.

Use a centered VerticalLayoutGroup for the content with authored row heights, spacing and padding. Let TMP preferred width accommodate changing digits. Avoid competing layout/size controllers and runtime AutoSize. Hide the next-level row when there is no next threshold, allowing the remaining row to center vertically by itself.

Set each Canvas/pocket placement and size to match its zone's stone extension. Preserve existing XY scale compensation. Calibrate text size, ring weight and spacing against the normal reference in a same-scale game-view crop.

## 4. Reuse the current tooltip and value flow

Move the existing `TooltipPointerHandler` from the old count label to one transparent uGUI hit target covering the usable pocket face, including count, information mark and optional level line. Keep its source as that zone's `LimitedZone` and its canvas target as SkillTree.

Disable raycasts on the content labels. Retain a single tooltip owner so crossing from digits to the mark or level line does not close/reopen the tooltip. Keep the hit rectangle inside the pocket and clear of neighboring nodes.

Extend `LimitedZoneVisual` to update the new row text/visibility and refresh the currently owned tooltip using `TooltipUI.IsTooltipOwner(pointerHandler)` and `RefreshCurrentTooltip()`. Existing `OnAllocatedCountChanged` covers level-limit changes too. Follow the nearby locale subscription/cleanup pattern where needed.

Use the existing tooltip skin, delay and pinning behavior. Preserve the provider's existing localized rules. This plan requires no new TooltipDescriptionData asset or TooltipTerms registration.

## Implementation order and acceptance

1. Prepare the derived glyph/font and validate original character metrics plus ⓘ centering.
2. Implement one representative rectangular zone's continuous extension and authored counter layout; compare its normal appearance with the approved crop before applying the layout elsewhere.
3. Apply the contour/content authoring to all eleven zones, positioning the three irregular zones individually.
4. Connect the whole-pocket tooltip target and event-driven refresh.
5. Perform scoped Editor verification and update the Skill tree/HUD presentation records with the implemented ownership and actual evidence.

The eventual verification is limited to current compilation after C# changes, font import/glyph checks, and representative visual/input checks on an ordinary rectangle, an irregular zone and the differently scaled large square. Inspect one- and two-line layouts, the longest real values, cool/copper states, whole-pocket hover, and neighboring node hover. The symbol and slab retain the same appearance when the tooltip opens. No test suite, broad audit or player build is proposed.

## Files expected to change during implementation

| Area | Expected work |
| --- | --- |
| Font authoring | Reproducible extension tool, derivative TTF/meta and existing Rubik TMP asset source/atlas update |
| `LimitedZoneStoneVisual.cs` | Optional authored outline source for current rectangle zones, correct coordinate frame/source renderer ownership |
| `LimitedZoneVisual.cs` | One-line count + glyph, optional level-row visibility, serialized layout/tooltip references and event refresh |
| `Assets/Prefabs/UI/LimitedZoneCounter.prefab` | Shared authored content and single uGUI hit target |
| `Assets/Scenes/MainScene.unity` | Eleven contours, counter instances, placement and serialized wiring through the Editor |
| System documentation | Record implemented rendering/layout/tooltip ownership and actual scoped verification |

The existing stone shader/material, limit calculations, node membership and saved progression were intended to be reused. The original planning pass changed no game assets or runtime code; the implementation record above describes the later authorized integration.
