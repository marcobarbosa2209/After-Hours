using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
[RequireComponent(typeof(PhotonTransformView))]
[RequireComponent(typeof(MeshCollider))]
public class ItemPickupable : MonoBehaviourPun, IPunInstantiateMagicCallback
{
    [Header("Item Settings")]
    public Item item;

    [Header("Pickup Settings")]
    public bool canPickup = true;

    [SerializeField]
    private float enablePickupDelay = 0f;

    [Header("State")]
    public bool pickedUp = false;

    [SerializeField]
    private Material outlineMaterial;
    private Material[] originalMaterials;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;

    public event Action onPickUp;

    void Awake()
    {
        SetupComponents();
        LoadOutlineMaterial();
    }

    void Start()
    {
        if (enablePickupDelay > 0)
        {
            canPickup = false;
            Invoke(nameof(EnablePickup), enablePickupDelay);
        }

        // Store original materials
        meshRenderer = GetComponentInChildren<MeshRenderer>();
        if (meshRenderer != null)
        {
            originalMaterials = meshRenderer.materials;
        }
    }

    void SetupComponents()
    {
        // Setup PhotonView
        PhotonView pv = GetComponent<PhotonView>();
        if (pv != null)
        {
            pv.OwnershipTransfer = OwnershipOption.Takeover;
            if (!pv.ObservedComponents.Contains(GetComponent<PhotonTransformView>()))
            {
                pv.ObservedComponents.Add(GetComponent<PhotonTransformView>());
            }
        }

        // Setup MeshCollider
        meshCollider = GetComponent<MeshCollider>();
        if (meshCollider != null)
        {
            meshCollider.convex = true;
            meshCollider.isTrigger = true;
        }

        // Setup Tag and Layer
        if (!gameObject.CompareTag("DroppedItem"))
        {
            gameObject.tag = "DroppedItem";
        }
    }

    void LoadOutlineMaterial()
    {
        outlineMaterial = Resources.Load<Material>("Materials/Outline Material");

        if (outlineMaterial == null)
        {
            Debug.LogWarning(
                "[ITEMPICKUPABLE] Could not load 'Outline Material' from Resources/Materials. Make sure the material is in a Resources folder."
            );
        }
        else
        {
            Debug.Log("[ITEMPICKUPABLE] Successfully loaded Outline  Material");
        }
    }

    void OnValidate()
    {
        // Auto-setup when inspector values change
        if (Application.isPlaying)
            return;

        // Ensure required components exist
        if (GetComponent<PhotonView>() == null)
        {
            gameObject.AddComponent<PhotonView>();
        }

        if (GetComponent<PhotonTransformView>() == null)
        {
            gameObject.AddComponent<PhotonTransformView>();
        }

        if (GetComponent<MeshCollider>() == null)
        {
            gameObject.AddComponent<MeshCollider>();
        }

        SetupComponents();
    }

    void EnablePickup()
    {
        canPickup = true;
        Debug.Log($"[ITEMPICKUPABLE] Pickup enabled for {item?.name ?? gameObject.name}");
    }

    public void SetCanPickup(bool value)
    {
        canPickup = value;
    }

    public void ToggleOutline(bool show)
    {
        if (show && GameManager.instance.selectedCharacterType != CharacterType.Yelena)
            return;

        if (meshRenderer == null)
            return;
        if (originalMaterials == null || originalMaterials.Length == 0)
            return;

        if (show && outlineMaterial != null)
        {
            // Add outline material
            Material[] newMaterials = new Material[originalMaterials.Length + 1];
            originalMaterials.CopyTo(newMaterials, 0);
            newMaterials[newMaterials.Length - 1] = outlineMaterial;
            meshRenderer.materials = newMaterials;
        }
        else
        {
            // Restore original materials
            meshRenderer.materials = originalMaterials;
        }
    }

    public void PickUp()
    {
        if (!canPickup)
        {
            Debug.LogWarning(
                $"[ITEMPICKUPABLE] Cannot pickup {item?.name ?? gameObject.name} - canPickup is false"
            );
            return;
        }

        if (pickedUp)
        {
            Debug.LogWarning(
                $"[ITEMPICKUPABLE] Item {item?.name ?? gameObject.name} already picked up"
            );
            return;
        }

        Debug.Log($"[ITEMPICKUPABLE] PickUp called for item {item?.name ?? gameObject.name}");

        pickedUp = true;
        onPickUp?.Invoke();

        Destroy(gameObject);
    }

    public bool isPlayerDropped = false;

    [PunRPC]
    public void SetPlayerDropped()
    {
        isPlayerDropped = true;
    }

    [PunRPC]
    public void DestroySelf()
    {
        if (photonView.IsMine)
        {
            PhotonNetwork.Destroy(gameObject);
        }
    }

    public void OnPhotonInstantiate(PhotonMessageInfo info)
    {
        object[] instantiationData = info.photonView.InstantiationData;
        if (instantiationData != null && instantiationData.Length > 0)
        {
            isPlayerDropped = (bool)instantiationData[0];

            if (instantiationData.Length > 1)
            {
                bool isKinematic = (bool)instantiationData[1];
                Rigidbody rb = GetComponent<Rigidbody>();
                if (rb != null)
                    rb.isKinematic = isKinematic;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        // Draw a sphere to show the item's position in the editor
        Gizmos.color = canPickup ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.2f);
    }
}
