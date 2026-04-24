using System;
using AfterHours;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PharmacySafe : MonoBehaviourPunCallbacks
{
    [SerializeField]
    private TextKeypad textKeypad;

    private bool isNear = false;
    public static bool isActivated = false;
    public static bool isTyping = false;

    [Header("Typing Settings")]
    [SerializeField]
    private string targetWord = "antipsychotics";

    [Header("Sounds")]
    [SerializeField]
    private AudioClip safeOpenSound;

    private AudioSource audioSource;

    public event Action OnSafeActivated;

    void Start()
    {
        isNear = false;
        isActivated = false;
        isTyping = false;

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

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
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

        Debug.Log(
            $"[PharmacySafe] OnInteract. isNear: {isNear}, isTyping: {isTyping}, isActivated: {isActivated}"
        );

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
        ToggleComponents(false);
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

            if (GameManager.instance.selectedCharacterType != CharacterType.Yelena)
                return;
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

    [PunRPC]
    public void ToggleComponents(bool on)
    {
        isActivated = !on;
        isNear = false;
        ExitTypingMode();

        GetComponent<BoxCollider>().enabled = on;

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
            if (audioSource != null && safeOpenSound != null)
                audioSource.PlayOneShot(safeOpenSound);

            OnSafeActivated?.Invoke();
        }
    }
}
