using System;
using System.Collections.Generic;
using LocalizationSupport;
using System.Globalization;
using InventorySystem;
using Items;
using ShopSystem;
using UnityEngine;

namespace Battle
{
    [CreateAssetMenu(menuName = "Battle/Location Definition")]
    public class LocationDefinition : ScriptableObject
    {
        private const string DefaultLocationIdPlaceholder = "location";

        [SerializeField] private string locationId = "location";
        [SerializeField] private string displayName;
        [Tooltip("Short number shown in the location card and battle HUD, such as 12.2. Leave empty to use the number from a level-N ID.")]
        [SerializeField] private string battleHudNumber;
        [TextArea]
        [SerializeField] private string description;
        [SerializeField] private Sprite mapIcon;
        [SerializeField] private Sprite battleBackground;
        [SerializeField] private LocationKind kind = LocationKind.Battle;
        [SerializeField] private EnemyConfigDatabase enemyDatabase;
        [SerializeField] private ShopDefinition shopDefinition;
        [SerializeField] private List<LocationLevelRewardEntry> levelRewards = new();
        [Header("Challenge")]
        [SerializeField] private LocationChallenge challenge;
        [SerializeField, Min(1)] private int challengeDurationSeconds = 30;
        [SerializeField] private List<EnemyBossDefinition> challengeEnemies = new();
        [SerializeField, Min(1f)] private float survivalEnemyMaxHealth = 100f;
        [Header("Unlock requirements")]
        [Tooltip("If empty, this location is available immediately. If filled, completing any one listed location unlocks this location.")]
        [SerializeField] private List<LocationDefinition> unlockPrerequisites = new();

        public string LocationId => IsPlaceholderId(locationId) ? name : locationId;
        public string DisplayName => IsChallenge
            ? GameLocalization.GetGameUI($"ui.challenge.{LocationId}.name", displayName)
            : string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string BattleHudNumber
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(battleHudNumber))
                    return battleHudNumber.Trim();

                const string levelPrefix = "level-";
                string id = LocationId;
                if (id.StartsWith(levelPrefix, StringComparison.Ordinal) &&
                    int.TryParse(id.AsSpan(levelPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                {
                    return number.ToString(CultureInfo.InvariantCulture);
                }

                return string.Empty;
            }
        }
        public string Description => IsChallenge
            ? GameLocalization.FormatGameUI($"ui.challenge.{LocationId}.goal", description, ChallengeDurationSeconds)
            : description;
        public Sprite MapIcon => mapIcon;
        public Sprite BattleBackground => battleBackground;
        public LocationKind Kind => kind;
        public bool IsBattle => kind == LocationKind.Battle;
        public bool IsShop => kind == LocationKind.Shop;
        public bool IsChallenge => IsBattle && challenge != LocationChallenge.None;
        public LocationChallenge Challenge => challenge;
        public int ChallengeDurationSeconds => Mathf.Max(1, challengeDurationSeconds);
        public IReadOnlyList<EnemyBossDefinition> ChallengeEnemies => challengeEnemies;
        public float SurvivalEnemyMaxHealth => Mathf.Max(1f, survivalEnemyMaxHealth);
        public EnemyConfigDatabase EnemyDatabase => enemyDatabase;
        public ShopDefinition ShopDefinition => shopDefinition;
        public IReadOnlyList<LocationLevelRewardEntry> LevelRewards => levelRewards;
        public IReadOnlyList<LocationDefinition> UnlockPrerequisites => unlockPrerequisites;
        public bool HasUnlockPrerequisites => unlockPrerequisites != null && unlockPrerequisites.Count > 0;

        private static bool IsPlaceholderId(string value)
        {
            return string.IsNullOrWhiteSpace(value) ||
                   string.Equals(value, DefaultLocationIdPlaceholder, System.StringComparison.Ordinal);
        }
    }

    public enum LocationKind
    {
        Battle = 0,
        Shop = 1
    }

    public enum LocationChallenge
    {
        None,
        TimedClear,
        Survival
    }

    public enum ChallengeResult
    {
        Cleared,
        PlayerDied,
        TimeExpired
    }

    [Serializable]
    public sealed class LocationLevelRewardEntry
    {
        [SerializeField] [Min(1)] private int levelNumber = 1;
        [SerializeField] private LocationRewardKind rewardKind = LocationRewardKind.Item;
        [SerializeField] private ItemDefinition itemDefinition;
        [SerializeField] [Min(1)] private int amount = 1;

        public int LevelNumber => Mathf.Max(1, levelNumber);
        public ItemDefinition ItemDefinition => itemDefinition;
        public int Amount => Mathf.Max(1, amount);
        public bool IsGold => rewardKind == LocationRewardKind.Gold;
        public bool IsValid => IsGold || (rewardKind == LocationRewardKind.Item && itemDefinition != null);

        public string GetRewardId(LocationDefinition location)
        {
            string locationId = location != null ? location.LocationId : "location";
            if (IsGold)
                return $"{locationId}:gold_reward:{LevelNumber}:{Amount}";

            string itemId = itemDefinition != null ? itemDefinition.SaveDefinitionId : "item";
            return $"{locationId}:level_reward:{LevelNumber}:{itemId}:{Amount}";
        }

        public InventoryItem CreateRewardItem()
        {
            return IsGold ? null : InventoryItem.FromItemDefinition(itemDefinition, Amount);
        }
    }

    public enum LocationRewardKind
    {
        Item = 0,
        Gold = 1
    }
}
