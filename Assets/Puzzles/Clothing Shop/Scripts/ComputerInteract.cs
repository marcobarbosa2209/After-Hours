using AfterHours;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ComputerInteract : MonoBehaviour
{
    [SerializeField]
    private TextKeypad textKeypad;

    private bool isNear = false;
    private static bool isTyping = false;
    public static bool isActivated = false;
    public static bool IsTyping { get; set; }

    [Header("Typing Settings")]
    [SerializeField]
    private string targetWord = "fear";

    private Register registerScript;

    void Start()
    {
        isActivated = false;
        isTyping = false;
        IsTyping = false;

        if (textKeypad != null)
        {
            textKeypad.Hide();
            textKeypad.OnCodeSubmitted += HandleCodeSubmitted;
        }
        else
        {
            // Try to find it if not assigned? Or just log error.
            // Assuming user will assign it in inspector as per request.
            Debug.LogWarning("[ComputerInteract] TextKeypad not assigned!");
        }

        GameObject registerBox = GameObject.Find("registerbox");
        if (registerBox != null)
        {
            registerScript = registerBox.GetComponent<Register>();
        }
        else
        {
            registerScript = FindFirstObjectByType<Register>();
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

        if (registerScript != null)
            registerScript.RegisterAction();

        isActivated = true;
        ExitTypingMode();

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            interactive.enabled = false;
        }

        GetComponent<Collider>().enabled = false;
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
}
