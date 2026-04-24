using System.Collections;
using System.Collections.Generic;
using AfterHours;
using NUnit.Framework;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TechShopKeypad : MonoBehaviourPunCallbacks
{
    TechShop techShopMinigame;

    [Header("Keypad Settings")]
    [SerializeField]
    private string correctCode = "963333";

    [SerializeField]
    private NumberKeypad numberKeypad;

    [SerializeField]
    private string inputCode = "";

    [SerializeField]
    private bool isActive = false;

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

        if (numberKeypad != null)
        {
            numberKeypad.OnCodeSubmitted += HandleCodeSubmitted;
        }
    }

    void OnDisable()
    {
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract -= OnInteract;
            InputHandler.instance.onPause -= OnPause;
        }

        if (numberKeypad != null)
        {
            numberKeypad.OnCodeSubmitted -= HandleCodeSubmitted;
        }
    }

    void Start()
    {
        // Ensure we subscribe if OnEnable missed it (due to execution order)
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract -= OnInteract; // Prevent double subscription
            InputHandler.instance.onInteract += OnInteract;

            InputHandler.instance.onPause -= OnPause; // Prevent double subscription
            InputHandler.instance.onPause += OnPause;
        }

        techShopMinigame = FindFirstObjectByType<TechShop>();

        if (buttonMeshRenderer != null)
        {
            buttonMaterials = new List<Material>(buttonMeshRenderer.materials);
        }
        else
        {
            Debug.LogError("[TECH SHOP KEYPAD] Button Mesh Renderer is null!");
        }

        if (numberKeypad != null)
        {
            numberKeypad.Hide();
        }
    }

    void OnInteract(InputValue value)
    {
        if (!value.isPressed)
            return;

        if (isNear && !isActive)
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
                // NumberKeypad handles clearing itself on Show()
            }

            Debug.Log("[TechShopKeypad] Keypad UI activated.");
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
            if (numberKeypad != null)
                numberKeypad.Hide();

            isActive = false;

            GameManager.instance.SetPaused(false);

            // Restore hotbar
            if (InventoryUI.instance != null)
            {
                InventoryUI.instance.SetHotbarVisible(true);
            }
        }
    }

    private void HandleCodeSubmitted(string code)
    {
        if (!isActive)
            return;

        if (code == correctCode)
        {
            Debug.Log("[TechShopKeypad] Correct code entered!");
            if (numberKeypad != null)
                numberKeypad.ShowFeedback(true);
            StartCoroutine(ShowSuccess());
        }
        else
        {
            Debug.Log("[TechShopKeypad] Incorrect code. Try again.");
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

    IEnumerator ShowSuccess()
    {
        GetComponent<PhotonView>().RPC("DeactivateKeypad", RpcTarget.AllBuffered);

        if (numberKeypad != null)
            numberKeypad.ShowFeedback(true);

        photonView.RPC("SetButtonSuccess", RpcTarget.AllBuffered, true);

        yield return new WaitForSeconds(1f);

        photonView.RPC("ResetButton", RpcTarget.AllBuffered);

        techShopMinigame.CompleteMinigame();

        if (numberKeypad != null)
            numberKeypad.Hide();

        GameManager.instance.SetPaused(false);

        enabled = false;
    }

    void OnTriggerStay(Collider other)
    {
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
                if (numberKeypad != null)
                    numberKeypad.Hide();
                inputCode = "";
                isActive = false;
                GameManager.instance.SetPaused(false);
            }
        }
    }

    public void ResetKeypad()
    {
        inputCode = "";
        isActive = false;

        photonView.RPC("ResetButton", RpcTarget.AllBuffered);

        foreach (var collider in GetComponents<Collider>())
        {
            if (!collider.isTrigger)
                collider.enabled = true;
            else
                collider.enabled = false;
        }

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            interactive.enabled = true;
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
