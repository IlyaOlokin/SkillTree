// Persist the same boundary the campaign uses to rebuild its actors between attempts.
string CaptureStageEntry(System.Collections.Generic.Dictionary<string,object> state, SaveSystem.ProgressSaveData progress,
    SaveSystem.PlayerSaveData playerData, SaveSystem.InventorySaveData inventory) {
    var save = new SaveSystem.ProfileSnapshotSaveData {
        player = playerData, progress = progress,
        skillTree = new SaveSystem.SkillTreeSaveData(), inventory = inventory
    };
    save.player.gold = (int)state["gold"];
    save.progress.shopPurchases = (System.Collections.Generic.List<SaveSystem.ShopPurchaseSaveData>)state["shopPurchases"];
    save.skillTree.allocatedNodeIds = (System.Collections.Generic.List<string>)state["allocated"];
    save.skillTree.unlockedNodeIds = (System.Collections.Generic.List<string>)state["unlocked"];
    foreach (var pair in (System.Collections.Generic.Dictionary<string,int>)state["investments"])
        save.skillTree.nodeInvestments.Add(new SaveSystem.NodeInvestmentSaveData { nodeId = pair.Key, skillPoints = pair.Value });
    foreach (var pair in (System.Collections.Generic.Dictionary<string,float>)state["powers"])
        save.skillTree.nodePowers.Add(new SaveSystem.NodePowerSaveData { nodeId = pair.Key, permanentPower = pair.Value });
    foreach (var pair in (System.Collections.Generic.Dictionary<string,Gems.GemInstance>)state["socketGems"]) {
        var gem = pair.Value.CaptureSaveData();
        gem.instanceId = "socket-" + pair.Key;
        save.skillTree.socketedGems.Add(new SaveSystem.SocketedGemSaveData { socketNodeId = pair.Key, gem = gem });
    }
    foreach (var slot in inventory.slots)
        if (slot.item?.gem != null) slot.item.gem.instanceId = "inventory-" + slot.slotIndex;
    return UnityEngine.JsonUtility.ToJson(save);
}

void RestoreStageEntry(System.Collections.Generic.Dictionary<string,object> state,
    System.Collections.Generic.Dictionary<string,object> entry, string[] route) {
    var save = UnityEngine.JsonUtility.FromJson<SaveSystem.ProfileSnapshotSaveData>((string)entry["save"]);
    int index = System.Array.IndexOf(route, (string)entry["location"]);
    if (index < 0 || save.progress.selectedLocationId != route[index])
        throw new System.InvalidOperationException("Saved location does not match the campaign route.");
    state["locationIndex"] = index;
    state["attempt"] = System.Convert.ToInt32(entry["attempt"]) - 1;
    state["progress"] = save.progress;
    state["shopPurchases"] = save.progress.shopPurchases;
    state["player"] = save.player;
    state["gold"] = save.player.gold;
    state["allocated"] = save.skillTree.allocatedNodeIds;
    state["unlocked"] = save.skillTree.unlockedNodeIds;
    state["powers"] = save.skillTree.nodePowers.ToDictionary(p => p.nodeId, p => p.permanentPower);
    state["investments"] = save.skillTree.nodeInvestments.ToDictionary(p => p.nodeId, p => p.skillPoints);
    if (save.inventory.slots.Count == 0 && save.skillTree.socketedGems.Count == 0) return;
    var definitions = UnityEditor.AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets" })
        .Select(guid => UnityEditor.AssetDatabase.LoadAssetAtPath<Items.ItemDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid)))
        .Where(item => item != null).ToArray();
    Items.ItemDefinition Item(string id) => definitions.Single(item => item.SaveDefinitionId == id);
    Gems.GemInstance Gem(SaveSystem.GemInstanceSaveData gem) => Gems.GemInstance.Restore((Gems.GemDefinition)Item(gem.definitionId), gem.instanceId);
    state["socketGems"] = save.skillTree.socketedGems.ToDictionary(s => s.socketNodeId, s => Gem(s.gem));
    state["entryInventory"] = (System.Action<InventorySystem.PlayerInventory>)(inventory => inventory.ApplySaveData(save.inventory, Gem, Item));
}
