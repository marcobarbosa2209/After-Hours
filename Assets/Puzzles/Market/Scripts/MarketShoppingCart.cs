using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class MarketShoppingCart : MonoBehaviourPunCallbacks, IInteractable
{
    [SerializeField]
    List<Transform> objectSpawnTransform;
    int lastIndexUsed;

    [SerializeField]
    private List<Item> validItems;

    private List<Material> originalMaterials;

    void Start()
    {
        if (objectSpawnTransform.Count == 0)
        {
            Debug.LogError(
                "[MARKETSHOPPINGCART] Item spawn position not assigned. Assigning default value (might be wrong)"
            );

            objectSpawnTransform[0] = transform;
            objectSpawnTransform[0].position = new Vector3(
                objectSpawnTransform[0].position.x,
                objectSpawnTransform[0].position.y + 2,
                objectSpawnTransform[0].position.z
            );
        }

        var renderer = GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            originalMaterials = new List<Material>(renderer.materials);
        }
    }

    public bool OnToolUse(Item item)
    {
        if (item == null)
        {
            Debug.LogError("[MARKETSHOPPINGCART] On Tool Use called without any item.");
            UIDebugManager.instance?.Log($"[MarketCart] OnToolUse: Item is null.");
            return false;
        }

        if (!validItems.Contains(item))
        {
            Debug.LogWarning(
                $"[MARKETSHOPPINGCART] Item '{item.name}' is not in the valid items list."
            );
            UIDebugManager.instance?.Log($"[MarketCart] Invalid item: {item.name}");
            return false;
        }

        UIDebugManager.instance?.Log($"[MarketCart] Spawning item: {item.name}");
        photonView.RPC(nameof(SpawnItem), RpcTarget.AllBuffered, item.name);
        return true;
    }

    [PunRPC]
    public void SpawnItem(string itemName)
    {
        Debug.Log($"[MARKETSHOPPINGCART] Attempting to load item: '{itemName}' from Resources.");
        Item item = Resources.Load<Item>(itemName);

        // Try loading from subfolders if direct load fails
        if (item == null)
        {
            item = Resources.Load<Item>($"Items/{itemName}");
        }
        if (item == null)
        {
            item = Resources.Load<Item>($"ScriptableObjects/Items/{itemName}");
        }

        if (item == null)
        {
            Debug.LogError(
                $"[MARKETSHOPPINGCART] Item '{itemName}' not found in Resources (tried root, Items/, ScriptableObjects/Items/). Ensure the Item ScriptableObject is in a Resources folder."
            );
            return;
        }

        lastIndexUsed++;
        if (lastIndexUsed >= objectSpawnTransform.Count)
        {
            lastIndexUsed = 0;
        }

        GameObject go = Instantiate(
            item.prefab,
            objectSpawnTransform[lastIndexUsed].position,
            objectSpawnTransform[lastIndexUsed].rotation
        );

        go.transform.SetParent(transform);

        go.GetComponent<ItemPickupable>().isPlayerDropped = true;
    }

    public void ShowToolHighlight(bool show)
    {
        // Highlight handled by Interactive component
    }

    public void ResetCart()
    {
        foreach (ItemPickupable item in GetComponentsInChildren<ItemPickupable>())
        {
            Destroy(item.gameObject);
        }
    }

    public void ResetMaterials()
    {
        var renderer = GetComponent<MeshRenderer>();
        if (renderer != null && originalMaterials != null)
        {
            renderer.materials = originalMaterials.ToArray();
        }
    }
}
