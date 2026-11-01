using UnityEngine;

namespace Visual
{
    public sealed partial class UnitShapeView
    {
        [Header("Wisps")]
        [SerializeField] private bool showWisps = true;
        [SerializeField] private WispOrbitVisual wispVisual;

        private void RefreshWisps()
        {
            if (wispVisual == null || !Application.isPlaying) return;
            wispVisual.SetPresentationVisible(showWisps && isActiveAndEnabled);
            foreach (StatType type in WispOrbitVisual.Types)
                wispVisual.SetCount(type, unit != null && unit.BaseUnitModifiers != null
                    ? unit.BaseUnitModifiers.GetStatValue(type) : 0f);
        }
    }
}
