using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple equipment system for the player.
/// - Defines slots (Head, Body, Weapon, etc.).
/// - Each equipped item has a name + attack/defence bonuses.
/// - Provides TotalAttackBonus / TotalDefenceBonus for combat to use.
/// - Has a tiny built-in "database" of known items for now.
/// </summary>
public class PlayerEquipment : MonoBehaviour
{
    public static PlayerEquipment Instance { get; private set; }

    public enum EquipmentSlot
    {
        Head,
        Body,
        Legs,
        Weapon,
        Offhand,
        Boots,
        Amulet,
        Ring
    }

    [Serializable]
    public class ItemDefinition
    {
        public string itemName;
        public EquipmentSlot slot;
        public int attackBonus;
        public int defenceBonus;
    }

    [Serializable]
    public class EquippedItem
    {
        public EquipmentSlot slot;
        public string itemName;
        public int attackBonus;
        public int defenceBonus;
    }

    public event Action OnEquipmentChanged;

    // For now we hard-wire a few item definitions. Later this can come from ScriptableObjects / data files.
    private readonly Dictionary<string, ItemDefinition> _defs = new Dictionary<string, ItemDefinition>();

    private readonly Dictionary<EquipmentSlot, EquippedItem> _equipped =
        new Dictionary<EquipmentSlot, EquippedItem>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        BuildDefaultDefinitions();
        InitEmptySlots();
    }

    private void BuildDefaultDefinitions()
    {
        // Example basic items
        AddDef("Training Sword", EquipmentSlot.Weapon, attackBonus: 3, defenceBonus: 0);
        AddDef("Bronze Sword",   EquipmentSlot.Weapon, attackBonus: 5, defenceBonus: 0);
        AddDef("Training Shield",EquipmentSlot.Offhand,attackBonus: 0, defenceBonus: 3);
        AddDef("Cloth Hood",     EquipmentSlot.Head,   attackBonus: 0, defenceBonus: 1);
        AddDef("Cloth Robe",     EquipmentSlot.Body,   attackBonus: 0, defenceBonus: 2);
        AddDef("Cloth Boots",    EquipmentSlot.Boots,  attackBonus: 0, defenceBonus: 1);
    }

    private void AddDef(string name, EquipmentSlot slot, int attackBonus, int defenceBonus)
    {
        if (string.IsNullOrEmpty(name)) return;

        _defs[name] = new ItemDefinition
        {
            itemName = name,
            slot = slot,
            attackBonus = attackBonus,
            defenceBonus = defenceBonus
        };
    }

    private void InitEmptySlots()
    {
        foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
        {
            if (!_equipped.ContainsKey(slot))
            {
                _equipped[slot] = null;
            }
        }
    }

    public IReadOnlyDictionary<EquipmentSlot, EquippedItem> Equipped => _equipped;

    public int TotalAttackBonus
    {
        get
        {
            int sum = 0;
            foreach (var kvp in _equipped)
            {
                var item = kvp.Value;
                if (item != null)
                    sum += item.attackBonus;
            }
            return sum;
        }
    }

    public int TotalDefenceBonus
    {
        get
        {
            int sum = 0;
            foreach (var kvp in _equipped)
            {
                var item = kvp.Value;
                if (item != null)
                    sum += item.defenceBonus;
            }
            return sum;
        }
    }

    /// <summary>
    /// Equip by itemName (must exist in the internal definition DB).
    /// If this replaces an existing item in that slot, the old one is lost for now.
    /// </summary>
    public bool TryEquip(string itemName)
    {
        if (string.IsNullOrEmpty(itemName))
            return false;

        if (!_defs.TryGetValue(itemName, out var def))
        {
            Debug.LogWarning($"[Equipment] No item definition found for '{itemName}'.");
            return false;
        }

        var eq = new EquippedItem
        {
            slot = def.slot,
            itemName = def.itemName,
            attackBonus = def.attackBonus,
            defenceBonus = def.defenceBonus
        };

        _equipped[def.slot] = eq;

        Debug.Log($"[Equipment] Equipped {def.itemName} in slot {def.slot}.");

        OnEquipmentChanged?.Invoke();
        return true;
    }

    public EquippedItem GetEquipped(EquipmentSlot slot)
    {
        _equipped.TryGetValue(slot, out var item);
        return item;
    }
}
