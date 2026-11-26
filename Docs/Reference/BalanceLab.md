# Balance Lab

[Home](../Home.md) · [Tooling](EditorAndBuildTools.md) · [Simulator contract](BalanceAgentStage1.md)

## Start without Codex

Open the saved MainScene in Unity Edit Mode with Pipeline enabled. Double-click
[LaunchLab.cmd](../../Tools/BalanceSimulation/LaunchLab.cmd) and keep its terminal
open. The browser opens the local lab on port 8877. **Проверить связь** checks
the scene, Play Mode and unsaved changes. The worker checks these again at launch.
The launcher resolves Node.js, PowerShell 7 and Unity CLI. StartLab.ps1 accepts
a different port. Restart the launcher after updating its server code.

## Campaigns and directed checks

All new checks use the ordinary v3 bot. On **Новый запуск**, select a build or
several builds. **Прохождение маршрута** plays up to the route and retry limits.
**До выбранного этапа** uses the same progression and stops after clearing the
selected stage or exhausting retries before it. The stage number is absolute
and must belong to the selected location. The series uses consecutive seeds
starting at **Первый сид**, shared across builds. **История** shows completed
campaigns and links their reports. Saved form settings retain the route, limits
and builds when upgrading from an earlier launcher.

### Build and behavior combinations

Select one or more values in each group on the launch form. The lab runs every
combination of build, node priority, tree direction and combat priority on the
same consecutive seeds. The preview lists each combination and its total campaign
count. Selecting Strength, standard and major-node focus with the remaining
defaults and one seed creates two independent campaigns.

| Selection | Effect on v3 decisions |
| --- | --- |
| Standard nodes, neutral direction, balanced combat | Original v3 allocation and purchase scores. Older saved settings use these defaults. |
| Major nodes | Prefers major and special nodes and paths leading to them within the existing three-node lookahead. Adds twice the calibrated major-node value to the normal path score. |
| Gem sockets | Triples the socket contribution of the best useful numeric local gem currently in inventory or affordable in an unlocked shop. |
| Near or far | Counts links on the authored graph from this build's starter. Favors the shallower or deeper end of the currently affordable frontier, including the destination of a projected path. The preference preserves allocation and point constraints. |
| Damage or defence | Uses the existing v3 offensive or defensive scoring style for nodes and gems. The base weights for projected offence and defence are 80/20 or 20/80, respectively. |

History, wave analysis, paired comparisons and report viewers identify each
combination separately, including when its seed is shared with another variant.
Selecting a row for replay restores its original choices. Other behavior choices
can be selected for the same entry. The initial build is fixed and the selected
behavior controls decisions that occur during the replay.

On 2026-11-21 the launch form showed two campaigns for Strength with standard and
major-node priorities on one seed. Adding the outward direction alongside neutral
expanded it to four. All four completed stage 10 on seed 1001 with distinct final
allocation lists. The standard, neutral, balanced campaign matched the full saved
gameplay record from before behavior selection was added.
[Four-combination run](../../Reports/BalanceSimulation/Lab/jobs/20261121221736035-db872f4f/report.md)
and [previous standard run](../../Reports/BalanceSimulation/Lab/jobs/20261121214649622-5b7b27ed/report.md).

## Inspect waves and replay a stage

Open **Анализ боёв** or **Разобрать волны** from history. Select a run and series,
then **Показать волны**. A row identifies a build, location, absolute stage and wave.
Reached and cleared counts use distinct campaigns. First and later clears refer
to stage attempts. **Застряли** counts campaigns ending at that wave after a
gameplay stop. Deaths and timeouts count individual wave attempts. A death
between waves can stop a campaign after it won its last recorded wave. The
default filter shows losses and stops. Uncheck it to see successful waves.

**Выбрать этап** opens the available entry states by source seed, attempt and
player level. **Переиграть этап** sets up one attempt starting at the saved
boundary. The source seed is the default. Change the first seed and run count
to vary combat randomness from the same starting state. Each run plays the
whole stage from its first wave using the campaign's production tick driver.
The player retains combat state between its waves. Replays start with the
recorded level, XP, points, nodes, investments, power, unlocks, inventory,
socketed gems, gold, shop purchases and location progress; normal v3 decisions
and the currently authored game content apply during the attempt.

Historical reports can supply wave counts and earlier HTML reports. Only
new lab campaigns record full stage entry states. For an older row,
**Пройти до этого этапа ботом v3** prepares a fresh campaign targeting that
stage. The ordinary bot can stop earlier or reach it with a different build.

## Persistence, interruption and comparison

Local jobs, episode reports, saved settings and paired comparisons live in
[Reports/BalanceSimulation/Lab](../../Reports/BalanceSimulation/Lab). Existing
archived jobs can be inspected, including individual series. Their original
results remain on disk. New jobs keep one series. One worker owns Unity at a
time. **Остановить** requests cancellation at a chunk boundary. **Возобновить**
keeps admitted episodes, validates their reports and tries to recover an
already completed attempt before restarting an incomplete campaign. A worker
checks game and simulator fingerprints before and after every campaign.
Changing controlled inputs requires a new job.

**Сравнить две проверки** pairs completed ordinary-bot results by build and
seed. Both runs must share scenario settings and simulator identity. Route
checks compare highest completed stage. Replays from the same source entry
compare the fraction of seeds that clear the target. Positive differences
favor the second run. The table includes paired means, medians, result counts
and an approximate 95% bootstrap interval from five paired seeds per build.

On 2026-11-20 a three-batch job finished all 75 campaigns after two interruptions.
Both first attempts had complete reports and produced the same gameplay records
as their repeats. The third batch logged a Windows access denial while publishing
the shared index. The first batch logged the report path and no terminating
exception. Verification reused both original archives, rejected a different seed
and preset, and rebuilt the third-batch checkpoint offline. A held Windows file
handle exercised both the metadata retry and the index warning path.

## Coverage

Campaign combat and the snapshot replay share the [campaign adapter](../../Tools/BalanceSimulation/Runtime/Campaign.cs).
The [stage-one limits](BalanceAgentStage1.md#honest-remaining-coverage) apply,
including incomplete coverage of influence and bridge gems and special effects.
The [wave analysis](../../Tools/BalanceSimulation/Lab/stages.mjs) can read
completed episodes of interrupted jobs offline.

For the directed-check migration on 2026-11-21, the archived level-9 stage 50
boss row counted 40 deaths and two stopped STR campaigns. A new STR campaign
targeted level-2 stage 10 with seed 1001. Replaying its saved entry produced
identical entry stats and all fields of the recorded boss wave.
[Source run](../../Reports/BalanceSimulation/Lab/jobs/20261121214649622-5b7b27ed/report.md)
and [stage replay](../../Reports/BalanceSimulation/Lab/jobs/20261121214706516-8dfa2913/report.md).

The ordinary STR bot subsequently reached and cleared level-9 stage 50 on seed
1001 on its first attempt, at level 94 with four socketed gems. Starting from
that entry reproduced the build order, entry stats and all three wave records.
Job creation through publication took 37.9 seconds for the campaign and 11.6
seconds for the stage replay on this machine.
[Campaign](../../Reports/BalanceSimulation/Lab/jobs/20261121214930888-920a54c5/report.md)
and [replay](../../Reports/BalanceSimulation/Lab/jobs/20261121215029725-2a5a350e/report.md).
