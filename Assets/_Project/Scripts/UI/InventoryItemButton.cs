using UnityEngine;
using TMPro;

/// <summary>
/// One row in the inventory list.
/// - Shows "Name xQuantity".
/// - When clicked, calls PlayerEquipment.TryEquip(itemName).
/// </summary>
public class InventoryItemButton : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TextMeshProUGUI itemLabel;   // <-- renamed + concrete TMP type

    private string _itemName;
    private int _quantity;

    private void Awake()
    {
        // Auto-find label if not wired in Inspector (safety net)
        if (itemLabel == null)
        {
            itemLabel = GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    public void Setup(string itemName, int quantity)
    {
        _itemName = itemName;
        _quantity = quantity;

        if (itemLabel != null)
        {
            itemLabel.text = $"{itemName} x{quantity}";
        }
    }

    // Hook this to the Button's OnClick in the prefab
    public void OnClick()
    {
        if (PlayerEquipment.Instance == null)
        {
            Debug.LogWarning("[InventoryItemButton] No PlayerEquipment.Instance.");
            return;
        }

        if (string.IsNullOrEmpty(_itemName))
            return;

        bool ok = PlayerEquipment.Instance.TryEquip(_itemName);
        if (ok)
        {
            Debug.Log($"[InventoryUI] Equipped '{_itemName}' from inventory.");
        }
        else
        {
            Debug.Log($"[InventoryUI] Failed to equip '{_itemName}'.");
        }
    }
}
