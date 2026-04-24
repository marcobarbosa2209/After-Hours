using System;
using System.Collections.Generic;
using System.Linq;
using AfterHours;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

public class InventoryUI : MonoBehaviour
{
    [Header("UI Toolkit")]
    [SerializeField]
    UIDocument inventoryDocument;

    private List<VisualElement> _backpackSlots = new();
    private List<VisualElement> _hotbarSlots = new();

    // Cache to quickly find which slot holds which inventory ID
    private Dictionary<string, Button> _itemElements = new();
    private VisualElement _inventoryContainer;
    private VisualElement _hotbarContainer;
    private VisualElement _rootContainer;

    // Preview Elements
    private Label _previewTitle;
    private Label _previewDescription;
    private VisualElement _previewImage;
    private ScrollView _previewScroll;

    // Store the select action to call it when clicking an item
    private Action<Item> _onSelectItem;

    public static InventoryUI instance;

    void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(this);
    }

    [Header("Inspection")]
    [SerializeField]
    private InventoryInspect inventoryInspect;

    [Header("Player Inspection")]
    [SerializeField]
    private List<CharacterGameObjectPair> characters;

    private bool _isInspectDragging;

    void Start()
    {
        if (inventoryDocument == null)
            inventoryDocument = GetComponent<UIDocument>();

        if (inventoryInspect == null)
            inventoryInspect = FindFirstObjectByType<InventoryInspect>();

        if (inventoryDocument != null)
        {
            var root = inventoryDocument.rootVisualElement;
            _inventoryContainer = root.Q<VisualElement>("INV-InventoryContainer");
            _hotbarContainer = root.Q<VisualElement>("INV-HotbarContainer");

            _previewTitle = root.Q<Label>("INV-Title");

            var itemContainer = root.Q<VisualElement>("INV-ItemContainer");
            if (itemContainer != null)
            {
                var firstItemBox = itemContainer.Q<VisualElement>("INV-Item");
                if (firstItemBox != null)
                {
                    _previewTitle = firstItemBox.Q<Label>("INV-Title");
                    _previewDescription = firstItemBox.Q<Label>("INV-DescriptionText");
                    _previewScroll = firstItemBox.Q<ScrollView>("INV-ScrollableDescription");
                }

                var itemBoxes = itemContainer.Query<VisualElement>("INV-Item").ToList();
                if (itemBoxes.Count > 1)
                {
                    _previewImage = itemBoxes[1].Q<VisualElement>("INV-ItemPreview");

                    // Register Inspection Callbacks
                    if (_previewImage != null)
                    {
                        _previewImage.RegisterCallback<PointerDownEvent>(evt =>
                        {
                            if (evt.button == 1) // Right Click to Rotate
                            {
                                _isInspectDragging = true;
                                _previewImage.CapturePointer(evt.pointerId);
                            }
                        });

                        _previewImage.RegisterCallback<PointerUpEvent>(evt =>
                        {
                            if (_isInspectDragging && evt.button == 1)
                            {
                                _isInspectDragging = false;
                                _previewImage.ReleasePointer(evt.pointerId);
                            }
                        });

                        _previewImage.RegisterCallback<PointerMoveEvent>(evt =>
                        {
                            if (_isInspectDragging && inventoryInspect != null)
                            {
                                inventoryInspect.OnDrag(evt.deltaPosition);
                            }
                        });

                        _previewImage.RegisterCallback<WheelEvent>(evt =>
                        {
                            if (inventoryInspect != null)
                            {
                                inventoryInspect.OnScroll(evt.delta.y);
                            }
                        });
                    }
                }
            }

            // ... (Rest of Start)
            // Query Backpack Slots
            _backpackSlots.Clear();
            for (int i = 1; i <= 6; i++)
            {
                var slot = root.Q<VisualElement>($"INV-BackpackSlot-{i}");
                if (slot != null)
                    _backpackSlots.Add(slot);
            }
            Debug.Log($"[InventoryUI] Found {_backpackSlots.Count} backpack slots.");

            // Query Hotbar Slots
            _hotbarSlots.Clear();
            for (int i = 1; i <= 5; i++)
            {
                var slot = root.Q<VisualElement>($"INV-HotbarSlot-{i}");
                if (slot != null)
                    _hotbarSlots.Add(slot);
            }
            Debug.Log($"[InventoryUI] Found {_hotbarSlots.Count} hotbar slots.");

            // Query Root Container
            _rootContainer = root.Q<VisualElement>("INV-Container");

            // Register callbacks for all slots
            foreach (var slot in _hotbarSlots)
            {
                RegisterSlotCallbacks(slot);
            }
            foreach (var slot in _backpackSlots)
            {
                RegisterSlotCallbacks(slot);
            }

            // Force inventory to be hidden at start
            SetInventoryVisible(false);
        }

        foreach (var character in characters)
        {
            if (character.character == GameManager.instance.selectedCharacter)
            {
                character.go.SetActive(true);
            }
        }
    }

    private void UpdatePreview(Item item)
    {
        if (item == null)
            return;

        if (_previewTitle != null)
            _previewTitle.text = item.displayName;

        // Update Description in ScrollView
        if (_previewScroll != null)
        {
            _previewScroll.Clear();
            var label = new Label(item.description);
            label.style.whiteSpace = WhiteSpace.Normal; // Enable wrapping
            label.style.unityTextAlign = TextAnchor.UpperLeft; // Align text to left
            label.style.fontSize = 36;
            label.style.color = new StyleColor(new Color(1f, 1f, 1f, 0.71f));
            _previewScroll.Add(label);
        }

        // Hide the static description text if we are using the scroll view
        if (_previewDescription != null)
            _previewDescription.style.display = DisplayStyle.None;

        // Update 3D Inspection
        if (inventoryInspect != null)
        {
            inventoryInspect.SetItem(item.prefab);
        }
    }

    public void SetInventoryVisible(bool visible)
    {
        Debug.Log(
            $"[InventoryUI] SetInventoryVisible: {visible}. Container is null? {_inventoryContainer == null}"
        );

        if (_rootContainer != null)
        {
            _rootContainer.pickingMode = visible ? PickingMode.Position : PickingMode.Ignore;
            _rootContainer.style.backgroundColor = visible
                ? new StyleColor(new Color(0, 0, 0, 0.5f))
                : new StyleColor(Color.clear);
        }

        if (_inventoryContainer != null)
        {
            _inventoryContainer.style.opacity = visible ? 1f : 0f;
            _inventoryContainer.pickingMode = visible ? PickingMode.Position : PickingMode.Ignore;
            Debug.Log($"[InventoryUI] Opacity set to: {_inventoryContainer.style.opacity}");
        }
    }

    public void SetHotbarVisible(bool visible)
    {
        if (_hotbarContainer != null)
        {
            // Just toggle the hotbar container visibility, do NOT disable the whole document/gameobject
            _hotbarContainer.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    // Drag and Drop State
    private bool _isDragging;
    private VisualElement _draggedElement;
    private VisualElement _originalSlot;
    private string _draggedInventoryId;
    private VisualElement _ghostIcon;

    // Internal dictionary to map inventoryId to Item
    private Dictionary<string, Item> _inventoryItems = new Dictionary<string, Item>();

    public void AddUIItem(
        string inventoryId,
        Item item,
        Action<string> removeItemAction, // This action is no longer used directly here
        Action<Item> selectItemAction // This action is no longer used directly here
    )
    {
        if (inventoryDocument == null)
            return;

        // Store item in internal dictionary
        _inventoryItems[inventoryId] = item;

        // Find first empty slot: Hotbar first, then Backpack
        VisualElement targetSlot = null;

        Debug.Log($"[InventoryUI] AddUIItem: Checking {_hotbarSlots.Count} hotbar slots.");
        foreach (var slot in _hotbarSlots)
        {
            var img = slot.Q<Button>("ItemImage");
            if (img != null)
            {
                if (img.userData == null)
                {
                    Debug.Log($"[InventoryUI] Found empty hotbar slot: {slot.name}");
                    targetSlot = slot;
                    break;
                }
            }
            else
            {
                Debug.LogWarning(
                    $"[InventoryUI] ItemImage Button not found in hotbar slot: {slot.name}"
                );
            }
        }

        if (targetSlot == null)
        {
            foreach (var slot in _backpackSlots)
            {
                // Check if the ItemImage inside has no user data (meaning empty)
                var img = slot.Q<Button>("ItemImage");
                if (img != null && img.userData == null)
                {
                    targetSlot = slot;
                    break;
                }
            }
        }

        if (targetSlot != null)
        {
            var itemElement = targetSlot.Q<Button>("ItemImage");
            if (itemElement != null)
            {
                if (item.icon != null)
                {
                    itemElement.style.backgroundImage = new StyleBackground(item.icon);
                }

                itemElement.userData = inventoryId;
                _itemElements[inventoryId] = itemElement;

                // Note: We do NOT register callbacks here anymore. They are registered in Start().
            }
        }
        else
        {
            Debug.Log("InventoryUI: No space for item.");
        }
    }

    private void RegisterSlotCallbacks(VisualElement slot)
    {
        var itemElement = slot.Q<Button>("ItemImage");
        if (itemElement == null)
            return;

        // Register Click Event for Preview
        itemElement.clicked += () =>
        {
            if (!_isDragging)
            {
                string invId = itemElement.userData as string;
                if (
                    !string.IsNullOrEmpty(invId) && _inventoryItems.TryGetValue(invId, out var item)
                )
                {
                    Debug.Log($"[InventoryUI] Item clicked: {item.displayName}");
                    UpdatePreview(item);
                    // We need to call selectItemAction. But we don't have it stored.
                    // We can use UiManager.instance.ChangeSelectedItem(item) directly.
                    UiManager.instance.ChangeSelectedItem(item);
                }
            }
        };

        // Register Pointer Events for Drag and Drop
        itemElement.RegisterCallback<PointerDownEvent>(evt =>
        {
            if (evt.button == 1) // Right Click
            {
                string invId = itemElement.userData as string;
                if (
                    !string.IsNullOrEmpty(invId) && _inventoryItems.TryGetValue(invId, out var item)
                )
                {
                    OnPointerDown(evt, itemElement, invId, item);
                }
            }
        });

        itemElement.RegisterCallback<PointerMoveEvent>(OnPointerMove);
        itemElement.RegisterCallback<PointerUpEvent>(evt =>
        {
            if (evt.button == 1)
            {
                OnPointerUp(evt);
            }
        });
    }

    private void OnPointerDown(
        PointerDownEvent evt,
        VisualElement itemElement,
        string inventoryId,
        Item item
    )
    {
        if (_isDragging)
            return;

        _isDragging = true;
        _draggedElement = itemElement;
        _draggedInventoryId = inventoryId;
        _originalSlot = itemElement.parent;

        // Create Ghost Icon
        var root = inventoryDocument.rootVisualElement;
        _ghostIcon = new VisualElement();
        _ghostIcon.style.backgroundImage = itemElement.style.backgroundImage;
        _ghostIcon.style.width = itemElement.resolvedStyle.width;
        _ghostIcon.style.height = itemElement.resolvedStyle.height;
        _ghostIcon.style.position = Position.Absolute;
        _ghostIcon.style.left = evt.position.x - (_ghostIcon.style.width.value.value / 2);
        _ghostIcon.style.top = evt.position.y - (_ghostIcon.style.height.value.value / 2);
        _ghostIcon.pickingMode = PickingMode.Ignore; // Important: Ignore raycasts so we can drop "through" it
        root.Add(_ghostIcon);

        itemElement.CapturePointer(evt.pointerId);

        // Visual feedback on original element (optional, maybe dim it)
        itemElement.style.opacity = 0.5f;
    }

    private void OnPointerMove(PointerMoveEvent evt)
    {
        if (!_isDragging || _ghostIcon == null)
            return;

        _ghostIcon.style.left = evt.position.x - (_ghostIcon.style.width.value.value / 2);
        _ghostIcon.style.top = evt.position.y - (_ghostIcon.style.height.value.value / 2);
    }

    private void OnPointerUp(PointerUpEvent evt)
    {
        if (!_isDragging)
            return;

        _isDragging = false;
        _draggedElement.ReleasePointer(evt.pointerId);
        _draggedElement.style.opacity = 1f;

        if (_ghostIcon != null)
        {
            _ghostIcon.RemoveFromHierarchy();
            _ghostIcon = null;
        }

        // Raycast to find target
        var root = inventoryDocument.rootVisualElement;
        Vector2 pointerPos = evt.position;
        VisualElement targetElement = root.panel.Pick(pointerPos);

        // Traverse up to find a slot or ItemImage
        VisualElement targetSlot = null;
        Button targetButton = null;

        // Helper to find parent slot
        VisualElement current = targetElement;
        while (current != null)
        {
            if (
                current.name != null
                && (
                    current.name.StartsWith("INV-BackpackSlot")
                    || current.name.StartsWith("INV-HotbarSlot")
                )
            )
            {
                targetSlot = current;
                targetButton = targetSlot.Q<Button>("ItemImage");
                break;
            }
            current = current.parent;
        }

        if (targetSlot != null && targetButton != null)
        {
            // Swap Logic
            if (targetButton != _draggedElement)
            {
                Debug.Log(
                    $"[InventoryUI] Swapping item {_draggedInventoryId} to slot {targetSlot.name}"
                );

                // Swap Data
                var targetInventoryId = targetButton.userData as string;
                var sourceInventoryId = _draggedInventoryId;

                var sourceBg = _draggedElement.style.backgroundImage.value;
                var targetBg = targetButton.style.backgroundImage.value;

                // Apply swap
                _draggedElement.style.backgroundImage = targetBg;
                _draggedElement.userData = targetInventoryId;

                targetButton.style.backgroundImage = sourceBg;
                targetButton.userData = sourceInventoryId;

                // Update Cache
                if (sourceInventoryId != null)
                    _itemElements[sourceInventoryId] = targetButton;
                if (targetInventoryId != null)
                    _itemElements[targetInventoryId] = _draggedElement as Button;

                // Note: We don't need to update the backend Inventory dictionary because it's just a collection of items.
                // The UI slot position determines the "Hotbar" status, which is handled by GetInventoryIdAtHotbarIndex looking at the UI.
            }
        }
        else
        {
            // Drop Logic
            Debug.Log($"[InventoryUI] Dropping item {_draggedInventoryId}");
            var inventory = InputHandler.instance.playerController.GetComponent<Inventory>();
            if (inventory != null)
            {
                inventory.DropItem(_draggedInventoryId);
            }
        }

        _draggedElement = null;
        _draggedInventoryId = null;
        _originalSlot = null;
    }

    public void RemoveUIItem(string inventoryId)
    {
        if (_itemElements.TryGetValue(inventoryId, out var itemElement))
        {
            itemElement.style.backgroundImage = null;
            itemElement.userData = null;

            // Unregister callbacks to prevent memory leaks or double registration if reused?
            // Actually, we reuse the slots. So we should probably clear callbacks?
            // But AddUIItem is called when adding a NEW item.
            // If we remove an item, the slot becomes empty.
            // When we add a new item, we might re-register callbacks on the same Button.
            // This could lead to multiple callbacks.
            // We should clear callbacks when removing, or check if already registered.
            // Since we can't easily check, let's just recreate the button? No, that's expensive.
            // We can unregister all callbacks of a type? No.
            // Better: In RemoveUIItem, we assume the slot is now "free".
            // In AddUIItem, we should probably unregister previous callbacks if any?
            // Or simpler: Only register callbacks ONCE in Start(), and handle data dynamically.
            // That is the robust way.

            _itemElements.Remove(inventoryId);
            _inventoryItems.Remove(inventoryId);
        }
        else
        {
            Debug.LogWarning($"InventoryUI.RemoveUIItem: id '{inventoryId}' not found.");
        }
    }

    public string GetInventoryIdAtHotbarIndex(int index)
    {
        if (index < 0 || index >= _hotbarSlots.Count)
            return null;

        var slot = _hotbarSlots[index];
        var itemElement = slot.Q<Button>("ItemImage");
        if (itemElement != null && itemElement.userData != null)
        {
            return itemElement.userData as string;
        }
        return null;
    }
}
