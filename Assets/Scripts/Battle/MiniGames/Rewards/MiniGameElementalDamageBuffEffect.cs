namespace Battle.MiniGames
{
    public sealed class MiniGameElementalDamageBuffEffect : MiniGameMoreStatBuffEffect
    {
        public override EffectVisualType VisualType => EffectVisualType.MiniGameElementalDamageBuff;

        public MiniGameElementalDamageBuffEffect(float duration, float moreElementalDamage)
            : base(duration, StatType.ElementalDamage, moreElementalDamage)
        {
        }

        protected override string GetDescriptionId() => "miniGameElementalDamageBuff";

        protected override string GetDescriptionFallback()
        {
            return "Grants [[0]]% more {elemental|Elemental Damage} for [[1]] seconds.";
        }
    }
}
