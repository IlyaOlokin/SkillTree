# Localization and language settings

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Menus](MenusAndScreenFlow.md)

Status: **source-reviewed, 2026-09-28**. Covers string lookup, formatting and menu
language persistence. Locale/table asset names were inspected; translation coverage,
font coverage, scene bindings and live language switching were not tested in Unity.

## String ownership

`GameLocalization` wraps Unity Localization string-table lookups. Its named tables are:

| Table | Helper / purpose |
| --- | --- |
| Descriptions | Get, GetContent, GetDescription; RuntimeTable and ContentTable both alias this table |
| Modifiers | GetModifier and FormatModifier |
| MainMenu | GetMainMenu and LocalizeMainMenuValueOrKey |
| GameUI | GetGameUI and FormatGameUI |
| Enemies | GetEnemy |
| Tutorial | TutorialDefinition and window labels |

Assets under `Assets/Localization` also include StaticText tables; these are not
listed as a GameLocalization constant. Do not assume the wrapper enumerates every
table or every scene-level localization binding. English, German and Russian locale
assets exist under `Assets/Localization/Locales`; their existence does not prove
every key has a translation in all three languages.

## Lookup and fallback contracts

The helper calls StringDatabase.GetTableEntry and obtains the entry's localized
string. Missing settings, blank table/key, missing entry or empty returned text
produce a lookup failure. GetFromTable returns the supplied fallback (or empty
string for a blank fallback). LocalizeValueOrKey instead returns the original
input when lookup fails; a missing key may therefore become visible as raw text.

The wrapper does not wait explicitly for initialization, catch all lookup errors,
or implement its own fallback-locale traversal. Package/table settings remain
separate from this source-level fallback behavior. Inspect those settings when
diagnosing startup text or language fallback rather than inferring them here.

`LocalizeEnum` uses `enum.<EnumTypeName>.<Value>` in Descriptions with a pretty-name
fallback. Renaming enum types/values can change lookup keys even without changing
the table helper. HumanizeIdentifier only inserts spaces before uppercase letters
following non-uppercase letters; it is not a translation mechanism.

## Formatting and embedded terms

The project's Format helpers replace `[[0]]`, `[[1]]`, etc. with each argument's
ToString value; null arguments become empty strings. Replacement is sequential
string replacement, not a full format-string parser or an explicit culture policy.
Unused placeholders remain. Preserve these tokens when translating.

Tooltip content can separately contain `{termId|visible text}` tokens, formatted
by TooltipTextLinkFormatter into TMP links. Keep the ID stable while translating
the visible label. GameLocalization itself does not turn those tokens into links;
the consuming presentation must invoke the formatter. Tooltip ownership, pinning
and nested-window behavior are described in [HUD and tooltips](HudAndTooltips.md).

Registered tooltip terms author title keys in Descriptions. TooltipDescriptionData
resolves its title in the selected locale, then explicitly tries English when the
localized title is missing. Gem, Damage Debt and Bleed Physical Damage opt into
the same English fallback for their description bodies. Other tooltip assets use
the existing description lookup and global fallback policy. Newly added term
titles are English-only until translated. Existing localized name entries are
retained.

## Selecting and saving a language

`MenuLanguageNodeAction` waits for localization initialization before initial node
selection. It prefers a valid saved language code, otherwise the current selected
locale, otherwise the first available locale. Node locale matching ignores case
and uses the locale code; optional name matching is available for authored nodes.

User allocation resolves the configured locale, sets SelectedLocale when different
and saves its code when changed. Initial selection applies the preferred locale
without saving it again. Missing settings or an unresolved configured locale logs
a warning. See [menu allocation](MenusAndScreenFlow.md) for graph and zone checks
that can affect selecting the node.

The language code lives in CloudSettingsService's separate settings document,
not the character snapshot. Despite the name, that service uses local SaveFileStorage;
no remote synchronization is established by this code. The menu action accepts an
injected service or constructs and loads a local fallback. Defaults use an empty
languageCode. See [save storage](SavesAndProfiles.md) before changing file ownership.

## Refresh is the consumer's responsibility

GameLocalization is a static lookup helper, not a global text-refresh service.
Inspected subscription sites include EnemyDataText, WaveUI, PlayerStatsWindow,
BonusZoneVisual and MenuVolumeZoneVisual. They subscribe to SelectedLocaleChanged.
TutorialWindow resolves its text when showing a topic and does not refresh an
already-visible topic on locale change. Do not extrapolate one component's refresh
behavior to every label or cached tooltip.

