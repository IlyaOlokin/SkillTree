using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(LayoutElement))]
public sealed class WaveStageCell : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image background;
    [SerializeField] private GameObject progressTrack;
    [SerializeField] private RectTransform progressFill;
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private Color availableColor;
    [SerializeField] private Color completedColor;
    [SerializeField] private Color lockedColor;
    [SerializeField] private Color selectedColor;
    [SerializeField] private Color numberColor;
    [SerializeField] private Color lockedNumberColor;

    public void Initialize(int number, UnityAction select)
    {
        numberText.SetText("{0}", number);
        button.onClick.AddListener(select);
    }

    public void Show(bool selected, bool unlocked, bool completed, float progress)
    {
        button.interactable = unlocked;
        numberText.color = unlocked ? numberColor : lockedNumberColor;
        background.color = selected ? selectedColor : !unlocked ? lockedColor : completed ? completedColor : availableColor;
        progressTrack.SetActive(selected);
        if (selected)
            progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
    }
}
