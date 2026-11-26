# Combat log plan

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Combat](../Systems/CombatAndEffects.md) · [Defences](../Systems/DefencesAndResources.md) · [HUD](../Systems/HudAndTooltips.md)

Status: **implemented, 2026-11-05**. The original design below is retained alongside
the [implementation record](#implementation-record). Combat receipt observation,
the ten-entry history, authored UI, scene wiring and English localization are now
present. Unity compilation and scoped isolated Play Mode checks passed. No player
build or automated test suite was run. Design example numbers are illustrative;
the implementation record distinguishes measured verification results. The current
contract is a newest-first, always-live list of at most ten attacks; the initial
frozen-inspection verification is historical and was superseded by the corrections
recorded below. The permanent scrollbar was checked programmatically in isolated
Play Mode, including its authored pointer-down reveal-cancellation callback.

The [current-level summary](#level-summary-2026-11-09) added on 2026-11-09 is
independent of that ten-entry history. Its verification is recorded separately
from the historical list checks below. The [in-game menu entry](#in-game-menu-entry-2026-11-13)
supersedes the original square toolbar toggle.

## Recommendation

Add a collapsible drawer in the narrow battle screen containing **the last ten
resolved attacks, newest first and always live**. The owner selected this limit on 2026-11-05 after rejecting
the proposed large history as difficult to navigate. Each entry has an expandable
explanation. Keep the collapsed entry readable
as a short sentence: who attacked whom, the outcome and damage types. Put defensive
amounts on a secondary line and the calculation behind expansion. No fixed numeric
columns, permanent six-type grid or per-modifier calculation dump.

This is a medium feature spanning combat receipts and authored UI. The combat
pipeline, formulas, stat system, save format and effect architecture do not need a
global rewrite. Existing events alone are insufficient for an accurate breakdown.
An immutable result and a few explicit observation points are required.

## What already exists and what is missing

| Need | Inspected support | Planned addition |
| --- | --- | --- |
| Attacker and actual target | `AttackContext.Attacker` / `Defender` | Stable session-local actor identity and display-name snapshot |
| Damage types and crit | Six `DamageInstance` components, crit flag and layer count | Immutable numeric copies; never retain the reused `DamageInfo` |
| Miss, block, parry | `AttackContext` flags and Unit events | One completed result, including the early evasion return |
| Armor, resistance, mitigation | Explicit sequential stages in `AttackProcessor` | Capture typed values before and after changed stages |
| Barrier absorption | Exact absorption and spent charges calculated inside `Barrier.TakeDamage` | Expose those local results before callbacks; charge-change events alone are insufficient |
| HP damage and deferral | `Unit.ReceiveDamage`, `Health.TakeDamage`, pre-HP hook | Immediate/deferred typed payload, HP before/after, overkill and latched death |
| Mystic result | Signed absorption in `MysticHealth` | Typed incoming impact and signed resource change as separate fields |
| Time | `BattleTickSystem.SimulationTime` | Sequence and attack/cause IDs for same-tick ordering |
| Effects | Accepted source/target application notification | Optional child annotations; an observation hook for paths intentionally omitting gameplay notifications |
| DoT and debt payments | Separate `ReceiveDoT` and direct debt-payment paths | Outside the ten-attack first version; these cannot be recovered from attack events |
| Window | uGUI, TMP, Rubik, shared UI skin/tooltips and pause controls | Authored drawer/entry/detail prefabs, presenter and bounded history service |

Before this feature was implemented, no combat-log/history service was found in
the inspected runtime scripts.

## Player-visible information

### Collapsed attack

Show attacker → target, a damage headline or named outcome, and the nonzero damage
types. Do not display timestamps, wave/location headings, “Example” labels or a
retention-capacity subtitle. Keep simulation time and encounter identity internal.
Use English text in the design preview. Use the two largest type components and a
small additional-types count if needed; expansion reveals all present types.
Use text and icons together, with existing damage-type colors as supporting cues.

Mark the player's outgoing attacks with a narrow green accent and green
attacker/target text; use red for attacks directed at the player. Keep the main
panel and numbers in the established warm skin, rather than coloring the entire
card. The participant labels remain readable independently of color. Use **bold**
for the primary damage amount, important defence amounts and final detail total.

The damage headline sums **all six components of the final attack payload**,
including Light and Darkness. These types use the same headline and type display
as the others. This presentation sum is not a claim that every component subtracts
Health: the expanded receipt separately shows actual Health damage and signed
mystic change, without altering combat arithmetic. If an attack is lethal, show a
kill marker. Living HP removed and overkill are retained internally but omitted
from the player-facing details. Do not call the entire
applied amount living HP lost. Typed amounts describe the applied attack payload;
do not invent which type consumed the last remaining HP.

Example entry, shown here in English for documentation:

> Enemy 3 → You · 42 damage
>
> Physical 28 · Fire 14
>
> Block 30 · Barrier 48

Show a visible **CRIT** label on critical attacks, or **CRIT ×2**, **CRIT ×3** for
multiple critical layers. Use bold warm-gold text so it remains distinct from
the green/red direction accent. Ordinary hits need no “Normal” label. Block,
parry and killing blow are small labels, not separate spam entries.
Successful zero-power block remains a Block label, without
claiming that it prevented damage. Parry has its own additional prevented amount;
do not double-count the block component. When the final typed damage is zero, lead with the
actual outcome: evaded, fully blocked, absorbed by Barrier, or damage deferred.
Multiple contributing defences belong in the same record.

### Expanded explanation

Expand a single entry inline. Use bold section headings and blank spacing for
the incoming attack, each changed defence stage, any deferral and the result.
Keep only changed, relevant stages in calculation order. A stage states a short
delta and remainder, such as **Prevented 20 · Remaining 130**; an increase uses
**Increased by** instead. Show all incoming/final types and the remaining per-type
breakdown after every changed defence stage. For conversion and mystic negation,
show per-type before/after transitions. Use a
vertical account of the damage rather than a table. A simple mixed
hit can read:

1. Incoming attack: 150, comprising Physical 100 and Fire 50.
2. Armor prevented 20 Physical; resistances prevented 10 Fire.
3. Block prevented 30; 90 remained.
4. Barrier absorbed 48; 42 remained. Show actual charges spent if any.
5. Applied to Health: 42, comprising Physical 28 and Fire 14.

This illustration assumes a barrier mask protecting both present types; the
innate mask normally protects Physical only. Values must come from the executed
pipeline, never from UI recalculation or an assumed mask.

Other relevant details are critical layer count, additional parry prevention,
damage increases from negative resistance, pre-mitigation type conversion,
nonzero damage mitigation, postponement, mystic change, HP before/after and
overkill. Format stage deltas with the correct direction. A change need not be
damage prevented. The current mystic-negation section shows the total typed
reduction and changed Light/Darkness components; it does not claim that the whole
reduction equals the flat negation amount, since opposite types can also cancel.

### Special outcomes that must be represented correctly

- **Evasion:** no damage amount is calculated in the current pipeline. Show an
  evasion outcome; do not invent a numerical amount avoided.
- **Mystic damage:** Light and Darkness appear as ordinary damage types in the
  headline and type breakdown. In combat they change dangerous signed absorption,
  rather than directly subtracting HP; the expanded receipt distinguishes these
  resource results. Opposite exposure may decrease, cancel or flip type. Death
  can occur while HP is positive. Never call this protective barrier absorption
  or mislabel the six-type presentation total as damage to Health.
- **Damage debt:** show damage deferred by this attack separately from immediate
  HP damage. Deferred damage is not prevention. A pure-debt attack can show zero
  immediate HP damage and a deferred amount. Subsequent debt-payment ticks are
  outside the first version rather than being misreported as new attacks.
- **Ailments:** current application precedes block. A fully blocked attack can
  still apply an ailment. If application annotations are included, show accepted
  application/refresh, not an unverified attempt or generic OnHit callback.
- **Lethal-strike mini-games:** pending or successfully cancelled attacks do not
  become log entries. Failure/expiry later resolves the actual enhanced attack
  once, which is recorded normally. Do not fabricate an evade or a zero-damage
  landed hit for cancellation.
- **Death and overkill:** preserve both before cleanup/reuse. Capture whether the
  HP or absorption threshold triggered death at the resource operation, not by
  checking whether an actor remains active later.

### Boundaries of the first version

This is an attack log, not a complete resource timeline. Do not add standalone
Bleed/Ignite ticks, debt payments, regeneration, buff changes or proc messages
to the ten-entry list. Accepted effects caused by an attack can be annotations
inside that attack's details, without extra rows.

DoT attribution is also a separate technical issue: current Ignite merges pools,
and merged Bleed loses origin information. Exact future attribution requires
additional effect bookkeeping. Never infer an attacker from the latest hit or
pretend that ten attack records explain every HP change. A death caused by an
out-of-scope periodic payment must not be attributed to the last ordinary hit.

## Retention: ten completed attacks

Keep **ten completed attacks across both sides combined**, with no hidden deep
archive and no retention setting. An evaded, fully blocked or zero-HP-impact
attack still occupies one slot. Multi-type damage and multiple critical layers
remain one attack. Each actually resolved extra/counterattack is a separate
entry. Pending, suppressed and cancelled opportunities do not occupy slots.

The eleventh completed attack replaces the oldest. Details, status labels and
wave separators do not occupy attack slots or create extra history. Store each
entry's wave/location identity with it rather than accumulating separate boundary
records. No separate supporting-event buffer or periodic aggregation is required.

The displayed rows always reflect the latest ten entries, newest first, including
while scrolling or inspecting an expanded entry. There is no frozen inspection
snapshot or To latest control. Anchor the viewport to surviving entry IDs when
new attacks arrive so row reuse does not move the reader to another attack. If
the expanded entry is evicted, clear its expanded ID and remove its detail.

After player death, finalize in-flight receipts, then retain the latest history
for inspection. Do not clear it on the initial death callback before a
killing attack has been recorded. Normal enemy death/wave advancement does not
clear history. Starting a new run or exiting the gameplay scene clears it.

## Window and interaction

MainScene's BattleCanvas uses a 480 × 1080 reference; its battle camera starts at
normalized X = 0.75, which alone does not prove its final runtime width. Top-left
battle controls already occupy Map/speed/
pause positions. Status icons occupy the lower area; mini-game activators also
use the battle field. Serialized hierarchy inspection establishes these
constraints, but does not prove a final empty rectangle.

Recommended window location: a full-strip-width bottom drawer immediately above the
existing player health/status band, constrained inside the battle canvas. Final
anchors/height require a visual check in the scene. Open height should show roughly
four to six compact entries;
these are design targets, not verified pixel dimensions. Keep a wide inspection
modal as an alternative only if the narrow drawer proves unreadable.

### Square toggle and window close controls

Owner requirements, 2026-11-05: use the same square utility-button style as Menu
and Map, available only in combat. The current toggle sits **immediately right of
Map**, with top-left anchors and center offset **(84, -32)** in the authored
reference layout. Use a **40 × 40**
button and **24 × 24** icon, `InterfaceButtonFill.png` plus the existing
normal/hover/pressed/disabled `InterfaceIconFrame` sprites. The earlier top-right
placement at (-32,-116) is superseded by the owner's toolbar correction.

Author the toggle and window under `BattleCanvas/BattleRoot`, following
`LocationFlowController`'s existing `FlowMode.Battle` activation contract. On leaving
combat for Map or Shop, close the window and reset the toggle's open state while
retaining the ten-attack history. Return to combat with the window closed. Combat
pause alone must not disable log inspection.

The window has a **32 × 32** top-right close control matching MainScene's
`LocationInfoWindow`: normal/hover/pressed/disabled icon frames, tiled button fill,
and literal Rubik **X**, 18pt, cream `#F7E6C2`. It is not a new close-icon asset.
Both X and repeated activation of the log toggle invoke the same close path,
including tween cancellation and selected-button state. The opening control
remains outside the window so closing the window never hides its own toggle.
There is no separate rectangular Hide/Show button.

- Opening does not pause the battle. Existing pause/speed controls remain usable.
- Newest entries are above older entries. Keep the view at the top while it is
  already following the top; otherwise preserve the viewport by surviving entry
  IDs while the displayed ten entries continue updating live. Expansion does not
  freeze history, and an evicted expanded entry closes.
- Expand one entry at a time. No pagination, search, filters or capacity slider
  are needed to navigate ten records.
- An authored right-pointing triangle Image rotates down for expansion. Reveal
  expanded details with an owned unscaled DOTween from the current scroll value,
  retaining eight pixels of bottom padding when they fit. If details are taller
  than the viewport, reveal their top instead. Retargeting, hiding, disabling,
  destruction, manual wheel input and drag input kill the owned tween without
  completing it.
- The permanent vertical scrollbar is 12 pixels wide. Its viewport has a fixed
  16-pixel right inset, reserving the bar and four-pixel gap without covering text.
- Preserve history through player death, wave transitions, map/shop opening and
  pause. Do not add location/wave separators to the player-visible list or clear
  on each enemy death.
- Own the log inside the gameplay scene. Discard it when that scene exits or a new
  run explicitly starts; no disk persistence or profile schema change.
- Collapse/disable the drawer under existing blocking mini-game/tutorial/modal
  UI without taking over their pause or CanvasGroup ownership.
- Death/completion windows must retain a safe read-only “Combat log” action.
  Open the retained history above their dimmer, return to the owning window on
  close and preserve its pause/input ownership. Post-death inspection must not
  require restarting the fight or resuming combat.

Use an authored uGUI/TMP/Rubik hierarchy, existing Interface skin sprites and
serialized references. Reuse the shared tooltip glossary where useful. Any
open/close animation follows the nearest DOTween pattern, uses the intended
unscaled presentation clock, starts from the displayed value and kills owned
tweens on retarget/hide/disable/destruction. Runtime code populates reusable
authored rows; it does not construct static UI artwork or hierarchy.

The revised design preview embeds the original `InterfacePanelFill.png`,
`InterfacePanelFrame.png`, `InterfaceButtonFill.png`, normal/hover/pressed
`InterfaceTextFrame` sprites, `PhysicalIcon.png`, `FireIcon.png`,
`LightDamageIcon.png` and `Rubik-VariableFont_wght.ttf`. Preserve the 64-pixel
tiled fill density, 8-pixel sliced frame and cream `#E7D7BD` labels. The exact
directional green/red hues are proposed accents, not existing prefab color
settings. The preview remains separate from Unity scene/prefab implementation.

### Combat log icon asset

Created `Assets/Sprites/UI/InterfaceCombatLogIcon.png` and its `.meta`: 64 × 64
RGBA, Single Sprite, 100 PPU, bilinear, clamp, mipmaps disabled, uncompressed
default import settings. GUID: `38a837925f9f43a69455ae9cb786ab3b`.
The symbol is a record sheet with two lines and a diagonal sword in the existing
cream utility-icon style. A follow-up edit corrected the sword grip/guard.
The built-in imagegen tool generated and edited the artwork; the corrected output
was downsampled to the same 64-pixel source size as the existing utility icons.
Its transparency was inspected against the actual panel brown. The asset appeared
in the design preview and the original square toolbar toggle.

Generation prompt, with Menu/Map/Stats PNGs as style references:

> Create ONE new game UI icon for a Combat Log button, matching the three supplied reference icons exactly in visual language. The references are style guides, not edit targets. A very simple upright record sheet with a folded upper-right corner, two short horizontal record strokes on its left, and a small diagonal sword along the lower-right edge. Strong clear silhouette, readable at only 24 by 24 screen pixels. Flat monochrome warm ivory #E7D7BD, uniform angular medium-weight strokes matching the reference Menu and Map icons. Center the symbol in a square canvas with generous padding, icon fills roughly 70 percent of canvas. Genuine transparent background and transparent holes between strokes. No background, no dark square, no panel, no border frame, no button artwork, no shadow, no gradients, no texture, no shading, no words, no text, no letters, no numbers, no logos or watermark. The finished bitmap must be a clean isolated UI symbol in the exact minimalist style of the supplied existing game assets.

Correction prompt applied to the generated image:

> Precise correction of this Combat Log icon. Fix ONLY the sword hilt at the bottom-left end. The blade points diagonally up-right. Give the sword one clean straight grip centered on the blade's same diagonal axis, extending down-left from one straight crossguard. The crossguard is perpendicular to the blade, with two short equal clean ends. The grip ends in a small simple centered pommel. Remove the malformed extra branch/notch/doubled protrusion around the handle and guard. Keep the sheet, folded corner, two horizontal record lines, sword blade position and shape, overall composition, spacing, cream color, line thickness and all other parts unchanged. Keep this a crisp minimalist single-color warm-ivory UI icon. Preserve genuine transparency in the background and every open hole between strokes: no stray pixels, no colored or white noise, no background texture, no checkerboard. No text, no new details, no surrounding frame.

## Implementation plan

1. **Add numeric receipts.** Proposed `Assets/Scripts/Battle/CombatLog/` types:
   immutable `CombatLogEntry`, six-value `DamageAmounts`, stage/receipt records
   and a local observation builder. Assign attack/cause IDs and capture
   `SimulationTime`, location/wave and actor generations at attack start.
2. **Instrument existing boundaries.** `AttackProcessor` captures actual damage
   stage outputs and all resolved outcomes. `Unit.ReceiveDamage`, `Barrier`,
   `Health` and `MysticHealth` provide exact receipt/resource results. Observe
   only the attack receipt; DoT/debt-payment logging is outside the first version.
   Preserve gameplay formulas, RNG consumption and gameplay event order.
3. **Handle nested work and cleanup.** Use local/nested observation contexts, not
   a single global current attack. Snapshot resource results before callbacks can
   heal, reset, deactivate or reuse actors. Freeze receipts without Unit or
   DamageInfo references. Keep the attack's original wave identity even if a
   synchronous transition occurs; do not clear on OnCombatStateReset or OnLevelChanged.
   Finalize successful and evaded receipts on their normal completion branches,
   before deferred follow-up attacks. Do not label an interrupted/exceptional
   pipeline as a successful attack from an unconditional finally block.
4. **Store bounded history.** A scene-scoped `CombatLogService`, bound once in
   `GameSceneInstaller`, owns a ten-attack buffer. The displayed list remains live
   and newest first, including during expansion. Keep formatting/localization in the presenter;
   avoid per-stage dictionaries, strings and per-tick TMP/layout updates.
   At this capacity, use up to ten reusable authored row instances and a normal
   ScrollRect; a virtualized long-list system is unnecessary. Preserve the scroll
   position when expanded content changes height.
5. **Author the drawer.** Proposed `Assets/Prefabs/UI/CombatLog/` drawer, row and
   detail prefabs plus serialized MainScene wiring. A presenter supplies names,
   amounts, glossary links, expansion and stable scroll behavior. Capture labels
   or localization identity plus fallback at event time so dead/reused enemies
   remain understandable. Internal IDs are never displayed as class names.
6. **Localize and document.** Add English entry templates, stage labels and
   outcomes through the existing localization pattern; preserve translations
   and list missing ru/de keys rather than invent translations. No new gameplay
   tooltip term is required unless a genuinely new glossary concept is authored.

The owner subsequently authorized in-game implementation. The following record
describes the actual paths, verification and remaining scope boundaries.

## Implementation record

Implemented on 2026-11-05:

- `Assets/Scripts/Battle/CombatLog` owns immutable `CombatLogDamage`,
  `CombatLogEntry`/stages, the attack-local builder and scene-owned
  `CombatLogService`. Its constructor subscribes to `AttackProcessor.OnAttackResolved`;
  Zenject binds interfaces/self non-lazily and disposes it on scene teardown.
- The live buffer retains ten resolved attacks involving the current player,
  sorted by an attack-start sequence so nested completion cannot reverse their
  history. Misses and fully prevented attacks count. Pending/cancelled lethal
  requests, DoT and debt-payment ticks do not create entries.
- `AttackProcessor`, `Unit`, `Barrier`, `Health`, `MysticHealth` and `Parry` capture
  actual stage outputs without changing formulas, RNG consumption or gameplay
  callback order. HP values are captured before health callbacks; death is latched
  before Unit death callbacks. Pooled actor identity and names are copied into the
  receipt. Enemy display labels use the one-based encounter pool slot, giving
  Enemy 1 / Enemy 2 / Enemy 3 regardless of scene names, attack order or global
  actor IDs. A survivor keeps its slot after another enemy dies; a new wave reuses
  the slots. EnemySpawner assigns the slot before initialization/activation, and
  standalone enemies default to slot 1. Historical labels remain copied strings.
  The result retains no mutable DamageInfo or Unit reference.
- Receipts preserve crit/layers, evasion, block/parry prevention, barrier
  absorption/spent charges, immediate/deferred typed damage, signed mystic change,
  HP before/after, living HP removed and overkill. Stage snapshots express both
  reductions and increases. Living HP removed and overkill are retained internally
  but no longer displayed.
- Accepted status-visible effects/debuffs are now copied into each attack receipt
  from `EffectController` after application/stacking, before received/source
  notification recursion. This includes direct applications, self-buffs, refreshes
  and bonus repeats without adding gameplay notifications. A nested-safe processor
  scope limits attribution to the same two participant identities. Rejected,
  absorbed and hidden service effects are omitted, as are applications before the
  processor starts or after its scope ends. The snapshot holds names and counts,
  not effect instances or factories. Names use the effect's existing localization
  at application time; later language changes do not relocalize historical effect
  names. Repeated applications of one effect type to the same recipient are
  combined. The UI groups bold names by recipient under **Effects applied** and
  omits an empty section. A count is applications during the attack, not final
  active stacks. Chill followed by Freeze may list both successful applications.
- `Assets/Scripts/UI/CombatLogWindow.cs` and `CombatLogRowView.cs` control authored
  references and batch live refresh once per rendered frame. The current display
  always presents the newest ten entries in descending ID order, including while
  scrolled or expanded. Surviving entry IDs anchor the viewport across refreshes;
  evicting the expanded ID closes its detail. There is no frozen view or To latest
  control. Only one row expands. Window fading and detail reveal use owned unscaled
  DOTween and never acquire a combat pause. Manual wheel/drag input cancels reveal
  without completing the tween.
- `Assets/Prefabs/UI/CombatLog/CombatLog.prefab` contains the window,
  close control, ScrollRect, labels and ten reusable instances of
  `CombatLogRow.prefab`. All six type slots/icons are authored; only the two
  largest present components and an additional-types count appear collapsed.
  Light and Darkness participate in the same six-type headline sum and type
  selection. Actual Health subtraction and signed mystic receipt remain unchanged
  and are distinguished in the details. Bold headings and spacing separate the
  initial attack, changed stages, deferral and result; stage summaries give the
  delta, remainder and its per-type breakdown. Conversion and mystic negation
  retain per-type before/after transitions. An authored static
  `InterfaceDisclosureArrow.png` Image rotates right/down, and row backgrounds use
  black at alpha 0.23.
- MainScene wires the prefab under BattleRoot to its existing LocationFlowController
  and mini-game controller. The original panel used bottom anchor Y=180, a height
  of 500 and 12-unit side margins. The summary extension below records the later
  centered panel. Leaving BattleRoot closes the window and retains scene-owned
  history. Modal pause owners prevent opening and hide an already-open window.
  Ordinary manual pause permits inspection.
- The authored permanent vertical scrollbar is 12 pixels wide. The viewport uses
  a fixed 16-pixel right inset to reserve the bar and gap. An isolated Play Mode
  check verified normalized scrolling and its authored pointer-down callback;
  the measured result below does not claim a manual mouse-drag playthrough.
- The death window shares BattleCanvas; the later combat-log sibling retains
  access to the last entries without restarting the fight. No new modal manager,
  save schema, profile persistence or gameplay tooltip definition was added.
- `Assets/Editor/CombatLogAuthoring.cs`, menu Tools/UI/Author Combat Log, creates
  the inspectable prefab/scene hierarchy explicitly in Edit Mode. It does not run
  automatically and preserves an existing CombatLog object rather than rebuilding
  unrelated UI. MainScene was dirty before this task: its pre-task state was copied
  to Temp/CombatLogBefore.unity before authoring. The saved scene adds 111 lines
  relative to that snapshot; pre-existing unsaved edits were retained.

### In-game menu entry (2026-11-13)

`GameMenu.prefab` owns the Combat Log row. MainScene's GameMenuController links
it to the Combat Log window under BattleRoot. The row is available in battle and
uses the log title's `ui.combatLog.title` localization key.

Choosing the row closes the menu with its normal unscaled fade. The log opens
after the menu releases its own pause lock. The log uses the current playback
state and honors other modal pause owners and active mini-games. The window's
X and Escape dismiss it. When opened from the menu, Escape restores focus to the shared MenuButton.
The battle Map button now occupies the former toolbar toggle position.

The death and completion screens also open this window through their own
Combat log buttons. A backdrop blocks clicks through to the result during
inspection and the close fade. Closing returns focus to the originating button.

### Level summary (2026-11-09)

The owner selected the two-lane design with quantities inside the segments.
The upper lane shows applied player damage by the six damage types and average
DPS. The lower lane shows damage taken, the quantity and percentage prevented,
and the contributions of Armor, Resistances, Block, Parry, Barrier and Others.
All category names occupy one horizontal row under each bar, and percentage
labels align across that bar; no alternating lower label row is used. Cramped
widths can use the localized compact `Resist.` label for Resistances. The four headline
metric values are bold. A quantity that cannot fit inside its segment moves
below the name. Others expands its actual contributing amounts,
including Hallowed Health, mystic negation, damage mitigation and other modifiers.
There is no visible level-scope or combat-time subtitle. The existing attack rows,
their formatting, expansion, ten-record limit and always-live history remain the
same.

`CombatLogService.Summary` owns a separate `CombatLogSummary`; it does not rebuild
totals from the ten retained entries. Its public values are typed `DamageDealt`
and `DamageTaken`, `ElapsedSeconds`, `AverageDps`, `PreventedDamage`,
`IncomingDamage`, `OthersPrevented` and `GetPrevented(CombatLogPreventionKind)`.
Both attack totals use the final applied six-type receipt, matching the existing
row headline. Light and Darkness contribute as ordinary positive damage amounts;
the summary is not a report of HP removed or signed mystic-resource change.
Applied attack totals include overkill, consistent with the row contract.

Defense percentages use one settled additive denominator:
`IncomingDamage = DamageTaken.Total + PreventedDamage`. This includes observed
damage amplification and paid deferred damage; it is not the unmodified
Calculated-stage total. Every segment uses that same denominator. Unpaid deferred
damage is neither taken nor prevented. Conversion between types, signed mystic
resource changes and hypothetical damage from an evaded attack are not counted
as prevention. Major defensive stages use their actual removed total; modifier
reductions are observed around their existing application. Hallowed Health has
its own recorded contribution inside Others, rather than displaying its
conditional 50% rule as a whole-level percentage.

Bleed and Ignite ticks and bursts contribute to the totals without creating
attack-list rows. Proportional player ownership follows their damage pools,
including Bleed merging and Ignite stacking; healing Bleed does not add damage.
Deferred debt contributes only when paid and retains its originating player
credit. A direct `ReceiveDoT` call without source attribution can count incoming
player damage but cannot invent outgoing player credit. These direct HP paths
exclude Light and Darkness because those paths do not apply either type to HP.
The observation runs before HP callbacks can synchronously change a wave or
stage.

The service advances its DPS denominator in the existing Mods-phase simulation
ticks only while the player is active, battle is active and an active enemy is
present. Pauses and respawn gaps add no time. Every actual level-attempt start
clears the summary, all ten history slots and `LatestId`. The spawner emits
`OnBattleAttemptStarted` immediately before creating wave 1, including an automatic
next stage or the next full farming cycle. Intermediate waves do not clear the log.
Selecting another stage, completing an attempt or leaving battle preserves the
previous log until the next first wave actually starts. If a start occurs inside
a killing hit or another nested attack callback, clearing is queued through
`RunAfterCurrentAttack` until after its receipt so that the old finishing hit cannot
appear in the new attempt. Both `Changed` and `SummaryChanged` notify the existing
window after clearing; ticking the DPS clock still does not alter attack history.

The 2026-11-09 whole-stage farming correction resets the spawner's completed-wave
counter after the final wave when battle continues. This repeats wave 1 through
the final wave of the selected stage, preserving the existing automatic-progression
and first-completion rules. See [stage cycles](../Systems/LocationsAndEnemies.md#whole-stage-farming-cycle-2026-11-09).

Scoped verification of this cycle/reset correction: Unity CLI `recompile` and
`recompile_status` completed with `failed: false` and no errors; source and scoped
diff checks passed. No new tests, Play Mode run or player build was performed.

`CombatLogSummaryAuthoring.Build` authors the summary in the existing CombatLog
prefab with serialized references, native uGUI Images and Rubik TMP labels. It
targets that prefab through `LoadPrefabContents` and `SaveAsPrefabAsset`, without
saving MainScene or invoking a global asset save. MainScene inherits the prefab
update without saving unrelated dirty scene edits. The helper configures height
820 while retaining Y=180 and the existing ScrollView hierarchy. `Window/Summary`
contains six outgoing and seven incoming segments; Others has four authored
detail rows. `CombatLogSummaryView` controls the authored values and layout;
`CombatLogSummaryBar` retargets its owned unscaled DOTween from currently displayed
values and kills it without completing on retargeting, disable and destruction.
No static UI objects are constructed at runtime.

New English **GameUI** entries use `ui.combatLog.summary.*`; their exact key/text
catalog is in [Localization](#localization). Existing damage-type and defense
labels are reused. Russian and German translations are TODOs; no existing
translations were replaced and no empty locale entries were added.

Verification for this addition, 2026-11-09:

- Unity CLI `recompile` followed by `recompile_status` completed with
  `failed: false` and an empty error list after the final runtime and UI changes.
- Executing `CombatLogSummaryAuthoring.Build` through `eval_file` saved only
  `CombatLog.prefab`. MainScene's dirty state and on-disk hash were unchanged;
  `CombatLogRow.prefab` also retained its SHA-256 hash. Comparing the original
  prefab YAML blocks found no lost existing IDs. The only four changed existing
  objects were the controller's summary reference, the window's height and new
  Summary child, and the ScrollView/Empty top insets. Existing list rows,
  viewport and scrollbar objects were unchanged.
- The actual saved Window prefab was rendered in an isolated Edit Mode preview
  with illustrative totals of 48,216 dealt, 1,607 DPS, 20,000 incoming, 6,840 taken
  and 13,160 prevented. Collapsed and Others-expanded renders were inspected.
  The production Others Button callback was invoked with the summary lifecycle
  enabled: expansion showed Hallowed Health 560 / 2.8% and damage mitigation
  200 / 1%. After the final single-row label correction, the saved collapsed
  summary measured 302 high with a 440-high list viewport; expanded height was
  356 with a 386-high viewport and two active Others entries. Category names
  and percentages aligned across each bar, all four headline values were bold,
  and the ten existing authored rows remained. Authoring defaults are Summary
  height 302, Incoming top 146 and ScrollView top 366. The final recompile and
  saved-prefab renders passed again while preserving MainScene's file and dirty
  state. No level-scope or combat-time subtitle appeared.
- Localization key/ID checks, new documentation links and scoped diff checks
  passed. No live combat Play Mode session, player build or automated test suite
  was run. The isolated renders verify authored appearance and the Others
  callback, not full campaign attribution or every dynamic combat transition.

### Verification performed

The initial implementation checks below are retained as historical evidence. Its
frozen-inspection behavior predates the owner's correction to always-live
newest-first display and does not verify the current interaction. The linked
report screenshots have since been replaced with captures of the corrected UI.

Raw `unity command recompile` followed by `recompile_status` completed with
`failed: false` and no compiler errors. Commands targeted
`C:/UnityProjects/SkillTree` outside the restricted shell. The real saved UI prefab
was instantiated in a temporary isolated Play Mode scene with temporary inactive
actors initialized for manual pipeline calls. MainScene/profile gameplay was not
started for verification; the user's background setting was restored and MainScene
reopened afterwards.

Observed results through production AttackProcessor:

- Eleven completed attacks retained ten entries, starting at ID 2 and ending at 11.
- Ordinary critical and two-layer critical outcomes were recorded; evasion returned
  an entry without invented damage.
- A 100 Physical / 50 Fire attack became 42 HP-bound damage after armor/resistance,
  Block 30 and Barrier 48, spending one barrier. Additional parry prevention was 30.
- An 18 Light hit changed signed absorption 0 to 18 with zero HP damage.
- A pre-HP deferral hook split 100 into 50 immediate and 50 deferred.
- A lethal 2,000 hit recorded HP 1,000 to -1,000, living HP removed 1,000 and overkill
  1,000, even when an OnDeath callback immediately restored health to 1,000.
- Repeated utility toggle closed/reopened the window; X closed it. The initial
  frozen-inspection check held displayed latest ID 18 while the live buffer reached
  19. That behavior was superseded; see the current correction check below.
- Frame counters advanced, confirming active Play Mode. The actual 480-reference
  battle-strip UI was captured with screen compositing and inspected for frame,
  clipping, type labels, bold figures, CRIT and direction colors. The report image
  files now contain the later corrected UI captures linked below.

Current correction checks, 2026-11-05:

- Scoped Unity compilation passed after the live-list, scrollbar and final
  per-type formatting changes, with recompile_status reporting failed: false.
  The final mixed-hit capture shows per-type remainders under every changed
  defence: Armor Physical 80 / Fire 50, Resistances 80 / 40, Block 60 / 30 and
  Barrier 28 / 14, in separate bold sections.
- In an isolated Play Mode view, displayed entry IDs were 18 through 9 in descending
  order. Adding entry 19 changed the displayed list to 19 through 10 and cleared
  the expanded old entry 9, confirming live eviction during inspection.
- A Light hit displayed an ordinary 18-damage headline, and a Darkness hit displayed
  an ordinary 21-damage headline. This verifies presentation, not a change to the
  underlying HP/mystic combat arithmetic.
- Expanding a 167-pixel detail moved scroll position from 0.9 to approximately
  0.6667 and made the whole detail visible with eight pixels of bottom padding.
- The scrollbar was active with Permanent visibility and width 12. Setting its
  value to 0.2 produced ScrollRect vertical normalized position 0.199999973.
  Invoking its authored persistent pointer-down callback cancelled an active
  reveal tween: started=true, cancelled=true. The obsolete footer was inactive.
  These are programmatic native-control/callback checks, not a claimed manual
  mouse-drag playthrough.
- Updated isolated Play Mode captures are saved as
  [compact view](../../Reports/CombatLog.png) and
  [expanded view](../../Reports/CombatLogDetails.png). The final restoration of
  per-type lines for each changed defence stage follows this capture/check record;
  no additional post-formatting visual result is claimed here.

The Console retained the known CLI/Pipeline unsupported `editor status` discovery
diagnostic. No changed-code exception was observed in the scoped verification.
Full campaign play, real overlapping mini-game/tutorial interactions, all extreme
modifier combinations and performance measurement were not run. No automated
tests were written. The log intentionally remains an attack history rather than
a complete HP/DoT timeline.

Current effect-annotation checks, 2026-11-06:

- Unity CLI `recompile` / `recompile_status` completed with `failed: false`,
  `compilationFailed: false` and no compilation errors.
- A direct Edit Mode check used temporary inactive actors in a disposable additive
  scene and the real accepted-effect controller path within a scoped capture.
  Two Distract applications became one `Distract ×2` annotation; two bonus-repeat
  Overcharge applications became `Overcharge ×2`; an attacker Embers application
  appeared under You. Rejected zero-charge Embers, a hidden service effect and an
  unrelated recipient were omitted. The formatted details grouped both enemy
  effects on one line and the player's effect on another, with bold names.
- With nonzero internal overkill/living-HP values, the formatted details contained
  neither Overkill nor Living HP removed. The temporary scene was closed and the
  previous active scene/capture restored. This was a scoped controller/text check,
  not a new full combat playthrough or visual capture; no tests were written.

Scene-button migration verification, 2026-11-06:

- `CombatLogButton` is now a direct MainScene BattleRoot child, beside
  ExitLocationButton in the hierarchy. The CombatLog controller's scene override
  references it. The reusable window prefab has neither a contained opening
  button nor a `toggleButton` reference. The existing runtime listener and
  combat-only BattleRoot visibility remain the same.
- The current dirty MainScene was copied to
  `Temp/CombatLogBeforeSceneToggle-20261106-151557.unity` before authoring, then
  saved with its existing edits preserved. All four world-space button corners
  matched before/after, with maximum distance zero. The
  [Edit Mode capture](../../Reports/CombatLogSceneButton.png) confirmed the existing
  toolbar appearance. No new Play Mode interaction check was run for this
  hierarchy-only migration.
- Unity compilation completed with no compilation errors. Build/Upgrade authoring
  now preserves a scene-owned toggle instead of including it in the window prefab.

### Localization

English entries use the existing **GameUI** table and `ui.combatLog.*` keys.
The shared key data and GameUI_en assets were updated. Existing ru/de text was
preserved; these new keys are translator TODOs and use the English code fallback.
The key/text catalog below matches the current `GetGameUI`/`FormatGameUI` fallback
strings. The six correction keys are `remaining`, `preventedRemaining`,
`increasedRemaining`, `deferral`, `deferredImmediate` and `result` under the same
`ui.combatLog.` prefix. The added `effectsApplied` key has English text
`Effects applied`. The retired `latest`, `latestNew`, `mysticChange`,
`stageChange`, `livingHealthLost` and `overkill` table entries remain preserved for compatibility but are not used
by the current window or row presenter. No empty ru/de entries were added.

| Key | English text |
| --- | --- |
| `ui.combatLog.absorbed` | Absorbed |
| `ui.combatLog.barrier` | Barrier |
| `ui.combatLog.barriersSpent` | Barriers spent |
| `ui.combatLog.block` | Block |
| `ui.combatLog.blocked` | Blocked |
| `ui.combatLog.crit` | CRIT |
| `ui.combatLog.critLayers` | CRIT×[[0]] |
| `ui.combatLog.damage` | <b>[[0]]</b> damage |
| `ui.combatLog.deferred` | Deferred |
| `ui.combatLog.deferredImmediate` | Deferred <b>[[0]]</b> · Immediate <b>[[1]]</b> |
| `ui.combatLog.deferredOutcome` | Damage deferred |
| `ui.combatLog.deferral` | Damage deferral |
| `ui.combatLog.empty` | No attacks yet. |
| `ui.combatLog.effectsApplied` | Effects applied |
| `ui.combatLog.enemy` | Enemy [[0]] |
| `ui.combatLog.evaded` | Evaded |
| `ui.combatLog.evadedDetail` | The attack was evaded before damage was calculated. |
| `ui.combatLog.fatal` | Fatal |
| `ui.combatLog.healthApplied` | Applied to Health |
| `ui.combatLog.healthChange` | Health |
| `ui.combatLog.incoming` | Incoming attack |
| `ui.combatLog.increasedRemaining` | Increased by <b>[[0]]</b> · Remaining <b>[[1]]</b> |
| `ui.combatLog.livingHealthLost` | Living HP removed |
| `ui.combatLog.moreTypes` | +[[0]] types |
| `ui.combatLog.mysticAbsorption` | Mystic absorption |
| `ui.combatLog.noDamage` | No damage |
| `ui.combatLog.overkill` | Overkill |
| `ui.combatLog.parry` | Parry |
| `ui.combatLog.preventedRemaining` | Prevented <b>[[0]]</b> · Remaining <b>[[1]]</b> |
| `ui.combatLog.remaining` | Remaining <b>[[0]]</b> |
| `ui.combatLog.result` | Result |
| `ui.combatLog.stage.armor` | Armor |
| `ui.combatLog.stage.beforeDeferral` | Before deferral |
| `ui.combatLog.stage.conversion` | Damage conversion |
| `ui.combatLog.stage.defenderModifiers` | Defender modifiers |
| `ui.combatLog.stage.incomingModifiers` | Attack modifiers |
| `ui.combatLog.stage.mitigation` | Damage mitigation |
| `ui.combatLog.stage.mysticNegation` | Mystic negation |
| `ui.combatLog.stage.resistance` | Resistances |
| `ui.combatLog.summary.averageDps` | Average DPS |
| `ui.combatLog.summary.damageDealt` | Damage dealt |
| `ui.combatLog.summary.damagePrevented` | Damage prevented |
| `ui.combatLog.summary.damageTaken` | Damage taken |
| `ui.combatLog.summary.dpsValue` | [[0]] /s |
| `ui.combatLog.summary.hallowedHealth` | Hallowed Health |
| `ui.combatLog.summary.incomingDamage` | Incoming damage |
| `ui.combatLog.summary.otherModifiers` | Other modifiers |
| `ui.combatLog.summary.others` | Others |
| `ui.combatLog.summary.resistancesShort` | Resist. |
| `ui.combatLog.summary.shareIncoming` | Share of incoming damage |
| `ui.combatLog.summary.taken` | Taken |
| `ui.combatLog.title` | Combat log |
| `ui.combatLog.type.cold` | Cold |
| `ui.combatLog.type.darkness` | Darkness |
| `ui.combatLog.type.fire` | Fire |
| `ui.combatLog.type.light` | Light |
| `ui.combatLog.type.lightning` | Lightning |
| `ui.combatLog.type.physical` | Physical |
| `ui.combatLog.you` | You |


## Important integration boundaries

- `DamageInfo.Target` is captured from the attacker's target provider; use the
  actual pinned `AttackContext.Defender` for a historical record.
- Enemy death callbacks can progress the wave and reset player combat state
  synchronously before `AttackProcessor` returns. Beginning-of-attack encounter
  snapshots are required to retain the killing hit
  under the correct wave. Ordering must use explicit receipt sequence/cause
  relationships, rather than UI callback order alone.
- `Health` permits negative HP. `HealthDamageTaken` can include overkill. UI must
  keep damage applied distinct from living HP removed internally. The latter and
  overkill are intentionally omitted from the log UI.
- Final `DamageInstance` still contains Light/Darkness and can retain pre-debt
  values. Summing it is not an HP-loss report.
- `Barrier.OnBarriersLost` also covers sacrifice, while charge count callbacks
  can trigger restoration. Neither is an exact damage-absorption receipt.
- Existing accepted-effect events deliberately suppress some repeated effects;
  do not change gameplay notification semantics merely to fill the log.
- BL-037 records historical combat allocation pressure. Bounded numeric storage
  and visible-row refresh address the design risk; no performance claim is made.
- BL-040 records barrier/lifesteal mask arithmetic risk. Log actual outcomes;
  fixing mask semantics is outside this feature.
- BL-014/018/019 record modal/input ownership risks. Do not introduce a new
  competing pause owner merely because the log is open.

## Minimum future verification

The scoped compilation and isolated receipt/live-list/scrollbar/per-type checks
already performed are recorded above. Future verification should stay focused on changed behavior: drawer fit,
scrollbar clipping/dragging, live eviction while scrolled or expanded, manual
reveal cancellation and relevant blocking mini-game overlap. Existing receipt
checks cover ordinary/mixed hits, evade, crit, block/parry, barrier, mystic damage,
deferral and lethal reset boundaries; they do not establish full campaign coverage.
Do not add test suites or run a player build for this feature without a separate
request. The original planning pass checked source and documentation links only;
the later implementation record lists the separate Unity checks actually run.

## Inspected source anchors

- `Assets/Scripts/Battle/AttackProcessor.cs`: pinned target, stage order, evasion
  return, nested/deferred actions.
- `Assets/Scripts/Battle/AttackContext.cs`, `DamageInfo.cs`, `Attacker.cs`: mutable
  attack payload, flags and reuse.
- `Assets/Scripts/Battle/Unit.cs`, `Health.cs`, `MysticHealth.cs`: actual receipt,
  callbacks, debt boundary, negative HP and signed absorption.
- `Assets/Scripts/Battle/Armor.cs`, `Resistance.cs`, `MysticNegation.cs`, `Block.cs`,
  `Parry.cs`, `Barrier.cs`: defence mutations and local numeric results.
- `Assets/Scripts/Battle/Effects/EffectController.cs`, `ActiveEffect.cs`,
  `Bleed.cs`, `Ignite.cs`, `DamageDebtEffect.cs`: effect provenance and periodic
  paths.
- `Assets/Scripts/Battle/BattleTickSystem.cs`, `EnemySystem/EnemySpawner.cs`:
  simulation time, pause ownership and synchronous wave transitions.
- `Assets/Scripts/Battle/CombatLog/CombatLogService.cs`, `CombatLogSummary.cs`:
  bounded history, level-attempt totals, prevention attribution and reset scope.
- `Assets/Scripts/UI/CombatLogSummaryView.cs`, `CombatLogSummaryBar.cs`,
  `Assets/Editor/CombatLogSummaryAuthoring.cs`: authored summary references,
  segment animation, adaptive labels and prefab-only authoring.
- `Assets/Scripts/DI/GameSceneInstaller.cs`, `Assets/Scenes/MainScene.unity`,
  `Assets/Scripts/UI/GameMenuController.cs`, `BattlePlaybackControls.cs`: existing
  scene registration, authored battle layout and presentation patterns.
