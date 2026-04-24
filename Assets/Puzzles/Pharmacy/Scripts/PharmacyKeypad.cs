using System.Collections;
using System.Collections.Generic;
using AfterHours;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PharmacyKeypad : MonoBehaviourPunCallbacks
{
    Pharmacy pharmacyMinigame;

    [Header("Keypad Settings")]
    [SerializeField]
    private string correctCode = "2452";

    [SerializeField]
    private NumberKeypad numberKeypad;

    [SerializeField]
    private string inputCode = "";

    [SerializeField]
    private bool isActive = false;

    [SerializeField]
    private bool isEnabled = false;

    [SerializeField]
    private MeshRenderer buttonMeshRenderer;

    [SerializeField]
    private Material successMaterial;

    [SerializeField]
    private Material failureMaterial;

    [SerializeField]
    private List<Material> buttonMaterials;

    private bool isNear = false;

    void OnEnable()
    {
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract += OnInteract;
            InputHandler.instance.onPause += OnPause;
        }
    }

    void OnDisable()
    {
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract -= OnInteract;
            InputHandler.instance.onPause -= OnPause;
        }

        // Ensure we unsubscribe if disabled while active
        if (numberKeypad != null)
        {
            numberKeypad.OnCodeSubmitted -= HandleCodeSubmitted;
        }
    }

    void Start()
    {
        isEnabled = false; // Force disabled on start to prevent premature activation

        // Ensure we subscribe if OnEnable missed it (due to execution order)
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract -= OnInteract; // Prevent double subscription
            InputHandler.instance.onInteract += OnInteract;

            InputHandler.instance.onPause -= OnPause; // Prevent double subscription
            InputHandler.instance.onPause += OnPause;
        }

        pharmacyMinigame = FindFirstObjectByType<Pharmacy>();

        if (buttonMeshRenderer != null)
        {
            buttonMaterials = new List<Material>(buttonMeshRenderer.materials);
        }
        else
        {
            Debug.LogError("[PHARMACY KEYPAD] Button Mesh Renderer is null!");
        }

        if (numberKeypad != null)
        {
            numberKeypad.Hide();
        }

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            interactive.enabled = false;
        }
    }

    void OnInteract(InputValue value)
    {
        if (!value.isPressed)
            return;

        Debug.Log(
            $"[PharmacyKeypad] OnInteract. isNear: {isNear}, isEnabled: {isEnabled}, isActive: {isActive}"
        );

        if (isNear && isEnabled && !isActive)
        {
            // Close inventory if open
            if (InventoryUI.instance != null)
            {
                InventoryUI.instance.SetInventoryVisible(false);
                InventoryUI.instance.SetHotbarVisible(false);
            }

            if (numberKeypad != null)
            {
                numberKeypad.Show();
                numberKeypad.OnCodeSubmitted -= HandleCodeSubmitted; // Prevent double sub
                numberKeypad.OnCodeSubmitted += HandleCodeSubmitted;
            }

            Debug.Log("[PharmacyKeypad] Keypad UI activated.");
            isActive = true;

            GameManager.instance.SetPaused(true);
        }
    }

    void OnPause(InputValue value)
    {
        if (!value.isPressed)
            return;

        if (isActive)
        {
            CloseKeypad();
        }
    }

    void CloseKeypad()
    {
        if (numberKeypad != null)
        {
            numberKeypad.Hide();
            numberKeypad.OnCodeSubmitted -= HandleCodeSubmitted;
        }

        isActive = false;
        GameManager.instance.SetPaused(false);

        // Restore hotbar
        if (InventoryUI.instance != null)
        {
            InventoryUI.instance.SetHotbarVisible(true);
        }
    }

    void Update()
    {
        // Empty Update as input is handled via events
    }

    private void HandleCodeSubmitted(string code)
    {
        if (!isActive)
            return;

        if (code == correctCode)
        {
            Debug.Log("[PharmacyKeypad] Correct code entered!");
            if (numberKeypad != null)
            {
                numberKeypad.ShowFeedback(true);
                numberKeypad.OnCodeSubmitted -= HandleCodeSubmitted; // Unsubscribe on success
            }
            StartCoroutine(ShowSuccess());
        }
        else
        {
            Debug.Log("[PharmacyKeypad] Incorrect code. Try again.");
            if (numberKeypad != null)
                numberKeypad.ShowFeedback(false);

            // Physical button feedback
            photonView.RPC("SetButtonSuccess", RpcTarget.AllBuffered, false);
            StartCoroutine(ResetPhysicalButtonsAfterDelay());
        }
    }

    IEnumerator ResetPhysicalButtonsAfterDelay()
    {
        yield return new WaitForSeconds(1f);
        photonView.RPC("ResetButton", RpcTarget.AllBuffered);
    }

    IEnumerator ShowSuccess()
    {
        GetComponent<PhotonView>().RPC("DeactivateKeypad", RpcTarget.AllBuffered);

        photonView.RPC("SetButtonSuccess", RpcTarget.AllBuffered, true);

        yield return new WaitForSeconds(1f);

        photonView.RPC("ResetButton", RpcTarget.AllBuffered);

        pharmacyMinigame.CompleteMinigame();

        if (numberKeypad != null)
            numberKeypad.Hide();

        isActive = false;
        GameManager.instance.SetPaused(false);

        // Restore hotbar
        if (InventoryUI.instance != null)
        {
            InventoryUI.instance.SetHotbarVisible(true);
        }

        enabled = false;
    }

    [PunRPC]
    public void DeactivateKeypad()
    {
        foreach (var collider in GetComponents<Collider>())
        {
            collider.enabled = false;
        }

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            interactive.enabled = false;
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (!isEnabled)
            return;

        if (other.CompareTag("Player"))
        {
            if (other.GetComponent<FPController>() != null)
            {
                isNear = true;
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isNear = false;
            if (isActive)
            {
                CloseKeypad();
            }
        }
    }

    public void EnableKeypad()
    {
        isEnabled = true;
        Debug.Log("[PharmacyKeypad] Keypad has been enabled and can now be interacted with.");

        foreach (var collider in GetComponents<BoxCollider>())
        {
            if (collider.isTrigger)
            {
                collider.enabled = true;
            }
        }

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            interactive.enabled = true;
        }
    }

    public void DisableKeypad()
    {
        isEnabled = false;
        Debug.Log(
            "[PharmacyKeypad] Keypad has been disabled and can no longer be interacted with."
        );

        foreach (var collider in GetComponents<BoxCollider>())
        {
            if (collider.isTrigger)
            {
                collider.enabled = false;
            }
        }

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            interactive.enabled = false;
        }
    }

    [PunRPC]
    public void SetButtonSuccess(bool success)
    {
        if (buttonMeshRenderer == null)
            return;

        buttonMeshRenderer.materials = success
            ? new Material[] { successMaterial }
            : new Material[] { failureMaterial };
    }

    [PunRPC]
    public void ResetButton()
    {
        if (buttonMeshRenderer == null)
            return;

        buttonMeshRenderer.materials = buttonMaterials.ToArray();
    }
}
