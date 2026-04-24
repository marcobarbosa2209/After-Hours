using Photon.Pun;
using UnityEngine;

public class Register : MonoBehaviourPunCallbacks
{
    public Animator registerAnimator;
    private GameObject key;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip openSound;

    private AudioSource audioSource;

    void Start()
    {
        key = GetComponentInChildren<ItemPickupable>().gameObject;
        key.SetActive(false);

        if (registerAnimator == null)
        {
            registerAnimator = GetComponent<Animator>();
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    public void RegisterAction()
    {
        var minigame = FindFirstObjectByType<ClothingShop>();
        minigame.CompleteMinigame();

        photonView.RPC("RPC_OpenRegister", RpcTarget.AllBuffered);
    }

    [PunRPC]
    public void RPC_OpenRegister()
    {
        registerAnimator.SetTrigger("Open");
        key.SetActive(true);

        if (audioSource != null && openSound != null)
        {
            audioSource.PlayOneShot(openSound);
        }
    }

    public void ResetRegister()
    {
        // Re-find the key since it was destroyed and respawned
        var pickupable = GetComponentInChildren<ItemPickupable>(true);
        if (pickupable != null)
        {
            key = pickupable.gameObject;
            key.SetActive(false);
        }
        else
        {
            Debug.LogWarning("[Register] Could not find key after reset!");
        }

        if (registerAnimator != null)
        {
            registerAnimator.Rebind();
            registerAnimator.Update(0f);
        }
    }
}
