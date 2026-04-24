using System;
using UnityEngine;
using UnityEngine.UI;

public class ItemUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Image image;
    [SerializeField] Button button;

    public string InventoryId { get; private set; }
    public Item Item { get; private set; }

    public void Initialize(string inventoryId, Item item, Action<string> removeItemAction, Action<Item> onSelectAction)
    {
        InventoryId = inventoryId;
        Item = item;

        image.sprite = item.icon;
        transform.localScale = Vector3.one;

        var invItem = GetComponent<InventoryItem>();
        if (invItem != null)
        {
            invItem.inventoryId = inventoryId;
            invItem.dropCallback = removeItemAction;
        }

        // clique = mostrar detalhes (não droppar)
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            Debug.Log($"ItemUI: selected inventory id: {inventoryId}");
            onSelectAction?.Invoke(item);
        });
    }

    void OnDestroy()
    {
        if (button != null) button.onClick.RemoveAllListeners();
    }
}