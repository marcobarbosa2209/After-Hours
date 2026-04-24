using System;
using AfterHours;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PharmacyComputer : MonoBehaviourPunCallbacks
{
    [SerializeField]
    private TextKeypad textKeypad;

    private bool isNear = false;
    private static bool isTyping = false;
    public static bool isActivated = false;
    public static bool IsTyping { get; set; }

    [Header("Typing Settings")]
    [SerializeField]
    private string targetWord = "why";

    public event Action OnComputerActivated;

    void Start()
    {
        isActivated = false;
        isTyping = false;
        isNear = false;
        IsTyping = false;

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

    void OnDestroy()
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

    void OnInteract(InputValue value)
    {
        if (!value.isPressed)
            return;

        if (isNear && !isTyping && !isActivated)
        {
            EnterTypingMode();
        }
    }

    void OnPause(InputValue value)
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

            StartCoroutine(SuccessRoutine());
        }
        else
        {
            if (textKeypad != null)
                textKeypad.ShowFeedback(false);
        }
    }

    private System.Collections.IEnumerator SuccessRoutine()
    {
        yield return new WaitForSeconds(1.0f);
        ToggleComputerComponents(false);
    }

    void Update()
    {
        if (isActivated)
        {
            if (isTyping)
                ExitTypingMode();
            return;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (isActivated || !enabled)
            return;

        if (other.GetComponentInChildren<FPController>() != null)
        {
            isNear = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!enabled)
            return;

        if (other.GetComponentInChildren<FPController>() != null)
        {
            isNear = false;
            if (isTyping)
                ExitTypingMode();
        }
    }

    private void EnterTypingMode()
    {
        if (isActivated)
            return;

        IsTyping = true;
        isTyping = true;

        if (textKeypad != null)
            textKeypad.Show();

        GameManager.instance.SetPaused(true);
    }

    public void ExitTypingMode()
    {
        IsTyping = false;
        isTyping = false;

        if (textKeypad != null)
            textKeypad.Hide();

        GameManager.instance.SetPaused(false);
    }

    [PunRPC]
    public void ToggleComputerComponents(bool on)
    {
        isActivated = !on;
        isNear = false;
        ExitTypingMode();

        GetComponent<Collider>().enabled = on;

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            interactive.enabled = on;

            BoxCollider collider = GetComponent<BoxCollider>();
            if (collider != null)
            {
                collider.enabled = on;
            }
        }

        if (!on)
        {
            Debug.Log("[PharmacyComputer] Computer deactivated.");
            OnComputerActivated?.Invoke();
        }
    }
}
