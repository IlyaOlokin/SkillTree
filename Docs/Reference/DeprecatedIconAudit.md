# Deprecated icon audit — 2026-11-04

[Home](../Home.md) · [HUD and tooltips](../Systems/HudAndTooltips.md)

## Current assignment status (2026-11-04)

The owner imported an approved subset of the generated artwork. Those imported sprites
were assigned through the live Unity Editor to **47 MainScene nodes and three effect
status mappings**. The seven HealingReceived nodes were already assigned by the owner
and were left untouched.

| Imported sprite | Nodes assigned in this pass |
| --- | ---: |
| `ArmorBarrierIcon.png` | 21 |
| `EvasionBarrierIcon.png` | 6 |
| `ArmorEvasionIcon.png` | 12 |
| `ElementalDamageAsPhysIcon.png` | 3 |
| `DualWieldingIcon.png` | 1 |
| `BleedToPhysDamageIcon.png` | 1 |
| `CriticalRegenIcon.png` | 1 |
| `RegenWhileBarrierActiveIcon.png` | 1 |
| `AilmentPowerWispsIcon.png` | 1 |

`Assets/Scripts/Visual/EffectIconsConfig.asset` now maps CriticalRegeneration `17`
to `CriticalRegenIcon`, Freeze `21` to `FreezeIcon`, and BleedPhysicalDamageBuff `23`
to `BleedToPhysDamageIcon`. Live AssetDatabase inspection confirmed `fileID: 21300000`
for each newly imported single sprite; retained slicing tables in their metadata
were not used as the source of sprite identity.

Enemy Intel was unchanged: these imported hybrid and mechanic-specific icons do not
match its generic feature categories. Its previously recorded missing category mappings
remain separate work. GearIcon remains the generic fallback.

Only **three direct IconsDepricated references remain** in the audited content: the
Damage Mitigation node uses `skill_364`, the combined Elemental Damage + Resistance +
Barrier node uses `skill_081`, and the test location's unused mapIcon uses `skill_522`.
No approved replacement for either remaining tree illustration was imported.

Evidence: [assignment plan](../../Reports/IconAudit/2026-11-04/assignment-plan.json),
[assignment result](../../Reports/IconAudit/2026-11-04/assignment-result.json), and the
inspected [Armor/Evasion cluster capture](../../Reports/IconAudit/2026-11-04/AssignedArmorEvasionCluster.png).
MainScene was saved after flushing Undo records; comparison with the pre-assignment
snapshot showed exactly 47 node-reference replacements, and the effect config showed
exactly three reference replacements. The prior Scene View was restored. No project C#
files changed, and no tests, build or recompilation were run. This verifies serialized
assignments and a scoped Editor appearance, not combat status playback.

## Historical inventory

The sections below preserve the earlier scan and generation record. Their counts and
backlog statements describe the state before the assignments above.

Historical source and serialized-asset inspection, after replacing the requested generic fallback with `GearIcon`: no images were generated during that scan, and no node-specific icons or feature/effect mappings were reassigned then.

Subsequent artwork batch, 2026-11-04: [Scenario icon results](../../Reports/IconAudit/2026-11-04/ScenarioIcons.md)
records 48 current candidates across twelve themes, including the requested Evasion + Barrier
and Barrier + Armor additions. Two groups were regenerated after the owner required existing
workflow palettes. Images remain in Scenario at the owner's request; Unity assignments are
still unchanged. The inventory and generation queue below describe the pre-generation state.

## Scope and counts

The GUID scan inspected **5,424 text assets under Assets**, including ignored files, using the GUIDs from all **521** sprite metadata files in `Assets/Sprites/IconsDepricated`. It covered scenes, prefabs, ScriptableObjects, materials, animation/configuration assets, scripts and metadata. Runtime-generated content and external binary bundles are outside this serialized-reference audit. No direct string-based `IconsDepricated` or `skill_NNN` lookups were found in `Assets/Scripts`.

After the fallback changes, **32 direct references to 12 deprecated sprite files remain in three files**:

| Source | Direct references | Meaning |
| --- | ---: | --- |
| `Assets/Scenes/MainScene.unity` | 29 | Authored tree node sprite overrides |
| `Assets/Scripts/Visual/EffectIconsConfig.asset` | 2 | Freeze and BleedPhysicalDamageBuff |
| `Assets/EnemyConfig/Locations/testLocationDefinition.asset` | 1 | Explicit test-location mapIcon; currently not consumed by the map node renderer |

