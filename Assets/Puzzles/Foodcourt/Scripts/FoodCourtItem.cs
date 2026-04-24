using System.Collections;
using AfterHours;
using UnityEngine;

/// <summary>
/// Food Court item that can be held by the player and placed on food trays.
/// Works exactly like DispenserKey/StorageKeycard - implements IHoldable and looks for IInteractable food trays.
/// </summary>
public class FoodCourtItem : MonoBehaviour, IHoldable
{
    [Header("Food Court Item Settings")]
    [Tooltip("Reference to the Item ScriptableObject this represents")]
    public Item item;

    [Header("Interaction Settings")]
    [SerializeField]
    private float interactDistance = 3f;

    [SerializeField]
    private LayerMask interactLayerMask;

    [SerializeField]
    private Camera playerCamera;

    [SerializeField]
    private string interactTag = "Interactable";

    private IInteractable currentHighlightedObject;
    private FoodTrayInteractable currentHighlightedTray;
    private GameObject currentHighlightGameObject;

    string inventoryId;
    Inventory ownerInventory;
    PlayerHand ownerHand;
    GameObject ownerObject;

    private Coroutine highlightCoroutine;

    void Awake()
    {
        if (item == null)
        {
            var pickupable = GetComponent<ItemPickupable>();
            if (pickupable != null)
            {
                item = pickupable.item;
            }
        }

        if (playerCamera == null)
        {
            if (InputHandler.instance != null && InputHandler.instance.playerCamera != null)
                playerCamera = InputHandler.instance.playerCamera;

            if (playerCamera == null)
                playerCamera = Camera.main;
        }
    }

    void Start()
    {
        highlightCoroutine = StartCoroutine(HighlightCoroutine());
    }

    IEnumerator HighlightCoroutine()
    {
        while (true)
        {
            CheckForFoodTray();
            yield return new WaitForSeconds(0.1f);
        }
    }

    void CheckForFoodTray()
    {
        if (playerCamera == null)
        {
            if (InputHandler.instance != null && InputHandler.instance.playerCamera != null)
                playerCamera = InputHandler.instance.playerCamera;

            if (playerCamera == null)
                playerCamera = Camera.main;

            if (playerCamera == null)
                return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Debug.Log("[FOODCOURTITEM] Checking for food tray...");
        Debug.Log(
            $"[FOODCOURTITEM] LayerMask value: {interactLayerMask.value}, Distance: {interactDistance}"
        );

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;
            Debug.Log($"[FOODCOURTITEM] Hit object: {hitObject.name}");

            if (hitObject.CompareTag(interactTag))
            {
                Debug.Log($"[FOODCOURTITEM] Object has interactable tag: {interactTag}");

                // Try to get IInteractable component
                IInteractable interactable = hitObject.GetComponent<IInteractable>();
                FoodTrayInteractable tray = hitObject.GetComponent<FoodTrayInteractable>();

                Debug.Log($"[FOODCOURTITEM] IInteractable component: {interactable}");
                Debug.Log($"[FOODCOURTITEM] FoodTrayInteractable component: {tray}");

                if (interactable != null && tray != null)
                {
                    Debug.Log("[FOODCOURTITEM] Food tray found, highlighting.");
                    if (currentHighlightedObject != interactable)
                    {
                        Debug.Log("[FOODCOURTITEM] New food tray, updating highlight.");
                        if (currentHighlightedObject != null)
                        {
                            currentHighlightedObject.ShowToolHighlight(false);
                            Debug.Log("[FOODCOURTITEM] Removing highlight from previous tray.");
                        }

                        currentHighlightedObject = interactable;
                        currentHighlightedTray = tray;
                        currentHighlightGameObject = hitObject;
                        currentHighlightedObject.ShowToolHighlight(true);
                    }
                    return;
                }
            }
        }

        // No tray found, clear highlight
        if (currentHighlightedObject != null)
        {
            Debug.Log("[FOODCOURTITEM] No tray in sight, clearing highlight.");
            currentHighlightedObject.ShowToolHighlight(false);
            currentHighlightedObject = null;
            currentHighlightedTray = null;
            currentHighlightGameObject = null;
        }
    }

    public void OnEquip(
        Item item,
        string inventoryId,
        GameObject owner,
        Inventory ownerInventory,
        PlayerHand hand
    )
    {
        this.inventoryId = inventoryId;
        this.ownerInventory = ownerInventory;
        this.ownerHand = hand;
        ownerObject = owner;

        Debug.Log($"[FOODCOURTITEM] Equipped {item.name}");
    }

    public void OnUnequip()
    {
        if (currentHighlightedObject != null)
        {
            currentHighlightedObject.ShowToolHighlight(false);
            currentHighlightedObject = null;
            currentHighlightedTray = null;
        }

        if (highlightCoroutine != null)
        {
            StopCoroutine(highlightCoroutine);
        }

        Debug.Log("[FOODCOURTITEM] Unequipped");
    }

    public void Use()
    {
        CheckForFoodTray();

        if (currentHighlightedTray == null)
        {
            Debug.Log("[FOODCOURTITEM] Use called but no tray highlighted");
            return;
        }

        Debug.Log(
            $"[FOODCOURTITEM] Placing {item.name} on {currentHighlightedTray.assignedCharacter}'s tray"
        );

        // Place the item on the tray (this will handle consuming the item from inventory)
        bool consume = currentHighlightedObject.OnToolUse(item);

        if (consume)
        {
            ownerInventory?.ConsumeItem(inventoryId);
            ownerHand?.ForceUnequipAndRemoveFromInventory(inventoryId);
        }

        // Clear highlight after placing
        if (currentHighlightedObject != null)
        {
            currentHighlightedObject.ShowToolHighlight(false);
        }

        currentHighlightedObject = null;
        currentHighlightedTray = null;
        currentHighlightGameObject = null;
    }
}
