using UnityEngine;

public interface IHoldable
{
    void OnEquip(
        Item item,
        string inventoryId,
        GameObject owner,
        Inventory ownerInventory,
        PlayerHand hand
    );
    void OnUnequip();
    void Use();
}
