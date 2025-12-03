using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Very simple inventory: mapping from item name to quantity.
/// Lives on the Player and broadcasts OnInventoryChanged when modified.
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    public event Action OnInventoryChanged;

    private readonly Dictionary<string, int> _items = new Dictionary<string, int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public IReadOnlyDictionary<string, int> Items => _items;

    public void AddItem(string name, int amount)
    {
        if (string.IsNullOrEmpty(name) || amount <= 0)
            return;

        if (_items.ContainsKey(name))
            _items[name] += amount;
        else
            _items[name] = amount;

        OnInventoryChanged?.Invoke();
    }
}
