using UnityEngine;

/// <summary>
/// World item pickup:
/// - Sits on a tile with a collider.
/// - When the player LEFT-CLICKS it (via PlayerInput raycast),
///   we call Collect(), which adds the item to inventory and destroys the pickup.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ItemPickup : MonoBehaviour
{
    [Header("Item")]
    public string itemName = "Training Sword";
    public int quantity = 1;

    [Header("Behaviour")]
    public bool destroyOnPickup = true;

    /// <summary>
    /// Called by PlayerInput when the player clicks this pickup.
    /// </summary>
    public void Collect()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.AddItem(itemName, quantity);
            Debug.Log($"[Pickup] Player picked up {quantity}x {itemName}");
        }
        else
        {
            Debug.LogWarning("[Pickup] No PlayerInventory.Instance found.");
        }

        if (destroyOnPickup)
        {
            Destroy(gameObject);
        }
    }
}
