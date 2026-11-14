# Unit shape rendering

[Home](../Home.md) · [Project map](../ProjectMap.md)

Source-reviewed **2026-09-29**. Source:
`Assets/Shaders/UnitShapeSdf.shader` and
`Assets/Scripts/Visual/UnitVisual/UnitShapeView.cs`.

## Painterly color

For the proposed ailment application/presence layer, see the
[ailment visual integration plan](AilmentVisualPlan.md). It reuses this style and
shape math. The subsequent [implementation record](AilmentVisualRendering.md)
describes the new layer and its verification limits.

The [8B procedural death module](UnitDeathVisualPlan.md) copies effective shader
appearance into independent playback after the live unit is disabled. Its separate
surface and ribbon shaders reuse the painterly functions and source paint settings.

`SkillTree/Unit Shape SDF` uses stepped glow/core energy and broad, angular
procedural patches. The patch pattern uses sheared, warped triangular cells in
shape-local coordinates; it follows the shape's rotation and mirroring without
scrolling with time. Existing pulse and contour animation still run.

Material controls in **Painterly Color**:

| Control | Default | Effect |
| --- | --- | --- |
| Paint Strength | 1 | Blend with the previous smooth shading; 0 restores it |
| Paint Tonal Steps | 5 | Rounded to an integer; fewer steps give stronger bands |
| Paint Patch Size | 0.14 | Larger values produce larger patches in local shape coordinates |
| Paint Patch Variation | 0.65 | Brightness differences between patches; 0 leaves only tonal bands |

Steps are logarithmic energy intervals, not a fixed total palette size. Glow and
core energies are rounded separately before mixing their authored colors; HDR
values above one remain available. The translucent halo is also stepped so its
alpha does not reintroduce a smooth gradient. Fill and geometric coverage keep
their original calculations, including SDF edge antialiasing and quad-edge fade.
Post-processing bloom can still soften the result.

These controls belong to the material. `UnitShapeView` continues to supply its
existing per-unit colors, shape and stat bindings through a property block; it
does not override the painterly controls. Existing materials inherit the shader
defaults until explicit values are saved. Set Paint Strength to 0 on a material
to disable the effect for its units.

## Lethal-strike UI projectiles

The **2026-10-29** lethal-strike presentation uses five prefab-authored projectiles
with a MeshRenderer Quad head, a native TrailRenderer and a small backward-spark
ParticleSystem, controlled by `LethalStrikeProjectileView`.
An authored orthographic Camera renders these effects into an assigned RenderTexture,
shown by a stock RawImage in `LethalStrikeMiniGame.prefab`. C# changes positions,
playback and shader properties; it does not draw UI meshes or create the static
effect hierarchy at runtime. The target and recovery UI use stock Image sprites,
including `Assets/Sprites/Hits/Ring.png` and the generated silhouette
`Assets/Sprites/UI/MiniGames/LethalStrikeShield.png`.

The directional head and historical trail are separate effects:

