# Limited Zone counter authoring data

`plan_counter_pockets.py` prepares offline authoring data for the approved B1.1
counter extension. It does not write Unity scenes or assets.

For a future zone, follow the [description pocket authoring guide](../../Docs/Reference/LimitedZoneAuthoringGuide.md).
These scripts retain the original batch assumptions: per-entity size overrides
in the Python helper, and exactly eleven placements, MainScene, fixed prototype
and capture locations in `IntegrateB11.cs`. They are historical migration tools,
not a general add-pocket command. Use fresh geometry and a focused Editor
operation for the requested target; do not rerun the old batch unchanged.

Inputs under `output/LimitedZone/B11Integration`:

- `before.json`: read-only Editor export of the eleven zones, all node positions
  and authored connection segments.
- `nodes-art.json`: node radii including the actual `NodeVisual.border` renderer
  extents. If present, this replaces the collider-only radii in the first export.

The script requires Shapely. A local installation for this authoring pass lives at
`output/LimitedZone/B11Integration/python`; that path is added only to this
script's Python module search path. It is not a game dependency.

Run from the project root:

```powershell
python Tools/LimitedZone/plan_counter_pockets.py
```

The output, `placements.json`, uses world XY coordinates. Each entry includes its
zone name/original position, one closed continuous polygon, counter face center
and dimensions, world-space font em size, and clearance diagnostics. The Editor
authoring step converts points into the zone's local coordinate frame.

Rectangles retain their original body bounds and 0.08-tree-unit corner cuts.
Linear SpriteShape body edges remain unchanged. Polygon union joins the new ear
without an internal rim. Candidates prioritize the right edge and the original
body's vertical center, shifting vertically only for obstruction clearance.

Text-face checks include all nearby node art and full connection segments. Added
stone checks include external node art and the previously exposed portions of
connections, allowing 0.1 tree units for its outer rim. Link portions already
inside the original slab/rim are not treated as a newly introduced stone
obstruction. They remain included in the text-face check.

This is geometric authoring assistance, not a replacement for the scoped final
game-view review. No test suite is included.