One additional old image is outside that folder: `Assets/Sprites/Icons/RegenerationIconDepr.png`, assigned to CriticalRegeneration in EffectIconsConfig.

A direct-reference count is not a count of visible instances: prefab inheritance and fallback lookup can expand one reference into many uses.

## Requested GearIcon replacement

`Assets/Sprites/Icons/GearIcon.png`, GUID `11faffd7374fb3a40b8f7c3ad1270074`, is now assigned to:

- `Assets/EnemyConfig/EnemyIntelIconConfig.asset:15` — defaultIcon.
- `Assets/Scripts/Visual/EffectIconsConfig.asset:15` — defaultIcon.
- `Assets/Prefabs/UI/EffectIcon.prefab:410` — generic authored icon placeholder, replaced by the actual effect sprite at runtime.
- `Assets/Prefabs/Nodes/MainMenu/MenuNode.prefab:296` — generic menu-node sprite. MainMenu has 41 instances of this prefab; 37 inherit its sprite and four override it. This is an inheritance count, not proof that all 37 images are visible.

The explicit test-location mapIcon remains unchanged because it is location content rather than a generic fallback.

## Artwork planning

The following nine themes remain candidates for dedicated new artwork if the existing shared groupings are retained. These are art-planning recommendations, not a claim that generic artwork cannot be reused. No exact dedicated replacement was identified from the current icon names and bindings.

| Theme | Current old sprite | Tree nodes | Other uses / reuse decisions |
| --- | --- | ---: | --- |
| Armor + Evasion hybrid | `skill_445` | 12 | Ten small nodes and two big nodes share it. The big nodes include balanced Armor/Evasion damage and Full Life Evasion / Low Life Armor. Separate variants are optional. |
| Chance to take elemental damage as physical | `skill_365` | 3 | One big node and two small nodes. |
| Dual Wielding | `skill_416` | 1 | Special node. |
| Damage Mitigation | `skill_364` | 1 | Existing DefenceIcon represents IncreasedDefence elsewhere; it is not an exact mechanic match. |
| Physical damage buff granted by Bleed | `skill_455` | 1 | Also the BleedPhysicalDamageBuff status icon. One shared image can replace both. PhysicalIcon is a possible generic reuse choice. |
| Life regeneration while a barrier is present | `skill_511` | 1 | HasBarrierLifeRegen_3 plus Intelligence. |
| Elemental damage + resistance + barrier hybrid | `skill_081` | 1 | +25% Elemental Damage, +5% Elemental Resistance, +6 Barrier Capacity and +1 Barrier Count. Existing BarrierElementalIcon is used for a different barrier-mask mechanic. |
| Ailment power from matching Wisps | `skill_497` | 1 | Ignite/Ash, Chill/Frost and Overcharge/Storm Wisp modifiers. AllWispsIcon is used for damage/defence per any Wisp, a different rule. |
| Freeze | `skill_433` | 0 | Status effect. FreezeRetaloationGemIcon exists as item artwork; choosing to reuse it for status would be an art decision. |

**Critical Regeneration** is a tenth theme only if it needs distinct artwork: its one tree node uses `skill_341`, and its status uses `RegenerationIconDepr.png`. The existing modern `Assets/Sprites/Icons/RegenerationIcon.png` is available for shared regeneration artwork.

### Ready artwork that still needs assignment

- **Healing Received:** all seven matching tree nodes still use `skill_318`; `Assets/Sprites/Icons/HealingReceivedIcon.png` and its metadata already exist in the working tree. Six nodes use AddedHealingReceived_0.05; the big node uses AddedHealingReceived_0.1 plus Maximum Health. No new artwork is needed for this group.
- **Critical Regeneration:** the modern RegenerationIcon can replace both old images if shared regeneration artwork is acceptable.
- **Enemy Intel:** all missing categories below already have modern candidate sprites. Their mappings were not changed by this audit, so they now show GearIcon until explicitly configured.

## Enemy Intel mapping backlog

All 16 explicit mappings already reference modern icons. **15 reachable feature types lack explicit mappings**, so they use the configured default. EnemyIntelProvider can emit these types. Strength and weakness use the same feature icon with different presentation colors.

All candidate files in this table are under `Assets/Sprites/Icons/`.

