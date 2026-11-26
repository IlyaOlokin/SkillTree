# Balance Lab

Start [LaunchLab.cmd](../LaunchLab.cmd) with MainScene saved in Unity Edit Mode.
The [operator guide](../../../Docs/Reference/BalanceLab.md) covers ordinary bot
campaigns, targeted stages, wave analysis, replay and balance comparisons.

For scripting, run `node Tools/BalanceSimulation/Lab/lab.mjs run <settings.json>`
with Node, PowerShell 7 and Unity CLI available. Copy the config of a current job
from [local results](../../../Reports/BalanceSimulation/Lab) for an example.
Campaign settings include strategies, runsPerStrategy, seed, locations,
maxAttemptsPerStage and maxWaveSeconds. Set `nodeFocuses` (standard, major,
sockets), `treeDirections` (neutral, near, far) and `combatStyles` (balanced,
damage, defence) to arrays. Each build and behavior combination receives
`runsPerStrategy` consecutive seeds. Omitted axes use the first listed value.
An optional until object selects a
location and absolute stage. A target refers to a recorded stage entry. The
CLI returns zero after successful publication.
