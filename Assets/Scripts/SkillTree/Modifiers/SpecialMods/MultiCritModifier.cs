using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Multi Crit", fileName = "New MultiCritModifier")]
    public class MultiCritModifier : Modifier
    {
        public override bool IsInPriority(ModifierPriority priority)
        {
            return priority == ModifierPriority.OnAttack;
        }

        public override void ApplyEffect(DamageInfo damageInfo)
        {
            if (damageInfo == null)
            {
                return;
            }

            damageInfo.AllowsMultiCrit = true;
        }

        public override string GetDescription()
        {
            return GameLocalization.GetModifier(
                "modifier.multiCrit.description",
                "{crit|Crit} Chance can exceed 100%. Each full 100% {crit|Crit} Chance grants another {crit|Crit} Damage Bonus layer, and the remainder rolls for one additional layer.");
        }
    }
}
