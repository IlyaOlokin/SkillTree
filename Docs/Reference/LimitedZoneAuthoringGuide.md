# Limited Zone description pocket authoring

[Home](../Home.md#follow-a-task) · [Project map](../ProjectMap.md) · [Skill tree](../Systems/SkillTree.md#limited-zone-presentation) · [B1.1 integration record](LimitedZoneCounterVisualPlan.md#implementation-record-2026-11-18)

This is the reusable workflow for adding the established **B1.1 description pocket** to another Limited Zone. It documents the process used on 2026-11-18, checked against the current rendering, layout and authoring source. This documentation pass did not change a scene, asset or runtime behavior.

## Meaning of a future request

A request to add the description part/pocket to an identified Limited Zone means:

- Extend its stone body with the B1.1 pocket and one continuous double rim/glowing outline.
- Put `current/max ⓘ` and the optional next-level line inside it, centered vertically as a group.
- Prefer the right side at the body's vertical center. On irregular/dense zones, use the nearest clear right-side boundary segment and shift vertically as needed.
- Connect the existing Limited Zone tooltip to the entire pocket. Keep the normal appearance when hovered.
- Preserve the zone's original body, member nodes, limits, allocation rules and save identifiers.

Use the existing provider's descriptions unless the owner also supplies a content change. A pocket request does not specify new gameplay rules or a literal copy of the example text in the generated concept.

## Start from an existing analogue

Use the [B1.1 normal reference](../../output/LimitedZone/TextConcepts-20261118/B1-Hover/B1-1-inline-info.png), left half only, and an already authored MainScene zone as the analogue. Reuse:

| Existing element | Responsibility |
| --- | --- |
| [LimitedZoneStoneVisual](../../Assets/Scripts/Visual/SkillTree/LimitedZoneStoneVisual.cs) | Samples the authored contour and sizes the existing stone quad |
| [LimitedZoneStone material](../../Assets/Materials/LimitedZoneStone.mat) and [shader](../../Assets/Shaders/LimitedZoneStone.shader) | Fill strata, both rim bands, available/full contour colors |
| [LimitedZoneCounter prefab](../../Assets/Prefabs/UI/LimitedZoneCounter.prefab) | Centered TMP rows and one transparent pocket hit target |
| [LimitedZoneVisual](../../Assets/Scripts/Visual/SkillTree/LimitedZoneVisual.cs) | Count, next-level visibility and owned-tooltip refresh |
| [LimitedZone](../../Assets/Scripts/SkillTree/LimitedZone.cs) | Existing rules and dynamic tooltip content |
| [RubikFont](../../Assets/Sprites/Fonts/RubikFont.asset) | Already contains the real U+24D8 information glyph |

There is no need to generate a new background image, icon or font for another pocket.

## 1. Inspect the selected zone and take fresh geometry

Use the [live Editor workflow](UnityEditorOperations.md) with the project explicitly targeted. Inspect the actual open scene, including unsaved edits. Record the intended target and leave unrelated objects/edits intact.

Read the **original body source**: the root SpriteRenderer or root SpriteShape. An existing `CounterOutline` is the combined body-plus-pocket visual, so using it as the original body would add a second extension. When updating an existing pocket, update its current authored child and content instance.

Collect the target's transform, source bounds/control points, local Canvas and its scale, current label/tooltip references, and fixed/level-based mode. Also collect nearby node artwork and connections:

- Node clearance must include the actual `NodeVisual.border` renderer extents. Collider-only radii can understate the visible stone rim.
- Include every authored connection segment that can approach the candidate pocket. The text face is checked against the complete segment, including portions inside the original body.
- Keep data in one coordinate frame. The offline helper uses world XY; the authored spline is stored in the owning zone's local frame.

The historical exporter produced this shape of data:

| Field | Required data |
| --- | --- |
| `zones[]` | Target identity/name, current `x/y`, source type and original body geometry |
| Rectangle geometry | `minx/miny/maxx/maxy` for an unrotated body |
| Spline geometry | `points[{x,y,mode}]`; include/sample tangents for curves |
| `nodes[]` | `{id,x,y,radius}`, using artwork-aware world radius |
| `edges[]` | `{ax,ay,bx,by}` connection endpoints |
| Optional `nodes-art.json` | Same node array with artwork-aware radii, replacing collider-only data |

Export into the current task's output folder. Entity IDs and old name/position matches are snapshot identifiers, not persistent game IDs; refresh/re-resolve them after scene changes. The old `before.json` and `placements.json` are historical evidence, not inputs for a new zone.

For a rotated rectangle, derive corners from its local sprite bounds and transform them; an axis-aligned world bounding box is not its body. For curved splines, preserve/sample the curves rather than silently replacing them with straight edges.

## 2. Choose the pocket position and dimensions

Try the right-hand boundary at the original body's vertical center first. On an irregular shape, examine a clear right-facing segment near that height; the global rightmost bounding-box point can be a poor attachment.

Use a compact calm face with room for the longest actual count, the information glyph, padding and any next-level line. Keep the existing fixed font sizes/proportions as the starting point. Fit both rows when a level threshold exists. If space is tight, shift along the right boundary or adjust the pocket/label size together; keep text and the hit target clear of node art and links.

The offline construction uses a horizontal slice through the body at several heights around the candidate. Its right edge establishes the attachment; a chamfered ear overlaps slightly into the body. The 2026-11-18 starting geometry, in tree units at scale 1, was:

| Parameter | Starting value |
| --- | --- |
| Ear half-height | 0.30 |
| Shoulder offset | 0.09 |
| Ear reach beyond the attachment | 0.92 |
| Outer corner cut | 0.10 |
| Overlap into the original body | 0.18 |
| Pocket center beyond the attachment | 0.52 |
| Authored content/hit rectangle | 0.70 × 0.42 |
| Conservative text-face rectangle used by the search | 0.62 × 0.30 |

These are source-recorded starting values for the original batch, not fixed dimensions for all future zones. The old batch had additional per-zone size adjustments. A manually fitted pocket is valid if it preserves the established appearance and clears the surrounding geometry.

Perform two distinct clearance checks:

1. Check the **whole text face** against actual node art and every complete nearby connection. Include line thickness and enough visual breathing room.
2. Check the **newly added stone** against external node art and previously exposed connection portions. A connection already contained in the old slab/rim is not a new stone-border obstruction; it still counts in the text-face check. Do not treat the internal polygon-union join as a visible rim.

Account for the shader's outward extent, not just the polygon boundary. With the material values inspected on 2026-11-18, the nominal outer luminous edge is:

```text
InnerWidth / 2 + OuterWidth + lineStart + OutlineWidth
0.045 / 2 + 0.10 + 0.010 + 0.0117 = 0.1442 tree units
```

Allow additional anti-aliasing/visual spacing and inspect Bloom at game scale. Re-read these settings if they change. The old search's numeric gap thresholds and 0.12 old-body buffer were placement heuristics; they are not a guarantee of full rendered-border clearance for another material or scene.

## 3. Build one joined contour

Form the **polygon union** of the original body and the overlapping chamfered ear. Preserve the rest of the original outline. The result must be one closed polygon with no holes, duplicate/zero-length edges or self-intersections. Do not place an independently framed rectangle on top: it would retain an internal seam and duplicate glow.

For an unrotated rectangular source, preserve the body's original bounds and the current fallback corner cut, `min(0.08, min(width,height) × 0.1)`, in tree units. Keep the same material-space origin so the body texture does not shift or stretch.

Author the result through the Editor:

1. Create or update an identity child `CounterOutline` under the target zone.
2. Use a SpriteShapeController as the stored outline. Disable both that controller and its SpriteShapeRenderer; it supplies points only.
3. Convert each world point with the owning zone's `InverseTransformPoint`.
4. Clear the spline, set it open, append the ordered points, then close it. Use Linear tangent mode for the polygonal result. This construction order avoids the closed-spline neighbor-distance error encountered at short union shoulders.
5. Assign that controller to `LimitedZoneStoneVisual.outlineSource`. Retain the original root body source and the existing `stoneRenderer`; the component manages original-renderer hiding separately.
6. Confirm the **sampled** outline fits the current 128-point shader limit. Curve subdivision can use more points than the control-point count. The existing quad bounds calculation includes the extension and currently adds 0.28 tree units of padding.

Only the existing stone quad renders. Its shader derives fill, both rims and the luminous outline from this one contour, giving the seamless B1 join.

## 4. Fit and connect the existing counter prefab

Instantiate one `LimitedZoneCounter` under the target's existing local Canvas. Preserve XY scale compensation for a nonuniformly scaled zone. To author from a desired world font em:

```text
world UI scale = desired world em / CountRow.fontSize
local X/Y scale = world UI scale / parent Canvas.lossyScale.X/Y
RectTransform.sizeDelta = desired world face size / world UI scale
```

Keep the prefab's single-line `count/max ⓘ`, TMP Geometry/Midline alignment, fixed font size and centered VerticalLayoutGroup. The glyph is centered through its font metrics. When there is no next threshold, hide the next-level object so the remaining row centers vertically alone.

Wire serialized references:

| Component | Reference |
| --- | --- |
| `LimitedZoneStoneVisual.outlineSource` | Target's authored `CounterOutline` |
| `LimitedZoneVisual.limitedZone` | Target LimitedZone |
| `LimitedZoneVisual.text / nextLimitText` | New prefab's CountRow / NextLevelRow TMP labels |
| `LimitedZoneVisual.tooltipPointerHandler / tooltipUI` | New prefab's handler / existing TooltipUI |
| `TooltipPointerHandler.tooltipSource / tooltipUI` | Target LimitedZone / existing TooltipUI |
| `TooltipPointerHandler.canvasTarget` | SkillTree |

Keep one transparent Image as the whole-pocket raycast target, with content labels' raycasts disabled. Its hit rectangle must fit the usable pocket face without covering a nearby node. Retire the old counter's active input/labels so it cannot duplicate the new owner. Use `LimitedZoneVisual.Refresh()` for the preview/current values.

Reuse the existing dynamic tooltip provider, skin, delay and pinning behavior. This visual wiring needs no new TooltipDescriptionData or glossary registration. If the owner separately requests new description assets/content, follow the corresponding tooltip/localization authoring rules.

## 5. Verify and save the scoped result

Use one relevant game-scale view of the affected zone. Check the joined shoulders, body texture, rim continuity, right-side position, readable count/ⓘ alignment, optional level row, and clearance from node art/connections. Check the actual target's raycasts across the pocket and confirm it uses the intended provider.

If runtime code changed, check current compilation before visual capture. Distinguish an Edit Mode preview, direct raycast and actual tooltip popup check; none proves the others. Existing historical verification limits remain in the [integration record](LimitedZoneCounterVisualPlan.md#verification-performed-and-limits).

Save the intended prefab/scene changes through the Editor, preserving unrelated ongoing edits. Record the target, chosen placement/offset, relevant screenshot and checks performed. Use the project's minimum verification scope; this workflow does not require a test suite or player build.

## Tool reuse boundary

[Tools/LimitedZone](../../Tools/LimitedZone/README.md) contains the source of the original geometric process:

- `plan_counter_pockets.py` is offline authoring assistance using Shapely. It currently expects linear source splines/unrotated rectangle bounds and includes size overrides keyed to old entity IDs.
- `IntegrateB11.cs` is the **historical eleven-zone migration**, with an exactly-11 guard, MainScene assumption, name/position matching, fixed prototype location and fixed capture views. It skips already-authored counters.

For a new request, adapt a focused authoring operation to the selected zone and fresh data, or author it directly in the Editor. Do not run the historical batch unchanged or assume it can update an existing/new pocket. No general-purpose add-pocket command is currently provided.
