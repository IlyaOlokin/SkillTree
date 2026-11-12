using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Freeze Immunity", fileName = "New FreezeImmunity")]
    public sealed class FreezeImmunity : Modifier
    {
        public const string DescriptionKey = "modifier.freezeImmunity.description";
        public const string Description = "You are immune to {freeze|Freeze}.";

        public override bool IsInPriority(ModifierPriority priority) => false;

        public static bool IsActive(Unit unit)
        {
            if (unit == null) return false;

            foreach (var collected in unit.GetAllModifiers())
            {
                if (collected.Modifier is FreezeImmunity && collected.IsApplicable(unit))
                    return true;
            }

            return false;
        }

        public override string GetDescription()
        {
            return GameLocalization.GetModifier(DescriptionKey, Description);
        }
    }
}
