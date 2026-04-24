using Photon.Pun;

public abstract class IDoor : MonoBehaviourPunCallbacks
{
    public abstract void OpenDoor();
    public abstract void CloseDoor();

    public virtual void SemiOpenDoor() =>
        UnityEngine.Debug.LogWarning("SemiOpenDoor not implemented for this door type.");

    public abstract void ToggleDoor();

    [PunRPC]
    public abstract void RPC_OpenDoor();

    [PunRPC]
    public abstract void RPC_CloseDoor();
    public abstract bool IsDoorOpen();
}
