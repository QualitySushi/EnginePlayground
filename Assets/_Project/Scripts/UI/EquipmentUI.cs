using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays current equipment and total stats.
/// Attach to Panel_Equipment.
/// </summary>
public class EquipmentUI : MonoBehaviour
{
    public Text equipmentText;

    private void OnEnable()
    {
        if (PlayerEquipment.Instance != null)
        {
            PlayerEquipment.Instance.OnEquipmentChanged += Refresh;
        }
        Refresh();
    }

    private void OnDisable()
    {
        if (PlayerEquipment.Instance != null)
        {
            PlayerEquipment.Instance.OnEquipmentChanged -= Refresh;
        }
    }

    private void Refresh()
    {
        if (equipmentText == null || PlayerEquipment.Instance == null)
            return;

        var eq = PlayerEquipment.Instance;
        var sb = new StringBuilder();

        sb.AppendLine("Equipment:");
        foreach (var kvp in eq.Equipped)
        {
            var slot = kvp.Key;
            var item = kvp.Value;

            if (item == null)
            {
                sb.AppendLine($"{slot}: (empty)");
            }
            else
            {
                sb.AppendLine(
                    $"{slot}: {item.itemName} " +
                    $"[Atk {item.attackBonus}, Def {item.defenceBonus}]"
                );
            }
        }

        sb.AppendLine();
        sb.AppendLine($"Total Attack Bonus: {eq.TotalAttackBonus}");
        sb.AppendLine($"Total Defence Bonus: {eq.TotalDefenceBonus}");

        equipmentText.text = sb.ToString();
    }
}
