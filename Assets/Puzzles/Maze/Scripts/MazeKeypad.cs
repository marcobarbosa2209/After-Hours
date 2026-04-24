using System.Collections;
using System.Collections.Generic;
using AfterHours;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class MazeKeypad : MonoBehaviourPunCallbacks
{
    [SerializeField]
    private TextKeypad textKeypad;

    private bool isNear = false;
    private static bool isTyping = false;
    public static bool isActivated = false;

    [Header("Typing Settings")]
    [SerializeField]
    private string targetWord = "pain will find them";

    [SerializeField]
    private MeshRenderer buttonMeshRenderer;

    [SerializeField]
    private Material successMaterial;

    [SerializeField]
    private Material failureMaterial;

    [SerializeField]
    private List<Material> buttonMaterials;

    public event System.Action OnComplete;

    public void Complete()
    {
        OnComplete?.Invoke();
    }

    private void Start()
    {
        isActivated = false;
        isTyping = false;
        isNear = false;

        if (buttonMeshRenderer != null)
        {
            buttonMaterials = new List<Material>(buttonMeshRenderer.materials);
        }

        if (textKeypad != null)
        {
            textKeypad.Hide();
            textKeypad.OnCodeSubmitted += HandleCodeSubmitted;
        }

        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract += OnInteract;
            InputHandler.instance.onPause += OnPause;
        }
    }

    private void OnDestroy()
    {
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract -= OnInteract;
            InputHandler.instance.onPause -= OnPause;
        }

        if (textKeypad != null)
        {
            textKeypad.OnCodeSubmitted -= HandleCodeSubmitted;
        }
    }

    private void OnInteract(InputValue value)
    {
        if (!value.isPressed)
            return;

        if (isNear && !isTyping && !isActivated)
        {
            EnterTypingMode();
        }
    }

    private void OnPause(InputValue value)
    {
        if (!value.isPressed)
            return;

        if (isTyping)
            ExitTypingMode();
    }

    private void HandleCodeSubmitted(string code)
    {
        if (!isTyping)
            return;

        if (code.Trim().Equals(targetWord, System.StringComparison.OrdinalIgnoreCase))
        {
            if (textKeypad != null)
                textKeypad.ShowFeedback(true);
            StartCoroutine(ShowSuccess());
        }
        else
        {
            if (textKeypad != null)
                textKeypad.ShowFeedback(false);
            StartCoroutine(ShowError());
        }
    }

    private void Update()
    {
        if (isActivated)
        {
            if (isTyping)
                ExitTypingMode();
            return;
        }
    }

    [PunRPC]
    public void Deactivate()
    {
        isActivated = true;
        ExitTypingMode();

        GetComponent<Collider>().enabled = false;
        GetComponent<Collider>().enabled = false;

        OnComplete?.Invoke();

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            Destroy(interactive);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (isActivated || !enabled)
            return;

        if (other.CompareTag("Player"))
        {
            var photonView = other.GetComponentInParent<PhotonView>();
            if (photonView != null && photonView.IsMine)
            {
                isNear = true;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!enabled)
            return;

        if (other.CompareTag("Player"))
        {
            var photonView = other.GetComponentInParent<PhotonView>();
            if (photonView != null && photonView.IsMine)
            {
                isNear = false;
                if (isTyping)
                    ExitTypingMode();
            }
        }
    }

    private void EnterTypingMode()
    {
        if (isActivated)
            return;

        isTyping = true;

        if (textKeypad != null)
            textKeypad.Show();

        GameManager.instance.SetPaused(true);
    }

    public void ExitTypingMode()
    {
        isTyping = false;

        if (textKeypad != null)
            textKeypad.Hide();

        GameManager.instance.SetPaused(false);
    }

    IEnumerator ShowError()
    {
        photonView.RPC("SetButtonSuccess", RpcTarget.AllBuffered, false);

        yield return new WaitForSeconds(1f);

        photonView.RPC("ResetButton", RpcTarget.AllBuffered);
    }

    IEnumerator ShowSuccess()
    {
        photonView.RPC("Deactivate", RpcTarget.AllBuffered);

        photonView.RPC("SetButtonSuccess", RpcTarget.AllBuffered, true);

        yield return new WaitForSeconds(1f);

        photonView.RPC("ResetButton", RpcTarget.AllBuffered);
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
