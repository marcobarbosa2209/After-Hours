using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Image image;
    public Transform parentAfterDrag;
    public Transform originalParent;
    private RectTransform rectTransform;
    private Canvas canvas;
    private CanvasGroup canvasGroup;

    [HideInInspector]
    public string inventoryId;

    [HideInInspector]
    public Action<string> dropCallback;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            canvas = FindFirstObjectByType<Canvas>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        originalParent = transform.parent;
        parentAfterDrag = originalParent;

        canvasGroup.blocksRaycasts = false;

        transform.SetParent(canvas.transform, true);
        transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        transform.position = UiManager.instance.mousePosition;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;

        GameObject pointerEnter = eventData.pointerEnter;
        bool dropToWorld = true;

        if (pointerEnter != null)
        {
            if (pointerEnter.GetComponentInParent<InventorySlot>() != null)
            {
                dropToWorld = false;
            }
        }

        if (dropToWorld)
        {
            if (!string.IsNullOrEmpty(inventoryId))
            {
                Debug.Log($"InventoryItem: dropping item {inventoryId} to world");
                dropCallback?.Invoke(inventoryId);
            }
            else
            {
                Debug.LogWarning("InventoryItem: inventoryId missing - cannot drop");
            }
            return;
        }

        if (parentAfterDrag == null)
            parentAfterDrag = originalParent;

        transform.SetParent(parentAfterDrag, false);
        rectTransform.anchoredPosition = Vector2.zero;
    }
}
