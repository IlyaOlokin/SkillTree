using UnityEngine;
using UnityEngine.UI;

public sealed class InterfaceActionButton : Button
{
    [SerializeField] private Color disabledTint = new(0.45f, 0.45f, 0.45f, 1f);
    [SerializeField] private Graphic[] tintGraphics = System.Array.Empty<Graphic>();

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        if (!isActiveAndEnabled)
            return;

        Color tint = state == SelectionState.Disabled ? disabledTint : Color.white;
        foreach (Graphic graphic in tintGraphics)
        {
            if (graphic != null)
                graphic.CrossFadeColor(tint, 0f, ignoreTimeScale: true, useAlpha: false);
        }
    }
}
