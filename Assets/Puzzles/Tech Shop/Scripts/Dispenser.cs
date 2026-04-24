using AfterHours;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class Dispenser : MonoBehaviour
{
    [Header("Dispenser Settings")]
    public bool active;
    public bool finished;
    public bool typing;
    public bool near;
    public event System.Action OnDispenserFinished;

    [Space]
    public string targetWord = "dispense";

    [Space]
    public TextKeypad textKeypad;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip successSound;

    private AudioSource audioSource;

    private Photon.Pun.PhotonView photonView;

    void Start()
    {
        photonView = GetComponent<Photon.Pun.PhotonView>();

        if (textKeypad != null)
        {
            textKeypad.Hide();
            textKeypad.OnCodeSubmitted += HandleCodeSubmitted;
        }

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            interactive.enabled = false;
        }

        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract += OnInteract;
            InputHandler.instance.onPause += OnPause;
        }
        else
        {
            Debug.LogWarning("[Dispenser] InputHandler instance is null in Start.");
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

        if (near && !typing && !finished)
        {
            EnterTypingMode();
        }
    }

    void OnPause(InputValue value)
    {
        if (!value.isPressed)
            return;

        if (typing)
            ExitTypingMode();
    }

    private void HandleCodeSubmitted(string code)
    {
        if (!typing)
            return;

        Debug.Log($"[Dispenser] Code submitted: '{code}', Target: '{targetWord}'");

        if (code.Trim().Equals(targetWord, System.StringComparison.OrdinalIgnoreCase))
        {
            Debug.Log("[Dispenser] Text matches. Exiting typing mode.");

            if (textKeypad != null)
                textKeypad.ShowFeedback(true);

            photonView.RPC("Finish", RpcTarget.AllBuffered);
        }
        else
        {
            if (textKeypad != null)
                textKeypad.ShowFeedback(false);
        }
    }

    [PunRPC]
    public void Finish()
    {
        if (audioSource != null && successSound != null)
            audioSource.PlayOneShot(successSound);

        StartCoroutine(FinishRoutine());
    }

    private System.Collections.IEnumerator FinishRoutine()
    {
        yield return new WaitForSeconds(1.0f); // Wait for feedback

        ExitTypingMode();

        GetComponent<Collider>().isTrigger = false;

        finished = true;
        near = false;
        OnDispenserFinished?.Invoke();

        foreach (Collider collider in GetComponents<Collider>())
        {
            if (collider.isTrigger)
            {
                collider.enabled = false;
            }
        }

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
        if (finished)
        {
            if (typing)
                ExitTypingMode();
            return;
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (other.GetComponentInChildren<AfterHours.FPController>() != null)
        {
            near = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!enabled)
            return;

        if (other.GetComponentInChildren<AfterHours.FPController>() != null)
        {
            near = false;
            if (typing)
                ExitTypingMode();
        }
    }

    public void ToggleDispenser(bool isActive)
    {
        photonView.RPC("SetActiveState", Photon.Pun.RpcTarget.AllBuffered, isActive);
    }

    [Photon.Pun.PunRPC]
    public void SetActiveState(bool isActive)
    {
        active = isActive;

        if (active)
        {
            var interactive = GetComponent<Interactive>();
            if (interactive != null)
            {
                interactive.enabled = true;
            }
        }
    }

    private void EnterTypingMode()
    {
        if (!active || finished)
            return;

        Debug.Log("[Dispenser] EnterTypingMode called. Pausing game.");
        typing = true;

        if (textKeypad != null)
            textKeypad.Show();

        GameManager.instance.SetPaused(true);
    }

    public void ExitTypingMode()
    {
        Debug.Log("[Dispenser] ExitTypingMode called. Unpausing game.");
        typing = false;

        if (textKeypad != null)
            textKeypad.Hide();

        GameManager.instance.SetPaused(false);
    }

    public void ResetDispenser()
    {
        active = false;
        finished = false;
        typing = false;
        near = false;

        if (textKeypad != null)
            textKeypad.Hide();

        // Reset Colliders
        foreach (Collider collider in GetComponents<Collider>())
        {
            collider.enabled = true;
        }

        // The main collider (which becomes non-trigger on finish)
        GetComponent<Collider>().enabled = true;
        GetComponent<Collider>().isTrigger = true;

        // Reset Interactive
        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            interactive.enabled = false;
            if (interactive.floatingIconInstance != null)
            {
                Destroy(interactive.floatingIconInstance);
            }
        }
    }
}
