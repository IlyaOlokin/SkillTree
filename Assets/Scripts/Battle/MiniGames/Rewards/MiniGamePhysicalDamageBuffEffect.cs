namespace Battle.MiniGames
{
    public sealed class MiniGamePhysicalDamageBuffEffect : MiniGameMoreStatBuffEffect
    {
        public override EffectVisualType VisualType => EffectVisualType.MiniGamePhysicalDamageBuff;

        public MiniGamePhysicalDamageBuffEffect(float duration, float morePhysicalDamage)
            : base(duration, StatType.PhysicalDamage, morePhysicalDamage)
        {
        }

        protected override string GetDescriptionId() => "miniGamePhysicalDamageBuff";

        protected override string GetDescriptionFallback()
        {
            return "Grants [[0]]% more {physical|Physical Damage} for [[1]] seconds.";
        }
    }
}
