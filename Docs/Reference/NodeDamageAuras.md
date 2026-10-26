# Node damage auras

[Home](../Home.md) · [Skill tree](../Systems/SkillTree.md) · [Magic root reference](ProceduralMagicRootUI.md)

## Visuals and ownership

The owner's selected concepts are Solar Breath for Light and Spiked Rift for
Darkness. They are additional node decorations, independent of modifier power
and the existing NodePowerAura. They do not change modifiers, allocation or saves.

`NodeDamageAuraVisual` lives on the gameplay node prefabs. `NodeVisual` initializes
it and forwards event-driven visual refreshes. Only eligible nodes instantiate
renderers. The aura controller has no Update callback; the shaders animate with
shader time. The Darkness mesh is generated once per visual initialization and
destroyed with its owner.

Light uses a full-rectangle SpriteRenderer and a procedural additive shader:
soft golden corona, irregular short tongues, expanding waves and six shader
motes. Darkness uses a single combined mesh containing 13 short angular tapered
branches, asymmetric forks and a halo. Its additive shader supplies a saturated
purple body, HDR core, glow skirts, painterly tonal patches and a small radial
pulse. Shape and color are inspired by Darkness Absorption; the large per-pixel
UI root segment loops are not reused. Darkness animation is an additional node
presentation rule; the UI absorption root itself is static.

Darkness also has a local-space XY ParticleSystem: three motes per second,
two-to-three-second lifetimes, at most 12 particles, small orbit/noise movement
and a soft diamond-shaped additive material. It plays only on active, presented
nodes. Offscreen simulation uses Pause rather than PauseAndCatchup.
All three orbital velocity axes use TwoConstants mode, with zero ranges on X/Y;
Unity rejects a mixture of Constant and TwoConstants orbital axes.

## Classification and state

Auto classification uses the node's authored `Modifiers` list. An ordinary
`BaseModifier` contributes Light or Darkness identity only when its container
has the exact LightDamage or DarknessDamage stat, an Added/Increased/More type,
and a positive value. Damage penalties, resistance, mitigation and absorption do
not match. Runtime gems and conditional/conversion special modifiers are not
automatically classified. Their visual identity can be authored with the
controller's Auto / None / Light / Darkness / Both override.

Modifier classification is cached. `RefreshContent()` clears the classification
cache and rebuilds the receiving controller after explicit authored-content,
override or prefab-reference changes. Ordinary power/activity notifications do
not rescan the modifier list. A stable SaveId hash supplies each node's seed.

Active nodes use full brightness and animation. Presented inactive nodes use
0.22 brightness, a static shader phase and no Darkness particles. Both-type nodes
multiply each aura's brightness by 0.65. Queue membership does not activate an
aura. These are presentation settings, not changes to node activity rules.

`SkillTreeFogOfWarController.NodePresentationState` initializes the aura before
collecting child renderers. Aura-owned renderers are excluded from generic
enabled-state restoration. Fog forwards visibility to the owner; hiding disables
its renderers and stops/clears particles. This keeps later activation and content
refreshes from bypassing fog or restoring stale renderer states.

## Authoring

- Controller: `Assets/Scripts/Visual/SkillTree/NodeDamageAuraVisual.cs`.
- Classifier: `Assets/Scripts/Visual/SkillTree/NodeDamageAuraClassifier.cs`.
- Geometry: `Assets/Scripts/Visual/SkillTree/NodeDarknessAuraMeshBuilder.cs`.
- Shaders: `Assets/Shaders/SkillTreeNodeLightAura.shader`,
  `SkillTreeNodeDarknessAura.shader`, `SkillTreeNodeAuraParticle.shader`.
- Shared materials: `Assets/Materials/NodeDamageAuras/LightAura.mat`,
  `DarknessAura.mat`, `DarknessMotes.mat`.
- Visual prefabs: `Assets/Prefabs/Visual/NodeLightDamageAura.prefab` and
  `NodeDarknessDamageAura.prefab`.
- Full-rectangle support sprite: `Assets/Sprites/NodeDamageAuras/AuraQuad.png`.

The explicit **Tools > Visual > Node Damage Auras > Configure Project** command
creates/configures these assets and controller references on Small, Big, Special,
Socket, Infinite, Harm and Travel node prefabs. It preserves other prefab fields
and does not save MainScene or unrelated dirty assets. It sets the generated
visual defaults; it is not called automatically at startup.

Tune shared material Intensity and Animation Speed, initially 0.9 and 1.05.
Darkness materials also expose body/core HDR colors and painterly controls.
Edit the particle child on the Darkness visual prefab to tune motes.

Sizing uses the border sprite's bounds and relative transforms. Light's shader
frame radius is 0.303 in normalized coordinates. Darkness geometry uses a frame
radius of one. Aura renderers use the border's sorting layer and order minus ten;
particles use order minus nine, keeping both behind the icon and frame. Generated
prefabs use the Node GameObject layer for the SkillTreeCamera culling mask.
Bounds include the halo, glow skirts and maximum shader deformation.

Materials are shared; event-driven per-renderer parameters use reusable
MaterialPropertyBlocks, following the existing power visual. This does not imply
SRP batching or a measured performance improvement. The active SkillTreeCamera
HDR/post-processing and scene Bloom are reused.

## Verification record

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
