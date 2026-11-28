using AudioSystem;
using InventorySystem;
using UnityEngine;

public class SkillTreeUI : MonoBehaviour
{
    [Header("Windows")]
    [SerializeField] private PlayerStatsWindow playerStatsWindow;
    [SerializeField] private PlayerInventory playerInventoryWindow;
    [SerializeField] private GameObject inventoryNewItemIndicator;

    private void OnEnable()
    {
        if (playerInventoryWindow != null)
        {
            playerInventoryWindow.OnInventoryChanged += RefreshInventoryIndicator;
            playerInventoryWindow.OnNewItemsChanged += RefreshInventoryIndicator;
        }

        RefreshInventoryIndicator();
    }

    private void OnDisable()
    {
        if (playerInventoryWindow != null)
        {
            playerInventoryWindow.OnInventoryChanged -= RefreshInventoryIndicator;
            playerInventoryWindow.OnNewItemsChanged -= RefreshInventoryIndicator;
        }
    }

    private void RefreshInventoryIndicator()
    {
        if (inventoryNewItemIndicator != null)
            inventoryNewItemIndicator.SetActive(playerInventoryWindow != null && playerInventoryWindow.HasNewItems);
    }

    public void TogglePlayerStatsWindow()
    {
        ToggleWindow(playerStatsWindow.gameObject);
    }
    
    public void TogglePlayerInventoryWindow()
    {
        ToggleWindow(playerInventoryWindow.gameObject);
    }

    private static void ToggleWindow(GameObject window)
    {
        bool show = !window.activeSelf;
        window.SetActive(show);
        UiAudio.Play(show ? UiAudio.Open : UiAudio.Close);
    }
}