- `Assets/Shaders/LethalStrikeProjectile.shader` renders a curved red energy lance
  with animated flow along its supplied travel direction, using
  `Assets/Resources/Visual/MiniGames/LethalStrikeProjectile.mat`.
  The generated `Assets/Sprites/UI/MiniGames/LethalStrikeProjectileMask.png` alpha
  owns its sharp nose, curved flanks and deep open rear cutout. Both the head and
  spark materials reference it in `_MainTex`; `_Direction` rotates its sampling.
  The shader supplies internal energy and painterly color, not the contour.
  Generation prompts and scoped render verification are recorded in the
  [mini-game contract](../Systems/BattleMiniGames.md#projectile-silhouette-generation).
- `Assets/Resources/Visual/MiniGames/LethalStrikeTrail.mat` uses
  `Assets/Shaders/LethalStrikeTrail.shader` on the native TrailRenderer. The
  material exposes geometric irregularity, flow speed and the shared paint controls.
- The few backward sparks remain a native ParticleSystem; they do not substitute
  for the head object or the TrailRenderer.
- `Assets/Resources/Visual/MiniGames/LethalStrikeProjectiles.renderTexture` is the
  authored UI effect target.

The effect stage compensates for its parent's lossy scale so its world scale stays
one. Its orthographic Camera size is `viewportHeight * 0.005`, independent of Canvas
scale. The presentation has authored scale 1.2, while each projectile's scale is
1.5. The TrailRenderer uses a separately authored width of 0.0825 world units,
about 8.25 local UI units before presentation scaling, with lifetime 0.22 seconds
and shader geometry jitter 0.006 before projectile scale.
The previous unscaled 0.18-world-unit trail became a thick beam under MainScene's
approximately 0.009259 Canvas scale. An overlay-only preview with a much larger
Canvas scale concealed that mismatch.

Layer 31, `MiniGameVfx`, is dedicated to effect renderers and their Camera. The
effect Camera renders only that layer; BattleCamera and SkillTreeCamera exclude
it. The stage's large local Z offset alone is insufficient isolation: Canvas scale
can place it within a scene Camera's clip range. Verify the actual Screen Space
Camera configuration and culling masks when changing these effects.

The TrailRenderer retains its world-space path samples, and reflection neither
rotates that history nor clears it. The head leaves toward its incoming side at
65 degrees from vertical, separating its return path from incoming shots. Old
samples fade naturally and new samples follow the changed motion. The
trail shader adds mild world-space vertex jitter and red color/flow variation to
that native path. It does not turn the path around with the head. Hiding sets
`emitting` false without erasing history; reset/disable clears the owned effects.
At the start of a new shot, clearing and seeding occur after moving the emitter
to its spawn position so the trail cannot bridge from the old position.
Only the spark emitter rotates backward and the head shader receives a new
`_Direction`. Real and feint approaches use the same appearance. Head and trail
shader clocks and spark simulation use unscaled time. Native TrailRenderer aging
uses Unity time; the combat tick pause leaves global time scale unchanged, so
the trail still ages during lethal strikes. Stable slot seeds do not consume
additional gameplay randomness, and renderer property blocks avoid per-projectile
material copies.

Head and trail materials follow the shared painterly rules above: angular patches,
stepped red energy and spatial alpha before smooth lifetime opacity. The current
edge-contact timing and editable layout are described in the
[mini-game contract](../Systems/BattleMiniGames.md#enemy-lethal-strikes-2026-10-29).
The superseded custom `LethalStrikeMiniGameGraphic` and
`LethalStrikeProjectileGraphic` presentation is no longer the authoring pattern.

Historical triangle/scale/culling verification on 2026-10-30: Unity compilation
completed without errors. A scoped Play Mode scene reproduced MainScene's Screen
Space Camera Canvas setup with orthographic size 5, reference resolution 1920x1080
and parent lossy scale approximately 0.009259. The effect stage stayed at world
scale `(1, 1, 1)` and the authored 0.055-world-unit trail projected to 5.5 UI units.
The directional triangles and thin trails were rendered and inspected; ShaderUtil
returned no messages for either projectile shader. Layer 31 was saved as
`MiniGameVfx`, and restored MainScene's BattleCamera and SkillTreeCamera both
excluded it. The saved trail lifetime is 0.22 seconds. The timing check accepted
input at `CenterAt + 0.04` with head opacity 1 and did not fail before the center.
Original scene/play-start/background settings were restored and the temporary
preview asset removed. No test files, test suites, full campaign or player build
were added or run. The earlier overlay preview does not substitute for this
camera/scale configuration.

Historical MeshRenderer/TrailRenderer verification on 2026-10-30: Unity compilation passed, and the final
MeshRenderer head/TrailRenderer/spark prefab was rendered and inspected. ShaderUtil
returned no messages for either projectile shader. An edge click preserved all
22 existing native trail positions with zero sampled drift and zero renderer
rotation change; one new position was appended. A later spawn-only fix cleared
and seeded the trail after moving its emitter, and the final render was inspected
again. The missed head reached the target center, and the feint remained stationary
through its smooth fade. Original editor scene/start-scene/background settings
were restored and the temporary preview assets removed. No player build was run.

Historical native-particle/prefab verification on 2026-10-29: Unity compilation
completed without errors. The authored prefab had five native projectile slots
and Rubik text; a capture after Canvas layout settled confirmed the red head and
native trail rendered through the assigned Camera and RenderTexture. Across a
reflection, 24 existing world-space trail particles retained their positions with
maximum sampled drift of zero. A contact-time check placed the head 47.999996
units from a radius-48 target, and input just after contact was accepted.
ShaderUtil returned no messages for either the head or WispGlow trail shader after
native GPU rendering. The original scene, play-start scene and background settings
were restored, and temporary preview/capture assets were removed. MainScene retains
its configured authored dimmer reference and owner-edited chance of 1. A guarded
cleanup normalized only byte-identical generated Texture2D IDs against the
pre-authoring backup; `git diff --check` passed. Earlier
custom-quad checks remain historical and do not substitute for these replacement
checks. No full campaign, repeated fatal-hit check or player build is claimed.

## Barrier styling

Added on **2026-09-30** in `Assets/Shaders/BarrierRingsSdf.shader`.
The barrier uses the same shared `PainterlyColor.hlsl` functions and four material
controls/defaults listed above. Its Patch Size control permits values down to
**0.001** (other shaders
retain their existing ranges). After accumulating its active and inactive ring
layers, it quantizes color brightness and alpha using a single shape-local patch
sample. RGB channels scale together to preserve the authored hue; quad-edge fade
is applied afterward. Charge counts, segment layout and break animation retain
their original calculations. Paint Strength 0 bypasses the filter entirely.

`BarrierRingView` does not override these four material properties. Its generated
fallback material also inherits the shader defaults. Change the controls on the
renderer material, or assign a saved material to the view for persistent tuning.

Verification: Unity 6000.4.6f1 imported and rendered the shader with no ShaderUtil
messages. An isolated side-by-side render with Paint Strength 0 and 1 confirmed
the stepped color/alpha and angular patches. Temporary preview objects were
removed. No gameplay test or build was run.

### Temporary barrier segments

`BarrierRingView` draws temporary barrier charges in outermost slots using
green-teal active and glow colors. The view exposes both colors and a temporary
charge preview count. A spent temporary segment goes transparent immediately.
The view keeps its slot through the DOTween break rotation, then compacts the
layout. Repeated losses retarget the rotation from its displayed position.
A new temporary grant, clearing remaining temporary charges, or a change to the
regular maximum rebuilds the layout immediately. If both pools exceed the renderer's
32 slots, the view reserves slots for temporary charges first.
See [barrier charges](../Systems/DefencesAndResources.md#barrier-charges).

## Hit-effect styling

Implemented on 2026-09-29. `Assets/Shaders/PainterlyColor.hlsl` holds the shared
patch and logarithmic energy functions used by the unit shader and both hit paths
under `Assets/Shaders/AttacksVFX`:

- `HammerShockwaveMasked.shader` samples two masks and animated noise, mixes
  damage-dependent layer colors, and outputs alpha-blended color. Each layer's
  color and spatial alpha are stylized using its deformed mask UV, before the
  existing lifetime fade. Its material has the same four Paint controls as units.
- `SwordHit.vfx`, `HammerHit.vfx`, and `StaffHit.vfx` contain respectively 7, 6,
  and 9 output contexts, migrated to Shader Graph outputs through Unity's VFX API.
  All use `PainterlyHit.shadergraph`, a URP unlit graph with Support VFX Graph.
  The graph processes texture RGB and alpha before multiplying explicit VFX
  `color` and `alpha` attribute inputs (`_ParticleTint`, `_ParticleOpacity`).
  Get Attribute operators connect these inputs on every output; do not replace
  them with mesh Vertex Color, which is white for these planar primitives.
  This retains damage tint and lifetime fading. Patch coordinates
  follow particle UVs. Each output exposes the same four Paint inputs; set
  `_PaintStrength` to 0 to disable the processing for that output.

Original texture bindings and Alpha/Additive blend choices are retained.
Additive particles can still combine into brighter colors; this is per-particle
styling, not quantization of the final composited frame. The graph uses the shared
`ParticleTint_float` HLSL function to apply the VFX attributes after stylization.
It does not affect cameras/UI.

`UnitVisualHitEffectController` supplies damage-presence flags and
`DominantBaseDamageType` to the spawned Visual Effects and passes the dominant
type to `ProceduralShockwavePlayer`. Those inputs and the controller are unchanged.

## Unit idle breathing

`UnitVisualIdleBreathingController` scales `VisualParent/Visual/Body` in the
shared `Assets/Prefabs/Unit.prefab`. The player and enemy variants inherit this
binding. `Body` holds `UnitShapeView` and its renderer, so surface effects attached
to the shape follow the breathing motion. Hit reactions scale the parent `Visual`
independently. The weapon, HUD, barrier and `WispOrbit` are outside `Body`.

## Wisp paint, trails and motion

`WispOrbitVisual` exposes separate Steel, Ash, Frost and Storm settings on
`VisualParent/Visual/WispOrbit`. `UnitShapeView` supplies Wisp counts through its
serialized reference to that component. Each group contains motion ranges,
trail lifetime/width/intensity
and four Paint controls shared by that type's sprite and trail. Property blocks
override `WispGlow.mat`, so edit these component settings rather than a runtime
material. Patch Size supports values down to 0.001.

`WispGlow.shader` uses the shared painterly functions on HDR color and spatial
alpha. Trail mode generates a thematic cross-section without a texture: a sharp
Steel blade, animated Ash flame edges, a Frost ribbon and a thin Storm core.
Lifetime alpha fades after quantization. Existing per-type colors remain intact.

Defaults: Steel travels uniformly at 210 degrees/second with a 0.22-second tapered
trail; Ash orbits at 55 with size/brightness pulsation and a 0.45-second flame
trail; Frost orbits at 25 with slow radius modulation and a 0.8-second trail;
Storm travels along straight legs between alternating inner/outer radius targets,
with jittered corners roughly every 0.085 seconds and a 0.32-second trail.
Speed/radius variation uses cosmetic randomness independent of gameplay RNG.
The one-time style migration preserves existing radius, size and colors while
assigning thematic motion defaults. Subsequent Inspector changes are retained.
Trails are transient children, follow unit visibility and are destroyed with wisps.

Storm trajectory is authored in the separate **Storm Trajectory** group on the
same component. Turn Duration and Angle Offset specify random min/max ranges
(X/Y, seconds/degrees). Radius Pattern selects alternating inner/outer corners,
random inward/outward corners, or a fixed radius offset. Radius Excursion defines
the amplitude and per-wisp spread; Excursion Multiplier defines its per-corner
min/max factor. Fixed Radius Offset applies only to Fixed mode. Travel Progress
is a normalized curve controlling movement along each leg (linear by default).
Orbit Radius and Orbit Speed remain in Storm Wisp. Storm does not use the shared
Flutter fields; the old amplitude and corner settings are migrated once into
Storm Trajectory to preserve authored values. Corner duration has a 0.02-second
minimum to bound cosmetic updates. No additional visual verification was run
for this Inspector change, per the owner's request.

## Verification record

Idle breathing (2026-11-13): In Unity Edit Mode, the player and enemy prefab
variants reached the authored inhale scale on `Body` and restored its base
scale when the tween was disposed. The other prefab transforms retained their
world matrices. The `MainScene` player inherited the `Body` binding and its
status icon root was outside `Body`.

Wisp update (2026-10-01): Unity loaded the revised C# and reported no shader
compiler messages. An isolated preview confirmed sprite colors and generated
trail geometry, but did not display the trails; in-game appearance and motion
remain unverified. Further visual checks are left to the owner as requested.

The initial unit shader revision failed D3D11 compilation because `triangle` was
used as a variable name. It was renamed to `triangleIndex`.

During the hit-effect implementation, Unity CLI was found outside the sandbox's
PATH and connected to Unity 6000.4.6f1. All three VFX assets were imported; Unity
ShaderUtil reported no messages for the unit shader, wave shader or particle
Shader Graph. Source comparison confirmed output counts, per-output block counts
and the texture GUID multisets were retained. No new shader errors were captured
during import/preview; tooling did report a command timeout and a temporary
serialized-object assertion during migration, so the console was not globally
error-free.

An isolated camera preview rendered the wave, but GPU particles remained culled
in that preview. Full in-game appearance, timing and color combinations remain
unverified. Temporary preview objects were cleaned up. No tests or build ran.

Color follow-up: the initial particle graph used mesh Vertex Color, and generated
VFX code supplied constant white instead of particle tint/alpha. Replaced that
input with explicit current-attribute connections on all 22 outputs. Unity
regenerated 7/6/9 output shaders. Inspected generated code confirms the final
color and alpha attributes, after output blocks, feed the fragment properties
and multiply the stylized texture. Shader Graph compilation reported no messages;
the in-game visual result still requires confirmation.
