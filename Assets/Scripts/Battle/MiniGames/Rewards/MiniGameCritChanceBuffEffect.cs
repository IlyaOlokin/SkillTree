namespace Battle.MiniGames
{
    public sealed class MiniGameCritChanceBuffEffect : MiniGameMoreStatBuffEffect
    {
        public override EffectVisualType VisualType => EffectVisualType.MiniGameCritChanceBuff;

        public MiniGameCritChanceBuffEffect(float duration, float moreCritChance)
            : base(duration, StatType.CritChance, moreCritChance)
        {
        }

        protected override string GetDescriptionId() => "miniGameCritChanceBuff";

        protected override string GetDescriptionFallback()
        {
            return "Grants [[0]]% more {crit|Crit} Chance for [[1]] seconds.";
        }
    }
}
