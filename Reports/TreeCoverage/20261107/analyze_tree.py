"""Read-only analysis of the 2026-11-07 live SkillTreeAnalyzer inventory.

Writes analysis artifacts beside the immutable snapshot, never Unity content.
Sums are content supply, not an attainable build or simulated effectiveness.
"""
import collections
import csv
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent
data = json.loads((ROOT / "tree-inventory.json").read_text(encoding="utf-8"))
nodes = data["nodes"]
definitions = data["definitions"]
for definition in definitions.values():
    definition["data"] = json.loads(definition["dataJson"])["MonoBehaviour"]

def short_type(definition):
    return definition["type"].rsplit(".", 1)[-1]

def family(definition):
    kind = short_type(definition)
    fields = definition["data"]
    if kind == "FullLifeModifier":
        return "NotFullLife" if fields.get("reverseCondition") else "FullLife"
    if kind == "TargetHasEffectModifier":
        effect = {1: "Bleed", 2: "Ignite", 3: "Chill", 4: "Overcharge"}.get(fields.get("targetEffect"), str(fields.get("targetEffect")))
        return "TargetHas:" + effect
    if kind == "ModifierContainerIfAbsorptionState":
        return "AbsorptionState:reverse=" + str(fields.get("reverseCondition", False))
    if kind == "ModifierContainerPerWisp":
        return "PerWisp:" + {85:"Steel",86:"Ash",87:"Frost",88:"Storm"}.get(fields.get("wispStat"), str(fields.get("wispStat")))
    return kind

stats = collections.defaultdict(lambda: {"sum": 0., "positive": 0., "negative": 0., "nodes": set(), "positive_nodes": set(), "negative_nodes": set(), "sources": 0})
families = collections.defaultdict(list)
sources = []
for node in nodes:
    for asset in node["modifiers"]:
        if asset not in definitions:
            continue
        definition = definitions[asset]
        fam = family(definition)
        families[fam].append((node, asset))
        category = "infinite_one_point" if node["infinite"] else ("plain_finite" if short_type(definition) == "BaseModifier" else "conditional_parameter")
        for container in definition["containers"]:
            scale = 1 if container["stat"] in {"BarrierDamageTypeMask", "LifeStealTypeMask", "SteelWisp", "AshWisp", "FrostWisp", "StormWisp"} else node["multiplier"]
            value = container["value"] * scale
            key = (category, container["stat"], container["kind"])
            row = stats[key]
            row["sum"] += value
            row["positive"] += max(0, value)
            row["negative"] += min(0, value)
            row["nodes"].add(node["id"])
            if value > 0:
                row["positive_nodes"].add(node["id"])
            elif value < 0:
                row["negative_nodes"].add(node["id"])
            row["sources"] += 1
            sources.append({"node_id":node["id"], "node_type":node["type"], "x":node["x"], "y":node["y"], "asset":asset,
                "family":fam, "category":category, "stat":container["stat"], "kind":container["kind"], "raw":container["value"], "effective":value})

with (ROOT / "stat-totals.csv").open("w", encoding="utf-8-sig", newline="") as file:
    writer = csv.writer(file)
    writer.writerow(["category", "stat", "modifier_type", "sum", "positive_sum", "negative_sum", "node_count", "positive_node_count", "negative_node_count", "entry_count"])
    for (category, stat, kind), row in sorted(stats.items()):
        writer.writerow([category,stat,kind,round(row["sum"],8),round(row["positive"],8),round(row["negative"],8),len(row["nodes"]),len(row["positive_nodes"]),len(row["negative_nodes"]),row["sources"]])
with (ROOT / "stat-sources.csv").open("w", encoding="utf-8-sig", newline="") as file:
    writer = csv.DictWriter(file, fieldnames=list(sources[0]))
    writer.writeheader()
    writer.writerows(sources)
