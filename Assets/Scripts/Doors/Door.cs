using Photon.Pun;
using UnityEngine;

public class Door : MonoBehaviourPun
{
    [Header("Door setup")]
    [SerializeField]
    private Transform doorTransform;

    [Tooltip("Ângulo Z quando fechada (relativo à rotação inicial)")]
    [SerializeField]
    private float closedZ = 0f;

    [Tooltip("Ângulo Z quando aberta (relativo à rotação inicial)")]
    [SerializeField]
    private float openZ = 90f;

    [Header("Animation")]
    [SerializeField]
    private float duration = 0.3f;

    [SerializeField]
    private AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    public bool IsOpen { get; private set; } = false;

    private Quaternion baseRotation;
    private Quaternion targetOpen;
    private Quaternion targetClosed;
    private Coroutine currentAnim;

    private MinigameDoor MinigameDoor;

    private void Awake()
    {
        if (doorTransform == null)
            doorTransform = transform;

        MinigameDoor = GetComponent<MinigameDoor>();
        if (MinigameDoor == null)
        {
            MinigameDoor = GetComponentInParent<MinigameDoor>();
        }
    }

    private void Start()
    {
        baseRotation = doorTransform.rotation;
        targetClosed = baseRotation * Quaternion.Euler(0f, 0f, closedZ);
        targetOpen = baseRotation * Quaternion.Euler(0f, 0f, openZ);

        doorTransform.rotation = IsOpen ? targetOpen : targetClosed;
    }

    public void ToggleDoor()
    {
        if (MinigameDoor != null && !MinigameDoor.CanOpen)
        {
            Debug.Log("Porta trancada!");
            return;
        }

        if (IsOpen)
            photonView.RPC(nameof(RPC_CloseDoor), RpcTarget.All);
        else
            photonView.RPC(nameof(RPC_OpenDoor), RpcTarget.All);
    }

    [PunRPC]
    private void RPC_OpenDoor()
    {
        IsOpen = true;
        StartRotateTo(targetOpen);

        if (MinigameDoor != null)
            MinigameDoor.OnDoorOpened();
    }

    [PunRPC]
    private void RPC_CloseDoor()
    {
        IsOpen = false;
        StartRotateTo(targetClosed);
    }

    private void StartRotateTo(Quaternion target)
    {
        if (currentAnim != null)
            StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(RotateTo(target));
    }

    private System.Collections.IEnumerator RotateTo(Quaternion target)
    {
        Quaternion start = doorTransform.rotation;
        if (duration <= 0f)
        {
            doorTransform.rotation = target;
            currentAnim = null;
            yield break;
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = ease.Evaluate(Mathf.Clamp01(t));
            doorTransform.rotation = Quaternion.Slerp(start, target, k);
            yield return null;
        }

        doorTransform.rotation = target;
        currentAnim = null;
    }

    public void Open() => photonView.RPC(nameof(RPC_OpenDoor), RpcTarget.All);

    public void Close() => photonView.RPC(nameof(RPC_CloseDoor), RpcTarget.All);
}
