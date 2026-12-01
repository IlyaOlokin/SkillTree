# Audio production plan

[Home](../Home.md) · [Project map](../ProjectMap.md) · [Audio runtime](../Systems/Audio.md)

Status: **combat cues wired, 2026-11-27**. The owner requested impactful, near-realistic
dark fantasy combat sounds and slightly more abstract UI/mini-game sounds. The
purchased packs in `C:\GameAssets\Audio` are the first source for production.
See the [first integration pass](#first-integration-pass-2026-11-27) for cue
assignments and the clip-selection plan. The November 4 pilots and other source
options below remain reference material. The November 27 review covered source,
serialized assets and pack filenames. It included no listening or Play Mode check.

Follow-up, 2026-11-04: the owner subsequently requested an isolated audition batch.
[Audio pilot](../../SoundDesign/Pilots/2026-11-04/README.md) contains seven events
with three generated takes each and three 50-second music sketches, plus a local
comparison page, originals, processing records and generation provenance. Technical
file preparation is complete. Owner feedback and the revised pass below supersede
the first pilot's provisional design choices; the final standard is still developing.
No gameplay integration was requested or performed.
The pilot's corrected comparison page embeds MP3 audition copies for portable
playback; PCM24 WAV files remain the unchanged masters. Browser metadata preload
and fractional-second duration labels are required for the audition UI.

The [second audition pass](../../SoundDesign/Pilots/2026-11-04-v2/README.md) preserves
the first files and applies the owner's actual listening feedback. It contains
21 event choices across seven events, including two retained first-pilot baselines,
and a new 180-second Rune Loom direction. See the owner-reviewed direction below.

## 1. Sound direction

The owner-reviewed vocabulary emphasizes stone/mineral contact, dry pressure,
embers and restrained resonance. Small muted metal, wood or glass gestures can
support tactile UI when they fit the selected reference. Physical combat represents
geometric circles: do not add flesh, gore or humanoid weapon/armor assumptions.
Dark fantasy comes from material, weight and controlled supernatural detail.

| Family | Intended experience | Construction | Avoid |
| --- | --- | --- | --- |
| Physical combat | Immediate, readable contact between geometric units | Clear transient, mineral/pressure body and short decay; separate initiation from actual contact | Flesh/gore, assumed humanoid equipment, trailer booms, oversized sub-bass, long baked hall tails |
| Generic block | A readable protective response applicable to circles | Damped contact, cushioning or restrained ward closure | Shield clang, excessive metal ringing or an equipment-specific identity |
| Magic and ailments | Supernatural but materially grounded | Fire/air/ice/stone/electrical texture with one restrained magical accent | Generic electronic lasers, constant sparkling noise, a new sound on every damage tick |
| Tree, gems and menus | Tactile objects carrying restrained magic | Stone-forward allocation derived from the existing cue; distinct small-material UI choices | Smartphone pops, cartoon buttons, replacing a useful existing reference without comparison |
| Mini-games | Clear runic information with the feel of an interface | Short abstract pulses and restrained resonant patterns from the same timbre | Recognizable instruments or materials, celebratory jingles, arcade bleeps, noisy countdowns, random pitch on information-bearing tones |
| Ambience and later music | Tension and space around readable actions | Quiet restrained beds; a common tonal vocabulary if music is commissioned/generated later | Continuous foreground drones masking combat or mini-game information |

Use impact plus material detail to create weight. Preserve contrast between ordinary
actions and rare outcomes. Match the visible game: abstract shapes and magical units
do not require invented footsteps, armor rattles or human screams on every event.

### Owner listening feedback, 2026-11-04

The owner found most first-pilot A/B/C sets almost identical, often sounding like
pitch changes. Future audition sets must compare **distinct design directions**
through material, envelope, texture, rhythm or tail. After a direction is selected,
produce a cohesive bank of related takes for repetition. Do not confuse that bank
with the earlier decision between different sound designs.

The UI-click family was positively received; one old representative is retained
for comparison while new choices change more than pitch. The old fire A remains
an unchallenged baseline, not a claimed approval. Impacts must exclude flesh, and
block must be a generic defensive response with much less metal. Mini-game result
gestures should be recognizably runic.

Node allocation should begin with the existing `Assets/Audio/UISounds/NodeAllocation.wav`.
The second pass actually reuses its waveform locally in three different stone
constructions and provides the current clip as a comparison reference. No existing
project recording is uploaded to a generator.

Rune Loom was the preferred music direction. The follow-up is a new 180-second
generation whose brief restricts the arrangement to three stable voices and asks
for repeated four/eight-bar material, fewer unique instruments and fewer novel
passages. The selected model has no audio-reference/continuation input, so this
is a new composition in that direction. The actual musical realization awaits
listening; requested repetition or instrument count is not a verified result.

## 2. Sources and tools

Audition the purchased packs first. Copy selected files into `Assets/Audio`, edit
the project copies as needed and record each original pack and filename. Use the
sources below for specific gaps and comparisons.

| Source | Planned role | Selection rule |
| --- | --- | --- |
| [Sonniss GDC bundles](https://gdc.sonniss.com/) | Main free archive for physical recordings, impacts, air and environmental textures | First search related recordings from the same vendor/session; these bundles sample many vendors and are not one stylistic pack |
| [Freesound](https://freesound.org/help/faq/) | Fill a specific missing material or gesture | Prefer CC0 recordings; verify each file's license. Use CC-BY only with recorded attribution obligations; exclude NC from this commercial-game workflow |
| Self-recorded foley | Small cloth, leather, stone and metal details | Keep a consistent microphone distance and quiet recording perspective; preserve original recordings |
| Scenario subscription | Organic UI, magical accents, mini-game tones and missing textures | Generate isolated events in one model per family, then edit and compare with approved physical anchors |
| [Audacity](https://www.audacityteam.org/) | Free editing, layering, EQ, envelope shaping and export | Use saved sessions and repeatable family presets; its [macros](https://manual.audacityteam.org/man/macros.html) can repeat suitable processing/export steps |

Useful material searches include `stone impact dry`, `stone scrape`, `damped impact`,
`wood click`, `ice crack`, `fire burst` and `muted glass resonance`. Prefer
clean, short, editable recordings over impressive previews with inseparable music,
large reverberation or several unrelated events.

The [Sonniss GDC license](https://sonniss.com/gdc-bundle-license/) allows commercial
project use and modification without attribution. It restricts supplying the sounds
as sounds and prohibits AI/ML training. Save the applicable bundle license. The
default proposed Scenario workflow uses text prompts, without uploading downloaded
library material; any later reference upload needs its own source/service review.

For every source retain its URL, author/vendor, original filename, download date,
license/version and required credit. A free download is not itself a license.
The owner also requires a visible source label on every audition card. State the
generation service/model, library/author or project filename, and identify local
editing/layering and retained earlier candidates. For mixed sounds, list the
components separately. Keep full source/asset IDs in the registry, with an official
source link where available. Mark an unknown external origin as unknown rather
than inferring authorship from its presence in the project.
Record the actual terms of generated material too: the applicable basis is
[Scenario's terms](https://www.scenario.com/terms-and-conditions) and model/provider
notices, not an assumption about a separate direct-provider subscription.

### Optional paid fallback, with listening previews

These are alternatives for a demonstrated gap after the free/Scenario pilot,
not a requirement or a shopping list. Compare demos at matched listening levels.

- [BOOM Medieval Weapons](https://www.boomlibrary.com/sound-effects/medieval-weapons/):
  an earlier optional weapon/armor reference, not the baseline after the owner's
  geometric-combat and neutral-block feedback. Only consider a specific material
  if it serves the actual on-screen event. Official
  listening previews: [Designed](https://soundcloud.com/boom-library/medieval-weapons-designed)
  and [Construction Kit](https://soundcloud.com/boom-library/medieval-weapons-construction).
- [BOOM Magic UI](https://www.boomlibrary.com/sound-effects/magic-ui/): a possible
  coherent UI/mini-game family combining physical materials with magical detail.
  Its product page has separate Designed and Construction Kit players; the official
  [trailer](https://www.youtube.com/watch?v=Z7yyB5-Z1L0) previews the product without
  establishing a particular edition.

Use the product pages' audio/video previews. Demo polish alone does not establish
that ordinary, frequently repeated actions will fit this game's mix. Check the
actual edition, price and [license](https://www.boomlibrary.com/terms-conditions-regular/)
before any future purchase.

## 3. Style compatibility and ownership

First compare materially different directions, then select an anchor set of
approximately ten representative sounds: light physical
impact, heavy impact, block, magic cast, death, click, node allocation, rune tone,
mini-game success and failure. Include the movement/contact pair in the pilot so
that the transition between them is approved as well. Initial candidates are choices
for listening, not approved references merely because a file was selected.

Build a short reference reel from the chosen anchors, with both isolated sounds
and an example busy sequence. Keep the same reel and playback volume for later
comparisons. Store anchor versions and the reason each was chosen.

Each new candidate must match its family in:

1. Material and recording perspective: perceived object size, distance and dryness.
2. Attack and weight: onset sharpness, midrange body and controlled low frequencies.
3. Decay and space: similar tail character; repeated sounds leave room for the next one.
4. Brightness and roughness: no isolated harsh modern-sounding accent.
5. Perceived level and importance: an ordinary cue does not overpower a major outcome.
6. Repetition: variants remain recognizably one action without a conspicuous repeated take.

Level-match before deciding whether a candidate is better. Listen against two nearby
anchors and in the reference sequence, not only in isolation. A candidate that fails
material, perspective or repetition fit is reworked or rejected. One person owns
the anchor set and final acceptance; a contributor proposes additions to that palette.

Create separate processing presets for combat, UI and magic: cleanup, tonal shaping,
envelope, optional restrained saturation and appropriate spatial treatment. Share
the palette and output targets, not one destructive EQ/reverb chain for every sound.
Bake ordinary layered events into one deliverable where gameplay does not need
independent control. Keep editable layers in the production session.

## 4. Scenario workflow

Read-only catalogue/schema inspection identified these candidates on 2026-11-04:

| Model | Verified controls | Planned use and limits |
| --- | --- | --- |
| Mirelo SFX 2.0 Text to Audio, `model_mirelo-sfx-2-0-text-to-audio` | `prompt`, `negativePrompt`, `duration`, `numOutputs`, `audioFormat`, `seed` | First pilot for short isolated textures. Current schema has no reference-audio input; catalogue describes mono output |
| ElevenLabs Sound Effects v3, `model_elevenlabs-sound-effects-v3` | `text`, `durationSeconds`, `promptInfluence`, `loop`, `outputFormat` | Alternative for a missing texture. No seed, negative-prompt or reference-audio input; inspect actual output format before promising lossless delivery |

Scoped catalogue access worked without an upgrade flag. Generation entitlement,
remaining CU and output quality were not tested. Recheck the schema at production
time. A model change starts a new comparison against the anchor set.

For Mirelo explicitly set a short duration, one output for each distinct audition
brief and WAV output; its current defaults are 30 seconds and two outputs. Write
separate A/B/C briefs with meaningfully different materials or gestures. Once the
owner selects an anchor, request a related variation bank. Record CU spent per accepted cue and establish a batch allowance from the
subscription's actual balance. Do not mass-generate the whole catalogue first.

Keep a constant prompt brief describing materials, perspective, space, recording
quality and exclusions. Change the event clause rather than the entire vocabulary.
Example draft for Mirelo, to be adapted after anchor listening:

> One isolated compact collision of dense carved mineral forms, close dry foley,
> a crisp stone contact and low pressure body, short gritty decay, grounded dark
> fantasy game sound, restrained low end, no flesh or equipment identity.

For `negativePrompt`: `flesh, gore, human body, metallic ring, music, speech, voices,
electronic beeps, laser, long reverberation, cinematic boom, clipping`. Adapt
exclusions to the specific cue; deliberate runic rhythms must not be excluded as
an unintended repeated sequence.

An interface derivative for the tree or menus could replace the event clause
with a small carved-stone token locking into a stone recess, followed by a
restrained resonant closure. Abstract resonances are the default for shared
mini-game arrivals and results.
For models without `negativePrompt`, incorporate only relevant exclusions in their
supported text field and respect its length limit.

The 2026-12-01 mini-game pass uses `Magic_and_Processed` for activator arrivals
and shared results. Echo Runes reuses three
`Stone` clicks from Ultimate Medieval Fantasy UI Sounds. Lethal Strike uses
Sword SFX Pack for deflections and recovery and a hit from Gore SFX for
failure. The imported copies in [`Assets/Audio/MiniGames`](../../Assets/Audio/MiniGames/)
preserve the pack filenames and bytes.
The [runtime cue table](../Systems/Audio.md#battle-mini-game-sounds) records the
assignments. Unity clip import and WAV hashes were verified. The mix in combat
has yet to be auditioned.

Preserve model ID, date, full inputs, seed when supported, job/asset IDs, original
download and editing session. A seed assists repeatability; it does not guarantee
matching style or recreation after a model/provider update. No audio fine-tuning
or automatic style-locking capability is assumed.

## 5. Standard deliverables

The following are initial production targets, to refine during the pilot.

| Property | Proposed standard |
| --- | --- |
| Edited master | WAV, PCM 24-bit, 48 kHz; preserve untouched originals separately. Conversion does not restore missing source quality |
| Channels | Mono for ordinary impacts and tactile UI; stereo only for a deliberate spatial role such as ambience/music |
| Start/end | Remove unintended leading silence; preserve the intended attack; eliminate clicks and truncate no useful decay. Use tiny fades only where needed |
| Peak/headroom | No clipping. Keep transient masters with headroom, initially around -6 to -3 dBFS for prominent impacts; quieter roles can be much lower |
| Loudness matching | Match perceived level within each role against its anchor. Do not peak-normalize or LUFS-normalize every short one-shot to the same number |
| Frequent cue length | Usually about 50–300 ms; longer material tails only when the real event needs them. Rare rewards/deaths may have longer decays |
| Audition directions and later variants | First compare three meaningfully different material/envelope/rhythm/tail directions. After selecting an anchor, produce a consistent variation bank, initially 4–6 takes for frequent combat and 2–3 for ordinary UI |
| Runtime pitch | Small variation, initially about ±2–4% for suitable physical sounds. Fixed pitch for rune identity, musical cues and timing information |
| Runtime format | Unity platform import presets determine compression and loading; the WAV master is not a claim about build encoding |

Tune the complete mix with headroom, preserving useful transients. Check the chosen
output ceiling in the pilot, initially no higher than -1 dBTP. This is a proposed
mix acceptance ceiling, not a reason to maximize every sound or apply a limiter to
each file. Establish any whole-program loudness target separately once delivery
platform and music are in scope.

Retain existing cue IDs where semantics still fit. Proposed new names describe
events, for example `combat.impact.block`, `ui.gem.socket` and `minigame.result.success`.
When copying source clips into the project, preserve their original filenames
and audio data unless the owner requests a rename or edit. The registry tracks
revisions. Preserve Unity GUIDs when replacing an already wired deliverable.

Keep production sessions, presets, licenses and a source ledger outside `Assets`;
keep large raw archives in controlled local storage. Import only selected runtime
files into the existing `Assets/Audio` structure, with new subfolders where needed.
Version final files, their `.meta` files and cue configuration together, subject to
source-license access rules. This plan does not reorganize existing assets.

## 6. Pipeline for each new cue

| Step | Action | Required result |
| --- | --- | --- |
| 1. Brief | Define semantic event, owner, trigger, audience, priority, family, anchor, length and variants | One unambiguous cue request; distinguish attempt from actual result |
| 2. Source | Audition the purchased packs, then use other sources for specific gaps | Originals plus complete provenance and terms |
| 3. Select | Compare candidates with the anchor at matched perceived level | A chosen candidate or explicit rejection reason |
| 4. Produce | Clean, layer, shape transient/body/decay and make variations | Editable session plus standardized WAV deliverables |
| 5. Integrate | Set cue clips, gain, pitch, cooldown and routing; wire the actual event | Inspectable authored references and correct event ownership |
| 6. Listen | Check in isolation and in one representative busy gameplay sequence | Correct timing, readable priorities, no conspicuous repetition or clipping |
| 7. Accept | Record decision and revision | Registry entry marked accepted; a later replacement repeats comparison |

The ledger can begin as a small plain-text JSON registry. Required fields are cue
ID, gameplay trigger, status, family, anchor, final files, original sources and
licenses, credit text, Scenario generation fields when applicable, processing
session/preset, output format/channels, gain/pitch/cooldown, routing/priority and
acceptance note. Track `requested → candidate → edited → integrated → accepted`,
plus `rejected` and `replaced` when relevant. Only accepted variants enter the main
library; integrated candidates can live in a clearly scoped audition setup.

Future lightweight editor validation should catch duplicate/missing IDs, null
clips and incompatible import settings. This is proposed tooling, not implemented
validation or permission to write a new test suite during this planning task.

## 7. Integration with the existing game

Source/serialized-asset inspection found a usable foundation:

- `GameAudio`, `AudioCueLibrary`, pooled one-shots, random variants, pitch variation,
  cue cooldowns and saved Master/SFX/Music volume controls already exist.
- `Assets/Audio/AudioCueLibrary.asset` currently has `ui.click`, `ui.nodeAllocation`
  and `combat.attack.sword`. Hammer/staff are requested by `UnitVisual` and the Unit
  prefab but absent from that library. Their silence is a content gap, not a style rule.
- Current attack audio starts with the visual attack request, not a confirmed
  damage impact. Separate swing/cast initiation from hit/block/parry results before
  authoring a full combat set. Distinct elemental staff identities need routing work.
- Actual channel routing is Master → SFX/Music. UI, Combat, MiniGames and Ambience
  are proposed internal SFX subgroups; they are not present routing capabilities.
- The default pool size of 12 is not a voice cap. Selection can immediately repeat
  the same clip. Existing cooldowns are shared per cue and use unscaled time.
- The inspected mini-game scripts contain no direct audio calls; serialized event
  wiring was not comprehensively audited. Scene sound coverage is not established.

Keep this architecture for the pilot. Add only the small missing mechanisms needed
by the chosen cues: semantic result hooks, category routing, no-immediate-repeat
selection, and a bounded priority policy for frequent versus essential sounds.
Do not start by replacing the audio system.

Automatic combat needs density control: ordinary hits and movement stay compact,
rare critical/defensive outcomes receive selective accents, and continuous ailments
normally sound on meaningful application/transition rather than every tick. Select
the dominant outcome instead of stacking every applicable reward/impact accent.
Set concrete voice budgets/cooldowns from the busy pilot, not from the pool's
initial allocation count. Do not suppress distinct essential mini-game information
with a global combat cooldown.

For mini-games, derive sounds from the view's actual input/result timing.
Echo Runes uses one stone-click cue with several clips, and the highlight shows
the rune identity. Support rapid clicks with short feedback, distinguish timing
success from failure, and avoid
spoiling feints through an early outcome sound. Visual feedback remains sufficient
when muted. Ordinary mini-games can overlap ongoing combat. The
[runtime combat ducking](../Systems/Audio.md#combat-volume-during-mini-games)
lowers combat cues to one third while mini-games are active.

Specify pause ownership per category. UI can remain responsive while combat loops
and future scheduled cues follow battle state. Existing one-shots do not
automatically pause with battle; music fades use unscaled DOTween. New transitions
should reuse the project's DOTween lifecycle/time-scale patterns.

For short repeated cues, begin with a preloaded low-latency import preset;
choose PCM/ADPCM or decompressed compressed assets based on the actual transient
quality and memory. Treat long ambience/music separately, considering streaming.
See Unity's [AudioClip import reference](https://docs.unity3d.com/6000.4/Documentation/Manual/class-AudioClip.html).
Keep spatialization deliberate: UI is 2D, while combat perspective must match the
fixed battle presentation rather than blindly inheriting every source's distance.

### First integration pass, 2026-11-27

Before integration, both `MainMenu` and `MainScene` serialized references to the same
[cue library](../../Assets/Audio/AudioCueLibrary.asset) and
[mixer](../../Assets/Audio/GameAudioMixer.mixer). All three current cue entries hold
one clip each. `combat.attack.sword` plays `SwordHit1.wav`; `SwordHit2.wav` is in
the project and has no reference in the cue library. Each playback already picks
one random clip from the cue's `Clips` array.

| Order | Events and placement | Pack families to audition |
| --- | --- | --- |
| 1 | Sword swing at the attack motion, sword contact at the defender's hit presentation, and a distinct response for block or parry | `Weapon Swing` or `Basic Fast Whoosh` for the swing. Short sword transients and `Earth_Impact_Short` for dry contact. Damped takes from `Sword Parry & Block` are candidates for a generic defensive response. |
| 2 | Hammer motion and contact. Fire, cold and lightning staff release at the casting unit and impact at the target | `Earth_Impact` and `Earth_Impact_Short` for a solid hammer body. `S_Fire_Cast`/`S_Fireball_Hit`, `S_Ice_Cast`/`S_Ice_Impact` and `S_Lightning_Cast`/`S_Lightning_Impact` for the staves. |
| 3 | Click, confirmed node allocation and socketing. Add one mini-game's input and result cues after the combat mix is readable | `UMF_UI_Wood`, `UMF_UI_Stone` and `UMF_UI_Magic_and_Processed`. Compare allocation candidates with the existing `NodeAllocation.wav`. |

Use one attack callback for the main weapon sound, the swing and the applicable
elemental accents. Use defence presentation for block and parry. The attack's
pre-defence damage composition selects the elemental layers. Light and Darkness
have empty banks until matching assets are available.

Start frequent swings and impacts with three to five distinct takes at comparable
perceived loudness. Reuse `Clips` in the Inspector and propose a per-cue
no-immediate-repeat option for frequent SFX. Choose one valid clip per accepted
playback, skip empty slots and allow a single valid clip to repeat. Update
selection history and cooldown when playback starts. Keep small pitch variation
for suitable physical cues. For a first listening pass, compare a fast fight and
a tree interaction sequence. Check contact timing, defence priority, repeated
attacks and the relative level of combat and UI.

The combat pass uses that shared library for layered weapon attacks, defence and
five ailment applications. The owner's seven sword attack clips keep their
original bank. The sword swing uses the earlier whooshes. Hammer and staff use
the former contact clips as their main attack sound and their motion clips as
the simultaneous swing. See [combat sounds](../Systems/Audio.md#combat-sounds).
The edited clips keep the source decay and trim near-silent edges. Per-clip
source paths are stored in the import metadata. The mix uses initial levels
pending an in-game listening pass.

## 8. Production order and completion gates

| Phase | Deliverable | Completion condition |
| --- | --- | --- |
| A. Palette | Anchor candidates, shared brief and short reference reel | Combat, UI and mini-games sound like one world at comparable listening levels |
| B. Vertical slice | Roughly 12–16 semantic cues: sword/hammer/staff initiation, physical hit/block/death, click/allocation/socket, one mini-game's arrival/action/results | One representative combat/tree/mini-game sequence works, with genuine variants for the most repeated sounds |
| C. Repeatable workflow | Cue registry, source/license archive, family presets and Unity import presets; minimal runtime changes | A new cue can follow the documented steps without ad hoc naming, provenance or gain decisions |
| D. Coverage expansion | Other mini-games, elemental/ailment identities, inventory/shop, locations, ambience and later music | Each added family passes the same anchor comparison and representative in-game listening |

Prioritize sounds players hear repeatedly and sounds needed to interpret outcomes.
Do not produce an exhaustive catalogue before phase B establishes the mix. Use
one representative busy listening pass after integration; expand verification only
for a newly identified problem or explicitly requested platform work.

Definition of done for a cue: provenance is recorded; the file meets its agreed
technical profile; variants match; the cue triggers once at the right event;
gain/routing/priority are set; it fits the anchors and busy sequence; references and
the acceptance note are committed together. Approval of this written plan does not
mean its unproduced sounds have passed listening.

## Evidence and remaining uncertainty

Inspected locally: [audio runtime documentation](../Systems/Audio.md), relevant
[backlog](../Backlog.md) entries, [mini-game documentation](../Systems/BattleMiniGames.md),
`Assets/Scripts/AudioSystem`, selected `UnitVisual` attack-audio paths,
`Assets/Audio/AudioCueLibrary.asset`, `Assets/Audio/GameAudioMixer.mixer` and selected
clip metadata/Unit prefab references. This is not an exhaustive scene audit.

BL-023 music transitions, BL-024 invalid/duplicate cues, BL-025 pool growth and
BL-026 mixer/settings remain open. Recheck their relevant evidence when those
parts are implemented; this planning pass does not close them. The historical
first-allocation load sample documented in Audio motivates planning preload, not
a claim that a current sustained performance problem has been reproduced.

External source/catalogue checks were read-only on 2026-11-04. No source audio was
auditioned, no license ledger for legacy project clips was established, and no
Scenario generation was executed. Proposed sound quality, numerical production
targets, credit efficiency and runtime density remain to be established in the pilot.

Scenario references: [audio guide](https://help.scenario.com/articles/3783035207-audio-generation-guide),
[audio API overview](https://docs.scenario.com/get-started/generation/audio-generation),
[FAQ](https://help.scenario.com/articles/1129045411-frequently-asked-questions-faq).
