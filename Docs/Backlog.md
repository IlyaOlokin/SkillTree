# Issue and verification backlog

[Home](Home.md) · [Project map](ProjectMap.md)

Compiled **2026-09-28** from the findings already recorded in this vault. This is
a triage list, not a new code audit, a runtime reproduction report or an approved
redesign. No gameplay fixes or tests were performed while compiling it.

Entries are **Open** unless an implementation update states otherwise. IDs are
stable; retain them when updating an entry.
Priorities are provisional: **P1** first investigation (lost rewards/progress,
economy integrity or combat correctness), **P2** normal investigation, **P3**
hardening, tooling or requirements clarification. Reachability in current content
must be checked before treating a source-level boundary as a player-facing bug.

Evidence types:

- **Observed gap**: implementation behavior explicitly recorded in the source review;
  the reported gameplay consequence still needs reproduction.
- **Risk**: a documented boundary with a conditional failure scenario.
- **Decision**: current behavior exists, but a different requirement is not established.
- **Verification gap**: missing tooling or validation, not evidence of a gameplay bug.

## First investigations

| ID | Priority / evidence | Finding and possible impact | Next step and closure criterion | Reference |
| --- | --- | --- | --- | --- |
| BL-001 | P1 / Observed gap; capacity cause removed in source | Direct and animated location rewards ignore failed `TryAddItem` and then record the claim. Unlimited inventory storage implemented on 2026-11-06 removes occupied capacity as an insertion failure, but caller failure handling was not changed. | Recheck remaining failure reachability; verify delivery, retry/reload and interruption behavior before closing the reward-delivery gap. | [Reward delivery](Systems/EconomyAndLoot.md#items-and-location-rewards), [unlimited storage](Systems/InventoryAndItems.md#slots-and-stacking) |
| BL-002 | P1 / Observed gap | Wallet `Tick` adds 1,000 gold on Y without an editor-only guard. The debug path may ship in a player build. | Check the active player-build input path; remove it or restrict it to an explicitly approved development mode. Verify normal builds cannot grant gold this way. | [Wallet](Systems/EconomyAndLoot.md#wallet-and-persistence) |
| BL-003 | P1 / Implemented | Chill duration reduction at or above 100% prevents Chill and rejects zero-duration repeats. A successful Chill roll can still lead to Freeze if the hit deals more than 40% of maximum HP as actual HP damage and ailment absorption lets Freeze through. | Play Mode verification below, at and above 100%, with redirection, absorption and repeats, remains pending. | [Chill and Freeze](Systems/AilmentsAndDebuffs.md#chill-and-freeze), [original duration fix](Reference/StatTypeFixes20261017.md) |
| BL-004 | P1 / Implemented; compilation verified | The attack armor path now clamps armor/physical damage to nonnegative values, matching the display/helper input policy. | Play Mode verification with strong Sunder and mixed damage remains pending. | [Armor](Systems/DefencesAndResources.md#evasion-and-armor), [fix record](Reference/StatTypeFixes20261017.md) |
| BL-005 | P1 / Risk | Item effects apply before consumption, without general rollback; node use ignores failed `TryConsumeItem`. Inventory-changing callbacks could grant an effect without consuming the item. | Reproduce use with callbacks that remove/change selection or inventory; ensure one successful effect corresponds to the required consumption, or an explicitly handled failure. | [Item use](Systems/InventoryAndItems.md#using-items) |
| BL-006 | P1 / Risk | Definition catalogs silently keep the first duplicate ID; unresolved definitions are skipped on restore. Ambiguous IDs or unavailable definitions can restore the wrong item or omit it. | Audit authored IDs and player-build catalog coverage; test duplicate/unresolved IDs and define recovery behavior before changing content IDs. Close with deterministic resolution and visible actionable failure handling. | [Save IDs](Systems/SavesAndProfiles.md#ids-and-version-changes), [fallback IDs](Systems/InventoryAndItems.md#persistence-and-definition-identity) |

### Stat source review, 2026-10-17

The [initial review](Reference/StatTypeReview20261017.md) recorded the pre-fix
boundaries. The subsequent owner-authorized
[implementation](Reference/StatTypeFixes20261017.md) corrected BL-003/004/039/041/042,
removed Poison and applied scoped allocation optimizations. Unity compilation
passed; no tests, gameplay playtest or performance capture ran. Mask semantics
(BL-040) were explicitly excluded by the owner and remain unchanged.

| ID | Priority / evidence | Finding and possible impact | Next step and closure criterion | Reference |
| --- | --- | --- | --- | --- |
| BL-039 | P2 / Implemented; compilation verified | Redistribution now runs in AttributeFinalization after AllAttributes expansion, consumes rounded final individual totals and clears already-applied multipliers before writing results. Existing definition/GUID retained. | Play Mode verification with unequal multipliers, AllAttributes and duplicate copies remains pending. | [Fix record](Reference/StatTypeFixes20261017.md) |
| BL-040 | P2 / Source-confirmed conditional mask failure | BarrierDamageTypeMask and LifeStealTypeMask use scalar arithmetic. Innate Physical=1 plus two elemental mask grants of 14 produces 29, losing Fire and gaining Light. The lifesteal grant is referenced twice in MainScene; simultaneous eligibility was not established. | Define integer grant/removal precedence, handle repeated/overlapping grants and removals, and exclude scalar Increased/More. Preserve existing signed removal content deliberately. | [Stat review](Reference/StatTypeReview20261017.md#correctness-findings) |
| BL-041 | P2 / Implemented; compilation verified | NoArmor now evaluates Armor plus unexpanded Defence without copying or merging source buckets. | Play Mode verification of the condition with Added/Increased/More Defence remains pending. | [Fix record](Reference/StatTypeFixes20261017.md) |
| BL-042 | P3 / Implemented; compilation verified | DPS uses ordinary/multi-crit expected-layer semantics; disabled barrier regeneration displays an em dash instead of an invalid interval. | Live panel verification remains pending; DPS intentionally remains a simplified estimate. | [Fix record](Reference/StatTypeFixes20261017.md) |

BL-037 implementation follow-up, 2026-10-17: the before-hash is now Editor-only
and float bit conversion no longer allocates byte arrays. Stat resets/clears reuse
More lists; aggregate predicates no longer clone complete stat storage. Phase and
effect-tick snapshots reuse separate nested-call buffers; effect membership uses
a hash set. Active tree/gem collection is cached with node/tree/recalculation
invalidation; zone refreshes and per-phase innate/outer collection remain live.
Unity compilation passed. No measured performance improvement or attribution of
the historical capture is claimed; BL-037 remains open. See the
[fix record](Reference/StatTypeFixes20261017.md).

## Economy, inventory and persistence

| ID | Priority / evidence | Finding and possible impact | Next step and closure criterion | Reference |
| --- | --- | --- | --- | --- |
| BL-007 | P2 / Risk | Gold and animated item credit occur at flight completion. Saving/leaving during flight may interrupt delivery or its persistence. | Test scene exit, save/reload and interrupted animations; reconcile each resolved reward with exactly one delivered or recoverable reward. Coordinate with BL-001. | [Gold flights](Systems/EconomyAndLoot.md#enemy-gold), [item flights](Systems/EconomyAndLoot.md#items-and-location-rewards) |
| BL-008 | P2 / Risk | Shop rollback handles a failed return, not arbitrary listener exceptions; gem exchange commits slots before its socket callback without exception rollback. | Trace actual callbacks and test failure/reentrancy at these boundaries; avoid partial gold/item/socket state and duplicate observer actions. | [Shop transactions](Systems/EconomyAndLoot.md#shop-purchase-and-sale-contracts), [gem exchange](Systems/InventoryAndItems.md#gem-exchange-boundary) |
| BL-009 | P2 / Implemented; compilation and scoped preview verified | Unlimited storage implemented on 2026-11-06 grows on add, socket return and restore. Reducing an internal count no longer truncates existing slots, and restore accepts valid item indices beyond a smaller saved count. Unity compilation passed; an isolated gallery preview grew storage from 24 to 52 entries. | Disk save/restore and Play Mode socket-return verification remain unperformed; no test suite was run for this change. | [Slots](Systems/InventoryAndItems.md#slots-and-stacking), [gallery verification](Systems/InventoryAndItems.md#compact-inventory-gallery-2026-11-06) |
| BL-010 | P3 / Decision; capacity rejection removed | Oversized item creation still clamps quantity to one stack; insertion still does not split across partial stacks. Unlimited storage now accepts a new stack when existing partial stacks cannot hold the entire incoming quantity. | Audit reward/shop callers for oversized construction and validate intended grant quantities. Do not redesign per-stack limits merely because total capacity is unlimited. | [Item creation](Systems/InventoryAndItems.md#ownership), [stacking](Systems/InventoryAndItems.md#slots-and-stacking) |
| BL-011 | P3 / Decision | No caller of `ItemDropResolver` was found in the inspected scripts; `ItemDropPickup` alone does not transfer items. Ordinary enemy item-table loot is not established. | Confirm whether ordinary enemy item drops are intended; inspect event wiring before deciding to connect the system or mark it unused. | [Item drops](Systems/EconomyAndLoot.md#items-and-location-rewards) |
| BL-012 | P2 / Verification gap | WebGL flush is asynchronous and pending saves can be lost on forced termination. Editor checks cannot establish browser durability. | Test real-browser reload after completed flush, interruption during flush and recovery; record the actual durability boundary. Do not promise persistence of unflushed actions. | [WebGL persistence](Systems/SavesAndProfiles.md#webgl-boundary) |

## Combat mini-games, effects and modal flow

Source follow-up, 2026-10-15: `DamageBuff.asset` and `AttackSpeedBuff.asset` both
currently declare the mini-game ID `damage`; `FindAvailableEventById` takes the
first available match. Actual authored ID-based call reachability was not checked.
The [visual redesign](Reference/BattleMiniGameVisuals.md) identifies its activator
motif by view type and leaves these event IDs, timing and reward contracts unchanged.
This observation does not close BL-014 through BL-016. BL-013 was retired when
the owner removed the time-modifier feature on 2026-11-07.

| ID | Priority / evidence | Finding and possible impact | Next step and closure criterion | Reference |
| --- | --- | --- | --- | --- |
| BL-013 | Retired / Feature removed, 2026-11-07 | The owner removed the time modifier, its definition and time-bonus runtime support. Rapid and Timing retain their authored local clocks; there is no longer a modifier-time contract for them to miss. | Source and filesystem checks confirmed removal; Unity compilation completed without compiler errors. This retires the feature-dependent gap rather than claiming a gameplay playtest passed. | [Mini-game timing](Systems/BattleMiniGames.md#views-and-timing), [modifier definitions](Systems/BattleMiniGames.md#modifier-definitions-2026-11-07) |
| BL-014 | P2 / Risk | The mini-game overlay now snapshots and restores CanvasGroup flags on open/close, added with lethal strikes on 2026-10-29. A modal changing those flags while the overlay is open can still have its newer state overwritten. | Verify overlapping modal changes in both close orders and preserve effective input blocking until all owners release it. The lethal-strike pause-owner check does not prove shared CanvasGroup ownership. | [Mini-game lifecycle](Systems/BattleMiniGames.md#run-lifecycle) |
| BL-015 | P2 / Risk | Low-level `TrySpawn` bypasses availability/cooldown checks and has no activator cap. As of 2026-12-01, active mini-games pause the spawn clock. | Trace callers and run prolonged/rapid-trigger scenarios to confirm the intended unlock, cooldown and concurrency rules. | [Spawning](Systems/BattleMiniGames.md#definition-availability-and-spawning), [lifecycle](Systems/BattleMiniGames.md#run-lifecycle) |
| BL-016 | P3 / Decision | Reviewed damage rewards ignore result score; same-type mini-game buffs replace strength and duration, potentially replacing a stronger buff with a weaker one. | Confirm intended scoring and replacement rules; test different strengths/scores and encode the approved behavior without assuming stacking is required. | [Mini-game rewards](Systems/BattleMiniGames.md#rules-and-rewards) |
| BL-017 | P2 / Risk | `EvasiveMomentum.MaxStacks` is three, but the effect class does not enforce insertion count. The cap may depend entirely on producers. | Trace every applying modifier and test repeated applications; confirm all producers enforce the intended cap or centralize enforcement if needed. | [Temporary effects](Systems/ReactiveCombatEffects.md#temporary-modifier-families) |
| BL-018 | P2 / Risk | Tutorial cleanup restores remembered time scale without shared ownership. Another modal changing time scale can be overwritten on tutorial close. | Test overlapping pause owners in both close orders; closing one owner must preserve the remaining owner's intended pause. | [Tutorial pause](Systems/Tutorials.md#presentation-and-pause-ownership) |
| BL-019 | P2 / Risk | Tutorial chains do not recheck blocking windows; the dimmer does not intercept raw hotkeys, and only configured input behaviours are disabled. | Test new blockers between chained topics and all active gameplay hotkeys; prevent modal overlap/input leakage according to intended UI behavior. | [Tutorial input and chains](Systems/Tutorials.md#presentation-and-pause-ownership) |
| BL-020 | P3 / Decision | Menu deallocation rejects disconnected dependents before optional branch collapse runs. Right-clicking a parent may not collapse its allocated branch. | Reproduce on the actual menu graph and decide intended UX; verify the chosen behavior preserves roots and protected selections. | [Menu deallocation](Systems/MenusAndScreenFlow.md#deallocation-and-single-selection-zones) |

## Localization, audio and HUD

| ID | Priority / evidence | Finding and possible impact | Next step and closure criterion | Reference |
| --- | --- | --- | --- | --- |
| BL-021 | P2 / Risk | Localization wrapper does not explicitly await initialization or catch every lookup error; unresolved keys may appear as raw text. | Test cold startup, absent/empty entries and invalid locale with actual table settings; ensure each affected consumer has an acceptable fallback and no startup failure. | [Lookup](Systems/Localization.md#lookup-and-fallback-contracts) |
| BL-022 | P2 / Observed gap | Visible tutorial text is not refreshed on locale change; other cached labels/tooltips require consumer-specific verification. | If switching language is reachable while these views are open, verify immediate refresh or define an explicit reopen policy. | [Locale refresh](Systems/Localization.md#refresh-is-the-consumers-responsibility) |
| BL-023 | P2 / Risk | Music startup sets target volume before fade-in; requesting the same clip kills the current fade before returning. Transitions may jump or remain at an interrupted volume. | Listen to switches and repeated same-clip requests at several fade positions; verify the intended ramp and final volume. | [Music transitions](Systems/Audio.md#music-transitions) |
| BL-024 | P2 / Risk | Duplicate cue IDs silently overwrite earlier entries. The 2026-11-27 combat pass added null-slot filtering and skips the cooldown when no clip is available. | Validate duplicate IDs and make malformed entries actionable. | [Cue resolution](Systems/Audio.md#cue-resolution-and-sound-effects), [lookup ownership](Systems/Audio.md#runtime-ownership) |
| BL-025 | P3 / Risk | SFX pool grows when busy and never shrinks; configured size is not a concurrency limit. Burst load can leave a larger pool resident. | Measure representative worst-case bursts; add a voice budget or reclamation only if measured cost or product requirements justify it. | [SFX pool](Systems/Audio.md#cue-resolution-and-sound-effects) |
| BL-026 | P2 / Risk | Missing mixer/parameters can silently prevent volume changes; startup depends on settings readiness. Graph constraints can also make volume nodes apply a count different from the saved value. | Test actual mixer names, initialization order, restart and constrained node graphs; verify audible volume and persisted settings agree with the selected control state. | [Mixer/settings](Systems/Audio.md#mixer-and-persistence-boundary), [volume nodes](Systems/Audio.md#menu-volume-nodes) |
| BL-027 | P3 / Risk | GSlider fill tween does not explicitly use unscaled time. A resource update during a zero-time-scale modal may leave an animated bar behind its numeric value. | Test updates while paused and decide whether HUD animations should continue; verify fill/text consistency under the chosen policy. | [HUD values](Systems/HudAndTooltips.md#values-and-presentation) |
| BL-043 | P2 / Implemented; source coverage verified | Active enemy-affix names were added and the duplicated Elemental Resistance definition now uses the shared `elementalward` key. The catalog scan resolved all 33 names used by its 34 reachable affix assets. | Verify rendered Enemy Intel text in the affected location pools and bosses when next inspecting that UI. | [English wording review](Systems/Localization.md#english-wording-review-2026-12-04) |
| BL-044 | P2 / Observed gap | Tutorial bodies with keyword tokens are assigned directly to TMP without the term formatter and link handling used by tooltips. | Decide whether tutorials should support term links or show plain text, then verify the affected lessons in English. | [English wording review](Systems/Localization.md#english-wording-review-2026-12-04) |
| BL-045 | P2 / Implemented; Edit Mode verified | The reset tooltip displays the configured slot. `ClearSave1`, `ClearSave2`, and `ClearSave3` now target their matching slots in MainMenu. | The three serialized targets and English tooltip titles were verified. A destructive profile reset was outside this check. | [Reset protocol](Systems/SavesAndProfiles.md#reset-protocol) |

Audio planning follow-up, 2026-11-04: bounded source/asset inspection reconfirmed
the cue-validation and growing-pool boundaries behind BL-024/BL-025. The inspected
library also lacks the hammer/staff IDs requested by UnitVisual/Unit, and attack
audio currently starts with the visual attack request rather than a confirmed
impact. See the [runtime snapshot](Systems/Audio.md#production-planning-snapshot-2026-11-04)
and proposed [production workflow](Reference/AudioProductionPlan.md). No listening,
Unity execution or fixes were performed; BL-023 through BL-026 remain open.

## Tooling and remaining verification

BL-028 follow-up, 2026-10-16: `Tools/Locations/check_locations.py` is still
absent during the enemy damage-growth change. The required content checker
could not be run; this remains a tooling limitation. See the
[damage controls and formula](Systems/LocationsAndEnemies.md#slower-enemy-damage-growth-2026-10-16).

BL-028 follow-up, 2026-11-26: located the checker in Git revision `7b2d3d5d`
and ran a temporary copy with its offence-stat reader pointed at
`GetDamageTypes`. The twelve [affected locations](Systems/LocationsAndEnemies.md#stat-affixes-in-levels-820)
produced the same findings before and after the affix changes. Level9 already
differed from Level7 in Affix Roll Settings. The validator remains absent from
the working tree.

BL-032 evidence update, 2026-10-04: a [live first-location balance playtest](Reference/BalancePlaytest20261004.md)
completed nine one-point starting-node comparisons and one Fire/barrier route
through the first boss. Background-focus stalls limited early wall-time data.
This adds bounded gameplay evidence; later locations, other boss builds, gems
and the broader integration/target-platform coverage remain unverified. BL-032
remains open.

Additional 2026-10-04 evidence: [120 isolated progression campaigns](Reference/BalanceCampaign20261004.md)
executed 5,010 waves with real XP, numeric-node allocation and simple boss reward
use. Seven locations were reached; stage 40 was attempted. This narrows the numeric
policy simulation gap, but does not verify later-location Play Mode/UI integration,
gems, special builds or target-platform behavior. BL-032 remains open.

Reporting/progression follow-up, 2026-10-04: 30 historical damage-build campaigns (raw artifacts subsequently deleted by the owner)
recorded 3,299 waves across four reached locations. Reports now include numeric
stat snapshots, active/allocated trees, Power and chronology. The five-second
export failure was addressed with direct on-disk per-campaign exports; the final
dataset was recovered from 29 saved records plus one rerun. Full-run speed metrics
and visual HTML interaction checks are unavailable for this run. This does not
close BL-032 or establish optimal-build balance.

| ID | Priority / evidence | Finding and possible impact | Next step and closure criterion | Reference |
| --- | --- | --- | --- | --- |
| BL-028 | P2 / Verification gap | Required `Tools/Locations/check_locations.py` was absent during the documentation survey. The documented content checks cannot currently be relied on. | Locate or restore the intended checker, confirm its rules against the owner guide, then run it for location-content work. Do not invent a substitute and label historical checks passed. | [Location validation](Locations/LocationCreationGuide.md), [tooling](Reference/EditorAndBuildTools.md#content-tools) |
| BL-029 | P3 / Risk | `CodexTwoClusters.cs` is an editor-update helper responding to Temp request files and can write scenes/assets. Its ongoing use is unknown. | Establish ownership and current consumers; retain, isolate or retire it deliberately. Confirm normal editor operation cannot trigger stale requests before considering this closed. | [Editor helper](Reference/EditorAndBuildTools.md#content-tools) |
| BL-030 | P2 / Verification gap | Build workflow has no regression-test step; existing .NET suites use stubs and cannot prove Unity integration. | Agree a proportionate release gate, run relevant suites and Unity checks, and record actual results. Building an artifact alone is not regression validation. | [Checks](Reference/EditorAndBuildTools.md#existing-automated-checks), [workflows](Reference/EditorAndBuildTools.md#repository-workflows) |
| BL-031 | P3 / Decision | Build script logs `-buildNumber` without applying a platform build-number setting. | Confirm whether consumers require a platform build number; implement and inspect output metadata if required, otherwise document the argument as informational. | [Build arguments](Reference/EditorAndBuildTools.md#build-entry-points) |
| BL-032 | P2 / Verification gap | Source review did not verify scene/prefab wiring, complete translations/fonts, audio routing/imports, target performance or current visual appearance. Historical render tests are not current results. | Split into scoped verification tasks when preparing a release or changing these areas; record platform, scene, steps and evidence. This umbrella entry is not a claim that all those areas are broken. | [Coverage limits](ProjectMap.md#coverage-limits-and-future-maintenance), [visual history](Reference/ProceduralMagicRootUI.md#historical-validation-record) |

BL-032 Limited Zone follow-up, 2026-11-18: the B1.1 counter integration has saved
authoring, scoped Edit Mode captures, live label/glyph initialization and three
targeted GraphicRaycaster pocket samples. Full tooltip popup/pinning and pointer
entry/exit remain unverified after an EventSystem raycast command timed out.
During Play Mode teardown an unrelated `MissingReferenceException` was observed
in `UI.NodeRefundConfirmation.Cancel` at line 114. That existing system was not
changed and no cause was established; recheck object lifetime during a future
scoped refund-window/scene-teardown task. This observation does not establish a
Limited Zone regression. The subsequent current Console status had zero errors
and warnings. See the [integration verification and limits](Reference/LimitedZoneCounterVisualPlan.md#verification-performed-and-limits).
The broader BL-032 verification gap remains open.

Refund-window follow-up, 2026-11-28. The live Console showed one error and
reported no compilation failure. Its latest captured exception and eleven
matching stacks in `Editor.log` point to `NodeRefundConfirmation.OnDisable`
calling `Hide` after the tooltip `CanvasGroup` has been destroyed. The log
repeatedly shows the edit scene being restored immediately afterward. The
[refund-window teardown fix](Systems/SkillTree.md#refund-confirmation-teardown)
passed a scoped Play Mode check. Closing the dialog restored tooltip visibility
and raycasts, and stopping Play Mode added no matching exception.

BL-032 UI/UX review, 2026-11-10: current interface source, authored scene/prefab
settings and selected static camera previews were inspected. The
[audit](../Reports/UIAudit20261110/Audit.md) distinguishes confirmed art/font
inconsistencies and source-based clarity gaps from proposed improvements.
It is not a complete runtime visual or interaction pass: animation, modal
overlap, all mini-games, locales and resolutions remain unverified. Temporary
presentation changes were discarded; no gameplay assets, profiles, tests or
build were changed or run. BL-032 remains open.

BL-032 selected UI audit implementation, 2026-11-10: ordinary font drift, the pin
hint, failed-purchase attention, completion titles/continuation and Escape routing
were implemented with authored references. The reusable
[Interface UI kit](Reference/InterfaceUIKit.md) records the retained design system.
Compilation passed with zero errors/compiler warnings; isolated Play Mode covered
price/stock feedback and single-window Escape/fade/blocker behavior. MainScene's
existing battle dimmer/background was retained. Profiles were not loaded by that
preview. Actual boss-to-next-stage combat, all locales/resolutions and remaining
audit proposals are outside this check; BL-032 remains open. See
[verification](../Reports/UIPolish20261110/Verification.md).

BL-032 combat-log refinement, 2026-11-10: stat-style section dividers and the
Others disclosure pivot/anchors/name inset were authored in the saved prefab;
runtime arrow updates now rotate in place. Compilation and scoped Edit Mode
closed/expanded appearance checks passed. The dirty MainScene and its file were
preserved; no Play Mode, tests or build were run. See
[summary refinement](Systems/HudAndTooltips.md#current-level-damage-summary-2026-11-09).
The broader BL-032 verification gap remains open.

BL-032 scoped attack-VFX follow-up, 2026-11-05: Light and Darkness layers were
added to SwordHit, StaffHit and HammerHit. All three graphs compiled successfully;
an isolated empty Play Mode scene rendered and inspected the base, individual and
combined mystic flags across three phases. Particle tint and alpha shader-input
bindings were verified through the resulting render. Normal combat playback and
target-device performance remain unverified; BL-032 stays open. See
[attack hit visuals](Systems/CombatAndEffects.md#attack-hit-visuals-2026-11-05)
for ownership, authoring requirements and capture limitations.

The same-day attack-VFX refinement corrected the omitted Light/Darkness dominant
base palette in the controller, all three graph switches and the hammer shader.
It also softened the Light halo alpha and added brighter Darkness rift shards.
Unity C# compilation and VFX compilation passed. An isolated Play Mode capture
used all three real hit prefabs, five synthetic damage variants and the current
controller's payload-transfer method; all fifteen selections matched, with Light
and Darkness codes also confirmed on the hammer material property block. The
two captured phases showed the softer halo, stronger Darkness accent and base
tint changes. This narrows prefab/payload coverage; the broader BL-032 gap remains.

BL-032 scoped map follow-up, 2026-10-31: the existing MainScene map now uses
prefab-authored framed nodes and spline-authored native LineRenderer paths. Compilation and
Play Mode checks covered real pointer raycasting, hover/disable cleanup and saved
completion badges. The subsequent visual revision replaced partial-progress arcs
and hover halos with a shared opaque frame, HDR brightness hover, checkmark slots
and three path states with RGB pulse. The native path revision removed 374 dash
objects; completed connections are brightest, incomplete ones dim, and transitions
pulse. Play Mode covered scrolling and viewport clipping. See [map presentation](Systems/LocationsAndEnemies.md#world-map-presentation-2026-10-31)
and the linked check record. This narrows the map visual/wiring gap; the broader
integration and target-performance scope remains open.

BL-032 evidence update, 2026-10-14: [8B unit death](Reference/UnitDeathVisualPlan.md#implementation-record)
compiled and was wired to player/enemy prefabs and MainScene. Real BattleCamera
captures verified shape-aware contour breakup and a single moving core. A lethal
enemy receipt launched a detached view; live playback returned it to its pool
while battle ticks were paused, and map exit cleared three active views. The
player game-over composition, full instant-respawn path, maximum pool load and
target-device performance were not separately checked. BL-032 remains open.

Warning-maintenance note, 2026-10-03: the `CodexTwoClusters` UDR0001 diagnostics
refer to its intentional Editor-domain lifetime. They are locally suppressed with
an explanation; its polling and file-triggered behavior are unchanged. **BL-029
remains open**, because ownership and stale-request safety were not investigated.
See [compiler warning maintenance](Reference/EditorAndBuildTools.md#compiler-warning-maintenance-2026-10-03)
for the scoped API updates, runtime static resets and other inspected false positives.

## Performance capture findings, 2026-10-01

Evidence: [542-frame Editor Profiler capture analysis](Reference/PerformanceCapture20261001.md),
recording `SkillTree_2026-10-01_21-14-37.data`, Unity 6000.4.6f1. Entries below are
**Open**. Costs were measured in the saved capture; relevant visual/save source was
inspected. No optimization, project build or test suite was run. Priorities are
provisional. BL-032 remains open: this capture adds scoped Editor evidence, not
standalone-player verification. Inclusive marker times overlap and must not be summed.

| ID | Priority / evidence | Finding and possible impact | Next step and closure criterion | Reference |
| --- | --- | --- | --- | --- |
| BL-033 | P1 / Capture-confirmed cost; root cause unisolated | SkillTreeCamera CPU rendering preparation dominates heavy segments. QueuePrepareIntegrateMainThreadObjects totals 11.455 s, 61.9% of recorded main-thread duration; average 21.134 ms/frame, maximum per-frame sum 63.545 ms. Segment averages range from 2.189 to 56.889 ms. This can cause sustained low frame rate. SpriteMask sample volume is a lead, not a confirmed cause; GPU timing is unavailable. | Reproduce the same expensive view in a development player capture, isolate renderer population and sprite-mask participation, then optimize the confirmed cause. Close with a comparable before/after capture demonstrating reduced preparation time and preserved visuals. | [Rendering evidence](Reference/PerformanceCapture20261001.md#1-skill-tree-cpu-rendering-preparation-dominates-heavy-segments), [Skill tree](Systems/SkillTree.md) |
| BL-034 | P1 / Capture-confirmed hitches; synchronous source path | GameSaveCoordinator.Tick has nine 39.794–65.157 ms spikes and directly-parented GC.Alloc samples totaling 19.87 MiB. Inspected code synchronously captures the complete profile, writes storage and updates metadata on the caller thread. Periodic saving can visibly interrupt gameplay. Exact capture/encoding/disk contributions are not separated. | Measure these stages separately and reduce main-thread cost; consider ordered background encoding/writes after main-thread state capture. Preserve whole-profile inventory/tree consistency, backup recovery, retries and profile-switch/quit ordering. Close with reduced save spikes in a comparable capture and appropriate persistence verification. | [Autosave evidence](Reference/PerformanceCapture20261001.md#2-synchronous-autosave-causes-distinct-gameplay-hitches), [Save scheduling](Systems/SavesAndProfiles.md#autosave-and-profile-switching) |
| BL-035 | P2 / Capture + inspected source | NodeConnectionRenderer.Update costs 1.275 ms/frame on average, maximum 2.386 ms. It scans every connection each frame; settled entries still call finalization and texture-state/progress setters. Stable connections incur repeated work. Texture uploads are already conditional on animation changes. | Track active transitions and finalize each completed transition once, preserving allocation/refund direction, state textures and animation appearance. Close with comparable capture showing lower idle cost and verified transition behavior. | [Visual evidence](Reference/PerformanceCapture20261001.md#3-stable-per-frame-skill-tree-visual-overhead), [Skill tree](Systems/SkillTree.md) |
| BL-036 | P3 / Capture + inspected source | NodePowerVisual.Update runs 2,764 times/frame, with aggregate average cost 0.364 ms/frame. Settled instances already return early but still receive callbacks. Fog Update averages another 0.768 ms/frame; texture upload/visibility refresh are conditional. Idle visual work consumes CPU budget, below the dominant rendering/save costs. | Investigate scheduling updates only for active visual transitions and avoiding idle reveal-animation scans; preserve power/color transitions, fog discovery and presentation visibility. Close with lower measured idle overhead in the same scenario. | [Visual evidence](Reference/PerformanceCapture20261001.md#3-stable-per-frame-skill-tree-visual-overhead) |
| BL-037 | P2 / Capture-confirmed allocation; allocator unisolated | GC.Alloc samples directly parented by BattleTickSystem.Update total 9.28 MiB over 18.499 s. The callback's average CPU time is only 0.183 ms/frame, so this is allocation pressure rather than the main CPU bottleneck. The precise combat allocator is not identified; this recording does not show consequential GC pauses. | Capture allocation call stacks in the same combat scenario, identify actual allocating functions and reduce avoidable allocations while preserving combat semantics. Close with comparable allocated-bytes measurements; do not claim a GC hitch fix without measured collection pauses. | [Allocation evidence](Reference/PerformanceCapture20261001.md#4-allocation-pressure-exists-gc-pauses-do-not-explain-these-spikes), [Combat](Systems/CombatAndEffects.md) |

The two longest frames (306.606 and 365.234 ms) are primarily EditorLoop overhead.

**BL-033 update, 2026-10-02 — optimization implemented; performance verification pending.**
The owner reported approximately four times higher FPS after disabling node masks;
this is a user-reported comparison, not a newly analyzed capture. The five gameplay
node prefabs now use hard circular clipping in the icon shader, with shared,
adjustable-radius materials and disabled SpriteMasks. Unity shader diagnostics
reported no errors; a SkillTreeCamera image was inspected and all 2,812 NodeVisual
instances in the open MainScene used the replacement materials with no enabled
child masks. The new shader disables dynamic batching to preserve local clipping
coordinates. A comparable performance capture is still required before closing
BL-033 or claiming the reported FPS gain is retained by the replacement.
See [node clipping controls](Systems/SkillTree.md#node-icon-circular-clipping).

Memory growth during this short Editor recording is not proof of a leak. Neither
is registered here as a confirmed gameplay defect; the report retains the evidence
and the missing player/GPU/memory-retention coverage.

## Maintenance and exclusions
**BL-038 implementation update, 2026-10-02 — verification pending.**
NodeVisual now coalesces repeated events in LateUpdate, disables idle callbacks
and avoids unchanged labels/colors and availability checks on active nodes.
Queue positions use a dictionary and connection events use an incident-connection
index. Queue pruning, gem influence and fog retain existing behavior. No tests,
Unity checks or profiling were run, at the owner's request. BL-038 remains open.

### BL-038 — allocation queue frame-rate drop

**2026-11-28 — funded-path queue flicker fixed.** Fully funded paths without a
visible queue or pending refund ahead of them animate without queue indicators,
using the existing operation cadence. See the
[funded-path rule](Systems/SkillTree.md#paths-queues-and-refunds).

**2026-10-22 — queued connection presentation added.** Planned authored links now
have a continuous thin lavender core with periodic thick segments. The renderer
uses node-specific queue notifications and its incident-edge index, with one
batched progress-texture upload for changed queue visuals. There are no additional
line objects or per-frame geometry rebuilds. This adds presentation only; no new
performance measurement was made and BL-038 remains open. See the
[visual contract and verification](Systems/SkillTree.md#queued-connection-appearance-2026-10-22).

**2026-10-22 — queue numbering corrected.** Stable labels introduced below left
remaining nodes numbered 2–10 after the first of ten completed. Display order now
uses the cached current queue position, so completion, cancellation and pruning
renumber affected entries. Node-specific notification dispatch remains in place.
This is a correctness fix; no new performance measurement was made and BL-038
remains open. See the [queue contract](Systems/SkillTree.md#allocation-optimization-implementation-2026-10-03).

**2026-10-03 — first optimization stage implemented; runtime verification pending.**
Queue views now receive node-specific notifications and use stable display numbers,
eliminating full-queue renumbering during execution. Planning/pruning use a shared
incremental reachability simulation; dependent refunds use one reverse graph pass.
Tree operations consolidate bonus notifications, and queue-only changes no longer
request stat/weapon updates. Operation cadence, actual queue order, refund exclusions,
combat Mods scheduling and the save format are retained. Targeted profiler markers
were added. Gameplay C# compiled with zero errors and 27 warnings against installed
Unity references; the active Play Mode was not restarted. No gameplay tests, player
build or new performance capture were run. BL-038 stays open until a comparable
recording and owner behavior checks confirm the result. See the
[implementation contract](Systems/SkillTree.md#allocation-optimization-implementation-2026-10-03).

**2026-10-03 — allocationTest2 analyzed; issue remains open.** The complete second
recording shows a 31.963 ms long-path input callback and 86 allocation-operation
frames averaging 32.181 ms total (12.618 ms PlayerLoop, 19.221 ms EditorLoop).
MainSkillTree.LateUpdate averages 4.297 ms and reaches 7.725 ms; queue-order changes
still broadcast to every NodeVisual for each changed queue entry. TMP.GenerateText
averages 0.953 ms during subsequent queue frames. Refund processing retains about
2.340 ms/frame in tree Update + LateUpdate. Source also shows repeated graph queries,
queue-only bonus invalidation and duplicate synchronous stat rebuilds when paused.
Their individual costs are not instrumented. First allocation includes a measured
4.976 ms audio load, 0.881 ms hierarchy expansion and Editor JIT overhead. Autosave
still has 11.7–17.1 ms completion-like spikes (BL-034). See the
[capture analysis and redesign proposals](Reference/PerformanceCaptureAllocationTest.md).
No gameplay implementation, tests, builds or new recordings were performed.

Third implementation update, 2026-10-02: queue processing skips repeated full graph
pruning while validated requests progress through active allocations. Live state
and custom predicates are still scanned; failures trigger full pruning. Queue
edits, deactivation/refund and topology changes invalidate validation. Head
allocation checks, cost, order and cadence remain unchanged. Built-in gem
influence reuses calculated power for ordinary-node changes; sockets, topology,
restore and unknown active influence rules retain full recalculation. No tests,
Editor checks or profiling were run; owner verification is pending. BL-038 remains open.

Owner comparison result, 2026-10-02: disabling connection transitions left the
reported queue-processing frame rate unchanged at approximately 28 FPS. This
comparison does not support transitions as the cause of the remaining drop.
Source inspection still shows full queue pruning before each queued allocation
and full gem influence recalculation on every MainSkillTree node-change event.
Their individual costs have not been measured in the updated implementation.

Second implementation update, 2026-10-02: removed unconditional full-tree visual
scheduling for queue and availability changes. MainSkillTree coalesces queue-order
differences and computes shared root reachability once per dirty frame. NodeVisual
schedules changed availability or queue labels; limited-zone notifications refresh
their own nodes. Verification and a comparable capture are pending; the owner
requested no checks. Queue pruning and gem influence costs are outside this
change. BL-038 remains open.

**Capture update, 2026-10-02:**
[NoAllocationEffect analysis](Reference/PerformanceCaptureNoAllocationEffect.md)
confirms a 69-frame expensive segment averaging 51.927 ms/frame, including
MainSkillTree.Update at 10.429 ms and all NodeVisual.LateUpdate calls at 10.400 ms.
There are exactly 2,812 NodeVisual callbacks on every selected frame despite earlier
event coalescing. Prioritize removing full-tree queue-label/availability callbacks
and repeated allocation work. EditorLoop contributes another 21.475 ms/frame.
The captured nested code does not isolate queue pruning from influence recalculation.
The flash was disabled; the reported slowdown persisted. No additional fix was
implemented during this capture analysis.

**Capture update, 2026-10-02:**
[NoAllocationEffect analysis](Reference/PerformanceCaptureNoAllocationEffect.md)
confirms a 69-frame expensive segment averaging 51.927 ms/frame, including
MainSkillTree.Update at 10.429 ms and all NodeVisual.LateUpdate calls at 10.400 ms.
There are exactly 2,812 NodeVisual callbacks on every selected frame despite earlier
event coalescing. Prioritize removing full-tree queue-label/availability callbacks
and repeated allocation work. EditorLoop contributes another 21.475 ms/frame.
The captured nested code does not isolate queue pruning from influence recalculation.
The flash was disabled; the reported slowdown persisted. No additional fix was
implemented during this capture analysis.

**P2 / Open / user-reported symptom with source-reviewed candidates, 2026-10-02.**
The owner reports lower FPS while many queued nodes are allocated. The service
already limits processing to one node operation per Tick. Each allocation causes
global NodeVisual refreshes through skill-point and node-allocation events, plus
queue-label refreshes; these can repeatedly traverse connectivity and linearly
search the queue for every visual. Further candidates are full queue pruning,
gem-power recalculation, fog updates and event-time connection scans. No capture
was taken, so their relative contribution is unknown. Prioritize coalesced visual
updates and queue/connection indexing, then conditional graph/influence invalidation
and fog work. Preserve custom conditions, limited zones, sockets, refunds and queue
ordering. Close after comparable queue processing shows improved frame times and
the owner verifies allocation behavior. No implementation or runtime verification
was performed in this investigation. See
[allocation queue investigation](Systems/SkillTree.md#allocation-queue-performance-investigation-2026-10-02).

**BL-034 update, 2026-10-02 — background autosave implemented; verification pending.**
Editor/non-WebGL autosave now captures and serializes the profile on the main thread,
then encodes, validates backups and writes on a single background worker. New dirty
events remain pending independently; failures restore dirty state and use the existing
retry delay. Explicit saves and profile/lifecycle transitions join the worker; storage
reads/writes/deletes also wait to avoid reset and backup races. Manifest updates remain
synchronous, and WebGL retains its previous path. The save format is unchanged.
No tests, Unity checks or measurements were run, at the owner's request; BL-034 remains
open until persistence behavior and reduced hitches are verified. See
[background autosave](Systems/SavesAndProfiles.md#background-autosave-2026-10-02).

**BL-035 / BL-036 update, 2026-10-02 — source changes implemented; verification pending.**
Connection updates now process only active transitions and finalize each completed
transition once. NodePowerVisual disables idle callbacks and wakes on new targets,
using an absolute 0.0001 completion tolerance. Node-change connection lookup remains
an event-time scan; fog was not changed. No Unity checks, tests or performance captures
were run for this change, at the owner's request. These entries remain open pending
owner verification and comparable timings. See
[visual transition scheduling](Systems/SkillTree.md#visual-transition-scheduling).

Start with BL-001 through BL-006; refine priority after checking reachability and
reproducing the scenario. For each investigation, record source revision, reproduction,
expected behavior and result. Update status to Investigating, Confirmed, Fixed,
Accepted behavior or Not reproducible, with evidence. A fix is closed only after
appropriate verification and an update to the affected system page.

Do not turn every documented implementation detail into a bug. Snapshot stat
semantics, next-hit versus attack-completion consumption, paused versus unscaled
clocks and specific stack replacement rules need their actual design context.
Level7's missing visual GUID references are explicitly intentional in the owner
guide. Freeze runtime support does not authorize new Freeze content, and historical
balance notes do not authorize rebalancing. Documentation corrections already made
(such as moved source paths) are not open gameplay defects.


Simulator maintenance, 2026-10-04: the external adapters/report pipeline were
reorganized and exercised with three fixed fights plus three bounded two-location
campaigns. Cached dispatch, direct atomic exports and full-publication work cleanup
were exercised. The retained 30-bot dataset was used for a same-data compression comparison
with JSON equality validation, preserving snapshots and graph data. Its original
uncompressed storage was restored at the owner's request. This adds narrow tooling evidence;
heavy-stage Pipeline timeouts, partial-bot resumption and visual viewer interaction
remain outside verified coverage. BL-032 remains open.

Balanced-campaign evidence, 2026-10-04: [50 five-policy runs](../Reports/BalanceSimulation/20261004-124706-435-campaign/verification.md)
recorded 8,071 waves, 6,268 snapshots and 12 reached locations. Archive/viewer payload
and final snapshot consistency were checked; temporary actors/modifiers were absent
after execution. Cold seeds 106/110 had no remaining supported numeric frontier
within the selected starter route and retained 3/7 points. This narrows numeric
policy coverage but does not close BL-032 or validate full cold/special/gem gameplay.

Adaptive policy evidence, 2026-10-04: [25 five-policy campaigns](../Reports/BalanceSimulation/20261004-135038-237-campaign/verification.md)
ran 3,535 normal and 2,683 probe waves. Frozen trial budgets/XP/seeds and progression
log isolation were checked; 156 changed layouts were committed, with 41 normal-stage
wins following changed-layout commits. On seeds 101–105, mean strength progression
improved 17→25 but dexterity regressed 51→42; elemental means stayed 14. The current
stage-only objective and persistent growth priorities can harm later progression;
this is a measured tool/policy limitation, not an established gameplay defect.
BL-032 remains open. No gameplay source, assets or profile-save contract changed.

Campaign simulator update, 2026-10-08: isolated bots now allocate sockets, retain
numeric local gems, buy from unlocked shops with production stock/gold/inventory
checks, and install through InventorySocketService. Gold completion rewards are
handled explicitly; the old item-only adapter would dereference a null Item for
these newly authored rewards. The adapter also preserves float skill-point and
node-cost values instead of the old integer assumptions. Compilation against the
installed Unity/game assemblies passed; all 15 balanced campaigns completed on
seeds 101–105 with 53 purchases and 53 socket insertions. Final gold/socket counts
match the last snapshots for all bots. This does not close BL-032 or verify UI navigation, influence/bridge
gems or special modifiers. See [runner scope](../Tools/BalanceSimulation/README.md#campaign-shops-and-local-gems-2026-10-08).

Simulator policy finding, 2026-10-08: the v1 heuristic rewarded BarrierCapacity
without checking barrier charges/mask or MysticNegation, allowing ineffective gem
purchases. Decision policy v2 projects current-build stat gains and models both
barrier absorption and the independent capacity/negation synergy. Compilation and
scoped metric checks passed; live campaigns and performance remain unverified due
to unavailable Pipeline discovery. This is a bot-policy issue, not a gameplay
Barrier defect, and does not close BL-032. See [policy v2](../Tools/BalanceSimulation/README.md#counterfactual-decision-policy-v2-2026-10-08).

Simulator policy v2 live follow-up, 2026-10-08: [all 15 requested campaigns](../Reports/BalanceSimulation/20261008-192754-223-campaign/verification.md)
finished without adapter errors. No BarrierCapacity gem was purchased; all 64
purchases had positive v2 scores and were inserted. Final snapshots matched final
gold/socket counts, and no temporary actors remained. This resolves the preceding
live-execution gap for this cohort, not every possible build/forecast. Mean
progression increased, but 238 attribute nodes also changed from 2 to 1, so this
is not a controlled algorithm-only improvement measurement. BL-032 remains open.

Bot node coverage, 2026-10-09: the owner's STR heat-map example was traced to a
BigNode whose +24% Armor is paired with GainAttackProgressOnHit_0.05. V2 excluded
the whole node because one modifier was nonnumeric. The owner requested no node
exclusion and a general 3.25-small-node directional estimate for major/special
nodes. V3 removes the type/modifier filter, preserves subtype/infinite investment,
and admits all frontier major nodes to detailed evaluation without per-node IDs
or a special-case modifier allowlist. Compilation passed; live v3 coverage remains
unverified. Historical viewer exclusions are now visibly marked. See
[policy v3](../Tools/BalanceSimulation/README.md#all-node-directional-policy-v3-2026-10-09).

All-node v3 live follow-up, 2026-10-09: [15 balanced campaigns](../Reports/BalanceSimulation/20261009-161427-810-campaign/verification.md)
completed without adapter errors. All 2,812 catalog nodes were admitted; 458
major/special nodes were allocated, and the owner's screenshot node was selected
by 2/5 STR bots. Mean cleared stages were STR 95, DEX 93, INT/lightning 93
(previous v2 means 51 / 95 / 15). All 137 positive-score gem purchases were
inserted. Final gold/socket/investment data and temporary-object cleanup matched.
This supersedes the live-v3-pending note for this cohort. Repeated infinite
investment did not occur; adaptive respec and individual special-modifier behavior
remain unverified. This does not close BL-032 or imply every strategy improved.

Balance-agent stage-one checkpoint, 2026-10-09: the external campaign adapter
was found to run unregistered actors, causing immediate modifier rebuilds, and
to omit EnemyUnit's injected player target, preventing player kill notifications.
Both bindings were corrected outside Assets. Live diagnostics confirmed deferred
Mods processing and exactly one kill event; two short three-strategy datasets
matched exactly. Actor cleanup and unchanged scene were checked. This is a bounded
contract/repeatability checkpoint; independent complex-mechanic Play Mode parity
and remaining coverage are still open. See [evidence and limits](Reference/BalanceAgentStage1.md).

Stage-one representative Play/Edit parity, 2026-10-09: an isolated native Play
Mode project using byte-identical gameplay DLLs matched 750 simulator snapshots
across Pain/Scar, received-effect repetition/unbinding, barrier loss/Surge/hit
progress and Ignite pool/expiry/DoT gating. Complete traces and semantic transitions
were checked, not just successful process exit. Main gameplay files and scene were
unchanged; the temporary project was cleaned after preserving evidence. This closes
the representative native-lifecycle gap for these scenarios, not all mechanics or
BL-032. See [evidence](../Reports/BalanceSimulation/20261009-175543-107-play-parity/verification.md)
and [remaining stage-one scope](Reference/BalanceAgentStage1.md).

Standalone/learning follow-up, 2026-10-09: [Balance Lab](Reference/BalanceLab.md)
now starts without Codex and persists settings, jobs, model versions and paired
comparisons. A live three-strategy batch updated 13 feature weights and recorded
65 context/action memory entries. Two frozen evaluation cohorts on new seeds
matched their full gameplay records; stop/resume preserved the completed episode.
A subsequent two-batch run used each newly learned model in the next batch and
published input/output model provenance. These checks establish tool operation,
not better agent strength. Influence/bridge choices, broad mechanic fidelity,
long-run learning quality and BL-032 remain open. See the
[scoped check record](../Reports/BalanceSimulation/Lab/verification-20261009.md).

Balance Lab follow-up, 2026-10-10: the completed 225-campaign job had 15 valid
updates, but a maximum accumulated feature-weight delta of only 0.00097206.
Trainer v2 removes per-decision averaging before the episode average and keeps
gradient-norm clipping. Its saved-batch replay is prospective, not evidence of
better gameplay. All 15 epoch reports were rebuilt from saved data, with precise
weight deltas and sampled/output model labels added to the UI. Polling previously
rebuilt every job card and closed expanded history every 2.5 seconds; unchanged
lists now stay intact, and updated lists restore open/table/page scroll state.
UI-script syntax was checked; browser interaction remains unverified after the
browser tool stopped because it could not identify the URL confidently. The
machine-readable record is local at `Reports/BalanceSimulation/Lab/verification-20261010.json`.
[Balance Lab workflow](Reference/BalanceLab.md)

BL-032 campaign update, 2026-11-20. The external campaign now applies player-bound
enemy generation rules and shares the game's first-wave attempt setup. A short fire
campaign completed two locations from the current Editor scene. Individual modifier
effects and balance deltas remain unmeasured. [Campaign coverage and sources](Reference/BalanceAgentStage1.md#campaign-coverage-reviewed-on-2026-11-20).

Balance Lab interruption follow-up, 2026-11-20. Both repeated episodes in the
75-campaign job had finished before their first attempts stopped. The worker now
recovers finished episodes and tolerates a locked shared index. The exact cause
of the first process exit is unknown. [Evidence and verification](Reference/BalanceLab.md#persistence-interruption-and-comparison).

Balance Lab update, 2026-11-21. Policy training was retired. Historical results
remain available for wave analysis. Current checks use the ordinary bot, with
stage targets and per-attempt entry states for replay. [Workflow](Reference/BalanceLab.md).

BL-032 evidence update, 2026-11-01: the
[shared tree and battle Wisp visual](Systems/SkillTree.md#node-wisp-previews-2026-11-01)
compiled and was wired through Unit and BigNode prefabs. Bounded MainScene Play
Mode inspection confirmed ten matching node grants, sampled orbit movement,
hide/show behavior and unchanged Wisp containers at Power -1, 0 and 1. A node
camera capture was inspected. No target-device performance measurement or full
combat playtest was performed; the broader verification gap remains open.

BL-032 evidence update, 2026-10-11: the new ailment visual layer compiled in
Unity and ShaderUtil reported no messages for the base shape and two new shaders
after fixing a reserved identifier. An isolated render covered five effects on
circle/square/triangle, with a close-up used to correct Bleed particle silhouette
and contrast. Shared Unit prefab material wiring was applied through Unity APIs.
Combat event playback, overlap with weapon/barrier/wisp visuals, target-device
performance and pause/pool behavior were not playtested; BL-032 remains open.
See [implementation and limits](Reference/AilmentVisualRendering.md).

Visibility follow-up for BL-032, 2026-10-11: C# recompiled and the three shader
diagnostic lists remained empty after stronger/growing application effects,
perimeter-moving Overcharge and grouped Bleed drops from wound marks. An isolated
six-moment sequence covered all five effects on three shapes. This is rendered
phase evidence, not combat-event playback or target-platform performance evidence;
the remaining BL-032 scope stays open.

Shape refinement for BL-032, 2026-10-11: a v3 isolated sequence and Bleed close-up
were rendered and inspected for smaller top-down Ignite, two local Chill bursts without a ring,
contracting Overcharge arcs and blood-blotch sources. This remains scoped render
evidence; normal combat overlap and target-device performance are still unverified.
The C# import completed and current ShaderUtil lists for the three affected
shaders were empty. The unrelated MainScene working changes were preserved.

Overcharge path follow-up, 2026-10-11: v4 preview frames were inspected after
making the zigzag spatially fixed and moving only its leading reveal/trailing
fade. Current shader diagnostics were empty; actual combat overlap and device
performance remain outside this bounded check.

Removal follow-up for BL-032, 2026-10-11: the retiring visual state uses a
0.3-second default and enforced 0.35-second maximum. A direct render sequence
covered fade/shrink, center-out thaw and tagged particle retirement across all
three shapes; the 350 ms frame contained only the base units. Actual combat
callback playback remains source-reviewed rather than playtested.
The subsequent Overcharge removal revision holds its leading edge and contracts
the tail toward it, replacing uniform line dimming while preserving the deadline.

BL-032 evidence update, 2026-10-12: the BonusZone aura compiled and was applied
to the existing nine-point linear SpriteShape in MainScene. A composited Play Mode
Game View capture verified transparent cyan fill, glowing contour and readable
nodes/links. See the [implementation record and screenshot](Reference/BonusZoneVisualPlan.md#implementation-record).
This closes only the scoped appearance/wiring check for that zone; arbitrary
outline edits, far zoom and target-device performance remain unverified. One
Pipeline framing timeout during Play Mode initialization was resolved by retrying
after the scene was ready; it was a tooling error, not an observed aura failure.

BL-032 evidence update, 2026-11-07: BonusZone fill and border now reuse the shared
painterly shading, with broad stepped teal/cyan/mint bands, sparse motes and a
quieter contour. Both live Editor shader imports returned empty ShaderUtil message
lists, and a 1600 x 1000 offscreen Edit Mode render was inspected. The camera was
restored and the already dirty MainScene was not saved. See the
[dated refinement record](Reference/BonusZoneVisualPlan.md#painterly-refinement-2026-11-07).
No new Play Mode check, tests, build or profiling was performed; far zoom,
arbitrary outline edits and target-device performance remain unverified.

BL-032 corner follow-up, 2026-11-07: `BonusZoneAuraVisual` now samples native
cubic curves at SpriteShape quality, superseding its linear-only restriction.
The current open MainScene outline was rounded from 11 linear vertices to 22
Broken points with Undo; gameplay membership was unchanged. Compilation completed
with `failed:false` and no errors, and a 1600 x 1000 offscreen Edit Mode render
showed matching rounded fill and contour. That pass saved the C# and left the
rounded spline in the open scene; the owner subsequently saved MainScene before
the source pass below. See the
[corner refinement record](Reference/BonusZoneVisualPlan.md#rounded-corners-2026-11-07).
No Play Mode check, tests, build, profiling or generalized curved-outline and
self-intersection checks were performed.

BL-032 source follow-up, 2026-11-07: the compact movable copper source and numeric
label are authored in `BonusZoneSource.prefab` and saved in MainScene. The old
paragraph is inactive; the existing hover tooltip shows the total modifier,
per-active-node rule and active count. Source energy, fill and border share Tint,
and local source energy is clipped by the native zone fill. Compilation completed
with `failed:false`, and all three shader-message lists were empty. Advancing
Play Mode frames, pointer ownership/exit, the actual zero-bonus display and a
temporary red near-edge placement were verified and visually captured. Source
count notifications now cover actual changes after silent-restore collection.
The original 20 member references and modifier were preserved. See the
[source record and limits](Reference/BonusZoneVisualPlan.md#movable-source-and-hover-description-2026-11-07).
This closes the scoped saved authoring, zero-bonus hover and moved/color-changed
source check; nonzero live count transitions, arbitrary placements/outline shapes,
far zoom and target-device performance remain unverified. No tests, build or
profiling was run for this source pass.

BL-032 scoped combat-presentation follow-up, 2026-11-18: the shared Unit prefab and
both variants now author independent attack, evade, hit and block-recoil layers,
an offhand weapon and a generated shield. Compilation completed with
`failed:false`. A disposable Edit Mode preview captured 31 poses and five actual
hand-aware attack dispatches covering preparation, ordinary/dual strikes,
progress jumps/rewind, defence, pause/suppression and reset. Read-only MainScene
inspection confirmed inherited references; its pre-existing unsaved state was
preserved. The existing hit timeline now cleans up on disable and retargets from
the displayed pose; partial blocks avoid a second knockback. See the
[source, captures and exact verification limits](Reference/CombatPresentation.md#verification).
This narrows the authored combat-animation gap; real Play Mode lifecycle/DI,
audio/VFX event overlap, accelerated wall-clock playback and target-device
performance remain outside this pass. No tests or player build were run.

BL-032 killing-blow follow-up, 2026-11-20. A lethal damage receipt disabled
the defender before its visual component received the hit. The defender now
requests the weapon impact immediately after barrier absorption. A scoped Play
Mode check applied lethal fire damage from a staff to an EnemyUnit prefab
instance. After the defender deactivated, exactly one StaffHit remained active
at its original renderer center with its tracer enabled.
See [attack hit visuals](Systems/CombatAndEffects.md#attack-hit-visuals-2026-11-05).

Later that day, all three weapons switched to a 70% impact scale and sampled
offsets around the target. A Play Mode check observed a different in-bounds
offset for each weapon and an active tracer on a lethal staff hit. A same-seed
render of the sword burst measured 115 × 105 pixels at full scale and
79 × 73 pixels at the new scale.
