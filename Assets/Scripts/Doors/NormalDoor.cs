using UnityEngine;

[RequireComponent(typeof(Photon.Pun.PhotonView))]
[RequireComponent(typeof(Photon.Pun.PhotonTransformView))]
[RequireComponent(typeof(BoxCollider))]
public class NormalDoor : IDoor
{
  private Photon.Pun.PhotonView photonView;
  private bool isOpen = false;

  [Header("Door setup")]
  [SerializeField] private Transform doorTransform;
  [Tooltip("Z angle when closed (relative to initial rotation)")]
  [SerializeField] private float closedZ = 0f;
  [Tooltip("Z angle when open (relative to initial rotation)")]
  [SerializeField] private float openZ = 90f;

  [Header("Animation")]
  [SerializeField] private float duration = 0.3f;
  [SerializeField] private AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

  private Quaternion baseRotation;
  private Quaternion targetOpen;
  private Quaternion targetClosed;
  private Coroutine currentAnim;

  public MinigameDoor MinigameDoor;

  private void Awake()
  {
    photonView = GetComponent<Photon.Pun.PhotonView>();

    if (doorTransform == null) doorTransform = transform;

    MinigameDoor = GetComponent<MinigameDoor>();

    if (MinigameDoor == null) MinigameDoor = GetComponentInParent<MinigameDoor>();
  }

  void Start()
  {
    // baseRotation = doorTransform.localRotation;
    // targetClosed = baseRotation * Quaternion.Euler(0f, 0f, closedZ);
    // targetOpen = baseRotation * Quaternion.Euler(0f, 0f, openZ);

    // doorTransform.localRotation = isOpen ? targetOpen : targetClosed;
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

  [Photon.Pun.PunRPC]
  public override void RPC_OpenDoor()
  {
    // StartRotateTo(targetOpen);
    GetComponent<Animator>().SetTrigger("Open");
  }

  [Photon.Pun.PunRPC]
  public override void RPC_CloseDoor()
  {
    // StartRotateTo(targetClosed);
    GetComponent<Animator>().SetTrigger("Close");
  }

  private void StartRotateTo(Quaternion target)
  {
    if (currentAnim != null) StopCoroutine(currentAnim);
    currentAnim = StartCoroutine(RotateTo(target));
  }

  private System.Collections.IEnumerator RotateTo(Quaternion target)
  {
    Quaternion start = doorTransform.localRotation;
    if (duration <= 0f)
    {
      doorTransform.localRotation = target;
      currentAnim = null;
      yield break;
    }

    float t = 0f;
    while (t < 1f)
    {
      t += Time.deltaTime / duration;
      float k = ease.Evaluate(Mathf.Clamp01(t));
      doorTransform.localRotation = Quaternion.Slerp(start, target, k);
      yield return null;
    }

    doorTransform.localRotation = target;
    currentAnim = null;
  }

  public override bool IsDoorOpen()
  {
    return isOpen;
  }

  public override void ToggleDoor()
  {

    if (MinigameDoor != null && !MinigameDoor.CanOpen) return;
    if (isOpen)
      CloseDoor();
    else
      OpenDoor();
  }
}