with (ROOT / "modifier-families.csv").open("w", encoding="utf-8-sig", newline="") as file:
    writer = csv.writer(file)
    writer.writerow(["family", "node_count", "entry_count", "Small", "Big", "Travel", "Limited", "Special", "Infinite", "distinct_assets"])
    for fam, entries in sorted(families.items(), key=lambda pair: (len(pair[1]), pair[0])):
        unique = {node["id"]: node for node, _ in entries}
        counts = collections.Counter(node["type"] for node in unique.values())
        writer.writerow([fam,len(unique),len(entries),*[counts[t] for t in ["Small","Big","Travel","Limited","Special","Infinite"]],len(set(a for _,a in entries))])
with (ROOT / "modifier-occurrences.csv").open("w", encoding="utf-8-sig", newline="") as file:
    writer = csv.writer(file)
    writer.writerow(["family", "node_id", "node_type", "x", "y", "asset"])
    for fam, entries in sorted(families.items()):
        for node, asset in entries:
            writer.writerow([fam,node["id"],node["type"],node["x"],node["y"],asset])

# Nearest authored attribute route is a placement heuristic, not cluster ownership.
by_id = {node["id"]:node for node in nodes}
distances = {}
for attribute in ["Strength", "Dexterity", "Intelligence"]:
    seeds = [node["id"] for node in nodes if node["type"] == "Travel" and any(
        short_type(definitions.get(asset, {"type":""})) == "BaseModifier" and any(
            c["stat"] == attribute and c["kind"] == "Added" and c["value"] > 0
            for c in definitions[asset]["containers"])
        for asset in node["modifiers"] if asset in definitions)]
    queue=collections.deque(seeds)
    distance=dict.fromkeys(seeds,0)
    while queue:
        current=queue.popleft()
        for other in by_id[current]["links"]:
            if other in by_id and other not in distance:
                distance[other]=distance[current]+1
                queue.append(other)
    distances[attribute]=distance
nearest={}
for node in nodes:
    values={attr:distance.get(node["id"],10**9) for attr,distance in distances.items()}
    minimum=min(values.values())
    nearest[node["id"]]="/".join(attr for attr in values if values[attr]==minimum) if minimum<10**9 else "Unreachable"
route_stats=collections.defaultdict(lambda: {"value":0.,"nodes":set()})
for row in sources:
    if row["category"] != "plain_finite" or row["effective"] <= 0:
        continue
    key=(row["stat"],row["kind"],nearest[row["node_id"]])
    route_stats[key]["value"]+=row["effective"]
    route_stats[key]["nodes"].add(row["node_id"])
with (ROOT / "stat-nearest-route.csv").open("w",encoding="utf-8-sig",newline="") as file:
    writer=csv.writer(file)
    writer.writerow(["stat","modifier_type","nearest_route","positive_sum","node_count"])
    for (stat,kind,route),row in sorted(route_stats.items()):
        writer.writerow([stat,kind,route,round(row["value"],8),len(row["nodes"])])

print("PLAIN FINITE: stat: Added positive / Increased positive / More positive [node counts]")
for stat in [entry["name"] for entry in data["stats"] if entry["name"] != "Empty"]:
    parts=[]
    for kind in ["Added","Increased","More"]:
        row=stats[("plain_finite",stat,kind)]
        parts.append(f'{row["positive"]:.4g} [{len(row["positive_nodes"])}]' + (f' neg {row["negative"]:.4g} [{len(row["negative_nodes"])}]' if row["negative"] else ''))
    print(stat + ": " + " / ".join(parts))
print("FAMILIES (all / ordinary / limited / special)")
for fam, entries in sorted(families.items(),key=lambda x:len(x[1])):
    unique={n["id"]:n for n,_ in entries}; counts=collections.Counter(n["type"] for n in unique.values())
    if fam!="BaseModifier":print(fam,len(unique),sum(counts[t] for t in ['Small','Big','Travel']),counts['Limited'],counts['Special'])