## Authoring and verification

Use the correct table and stable keys, preserve formatting/link tokens, and verify
literal fallback behavior. Location/enemy additions still follow the required
RU/EN/DE work in the [location guide](../Locations/LocationCreationGuide.md).
Writing this project's documentation in English does not remove game locales.

Recommended checks: first launch with no saved code; invalid saved code; switching
language with open windows; missing/empty entries; literal text; argument formatting;
term links; long translations and font glyphs. These checks were not run here.
This page is not a translation-completeness audit.

## Stat Window effect groups

The [Ailments and Debuffs groups](HudAndTooltips.md#player-stats-hover-descriptions-and-formulas-2026-10-26)
use the existing `tooltip.term.*.title` entries for effect names. Their rows share
five `ui.playerStats.stat.*` entries in Descriptions for Chance, Power,
Mitigation, Duration Reduction and Avoidance. English, Russian and German tables
contain those short labels. Keep the effect name in the group heading when
editing the row translations.

## WaveUI level abbreviation (2026-11-18, historical)

The [battle stage strip](HudAndTooltips.md#battle-stage-strip-2026-11-29)
now uses local stage numbers and `Descriptions/ui.wave.progress`. The old
level-abbreviation entry is retained in the table.

`Descriptions/ui.wave.level` contains `Lvl [[0]]` in English, matching WaveUI's
fallback and the authored MainScene label. Its shared translator comment requires
a short, recognizable abbreviation for level, with normal locale casing instead
of all caps. Preserve `[[0]]`, which inserts the selected level number. Russian
and German translations remain translator TODOs and use the existing fallback
behavior until supplied.

Verification was limited to source, serialized entry IDs, placeholder and comment
checks. No live Editor, Play Mode, tests or build were run for this text change.

## Freeze ailment wording (2026-11-05)

Updated existing English entries in `Descriptions`:

- `description.ailments2`: `{ignite|Ignite}, {chill|Chill}, {freeze|Freeze}, {overcharge|Overcharge} and {bleed|Bleed} are ailments.`
- `description.ailments3`: `For {bleed|Bleed}, {ignite|Ignite}, {chill|Chill} and {overcharge|Overcharge}, base application chance equals matching hit {damage|damage} as a percentage of the target's Maximum Health.`
- `description.freeze2`: `Freeze is an {ailment|Ailment} that prevents attacking for 2 seconds.`

This exposes Freeze's existing ailment membership without suggesting it uses the
ordinary damage-derived ailment roll. The existing `ailment` and `freeze`
registrations still point to `Descriptions/Ailments.asset` and
`Descriptions/Freeze.asset` under `Assets/Scripts/TooltipSystem`; their stable
keys and GUIDs are unchanged. No tooltip asset or database rewrite is needed.
Russian and German translations of these three revised entries remain translator
TODOs; existing translations are preserved.

`Assets/Scripts/Battle/Effects/Freeze.cs` uses the same revised `description.freeze2`
text as its English fallback. Live Editor readback resolved both registered
glossary assets and all five of their existing description keys. Compilation
completed with zero errors and compiler warnings; no combat playtest was run.

The new [no-ailments modifier](StatsAndModifiers.md#modifier-while-free-of-ailments-2026-11-05)
adds its own two English `Modifiers` entries and links the same `ailment` term.

## Tooltip glossary update, 2026-10-26

The glossary now registers `ailmentGuard`, `barrierCapacity`, `crit`, `lifeSteal`,
`mysticCleansePerSecond`, `mysticNegation`, `lowLife`, `fire`, `cold`, `lightning`,
`healingReceived` and `blockPowerMomentum`. Their assets live in
`Assets/Scripts/TooltipSystem/Descriptions`; titles and bodies use Descriptions.
New text is English-only; Russian and German translations remain TODOs.

`Ailment Chance` links only its Ailment word. `Crit Damage Bonus` links only Crit,
with Damage left plain. Low Life is one linked term; its description states the
default inclusive 25% Health threshold, matching Unit.IsOnLowLife. Light and
Darkness descriptions now explain negation and their respective absorption.
Power describes effects, modifiers and node bonuses.

Follow-up: standalone Crit, Crits and Critical mentions are now linked throughout
description prose and C# fallbacks, preserving visible spelling and case. Names,
titles and enum display labels stay plain text; AGENTS.md records this authoring
rule. Existing composite links and dedicated linkedName entries are preserved.
Barrier and Barrier Capacity descriptions explicitly identify Physical damage as
the default absorbed type. Physical damage, Defence and combat tutorial wording
use the same terminology; Defence names Barrier Capacity instead of the obsolete
"barrier power" label.
The follow-up scan checked all locale tables: description prose has no remaining
unlinked standalone Crit variants, name/title fields contain no keyword tokens,
and all 17 linkedName values remain unchanged. Unity recompilation completed
with zero errors and warnings; no tests or gameplay playtest were run.

All Attributes, Attributes, Attack Speed, Barrier Count, Barrier Regeneration
Speed, Bleed Physical Damage, Distract Mitigation, Elemental Resistance, Evade,
Parry Power and Sunder Mitigation intentionally use plain text in edited prose.
StatTypeTooltipFormatter applies the same policy to the corresponding stat names
and maps CritChance/CritDamageBonus to `crit` and AilmentChance to `ailment`.
Existing `linkedName` entries were explicitly preserved; their content is outside
this cleanup, including the existing BleedPhysicalDamageBuff linkedName token.

The trailing newline was removed from the shared `description.relentlessMomentum2`
key and from DarknessAbsorption's `description.darknessAbsorption3` reference.
Their existing IDs and translations are preserved.

Block Power Momentum's modifier text contains only the trigger and a linked buff
name. The registered buff description reuses `effect.blockPowerMomentum.description`;
BaseEffect and the combat icon use that same glossary asset. See
[HUD and tooltips](HudAndTooltips.md#glossary-and-buff-descriptions-2026-10-26).

Verification: `unity recompile --project-path C:/UnityProjects/SkillTree --format json`
completed with zero errors and warnings. A read-only live Editor `eval` loaded all
12 new descriptions and checked their English titles, body keys and nested terms,
plus both corrected existing keys. Existing linkedName values were compared with
the pre-change content. No tests, player build or pointer-hover playtest were run.

## English wording review (2026-12-04)

The source review matched 1,248 English keys to values across eight string-table
collections and found no missing or blank English values for those declared
keys. The Items collection has no entries. Item text is authored in Descriptions
and in individual item assets. Two English Parry values in Descriptions have no
shared keys. Registered tooltip references, active content, and selected
runtime lookups were reviewed separately from table coverage.

The [review page](../../Tools/Localization/EnglishReview/dist/index.html) records
the original wording and source evidence. The owner-approved pass added 22
English modifier keys, standardized equivalent trigger wording, added active
enemy-affix names, and corrected the shared Elemental Resistance affix key. The
Infinite Node line moved from GameUI to Descriptions with its stable ID and all
three existing translations. Gem and Damage Debt now use Descriptions from
their glossary assets. The two unkeyed Parry values are retained. The historical
Bleed Physical Damage `linkedName` now resolves to the registered glossary and
the modifier links to that same term. Its status tooltip still displays the
applied damage bonus and duration. Both tooltip paths were checked in Edit Mode.

Approved combat changes are documented under [damage receipt](CombatAndEffects.md#damage-and-resource-boundaries)
and [attack resources](ReactiveCombatEffects.md#stored-attack-resources).
The new modifier entries and the changed English descriptions still need
matching translations where locales have no corresponding wording. The enemy
affix keys were added in all three supported languages. Unity verified 1,278
English keys with no missing values, 67 registered term references, and the
Infinite Node migration in all three locales. Compilation reported zero errors
and 28 warnings in files outside the implementation changes. The location check
reproduced the 12 errors and 11 warnings already recorded in the location guide.
No Play Mode session was run.

## Source entry points

- `Assets/Scripts/Localization/GameLocalization.cs`
- `Assets/Scripts/MenuTree/MenuLanguageNodeAction.cs`
- `Assets/Scripts/SaveSystem/SaveSettingsServices.cs`
- `Assets/Scripts/SaveSystem/SaveDataModels.cs`
- `Assets/Scripts/TooltipSystem/TooltipTextLinkFormatter.cs`
- `Assets/Scripts/Tutorials/TutorialDefinition.cs`
- `Assets/Scripts/Tutorials/TutorialWindow.cs`

Related: [tutorial authoring](../Tutorials/README.md), [audio settings](Audio.md),
[stats and modifier descriptions](StatsAndModifiers.md).
