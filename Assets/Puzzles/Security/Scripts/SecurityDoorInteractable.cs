using System.Collections.Generic;
using System.Linq;
using AfterHours;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

public class SecurityDoorInteractable : MonoBehaviourPunCallbacks, IInteractable
{
    [SerializeField]
    private Item validItem;

    public event System.Action OnDoorUsed;

    private bool isNear = false;

    void Start()
    {
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract += OnInteract;
            Debug.Log("[SECURITY DOOR] Subscribed to InputHandler.onInteract");
        }

        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract += OnInteract;
            Debug.Log("[SECURITY DOOR] Subscribed to InputHandler.onInteract");
        }
        else
        {
            Debug.LogError("[SECURITY DOOR] InputHandler.instance is null during Start!");
        }
    }

    void OnDestroy()
    {
        if (InputHandler.instance != null)
        {
            Debug.Log("[SECURITY DOOR] Unsubscribing from InputHandler.onInteract");
            InputHandler.instance.onInteract -= OnInteract;
        }
    }

    void OnInteract(UnityEngine.InputSystem.InputValue value)
    {
        Debug.Log(
            $"[SECURITY DOOR] OnInteract called. isPressed: {value.isPressed}, isNear: {isNear}"
        );

        if (!value.isPressed)
        {
            Debug.Log("[SECURITY DOOR] Input value is not pressed. Returning.");
            return;
        }

        if (!isNear)
        {
            Debug.Log("[SECURITY DOOR] Player is not near. Returning.");
            return;
        }

        if (
            PlayerAbilityManager.LocalInstance != null
            && (
                PlayerAbilityManager.LocalInstance.HasAbility("Key")
                || PlayerAbilityManager.LocalInstance.HasAbility("Clothing Shop Key")
            )
        )
        {
            Debug.Log("[SECURITY DOOR] Player has key ability. Opening door.");
            OnDoorUsed?.Invoke();
        }
        else
        {
            Debug.Log("[SECURITY DOOR] Player does NOT have key ability.");
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            var photonView = other.GetComponentInParent<PhotonView>();
            if (photonView != null && photonView.IsMine)
            {
                if (!isNear)
                    Debug.Log("[SECURITY DOOR] Local Player entered trigger (isNear = true)");
                isNear = true;
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            var photonView = other.GetComponentInParent<PhotonView>();
            if (photonView != null && photonView.IsMine)
            {
                Debug.Log("[SECURITY DOOR] Local Player exited trigger (isNear = false)");
                isNear = false;
            }
        }
    }

    // Deprecated IInteractable method, kept for interface compliance if needed, but logic is moved to OnInteract
    public bool OnToolUse(Item i)
    {
        return false;
    }

    public void ShowToolHighlight(bool show)
    {
        // handled by interactive
    }
}
