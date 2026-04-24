using AfterHours;
using Photon.Pun;
using UnityEngine;

public class MedicationController : MonoBehaviour, IHoldable
{
    public float healAmount = 25f;
    public float healAmountMultiplier = 1f;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip consumeSound;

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
            Debug.LogError("[MEDICATION] Owner object is null.");
            return;
        }

        // medic heals 25% more
        healAmountMultiplier =
            GameManager.instance.selectedCharacterType != CharacterType.Jane ? 1f : 1.25f;

        healAmount *= healAmountMultiplier;

        if (player.GetComponent<PhotonView>().IsMine)
        {
            var sanity = player.transform.parent.GetComponentInChildren<SanityManager>();
            if (sanity != null)
            {
                Debug.Log(
                    $"[DEBUGGING HALLUCINATION] [MedicationController.cs] Applying healing to SanityManager. Amount: {healAmount}"
                );
                sanity.HealingItem(healAmount);
                Debug.Log($"[MEDICATION] Healed player for {healAmount} sanity.");

                // Play sound
                var audioSource = player.GetComponentInChildren<AudioSource>();
                if (audioSource != null && consumeSound != null)
                {
                    audioSource.PlayOneShot(consumeSound);
                }
            }
            else
            {
                Debug.LogError("[MEDICATION] Player does not have a SanityManager component.");
            }
        }

        ownerInventory?.ConsumeItem(inventoryId);
        ownerHand?.ForceUnequipAndRemoveFromInventory(inventoryId);
    }

    public void UseSecondary()
    {
        if (GameManager.instance.selectedCharacterType != CharacterType.Jane)
        {
            Debug.Log(
                $"[MEDICATION] UseSecondary as {GameManager.instance.selectedCharacter.name} - Only Jane can heal others."
            );
            return;
        }

        Debug.Log("[MEDICATION] UseSecondary as Jane - Attempting to heal target.");

        if (InputHandler.instance == null || InputHandler.instance.playerCamera == null)
        {
            Debug.LogError("[MEDICATION] InputHandler or PlayerCamera is null.");
            return;
        }

        Ray ray = new Ray(
            InputHandler.instance.playerCamera.transform.position,
            InputHandler.instance.playerCamera.transform.forward
        );
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 3f)) // 3 meters range
        {
            Debug.Log($"[MEDICATION] Raycast hit: {hit.collider.name}");

            if (hit.collider.CompareTag("Player"))
            {
                PhotonView targetView = hit.collider.GetComponentInParent<PhotonView>();

                if (targetView != null)
                {
                    Debug.Log(
                        $"[MEDICATION] Found target player: {targetView.Owner.NickName} (Actor: {targetView.OwnerActorNr})"
                    );

                    float amount = healAmount * 1.25f;

                    PhotonView myView = GetComponent<PhotonView>();
                    if (myView != null)
                    {
                        myView.RPC(
                            "RPC_ReceiveMedication",
                            RpcTarget.All,
                            targetView.OwnerActorNr,
                            amount
                        );

                        ownerInventory?.ConsumeItem(inventoryId);
                        ownerHand?.ForceUnequipAndRemoveFromInventory(inventoryId);
                    }
                    else
                    {
                        Debug.LogError(
                            "[MEDICATION] This MedicationController does not have a PhotonView!"
                        );
                    }
                }
            }
        }
    }

    [PunRPC]
    public void RPC_ReceiveMedication(int targetActorNumber, float amount)
    {
        if (PhotonNetwork.LocalPlayer.ActorNumber == targetActorNumber)
        {
            Debug.Log($"[MEDICATION] Received healing RPC. Amount: {amount}");

            GameObject localPlayer = InputHandler.instance.playerController.gameObject;
            if (localPlayer != null)
            {
                SanityManager sanity = localPlayer.GetComponent<SanityManager>();
                if (sanity != null)
                {
                    sanity.HealingItem(amount);

                    // Play sound
                    var audioSource = localPlayer.GetComponentInChildren<AudioSource>();
                    if (audioSource != null && consumeSound != null)
                    {
                        audioSource.PlayOneShot(consumeSound);
                    }
                }
                else
                {
                    Debug.LogError("[MEDICATION] Could not find SanityManager on local player.");
                }
            }
        }
    }
}
