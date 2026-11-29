# SkillTree agent guide

## Scope and verification

- Follow the user's requested outcome and preserve their ongoing edits. Start with
  the relevant code, asset or document and inspect the nearest existing analogue.
  Search project source in `Assets/` first. Use `Packages/manifest.json` and
  `Packages/` for dependencies, then `Library/PackageCache/` as read-only package
  source. Skip generated caches and unrelated systems.
- Keep searches and tool output focused. Read the relevant file ranges, Console
  entries or fields. Reuse what you already inspected. Ask when a focused pass
  leaves an essential entry point, mechanic or owner decision unclear. A requested
  survey or documentation pass can read further within its agreed scope.
- Write tests only when explicitly requested. Perform the minimum verification
  needed for the requested change. Additional suites, builds, audits and repeated
  checks require an explicit request. This takes precedence over the guides below.
  Documentation-only changes need relevant link and source checks.

## Live Unity Editor

Run Unity CLI commands that discover or contact the live Editor with
`sandbox_permissions: require_escalated` and explicitly target
`C:/UnityProjects/SkillTree`. The restricted shell blocks loopback and process
inspection. Do not disable the sandbox or broaden descriptor permissions.
Wait for readiness after compilation or domain reload before sending mutations.
Never blindly retry a mutation after an acknowledgement timeout.

`Assets/Editor/PipelineDiscoveryRecovery.cs` restores a missing discovery file via
the running server's heartbeat writer. It cannot start a stopped server. Recheck
its reflection hooks after Pipeline upgrades. For live C# commands and scoped
Editor verification, read [Unity Editor operations](Docs/Reference/UnityEditorOperations.md).
For tooling, regression runners, builds and deployment, see
[Editor and build tools](Docs/Reference/EditorAndBuildTools.md).

## Visuals and tooltips

- Use the existing DOTween pattern for timed UI, node and visual-property
  transitions when suitable. Inspect the nearest analogue. Preserve lifecycle and
  time scale. Kill owned tweens on retarget, hide, disable or destruction as
  needed, and retarget from the displayed value without completing the old tween.
  Avoid parallel coroutine or Update interpolation when the tween fits.
- Author static UI, layout, Images, TextMeshPro, fonts, materials, native VFX and
  references in prefabs or scenes. Use Rubik and serialized references. Runtime
  code controls gameplay, visibility, values and animation of authored objects.
  Avoid creating static UI objects or components at runtime when they can be
  authored in the Editor. Use authored or generated sprites for artwork and
  native particle/trail systems or shaders for
  effects. Avoid custom C# meshes or procedural Graphics for new UI artwork.
  Save assets used in Unity in the project, wire their references and preserve
  unrelated UI systems.
- For icon generation, discover Scenario's current ready **Icons** workflow.
  Give it a short subject and preserve its style, settings and **four variants**.
  Use direct model generation only by explicit request. Keep outputs in Scenario
  until download or Unity import is requested. The workflow inspected on
  2026-11-07 was `Icons — SkillTree batch 2026-11-04` with input `text12`.
- Keep player-facing descriptions concise, with gameplay rules only and no
  examples or parentheses. Modifier text states the trigger, conditions, chance
  or quantity and mechanic. Link named effects to their registered terms and
  put shared rules in their tooltips. Include only source-specific changes or
  actual exceptions. Do not invent stack caps or timed expiry.
- Keep names and titles plain text and preserve existing `linkedName` entries
  unless asked to change them. In descriptions, link standalone Crit, Crits and
  Critical to `crit` with their visible casing. Never nest keyword tokens.
- In Stat Window, apply the TextMesh Pro `Stat Tooltip` text style to stat names
  and headings with their own description tooltip. Update the style assignment
  whenever tooltip wiring changes. Use `Normal` for names and headings without
  descriptions, including rows whose numeric value has a formula tooltip.
  In Ailments and Debuffs, keep the effect name, description tooltip and marker
  on the effect subheading. Use short stat labels and plain values in its rows.
- When the task includes creating or updating a `TooltipDescriptionData` asset,
  update `Assets/Scripts/TooltipSystem/TooltipTerms.asset`. Register new terms,
  preserve existing term IDs and description references, and verify each link
  resolves to the correct asset. Modifier-only work follows the manual wiring
  boundary below.

## Task guides

Read the matching guide before starting the corresponding work.

| Task | Guide |
| --- | --- |
| Propose a mechanic, major node, special modifier or gem | [Mechanic design](Docs/SkillTree/MechanicDesignGuide.md) |
| Add or change a modifier | [Modifier implementation](Docs/SkillTree/ModifierImplementationGuide.md) |
| Fill, balance or review skill-tree node content | [Skill-tree filling](Docs/SkillTree/SkillTreeFillingGuide.md) |
| Create, extend, balance or review locations, enemy pools, bosses, affixes or level power | [Location creation](Docs/Locations/LocationCreationGuide.md) |

Combat is automatic. Build decisions come from tree allocation and gem
placement. Proposals require scoped source inspection and do not authorize
implementation. For modifier implementation, ask for the mechanic if essential
gameplay is unspecified. Reuse existing analogues. The modifier's own
ScriptableObject asset and meta and necessary English localization are in scope.
In modifier-only work, node assignment, other serialized configuration, icons
and tooltip wiring require explicit authorization. The implementation guide
covers the checklist, localization, manual wiring, icon prompt and verification.

Use the owner's authoring guides for balance rules. Historical balance
observations and existing assets are references. Inspection or documentation
requests do not authorize rebalancing. After location-content edits, run the
read-only `Tools/Locations/check_locations.py` check described in the location
guide. Locate or restore the intended checker if missing and report any
verification limit.

## Documentation

Use [Home](Docs/Home.md#follow-a-task) to find the relevant system and workflow.
Use the [project map](Docs/ProjectMap.md) for source entry points and the
[backlog](Docs/Backlog.md) for known issues in the affected area. Read the matching
system pages and only relevant dependencies. Check documented behavior against
the source when it matters. Recheck recorded risks before treating them as bugs
and update the matching backlog and system entries when investigated or fixed.

Update affected docs for changes to behavior, ownership, saves or verification,
and record clearly needed findings encountered during the task. Write in
English. Keep stable paths, relative links and Home/project-map navigation.
Preserve rule meaning and numeric values when translating older references.
Distinguish source findings, historical checks and verification performed now.
