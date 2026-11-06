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
        playerStatsWindow.gameObject.SetActive(!playerStatsWindow.gameObject.activeSelf);
    }
    
    public void TogglePlayerInventoryWindow()
    {
        playerInventoryWindow.gameObject.SetActive(!playerInventoryWindow.gameObject.activeSelf);
    }
}
