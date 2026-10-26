# Node auras

[Home](../Home.md) · [Skill tree](../Systems/SkillTree.md)

## Manual authoring

On the required node, open **Node Damage Aura Visual** in the Inspector:

1. Enable **Has Aura**.
2. Choose **Aura Type: Light or Darkness**.
3. Adjust **Aura Size** for this node if needed.

Every node prefab defaults to Has Aura off. Modifiers, damage values, icons,
node power and gems never enable or select an aura. Nothing is assigned to
individual scene nodes automatically. The former classifier and generated
Darkness spike mesh have been removed.

MainScene was explicitly authored on 2026-10-26 at the owner's request: auras
are enabled on 19 Big nodes, comprising 10 Light and 9 Darkness nodes. Selection
used positive ordinary Added/Increased modifiers for the corresponding damage
stat. Two nodes pair a positive bonus with a negative opposite-type modifier;
their aura follows the positive bonus. Other nodes remain without an enabled
aura. These are saved manual scene overrides, not runtime modifier detection.
Editor readback found no mismatches and confirmed the scene was saved.

`NodeDamageAuraVisual` retains hidden references to the shared visual prefabs.
`NodeVisual` initializes it and forwards event-driven state changes. Changing
manual fields on an initialized owner in the Inspector rebuilds its visual in
an Editor delay callback, outside serialization. Runtime callers can use
`SetAura(bool, NodeDamageAuraType)`, `SetAuraSize(float)` and `RefreshContent()`.
The controller has no permanent Update callback. DOTween owns the short size
transition, following the project's existing node and visual tween patterns.

## Appearance and size

Both styles use a full-rectangle SpriteRenderer and additive HDR shading. Light
retains Solar Breath: a soft golden corona, short irregular light folds,
expanding waves and shader motes. Its default footprint is now smaller.
Darkness is a soft violet veil with drifting smoky folds, dark gaps, contracting
broken arcs, subtle flicker and flying purple motes. It has no tentacle or spike
geometry. The existing scene HDR and Bloom are reused.

Global footprint controls are on the shared materials:

- `Assets/Materials/NodeDamageAuras/LightAura.mat`: **Aura Spread**, default 0.65.
- `Assets/Materials/NodeDamageAuras/DarknessAura.mat`: **Aura Spread**, default 0.72.

Lower Aura Spread reduces the distance the effect extends beyond the node
frame. It does not move the inner edge under the icon. Aura Size multiplies
this spread for one node. Brightness and motion speed remain available as
Intensity and Animation Speed, initially 0.9 and 1.05.

## Allocation and visibility

Allocation, rather than combat activity, determines the aura state:

| State | Brightness | Relative spread | Motion |
| --- | --- | --- | --- |
| Unallocated | 0.22 | 0.70 | Animated |
| Allocated | 1 | 1 | Animated |
| Hidden by fog or disabled | Not rendered | Not rendered | Particles stopped and cleared |

Unallocated Brightness and Unallocated Size are adjustable per owner. The shader
always receives Animation Weight 1 for presented auras, including unallocated
nodes. Darkness motes play on allocated nodes; the smoky aura itself remains
animated before allocation. Existing NodePowerAura remains independently owned.

Allocation and refunds blend the displayed spread with DOTween **InOutSine** over **Size
Transition Duration**, default 0.35 seconds. A rapid reversal starts from the
currently displayed size; repeated refreshes with the same target do not restart
the transition. Initial creation, content rebuilds and Edit Mode snap directly to
the correct size. Hidden or disabled owners kill the tween and settle to the
latest target. A duration of zero restores immediate size changes. Brightness
and particle playback still follow allocation immediately. The transition uses
DOTween's normal scaled update, matching the aura shaders and existing node
color animation. Retargeting kills the previous tween without completing it;
destruction also kills it through the explicit owner cleanup and GameObject link.

Sizing uses the border sprite's bounds and relative transforms. Both shaders
use a node-frame radius of 0.303 in normalized quad coordinates. Their radial
mapping scales only the distance outside that radius. The fixed quad bounds
include the largest supported aura extent. Sorting uses the border's layer,
with aura order minus ten and motes order minus nine.

Fog initializes owners before collecting child renderers and excludes managed
renderers from its generic enabled-state snapshot. It forwards visibility to
the owner, including when Has Aura is enabled later while a node is hidden.

## Darkness motes

The local XY ParticleSystem emits three motes per second, with two-to-three-second
lifetimes, a maximum of 12, slow orbit/noise movement and a soft diamond material.
All orbital axes use TwoConstants mode, with zero X/Y ranges. Offscreen simulation
uses Pause, avoiding catch-up. The child scale of 0.1515 compensates for the quad
root's coordinate system, keeping particle settings in frame-radius units.

## Assets and maintenance

- Controller and enums: `Assets/Scripts/Visual/SkillTree/NodeDamageAuraVisual.cs`
  and `NodeDamageAuraTypes.cs`.
- Shaders: `Assets/Shaders/SkillTreeNodeLightAura.shader`,
  `SkillTreeNodeDarknessAura.shader`, `SkillTreeNodeAuraParticle.shader`.
