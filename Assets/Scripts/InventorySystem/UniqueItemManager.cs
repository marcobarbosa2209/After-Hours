using Photon.Pun;
using UnityEngine;

public class UniqueItemManager : MonoBehaviour
{
    // singleton instance
    public static UniqueItemManager instance;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }

    // map of collected unique items
    [SerializeField]
    public readonly System.Collections.Generic.HashSet<string> collectedUniqueItems =
        new System.Collections.Generic.HashSet<string>();

    // event for when a unique item is collected
    public static event System.Action<string> OnUniqueItemCollected;

    // check if a unique item has been collected
    public bool IsUniqueItemCollected(string itemName)
    {
        return collectedUniqueItems.Contains(itemName);
    }

    // mark a unique item as collectedπ
    public void CollectUniqueItem(string itemName)
    {
        GetComponent<PhotonView>().RPC("RPC_CollectUniqueItem", RpcTarget.AllBuffered, itemName);
    }

    // add unique item RPC
    [PunRPC]
    public void RPC_CollectUniqueItem(string itemName)
    {
        if (!collectedUniqueItems.Contains(itemName))
        {
            collectedUniqueItems.Add(itemName);
            OnUniqueItemCollected?.Invoke(itemName);
            Debug.Log(
                $"[UNIQUEITEMMANAGER] Collected unique item: {itemName}. Current items: [{string.Join(", ", collectedUniqueItems)}]"
            );
        }

        uniqueItemsUI.UpdateUniqueItems(collectedUniqueItems);
    }

    // reset specific unique item
    public void ResetUniqueItem(string itemName)
    {
        GetComponent<PhotonView>().RPC("RPC_ResetUniqueItem", RpcTarget.AllBuffered, itemName);
    }

    [PunRPC]
    public void RPC_ResetUniqueItem(string itemName)
    {
        if (collectedUniqueItems.Contains(itemName))
        {
            collectedUniqueItems.Remove(itemName);
            Debug.Log(
                $"[UNIQUEITEMMANAGER] Unique item reset: {itemName}. Current items: [{string.Join(", ", collectedUniqueItems)}]"
            );
        }

        uniqueItemsUI.UpdateUniqueItems(collectedUniqueItems);
    }

    [Header("UI References")]
    public UniqueItemsUI uniqueItemsUI;

    public void ToggleWalkieTimer(bool on)
    {
        uniqueItemsUI.ToggleWalkieTimer(on);
    }

    public void UpdateWalkieTalkieTimer(string timer)
    {
        uniqueItemsUI.UpdateWalkieTalkieTimer(timer);
    }
}
