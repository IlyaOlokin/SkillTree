using Items;

namespace AudioSystem
{
    internal static class UiAudio
    {
        public const string Click = "ui.click";
        public const string Open = "ui.panel.open";
        public const string Close = "ui.panel.close";
        public const string Select = "ui.select";
        public const string Confirm = "ui.confirm";
        public const string Reject = "ui.reject";
        public const string Socket = "ui.gem.socket";
        public const string Unsocket = "ui.gem.remove";
        public const string Purchase = "ui.shop.purchase";
        public const string Claim = "ui.reward.claim";
        public const string Victory = "ui.result.victory";
        public const string Defeat = "ui.result.defeat";
        public const string LevelUp = "ui.progression.levelUp";

        public static void Play(string cueId) => GameAudio.Instance?.PlaySfx(cueId);

        public static void PlayItemUse(ItemDefinition item) => Play(item switch
        {
            GrantSkillPointsConsumableDefinition => "ui.item.skillPoint",
            IncreaseNodePowerItemDefinition => "ui.item.nodePower",
            _ => Confirm
        });
    }
}
