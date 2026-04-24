using UnityEngine;

public enum ItemUsageType
{
    None,
    Holdable,
    ToggleableAbility,
    InteractiveTool,
    WalkieTalkie,
    Consumable,
}

[CreateAssetMenu(fileName = "New Item", menuName = "AfterHours/Item")]
public class Item : ScriptableObject
{
    public string displayName = "New Item";
    public string description = "A simple item.";
    public Sprite icon = null;
    public GameObject prefab = null;
    public GameObject handPrefab = null;

    [Header("Unique Item Settings")]
    public bool isUniqueItem = false;
    public ItemUsageType usageType = ItemUsageType.None;

    [Header("Walkie-Talkie Settings (if usageType is WalkieTalkie)")]
    public float initialBatteryTime = 300f;

    [Header("Consumable Settings (if usageType is Consumable)")]
    public float batteryRestoreTime = 0f;

    public static Item FindItem(string itemName)
    {
        Item[] allItems = Resources.LoadAll<Item>("");
        foreach (Item item in allItems)
        {
            if (item.name == itemName || item.displayName == itemName)
            {
                return item;
            }
        }
        Debug.LogWarning($"[Item] Item '{itemName}' not found.");
        return null;
    }

    [Header("Holdable Settings")]
    public Vector3 position;
    public Vector3 rotation;
    public Vector3 scale = Vector3.one;
}
