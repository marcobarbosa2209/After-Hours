using AfterHours;
using Photon.Pun;
using UnityEngine;

public class BatteryPickup : MonoBehaviour, IHoldable
{
    public float rechargeAmount = 25f;
    string inventoryId;
    Inventory ownerInventory;
    PlayerHand ownerHand;
    GameObject ownerObject;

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
    }

    public void OnUnequip() { }

    public void Use()
    {
        GameObject player = ownerObject;

        if (player == null)
        {
            Debug.LogError("[BatteryPickup] Owner object is null.");
            return;
        }

        if (player.GetComponent<PhotonView>().IsMine)
        {
            var wta = player.transform.parent.GetComponentInChildren<WalkieTalkieAbility>();
            if (wta != null)
            {
                wta.AddBatteryTime(rechargeAmount);
                Debug.Log(
                    $"[BatteryPickup] Recharged Walkie-Talkie battery by {rechargeAmount} seconds."
                );
            }
            else
            {
                Debug.LogError(
                    "[BatteryPickup] Player does not have a WalkieTalkieAbility component."
                );
            }
        }

        ownerInventory?.ConsumeItem(inventoryId);
        ownerHand?.ForceUnequipAndRemoveFromInventory(inventoryId);
    }
}
