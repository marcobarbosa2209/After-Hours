using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "AfterHours/ItemDatabase")]
public class ItemDatabase : ScriptableObject
{
    public List<Item> items = new();

    private static ItemDatabase instance;
    public static ItemDatabase Instance
    {
        get
        {
            if (instance == null)
                instance = Resources.Load<ItemDatabase>("ItemDatabase");
            return instance;
        }
    }

    public Item GetItemByName(string name)
    {
        return items.Find(i => i.name == name);
    }
}