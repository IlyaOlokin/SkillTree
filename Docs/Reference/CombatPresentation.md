# Combat body, hands and defence presentation

[Home](../Home.md) · [Combat and effects](../Systems/CombatAndEffects.md) · [Unit rendering](UnitShapeRendering.md)

Implemented 2026-11-18. This is a presentation change; attacks, damage resolution,
block/parry rules and the Dual Wielding threshold retain their existing timing.

## Authored ownership

`Assets/Prefabs/Unit.prefab` owns the shared hierarchy. PlayerUnit and EnemyUnit
inherit it with their existing direction, weapon and renderer references.

```text
VisualParent                 authored size and entrance/exit movement
  AttackPose                 attack anticipation, lunge and deformation
    EvadePose                sideways dodge and lean
      HitPose                hit deformation, wobble and ordinary recoil
        BlockRecoilPose      shield-block recoil
          BarrierVisual
          Visual / Body      existing shape and idle breathing
          WeaponParent / Weapon
          OffHandWeaponParent / OffHandWeapon
          ShieldParent / Shield
```

Each animated transform has one owner. Combat movement does not move the Unit
root or change targeting. Existing shader, ailment and death rendering references
remain on their authored objects. Death can capture the displayed shape before
disable cleanup restores animation poses.

## Attacks and preparation

`UnitVisualAttackAnimationController` listens directly to Attacker's hand-aware
presentation event and progress notifications. Unit.OnAttack continues to request
the existing sound; it no longer starts a duplicate weapon animation.

The preparation window is 0.2 attack progress before the next pending attack:

| Mode | Hand | Preparation begins | Real attack |
| --- | --- | --- | --- |
| Ordinary | Main | 0.8 | 1.0 |
| Dual Wielding | Off | 0.6 | 0.8 |
| Dual Wielding | Main | 0.8 | 1.0 |

Paused DOTween timelines sample preparation from actual progress. The real
presentation event commits the contact pose, then follow-through and recovery.
The offhand has its own transform and tracks, so its recovery can overlap mainhand
preparation. Body contributions from both hands compose on AttackPose. Offhand
sprite, child pose and swing are mirrored from the current main weapon.

External progress changes inside a preparation window catch up from the displayed
pose over 0.04 simulation seconds. Crossing an actual attack goes directly to
contact without replaying a missed windup. Progress reductions relax or seek the
preparation; already-fired extra attacks are excluded from the pending snapshot.
An actual strike takes priority over later preparation updates in the same frame.

Preparation, recovery and defence sequences use BattleTickSystem.SimulationTime,
including combat speed and pause. Freeze and pending lethal-strike resolution
also hold the attack controller's pose and local animation clock. A lethal-strike
cycle consumed without an actual attack does not produce a cosmetic strike.

## Defence and offhand visibility

`UnitVisualDefenceAnimationController` animates a quick alternating sideways/backward evade
relative to the authored combat direction. The defender's `OnEvadePresentation`
starts the dodge and places the attacker's weapon effect on the opposite side
using the direction of that same movement. Successive dodges alternate sides.
The existing `OnEvade` event handles gameplay reactions.

Without Dual Wielding, positive persistent BlockChance displays a resting offhand
shield. OnBlockResolved raises it toward the attacker, then plays a separate
shield impact/flash with a small unit recoil, holds, and returns calmly. The
incoming weapon effect spawns at the shield center at the start of that impact
phase for both blocks and parries. It uses the attack's pre-defence damage colors
even if the shield absorbs all damage. Attacks blocked during the same raise
share its contact point, and a lethal blocked hit releases the pending effect
at the raised position before the defender disappears. A conditional attack-local
block can briefly reveal the shield when its idle chance is zero.

`EnemyUnit.prefab` rotates the child shield sprite 180° so it stays upright
both at rest and when the enemy raises it toward the player.

Dual Wielding shows a copy of the main weapon and hides the shield. Its current
node already supplies the modifier that zeroes block chance; this change adds no
new stat rule. Visibility refreshes after stat recalculation and on enable.

The existing hit controller retains weapon/type VFX and flash, uses directional
squash/stretch and retargets from the displayed pose. Blocked hits skip ordinary
knockback so partial blocks do not add a second recoil. Owned timelines and tint
are restored on reset, disable and destruction; inactive hit events cannot restart
them after a lethal hit disables the unit.

## Assets and authoring

- Sprite: `Assets/Sprites/CombatShield.png`, transparent RGBA, generated with the
  built-in image tool from `Assets/Sprites/Weapons.png` as the style reference.
- [Generation prompt and record](../../Design/CombatPresentation/ShieldPrompt.md).
- `Tools/CombatPresentation/AuthorCombatPresentation.cs` authors the hierarchy and
  serialized references through the Editor without creating static equipment at
  runtime. It preserves existing object identities and variant configuration.