- Shared materials: `Assets/Materials/NodeDamageAuras`.
- Visual prefabs: `Assets/Prefabs/Visual/NodeLightDamageAura.prefab` and
  `NodeDarknessDamageAura.prefab`.
- Support sprite: `Assets/Sprites/NodeDamageAuras/AuraQuad.png`.

**Tools > Visual > Node Damage Auras > Configure Project** configures the shared
visual assets and prefab references on Small, Big, Special, Socket, Infinite,
Harm and Travel nodes. It preserves manual checkbox/type choices, never infers
aura identity and does not save MainScene. Running it intentionally restores
shared visual defaults. Materials are shared; per-owner parameters use reusable
MaterialPropertyBlocks. No batching or performance improvement is assumed.

## Current verification

The DOTween revision compiled with zero errors/warnings on 2026-10-26. A temporary
Light owner in Play Mode was inspected using DOTween's Goto/Complete controls:
the 0.35-second growth midpoint was 0.85 from an initial 0.7; refund started at
the same 0.85, passed through 0.775 and completed at 0.7. A repeated refresh kept
the same tween, completion cleared the handle, and hiding killed the tween and
disabled the renderers. The temporary owner was destroyed after inspection.

The earlier coroutine size transition was verified on 2026-10-26 with a temporary Light owner in
Play Mode. Its shader spread moved from 0.7 to 1 and returned to 0.7; repeated
state refreshes did not prevent completion. Retargeting changed the displayed
value by only 0.000110 on that frame, and the coroutine reference was null after
completion. The temporary node was removed. The final C# compilation reported
zero errors/warnings and the running Editor confirmed compilationFailed false.
This historical check predates the replacement with DOTween.

The manual-authoring and radial Darkness revision was checked on 2026-10-26:

- Unity CLI recompile completed with zero errors and warnings. ShaderUtil had
  no messages for either aura shader or the particle shader after rendering.
- Play Mode frame advancement was confirmed. Before creating temporary samples,
  the loaded scene had zero enabled manual auras and zero aura renderers; damage
  modifiers no longer selected visuals.
- Four temporary SmallNode samples demonstrated Light/Darkness in allocated and
  unallocated states. The latter supplied Visibility 0.22, StateScale 0.7 and
  AnimationWeight 1; allocated samples supplied 1 for all three values.
- The [state comparison](../../output/NodeDamageAuras/manual-states.png) was
  inspected with the real frame/icons and scene Bloom. Allocated samples are
  above unallocated samples. Darkness uses only a SpriteRenderer, with no old
  mesh renderer or protruding geometry.
- Switching Has Aura off removed managed renderers. Re-enabling while hidden
  kept them hidden; revealing restored the moving unallocated aura.
- Temporary objects disappeared after stopping Play Mode, the previous
  background setting was restored, and no individual scene nodes were assigned
  an aura or saved by the authoring commands.

The remaining Console error during inspection was the unrelated Pipeline
message `No command named 'editor status'`, not an aura compilation or runtime
failure. No automated tests, player build or full profiler capture were run.
Results below describe the earlier implementation and are historical.

## Historical first implementation verification


Scoped verification completed on 2026-10-26 in Unity 6000.4.6f1:

- `unity recompile --project-path C:/UnityProjects/SkillTree --format json`
  completed with zero compilation errors and warnings. ShaderUtil returned no
  messages for all three new shaders, including after rendering.
- Play Mode frame advancement was confirmed by the Pipeline `wait_for` command.
  In the loaded runtime state, 31 Light and 26 Darkness owners initialized,
  creating 31 Light renderers and 52 Darkness renderers including particle
  renderers. No automatically eligible loaded owner remained uninitialized.
  Other node owners created no aura renderers.
- Temporary copies of the actual SmallNode prefab rendered both active effects
  with their real icons, frame and the existing scene HDR/Bloom. The
  [active pair](../../output/NodeDamageAuras/active-pair.png) and
  [pair with NodePowerAura](../../output/NodeDamageAuras/with-power.png) were
  visually inspected. The temporary camera used the source SkillTreeCamera's
  culling mask so the existing 2D light also illuminated the node sprites.
- A sampled Darkness system had six live particles. Owner visibility off
  disabled its renderers, stopped emission and cleared particles; visibility on
  restored rendering and playback. Switching the temporary node inactive set
  shader visibility to 0.22 and animation weight to zero, with no particles.
  Reactivation resumed playback.
- Play Mode was stopped, temporary scene objects disappeared and the original
  run-in-background setting was restored. Captures were moved outside Assets.
  No MainScene save was performed by the authoring/verification commands.
- Final particle verification found and corrected mixed orbital curve modes in
  the generated preset and authoring command. The saved prefab then simulated
  3.5 seconds with eight live particles and no error callbacks. After clearing
  the earlier diagnostic messages, Console reported zero errors and warnings.

The visual checks used temporary node copies and explicit controller visibility
calls. Full allocation/refund and fog-discovery progression were source-reviewed,
not end-to-end playtested. No automated tests, full profiler capture or player
build were run. The existing BL-033/BL-036 performance findings remain open.
