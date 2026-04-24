using AfterHours;
using UnityEngine;

[RequireComponent(typeof(Photon.Pun.PhotonView))]
[RequireComponent(typeof(Photon.Pun.PhotonTransformView))]
[RequireComponent(typeof(MinigameDoor))]
[RequireComponent(typeof(BoxCollider))]
public class VerticalSlidingDoor : IDoor
{
    public bool isOpen = false;

    [Header("Door setup")]
    [SerializeField]
    private Transform doorTransform;

    [Tooltip("Height position when closed (relative to initial position)")]
    [SerializeField]
    private float closedY = 0f;

    [Tooltip("Height position when open (relative to initial position)")]
    [SerializeField]
    private float openY = 90f;

    [SerializeField]
    private float semiOpenY = 15f;

    [SerializeField]
    private bool startSemiOpen = false;

    [Header("Animation")]
    [SerializeField]
    private float duration = 0.3f;

    [SerializeField]
    private AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    private Coroutine currentAnim;

    public MinigameDoor MinigameDoor;

    private void Awake()
    {
        if (doorTransform == null)
            doorTransform = transform;

        MinigameDoor = GetComponent<MinigameDoor>();

        if (MinigameDoor == null)
            MinigameDoor = GetComponentInParent<MinigameDoor>();
    }

    void Start()
    {
        if (startSemiOpen)
        {
            SemiOpenDoor();
        }
    }

    public override void OpenDoor()
    {
        if (!isOpen)
        {
            isOpen = true;
            photonView.RPC(nameof(RPC_OpenDoor), Photon.Pun.RpcTarget.AllBuffered);
        }
    }

    public override void CloseDoor()
    {
        if (isOpen)
        {
            isOpen = false;
            photonView.RPC(nameof(RPC_CloseDoor), Photon.Pun.RpcTarget.AllBuffered);
        }
    }

    public override void SemiOpenDoor()
    {
        if (photonView == null)
            Debug.LogError("[DOOR] photonView is null in SemiOpenDoor!");
        photonView.RPC(nameof(RPC_SemiOpenDoor), Photon.Pun.RpcTarget.AllBuffered);
    }

    [Photon.Pun.PunRPC]
    public override void RPC_OpenDoor()
    {
        StartMoveTo(openY);
        if (MinigameDoor != null)
        {
            MinigameDoor.OnDoorOpened();
            MinigameDoor.PlayOpenSound();
        }
    }

    [Photon.Pun.PunRPC]
    public override void RPC_CloseDoor()
    {
        StartMoveTo(closedY);
        if (MinigameDoor != null)
            MinigameDoor.PlayCloseSound();
    }

    [Photon.Pun.PunRPC]
    public void RPC_SemiOpenDoor()
    {
        StartMoveTo(semiOpenY);
        if (MinigameDoor != null)
            MinigameDoor.PlayUnlockSound();
    }

    private void StartMoveTo(float targetY)
    {
        Debug.Log($"[DOOR] Animando porta para Y={targetY}");
        if (currentAnim != null)
        {
            StopCoroutine(currentAnim);
            Debug.Log($"[DOOR] Animação anterior interrompida.");
        }

        currentAnim = StartCoroutine(AnimateDoorMovement(targetY));
    }

    private System.Collections.IEnumerator AnimateDoorMovement(float targetY)
    {
        Vector3 startPos = doorTransform.localPosition;
        Vector3 targetPos = new Vector3(startPos.x, targetY, startPos.z);

        float elapsed = 0f;
        float duration = this.duration;

        Debug.Log(
            $"[DOOR] Iniciando animação da porta de Y={startPos.y} para Y={targetY} em {duration}s"
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = ease.Evaluate(t);
            doorTransform.localPosition = Vector3.Lerp(startPos, targetPos, easedT);
            Debug.Log(
                $"[DOOR] Animação em andamento: t={t:F2}, easedT={easedT:F2}, Y={doorTransform.localPosition.y:F2}"
            );
            yield return null;
        }

        doorTransform.localPosition = targetPos;
        Debug.Log($"[DOOR] Animação concluída. Posição final Y={doorTransform.localPosition.y:F2}");
        currentAnim = null;
    }

    public override bool IsDoorOpen()
    {
        return isOpen;
    }

    public override void ToggleDoor()
    {
        if (MinigameDoor != null && !MinigameDoor.CanOpen)
        {
            Debug.LogWarning($"[DOOR] Porta {MinigameDoor.doorName} não pode abrir!");
            return;
        }

        if (isOpen)
        {
            Debug.Log($"[DOOR] Fechando porta {MinigameDoor?.doorName}");
            CloseDoor();
        }
        else
        {
            Debug.Log($"[DOOR] Abrindo porta {MinigameDoor?.doorName}");
            OpenDoor();
        }
    }
}
