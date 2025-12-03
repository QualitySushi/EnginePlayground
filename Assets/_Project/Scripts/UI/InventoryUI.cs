using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds a clickable inventory list:
/// - Spawns one button per item in PlayerInventory.
/// - Clicking a button equips that item via PlayerEquipment.
/// Attach to Panel_Inventory.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    [Header("UI References")]
    public Transform itemsParent;        // e.g. a Vertical Layout Group under Panel_Inventory
    public GameObject itemButtonPrefab;  // prefab with Button + InventoryItemButton

    private void OnEnable()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.OnInventoryChanged += Refresh;
        }
        Refresh();
    }

    private void OnDisable()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.OnInventoryChanged -= Refresh;
        }
    }

    public void Refresh()
    {
        if (itemsParent == null || PlayerInventory.Instance == null || itemButtonPrefab == null)
            return;

        // Clear existing children
        for (int i = itemsParent.childCount - 1; i >= 0; i--)
        {
            Destroy(itemsParent.GetChild(i).gameObject);
        }

        var items = PlayerInventory.Instance.Items;
        foreach (var kvp in items)
        {
            string itemName = kvp.Key;
            int quantity = kvp.Value;

            var go = Instantiate(itemButtonPrefab, itemsParent);
            var btn = go.GetComponent<InventoryItemButton>();
            if (btn != null)
            {
                btn.Setup(itemName, quantity);
            }
        }
    }
}
