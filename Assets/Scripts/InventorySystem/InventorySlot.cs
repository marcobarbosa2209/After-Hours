using UnityEngine;
using UnityEngine.EventSystems;

public class InventorySlot : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        var item = eventData.pointerDrag?.GetComponent<InventoryItem>();
        if (item == null)
            return;

        if (transform.childCount == 0)
        {
            item.parentAfterDrag = transform;
        }
        else
        {
            var existingItem = transform.GetComponentInChildren<InventoryItem>();

            existingItem.transform.SetParent(item.originalParent);
            item.parentAfterDrag = transform;
        }
    }
}
