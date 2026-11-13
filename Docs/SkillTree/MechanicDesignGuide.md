# Mechanic design for modifiers, nodes and gems

[Home](../Home.md) · [Agent guide](../../AGENTS.md)

### Owner's design direction

The core combat is automatic: the player does not directly control the character.
The player's agency is building the skill tree and placing gems. Design new content
to improve that experience through meaningful build decisions, experimentation and
readable combat outcomes. Do not assume manual dodging, aiming, movement, ability
buttons or player-timed combos. Existing mini-games are a separate system, not a
default requirement for a new modifier.

When asked to invent mechanics, act as a game designer and propose mechanics;
do not ask the owner to supply the very idea they requested. A design request does
not authorize implementation or serialized-content edits. For implementation of
an unspecified mechanic, follow the [modifier guide](ModifierImplementationGuide.md). Distinguish
current behavior, a proposed design and implementation work explicitly.

### Fast orientation and current system boundaries

Start with this section and the relevant linked pages, then inspect only the source
analogues needed for the proposal. Do not repeat a whole-project survey per idea.

- Read [tree authoring](SkillTreeFillingGuide.md) for node themes,
  allowed stats, branch consistency and budgets; [tree runtime](../Systems/SkillTree.md)
  for allocation, activity and power; [gems](../Systems/Gems.md) for placement.
- Read [stats](../Systems/StatsAndModifiers.md) and
  [combat](../Systems/CombatAndEffects.md) for combat modifiers. Follow only the
  relevant defence, ailment, reactive-effect or effect-event references.
- Consult relevant [backlog](../Backlog.md) entries. Known risks are not intended
  design features or reliable foundations for a synergy; recheck relevant evidence.
- Nodes contribute when active, not merely allocated. Ordinary modifier power is
  scaled by `max(0, 1 + PermanentPower + RuntimePower)`. Infinite nodes instead scale
  supported scalar Added/Increased modifiers by invested points; special mechanics
  are not currently supported there.
- Current gem kinds are LocalModifiers, NodeInfluence and Bridge. Local modifiers
  and influence require an active socket; pending bridge endpoints are inactive.
  Influence uses shortest authored-link distance through ConnectedNodes, even
  through unallocated nodes. Overlapping power bonuses add; sockets and infinite
  nodes cannot receive power. Bridges change allocation connectivity, not influence
  distance. Allocation-dependent influence, conversion, negative influence or a
  combination of gem kinds must be identified as requiring new support.
- Numeric stats use Added sum times (1 + Increased sum) times the product of More
  factors. Do not treat these as interchangeable or assume every stat is capped.
- Attacks advance automatically with AttackSpeed. Attack-start, landed-hit,
  critical, block, actual HP-loss and attack-completed triggers are different.
  OnHit precedes damage; ailments are attempted before block. DoT bypasses the
  ordinary attack pipeline. Define the precise trigger instead of just "on damage".
- Useful inspected analogues: DamageTakenAsPain listens to actual attack HP loss;
  PainConsumedGrantsScar turns consumed Pain into temporary defence with reduced
  healing. Their code is in `Assets/Scripts/SkillTree/Modifiers/ReactMods`; effects
  are in `Assets/Scripts/Battle/Effects`. They illustrate linked resources and
  tradeoffs, not an approved numeric balance template. Inspect both producer and
  effect before reusing any other named mechanic.

This orientation was checked against documentation and selected combat, reactive
modifier and gem-influence source on 2026-10-03. It is not a complete content catalog,
scene-wiring audit or playtest; recheck code when a specific boundary matters.

### Require a change in build decisions

For each major node, special modifier or new gem, complete this sentence concretely:
"Because of this mechanic, the player will invest in ___, give up ___, and choose
___ instead of ___." Explain why those choices help the mechanic function. A new
name, animation or conditional damage bonus is insufficient if the optimal tree
and gem placement remain the same. Simple numeric small nodes remain valid support
and progression rewards under the filling guide; do not force a special mechanic
onto every small node.

Prefer one clear central rule with several compatible ways to support it:

- Change the relative value of existing stats, such as attack frequency versus
  per-hit strength, ailment variety versus specialization, or defence versus healing.
- Connect a resource generator to a spender, with a meaningful constraint on how
  the player builds around their rates, capacity or consumption timing.
- Offer conversion, thresholds or specialization with an opportunity cost that
  changes allocation priorities. Describe conversion order and double-scaling risks.
- Make socket choice, graph distance, competing influence targets or access through
  a bridge matter. Specify the graph and eligible node states for any new tree rule.
- Give alternative routes distinct roles and allow cross-archetype synergy where
  access supports it, while respecting the owner's archetype and node-budget rules.

These are design tools, not claims that every option already exists in code.
Do not add forced drawbacks solely to make a mechanic look deep: point costs,
socket competition, narrower coverage and lost alternatives can supply real costs.
Avoid universal best picks, arbitrary mandatory pairings and builds that do nothing
until several rare pieces are collected. Identify a usable entry state and how
later investment changes the build. Keep the main rule easy to explain and its
activation visible enough for the player to learn from automatic combat.

### Proposal format and design review

Scale detail to the request. For each developed candidate provide:

1. **Role and experience:** modifier/node/gem, intended archetype or hybrid, the
   build fantasy and the player decision it introduces.
2. **Exact rule:** owner and target, trigger, condition, reward, cost, duration,
   stacking/refresh/consumption and limits. Mark provisional numbers as tuning
   hypotheses; do not present untested values as balanced.
3. **Build consequences:** concrete supporting stats/nodes or gem placement,
   what becomes less attractive, and at least two meaningfully different support
   plans when the mechanic permits them. Compare with the build without this item.
   Use inspected existing synergies and distinguish proposed partners.
4. **Progression and tradeoff:** minimum useful setup, further investment, point
   and socket opportunity costs, and a situation or build where another option wins.
   For a gem, state its kind, placement rule and how moving it changes the outcome;
   for a cluster, explain alternative routes and the shared large-node budget.
5. **Readability:** a short player-facing rule and the signal that communicates
   activation, stacks or resource use. Identify new UI needs as proposed work.
6. **Balance risks and feasibility:** existing analogues, reuse versus new hooks,
   power scaling, multiple copies, extreme speed/chance, feedback loops and relevant
   short encounters versus bosses. Include miss/block/DoT/reset boundaries only
   where they affect this mechanic. Do not assume kills or taking HP damage are
   equally available in every encounter.

Before recommending a candidate, ask whether it changes an actual investment or
placement decision, has a credible alternative at comparable cost, works in
automatic combat, and produces an understandable outcome. Revise weak candidates;
do not hide a plain numerical upgrade behind a complicated condition. When asked
for several ideas, vary the decisions and mechanical roles rather than reskinning
the same trigger. Recommend the strongest fit with a reason and state uncertainty.

Design reasoning and scoped source inspection are enough for an ideation task.
Suggest a small relevant playtest criterion if helpful, but do not run simulations,
write tests, build Unity or edit gameplay merely to validate a proposal. Implementation
follows the [modifier guide](ModifierImplementationGuide.md). Use the
[skill-tree filling guide](SkillTreeFillingGuide.md) for content filling.
