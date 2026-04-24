using System;
using System.Collections.Generic;
using UnityEngine;

public class LoreItemManager : MonoBehaviour
{
    public List<CharacterLoreItemPair> characterLoreItemPairs;

    void Start()
    {
        foreach (var pair in characterLoreItemPairs)
        {
            pair.item.onPickUp += () =>
            {
                string key = "LoreItemDiscovered_" + pair.character.ToString();
                PlayerPrefs.SetInt(key, 1);
                PlayerPrefs.Save();
                Debug.Log(
                    $"[LoreItemManager] Discovered lore item for {pair.character}. Saved to PlayerPrefs: {key}"
                );
            };
        }
    }
}

[Serializable]
public class CharacterLoreItemPair
{
    public CharacterType character;
    public ItemPickupable item;
}