| Feature type | Existing candidate sprite |
| --- | --- |
| Damage | `DamageIcon.png` |
| ElementalDamage | `ElemDamageIcon.png` |
| MysticDamage | `MysticDamage.png` |
| LightDamage | `LightDamageIcon.png` |
| DarknessDamage | `DarknessDamageIcon.png` |
| MysticNegation | `MysticNegationIcon.png` |
| MysticCleanse | `MysticCleanseIcon.png` |
| CriticalDamage | `CritDamageBonusIcon.png` |
| Ailment | `AilmentPower.png` |
| Ignite | `IgniteIcon.png` |
| Chill | `ChillIcon.png` |
| Overcharge | `OverchargeIcon.png` |
| Sunder | `SunderIcon.png` |
| Distract | `DistractIcon.png` |
| Expose | `ExposeIcon.png` |

`Assets/Prefabs/EnemyUnit.prefab:788` wires the config. See `EnemyIntelIconConfig.GetIcon` and `EnemyIntelProvider` for resolution and feature production.

## Effect icon backlog

The config is wired through `Assets/Prefabs/Unit.prefab:298`. Every current non-None EffectVisualType has an explicit mapping; the default is a safety fallback.

| Config line | Effect | Current sprite | Remaining work |
| ---: | --- | --- | --- |
| 56 | Freeze | `IconsDepricated/skill_433.png` | Generate dedicated art or select a reuse candidate. |
| 60 | BleedPhysicalDamageBuff | `IconsDepricated/skill_455.png` | Share new art with the matching tree node, or explicitly choose generic physical-damage art. |
| 48 | CriticalRegeneration | `Icons/RegenerationIconDepr.png` | Modern RegenerationIcon already exists; distinct art is optional. |

Freeze is reachable through Chill upgrade and the working-tree FreezeAttackerOnHitTaken modifier. BleedPhysicalDamageBuff is produced by BleedGrantsPhysicalDamageBuff. PeriodicElementalChargesEffect hides its service status icon; its resulting elemental charges retain their own mappings.

## Other residual configuration

`Assets/EnemyConfig/Locations/testLocationDefinition.asset:18` still has `skill_522` as mapIcon. The test location is registered in the scene's catalog, but the current LocationMapNodeVisual selects its own icons by node kind and does not read Location.MapIcon. This is residual authored data rather than an identified missing player-facing illustration.

No other direct IconsDepricated references were found in scanned inventory/item/gem assets, proc-icon modifier assets, tooltips, UI assets, scenes or materials. This does not classify modern-looking files as artistically complete or check all empty icon fields.

## Exact tree instances

The tree has no central icon registry: NodeVisual retains its authored nodeImage.sprite for ordinary nodes; occupied sockets use the gem's icon, and root weapon art is handled by RootNodeWeaponIcon. All 29 old tree references are scene overrides; node prefabs contain none.

Positions below are the prefab-root local coordinates stored in the scene, not inferred world coordinates. The linked JSON also records stable save IDs, legacy hierarchy paths, source prefabs and full modifier asset paths.

