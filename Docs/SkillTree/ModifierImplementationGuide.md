# Modifier implementation

[Home](../Home.md) · [Agent guide](../../AGENTS.md)

Apply this workflow when adding or changing a modifier. Start from the user's
actual mechanic description; if it is missing or still a template placeholder,
ask for it rather than inventing gameplay. Follow existing project patterns:
inspect analogues before implementation and avoid new architecture unless needed.
Existing analogues are a reason to reuse the established pattern, not to ask
whether to start fresh.

### Scope and serialized content boundary

- Implement the code portion: new or changed `.cs` files, battle logic, runtime
  bindings, events/hooks, enum values and localization keys as needed.
- Create and configure the modifier's own ScriptableObject `.asset` and `.meta`
  files as part of modifier implementation, using the requested settings and
  existing serialization patterns. Verify the script GUID and serialized values,
  and report the exact asset path in the final response. This does not authorize
  assigning the asset to nodes or changing other gameplay configuration.
- Leave node links, other gameplay/config `.asset`, `.prefab`, `.unity`,
  icon mappings, tooltip database entries and similar serialized configuration
  as **Manual Unity Editor Steps**. Do not create or configure them yourself,
  including through editor scripts or automation, unless the user explicitly
  overrides this boundary. When the task also explicitly calls for a
  `TooltipDescriptionData` asset, follow the [tooltip registration rule](../../AGENTS.md#visuals-and-tooltips).
- Localization string tables are the exception: they may be edited manually.
  Write only English localization text. Never invent `ru`/`de` translations;
  add empty entries only if ID synchronization requires them, otherwise list
  exact missing keys as translator TODOs. Preserve existing translations.

### 1. Analyze the mechanic and inspect analogues

Read [Stats and modifiers](../Systems/StatsAndModifiers.md), the relevant
[backlog](../Backlog.md) entries, and only the other system pages needed for this mechanic.
Inspect similar modifiers, effects and mechanics in the source. Briefly explain
which analogues were selected, why they fit, and the resulting code location and
implementation pattern.

Establish what the modifier does, when it triggers and who it affects. Classify
it as passive, reactive, conditional, special and/or effect-related. Decide
explicitly whether it needs `CreateRuntimeBinding`, a separate `BaseEffect`,
buff or debuff, new events/hooks, enum values or changes to battle flow. Reuse
existing lifecycle and event contracts wherever possible.

### 2. Present a checklist before editing

Mark each item as required or not applicable, with intended paths/identifiers
where known:

- Modifier `.cs` location and any separate effect `.cs`.
- Mechanic, binding, event/hook or battle-flow changes.
- `EffectVisualType`, status-icon visibility and effect display name.
- Localization table name, modifier-description key and English text.
- Effect-display-name key and English text, if needed.
- English table entries and any required empty `ru`/`de` entries or translator TODOs.
- Manual Unity Editor asset/configuration steps.
- Minimum compilation and behavior verification appropriate to the change.

This checklist is an implementation update, not an approval gate. Proceed with
authorized work unless essential gameplay requirements are unresolved.

### 3. Implement and review behavior, localization and UI

Implement the code using the selected analogues. Check stack/refresh/replace
rules, duration and expiry, event timing, affected targets, runtime binding
cleanup and relevant edge cases. Ensure the English description matches actual
code, including conditions, values and formatting placeholders.

Verify the actual localization table name and exact keys, including an effect
display name if needed. Check that missing configuration does not unexpectedly
expose class names or other player-facing fallback text. Explain any remaining
fallback or missing-text behavior that depends on manual setup.

Start equivalent trigger descriptions with the same `On …` phrase. Distinguish
`On Hit` from `On Hit Taken` and `On Attack`. Put the condition or chance next,
then the result. Use `per` for repeated quantities and keep the terms Added,
Increased and More aligned with the actual stat operation. Link named effects to
their shared rules and keep source-specific exceptions in the modifier text.

- `On Hit, gain [[0]].`
- `On Hit, [[0]]% chance to apply {bleed|Bleed}.`
- `On Hit Taken, gain [[0]].`

Determine whether the effect should appear in status icons, whether a new
`EffectVisualType` is necessary, and whether icon mapping, tooltip or display-name
configuration remains manual. State what the player will see before those steps
are completed. Do not imply the modifier is wired into gameplay when only its
code is implemented.

### 4. Provide an English icon-generation prompt

For each new modifier, write a ready-to-copy English prompt for another image
generation model. For an existing modifier being changed, provide or revise the
prompt to match its resulting mechanic. Describe a concrete visual symbol or
scene that communicates the mechanic, the focal subject, composition, palette,
lighting, background and style. Use available project icon references to guide
style; label a proposed style as a proposal if no reference was inspected.
Keep the silhouette clear and the composition readable at small skill-tree icon
sizes; avoid text, letters, numbers, logos and watermarks. Do not imply that an
image was generated, imported or mapped: this deliverable is the English prompt,
and asset setup remains a manual step unless separately requested.

### 5. Verify and report

For code changes, run the available scoped compilation/build check and report
the actual command or tool and result. Prefer compilation over a full player
build when sufficient. If unavailable, state the limitation and what remains
unverified. Separate unrelated warnings from errors caused by the change.
Follow the [project verification scope](../../AGENTS.md#scope-and-verification): do not write tests unless asked
or expand into extra suites, builds or audits. Documentation-only edits require
only relevant link/source checks, not Unity compilation.

The final response must include:

- What was implemented in code and the chosen analogues/pattern.
- Changed `.cs`, localization and documentation files.
- Exact localization table names, keys and English texts (including effect names
  when applicable); distinguish added entries from proposed/manual entries, and
  list any empty `ru`/`de` entries or translator TODOs. If none are needed, say so.
- **Icon Generation Prompt**: the complete English prompt.
- **Manual Unity Editor Steps**: concrete asset creation and wiring instructions,
  including modifier settings, node links, icons and tooltip entries as applicable.
- Verification actually performed, outstanding risks and remaining work.