- Main tuning fields live in the attack, hit and defence controller sections on
  UnitVisual: preparation window/catch-up, body offsets, arc, recovery, directional
  hit deformation, evade distances, shield slide/hold/return, flash and block recoil.

## Rhythm refinement from owner feedback

The 2026-11-18 refinement makes withdrawal and recovery more legible:

- Evade: 0.08 s departure, 0.06 s hold and 0.34 s InOutSine return. The 0.28
  sideways displacement includes a 0.075 backward step and a smaller 6-degree
  lean, distinguishing the evasive hop from a hit reaction.
- Shield: sprite scale 0.063, exactly 60% of the initial 0.105. Its resting
  sideways offset increases from 0.65 to 0.8; its raised front offset is 0.55.
  The phases are 0.055 s raise, 0.075 s impact with a 0.08 shield pushback,
  0.065 s hold and 0.34 s InOutSine return. Flash and body recoil begin with the
  impact after the raise.
- Weapon recovery: 0.42 s instead of 0.2 s. Follow-through occupies 35% with
  OutQuad; the remaining 65% returns with InOutSine.
- Windup: 0.14 backward displacement opposite the attack direction, and a
  24-degree rotation from authored rest against the signed rest-to-impact swing.
  The authored 0.11/0.09 preparation weights devote 55% of the same 0.2 progress
  window to withdrawal before the forward stroke. Both hands mirror this rule;
  actual attack moments and direct progress-jump behavior are unchanged.

`Tools/CombatPresentation/TuneCombatPresentation.cs` applies only these named
controller parameters, shield scale and resting offset through the Editor. It
preserves unrelated prefab fields and open-scene edits.

## Weapon inlays

The sword's inlay fills the central fuller to its steel edges. The hammer's
painted metal panels meet at the same two stepped seams that emit light.
The staff has a filled orb. Both weapon renderers on the shared
`Unit` prefab use `Assets/Materials/WeaponVeins.mat`. The sprites in
`Assets/Sprites/Weapons.png` share the secondary texture `_VeinMask` from
`Assets/Sprites/WeaponVeins.png`. Its red channel defines the engraving, green
shapes the luminous surface and blue stores a soft halo. The sprites use
Full Rect meshes so the halo extends past the weapon silhouette.

Edit the matching weapon impact graph's `FireColor`, `ColdColor`,
`LightningColor`, `LightColor` or `DarknessColor` to change the hue for both
the hit and its weapon. In the **WeaponVeins** material, **Vein Glow** controls
HDR emission and the local halo for all three weapons. At zero, the inlay keeps
its damage color with the emission and halo off.
Both hands use the owner's strongest positive nonphysical damage stat.
The tint refreshes on equip, stat recalculation and combat reset. Zero positive
nonphysical damage leaves the neutral engraving visible with no emission.
The hit effect and staff tracer use the attack's pre-defence damage palette.

A scoped Unity Editor render on 2026-11-26 used the player and enemy prefabs
with battle-camera settings and covered all five colors and the physical-only
case.
An isolated battle-camera render compared **Vein Glow** at 2 and 0 on all
three weapons and verified that zero leaves only the colored inlays.
A scoped Unity Editor check ran the attack processor against a defender with
full elemental-to-physical conversion. The hammer effect kept its incoming
Fire palette. An evaded attack used its prepared Darkness palette. Both hands
kept the owner's Cold tint until its stats refreshed with Light damage.

## Weapon motion and hit reactions (2026-11-19)

The sword readies beside the wielder on the equipped hand's side. The point
angles slightly inward toward the facing edge of the target, and the blade
extends and withdraws along that line before lowering to rest.
The hammer draws back farther and brings its head forward, then holds contact for
up to 0.04 simulation seconds before following through. The hold fits inside the
authored recovery duration. Elemental
staves aim during preparation, extend toward the target and recover along the
cast line. Both hands use the equipped weapon's motion. Changing weapons during
preparation blends from the displayed pose over the existing catch-up interval.

Each spawned `StaffHit` owns a `StaffTracer`. The damage receipt identifies the
casting hand. Its authored `StaffTip` and the spawned VFX Graph origin define
the line at impact. The visible core starts 0.08 world units beyond the staff
and ends 0.12 units before the burst, with smaller gaps for short shots. Both
ends taper. The full streak appears on the first frame, then fades from the
staff toward the burst over 0.18 combat seconds. It reads the dominant damage
color from that burst. On the Default sorting layer, unit bodies and weapons
draw below the tracer at order 7 and the staff impact at order 8.

On the receiving unit, flash, squash and knockback now release from their own
peaks. With the shared prefab settings, a regular hit flashes in 0.03 seconds
and fades over the next 0.06, while the body continues to settle. An unblocked
critical hit increases recoil distance and deformation by 60% and holds each
peak for another 0.035 simulation seconds. A partial block keeps the shield's
recoil and the regular body flash.

