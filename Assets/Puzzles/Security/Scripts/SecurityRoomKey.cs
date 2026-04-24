using System.Collections;
using AfterHours;
using UnityEngine;

public class SecurityRoomKey : MonoBehaviour, IHoldable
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

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;

            if (hitObject.CompareTag(interactTag))
            {
                IInteractable interactible = hitObject.GetComponent<IInteractable>();
                if (interactible != null)
                {
                    if (currentHighlightedObject != interactible)
                    {
                        if (currentHighlightedObject != null)
                        {
                            currentHighlightedObject.ShowToolHighlight(false);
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

    IEnumerator HighlightCoroutine()
    {
        while (true)
        {
            CheckForInteractable();
            yield return new WaitForSeconds(0.1f);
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
        Debug.Log("[SECURITY ROOM KEY] Use called.");
        CheckForInteractable();

        Debug.Log("[SECURITY ROOM KEY] Current highlighted object: " + currentHighlightedObject);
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
