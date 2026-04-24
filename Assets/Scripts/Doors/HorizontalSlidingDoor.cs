using UnityEngine;

[RequireComponent(typeof(Photon.Pun.PhotonView))]
[RequireComponent(typeof(Photon.Pun.PhotonTransformView))]
[RequireComponent(typeof(MinigameDoor))]
[RequireComponent(typeof(BoxCollider))]
public class HorizontalSlidingDoor : IDoor
{
  private Photon.Pun.PhotonView photonView;
  private bool isOpen = false;

  [Header("Door setup")]
  [SerializeField] private Transform doorTransform;
  [Tooltip("Z position when closed (relative to initial position)")]
  [SerializeField] private float closedZ = 0f;
  [Tooltip("Z position when open (relative to initial position)")]
  [SerializeField] private float openZ = 90f;

  [Header("Animation")]
  [SerializeField] private float duration = 0.3f;
  [SerializeField] private AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

  private Coroutine currentAnim;

  public MinigameDoor MinigameDoor;

  private void Awake()
  {
    photonView = GetComponent<Photon.Pun.PhotonView>();

    if (doorTransform == null) doorTransform = transform;

    MinigameDoor = GetComponent<MinigameDoor>();

    if (MinigameDoor == null) MinigameDoor = GetComponentInParent<MinigameDoor>();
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
    StartMoveTo(openZ);
    if(MinigameDoor != null) MinigameDoor.OnDoorOpened();
  }

  [Photon.Pun.PunRPC]
  public override void RPC_CloseDoor()
  {
    StartMoveTo(closedZ);
  }

  private void StartMoveTo(float targetZ)
  {
    if (currentAnim != null) StopCoroutine(currentAnim);

    currentAnim = StartCoroutine(AnimateDoorMovement(targetZ));
  }

  private System.Collections.IEnumerator AnimateDoorMovement(float targetZ)
  {
    Vector3 startPos = doorTransform.localPosition;
    Vector3 targetPos = new Vector3(startPos.x, startPos.y, targetZ);

    float elapsed = 0f;
    float duration = this.duration; 

    while (elapsed < duration)
    {
      elapsed += Time.deltaTime;
      float t = Mathf.Clamp01(elapsed / duration);
      t = ease.Evaluate(t);
      doorTransform.localPosition = Vector3.Lerp(startPos, targetPos, t);
      yield return null;
    }

    doorTransform.localPosition = targetPos;
    currentAnim = null;
  }

  public override bool IsDoorOpen()
  {
    return isOpen;
  }

  public override void ToggleDoor()
  {

    if(MinigameDoor != null && !MinigameDoor.CanOpen) return;

    if (isOpen)
      CloseDoor();
    else
      OpenDoor();
  }
}