## Verification

A scoped Unity Editor check advanced the shared Unit prefab's combat clock
through a block and a parry during the same shield raise. Each queued impact
fired once at the raised shield's center, with zero position error in that
sample. Unity script compilation passed. This check sampled controller timing
and position in Edit Mode.

On 2026-11-20, two successive staff misses in Play Mode went through
`AttackProcessor` with the main and off hands. The defender dodged right then
left. Each attack spawned one 70%-scale burst outside the opposite edge,
with its fire and light layers and a tracer ending 0.12 units from the burst.
Both evades fired, the defender stayed at 100 HP and zero hit receipts fired.

For the 2026-11-19 refinement, Unity compilation passed. A disposable Edit Mode
scene rendered the PlayerUnit and EnemyUnit prefabs side by side across 32
samples per version at 30 samples per simulation second. The comparison used
a sword, a hammer with a critical hit, and a fire staff. It sampled the attack
and body-reaction controllers directly, with a manual clock. Gameplay event
dispatch, audio and hit particle effects were outside this preview.

The revised sword thrust was sampled on the same clock and prefabs. At guard,
contact and early withdrawal the player's hilt stayed beside the body on the
right, with the tip reaching the enemy's near edge at contact. The enemy preview
showed the downward thrust on the right for the main hand and on the left for the
offhand. Unity compilation passed.

Unity compilation completed without compiler errors after the implementation.
The Editor authoring command saved all three prefabs and imported the shield.
Read-only inspection of the already-open MainScene confirmed its PlayerUnit
inherited attack, offhand and shield references, with hit motion bound to HitPose.
The scene was already dirty before this work and was not saved or replaced.

For the rhythm refinement, compilation again completed with `failed:false` and
the targeted tuning command saved the three prefabs. A separate
[12-pose storyboard](../../Design/CombatPresentation/Preview/RhythmRevision/rhythm-storyboard.png)
and [measurement record](../../Design/CombatPresentation/Preview/RhythmRevision/capture.json)
show backward mirrored windups, weapon recovery still active at 0.25 s,
evade departure at 0.08 s and halfway return at 0.31 s, and shield raise/impact/
mid-return at 0.055/0.13/0.365 s. Shield scale is 0.063 and its idle offset is
0.8. Evade and shield return to rest after 0.48/0.535 s. Only the affected
poses were captured; the initial 31-pose check was not repeated. This uses the
same disposable Edit Mode/manual-clock scope described below. MainScene's
pre-existing dirty state remained unchanged; no Play Mode or build was run.

For the initial implementation, `Tools/CombatPresentation/CaptureCombatPresentation.cs`
captured and inspected 31
sampled poses in a disposable Edit Mode preview scene with the production prefab
clones and their actual materials. Preview-only 2D lighting illuminated the
equipment. Five real Attacker dispatches recorded Main at 1.0, Off at 0.8, Main at
1.0, a direct Main jump and a direct Off jump. The captures cover anticipation,
contact, independent hand recovery, external catch-up and rewind, evade,
block/parry, partial-block recoil, conditional shield visibility, pause/Freeze
hold and hard reset.

- [Attack storyboard](../../Design/CombatPresentation/Preview/attacks-storyboard.png)
- [Defence storyboard](../../Design/CombatPresentation/Preview/defence-storyboard.png)
- [Progress storyboard](../../Design/CombatPresentation/Preview/progress-storyboard.png)
- [Pose/event and scene-state record](../../Design/CombatPresentation/Preview/capture.json)

The preview manually samples SimulationTime and clears the private strike-frame
guard between renders to represent successive frames inside one Editor command.
Controllers are initialized directly without UnitVisual.Awake or DI, audio,
notification and VFX event playback. Freeze suppression uses a disposable effect
list entry without full stat-effect application. These are scoped pose/event
checks, not advancing Play Mode evidence or 2x/4x wall-clock verification. No full
campaign, player build, performance measurement or automated suite was run.

The initial preview Global Light2D logged conflicts with global lights in the
already-loaded MainScene. Preview cleanup removed it; the reusable capture helper
now uses a local light to avoid that conflict. Historical preview/CLI compatibility
entries remain in Console; successful compilation is not a clean-Console claim.

## Source

- `Assets/Scripts/Battle/AttackPresentation.cs`
- `Assets/Scripts/Battle/Attacker.cs`
- `Assets/Scripts/SkillTree/Modifiers/ReactMods/DualWielding.cs`
- `Assets/Scripts/Visual/UnitVisual/UnitVisual.cs`
- `Assets/Scripts/Visual/UnitVisual/UnitVisualAttackAnimationController.cs`
- `Assets/Scripts/Visual/UnitVisual/UnitVisualDefenceAnimationController.cs`
- `Assets/Scripts/Visual/UnitVisual/UnitVisualHitEffectController.cs`