| Scene line | Node instance ID | Type | Local X, Y | Old sprite | Modifier assets |
| ---: | --- | --- | --- | --- | --- |
| 4868 | `23463501` | SmallNode | -33.5, 10 | `skill_445` | `AddedArmor_3`, `AddedEvasion_3` |
| 50496 | `256511310` | BigNode | -32, 11 | `skill_445` | `BalancedArmorEvasionModifierIncreasedDamage_0.25`, `IncreasedEvasion_0.06` |
| 53480 | `274589240` | BigNode | 36, 56.5 | `skill_365` | `AddedElementalDamageTakenAsPhysicalChance_0.1` |
| 69892 | `366114424` | SmallNode | 4.5, 49.5 | `skill_318` | `AddedHealingReceived_0.05` |
| 72553 | `377866198` | SmallNode | 16, 58 | `skill_445` | `IncreasedArmor_0.06`, `IncreasedEvasion_0.06` |
| 85184 | `446748248` | SpecialNode | -38.5, 39.5 | `skill_416` | `DualWielding`, `MoreBlockChance_-1`, `MoreDamage_-0.5` |
| 88665 | `461417688` | SmallNode | 8, 48.5 | `skill_318` | `AddedHealingReceived_0.05` |
| 93342 | `485852699` | SmallNode | 16, 57 | `skill_445` | `IncreasedArmor_0.06`, `IncreasedEvasion_0.06` |
| 96812 | `501708970` | SmallNode | 7.5, 49.5 | `skill_318` | `AddedHealingReceived_0.05` |
| 128797 | `640084253` | SmallNode | 5.5, 50 | `skill_318` | `AddedHealingReceived_0.05` |
| 175746 | `873540918` | SmallNode | 6.5, 50 | `skill_318` | `AddedHealingReceived_0.05` |
| 179410 | `890657220` | SmallNode | -32.5, 12 | `skill_445` | `AddedArmor_3`, `AddedEvasion_3` |
| 189941 | `948376715` | BigNode | 22, 55 | `skill_364` | `AddedDamageMitigation_0.05` |
| 239103 | `1190140385` | BigNode | 46, 22.5 | `skill_455` | `BleedGrantsPhysicalDamageBuff` |
| 246760 | `1235148706` | SmallNode | -33.5, 12 | `skill_445` | `AddedArmor_3`, `AddedEvasion_3` |
| 272358 | `1363086338` | SmallNode | 4, 48.5 | `skill_318` | `AddedHealingReceived_0.05` |
| 292779 | `1456515195` | BigNode | 13.5, 8.5 | `skill_341` | `CriticalRegenerationOnCrit` |
| 292876 | `1457453150` | SmallNode | -32.5, 10 | `skill_445` | `AddedArmor_3`, `AddedEvasion_3` |
| 295014 | `1466318936` | SmallNode | 17, 58 | `skill_445` | `AddedArmor_3`, `AddedEvasion_2` |
| 306651 | `1527041169` | BigNode | -4, 15 | `skill_511` | `HasBarrierLifeRegen_3`, `AddedIntelligence_10` |
| 316064 | `1578715986` | SmallNode | -33, 11 | `skill_445` | `IncreasedArmor_0.06`, `IncreasedEvasion_0.06` |
| 373915 | `1868928533` | SmallNode | 18, 58 | `skill_445` | `AddedArmor_3`, `AddedEvasion_2` |
| 376058 | `1882350336` | BigNode | 0, -3.5 | `skill_081` | `IncreasedElementalDamage_0.25`, `AddedElementalResistance_0.05`, `AddedBarrierCapacity_6`, `AddedBarrierCount_1` |
| 376276 | `1883922269` | SmallNode | 35, 56 | `skill_365` | `AddedElementalDamageTakenAsPhysicalChance_0.03` |
| 562244 | `2014994501` | BigNode | -36, 51 | `skill_497` | `IgnitePowerPerAshWisp`, `ChillPowerPerFrostWisp`, `OverchargePowerPerStormWisp` |
| 563560 | `2021386894` | SmallNode | -34, 11 | `skill_445` | `IncreasedArmor_0.06`, `IncreasedEvasion_0.06` |
| 570074 | `2064459034` | BigNode | 6, 48.5 | `skill_318` | `AddedHealingReceived_0.1`, `AddedMaximumHealth_20` |
| 577130 | `2097655062` | SmallNode | 37, 56 | `skill_365` | `AddedElementalDamageTakenAsPhysicalChance_0.03` |
| 585947 | `2141471943` | BigNode | -35, 11 | `skill_445` | `FullLifeModifierIncreasedEvasion`, `LowLifeIncreasedArmor_0.25` |

## Evidence and limits

- [All current deprecated references, JSON](../../Reports/IconAudit/2026-11-04/deprecated-icon-references.json).
- [All current deprecated references, CSV](../../Reports/IconAudit/2026-11-04/deprecated-icon-references.csv).
- [All 29 tree nodes with identity, position and modifiers](../../Reports/IconAudit/2026-11-04/tree-nodes.json).
- Inspected sources: NodeVisual, RootNodeWeaponIcon, EnemyIntelIconConfig, EnemyIntelProvider, EffectIconsConfig, UnitVisualEffectsController, UnitEffectIconView, MenuNodeVisual and LocationMapNodeVisual.
- Verification performed now: GUID-to-file mapping, complete serialized text scan and targeted source inspection. The four fallback references were checked against GearIcon metadata and their exact diffs. No runtime code changed; no Unity compilation, tests, player build or live visual check was performed.
- The working tree already contained unrelated edits and new art, including HealingReceivedIcon. They were preserved. MainScene was inspected only and was not modified by this task.
