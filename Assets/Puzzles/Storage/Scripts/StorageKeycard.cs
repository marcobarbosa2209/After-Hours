using System.Collections;
using AfterHours;
using UnityEngine;

public class StorageKeycard : MonoBehaviour, IHoldable
{
    [SerializeField]
    private float interactDistance = 3f;

    [SerializeField]
    private LayerMask interactLayerMask;

    [SerializeField]
    private Camera playerCamera;

    [SerializeField]
    private string interactTag = "Interactable";

    private IInteractable currentHighlightedObject;
    private GameObject currentHighlightGameObject;

    string inventoryId;
    Inventory ownerInventory;
    PlayerHand ownerHand;
    GameObject ownerObject;
    Item item;

    private Coroutine highlightCoroutine;

    void Awake()
    {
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
            CheckForInteractable();
            yield return new WaitForSeconds(0.1f);
        }
    }

    void CheckForInteractable()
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

        Debug.Log("[STORAGE KEY] Checking for interactable...");
        Debug.Log(
            $"[STORAGE KEYCARD] LayerMask value: {interactLayerMask.value}, Distance: {interactDistance}"
        );

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;
            Debug.Log($"[STORAGE KEYCARD] Hit object: {hitObject.name}");

            if (hitObject.CompareTag(interactTag))
            {
                Debug.Log($"[STORAGE KEYCARD] Object has interactable tag: {interactTag}");
                IInteractable interactible = hitObject.GetComponent<IInteractable>();
                Debug.Log($"[STORAGE KEYCARD] Interactable component: {interactible}");
                if (interactible != null)
                {
                    Debug.Log("[STORAGE KEYCARD] Interactable found, highlighting.");
                    if (currentHighlightedObject != interactible)
                    {
                        Debug.Log("[STORAGE KEYCARD] New interactable, updating highlight.");
                        if (currentHighlightedObject != null)
                        {
                            currentHighlightedObject.ShowToolHighlight(false);
                            Debug.Log("[STORAGE KEYCARD] Removing highlight from previous object.");
                        }

                        currentHighlightedObject = interactible;
                        currentHighlightGameObject = hitObject;
                        currentHighlightedObject.ShowToolHighlight(true);
                    }
                    return;
                }
            }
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
        this.item = item;
    }

    public void OnUnequip() { }

    public void Use()
    {
        CheckForInteractable();

        if (currentHighlightedObject == null)
            return;

        bool consume = currentHighlightedObject.OnToolUse(item);
        currentHighlightedObject.ShowToolHighlight(false);
        currentHighlightedObject = null;
        currentHighlightGameObject = null;

        if (consume)
        {
            ownerInventory?.ConsumeItem(inventoryId);
            ownerHand?.ForceUnequipAndRemoveFromInventory(inventoryId);
        }

        StopCoroutine(highlightCoroutine);
    }
}
