using Photon.Pun;
using UnityEngine;

public enum DoorState
{
    Locked,
    Unlocked,
    Open,
}

public class MinigameDoor : MonoBehaviourPunCallbacks
{
    [Header("Door Settings")]
    public string doorName = "Minigame Door";
    public DoorState doorState = DoorState.Locked;

    [Space]
    [Header("Zone Settings")]
    public MinigameZone previousZone;
    public MinigameZone nextZone;

    public bool IsLocked => doorState == DoorState.Locked;
    public bool CanOpen =>
        (
            previousZone.AreAllPlayersInZone()
            && doorState == DoorState.Unlocked
            && previousZone.zoneState == ZoneStatus.Completed
        )
        || nextZone.zoneState == ZoneStatus.Completed;

    [Space]
    [Header("Door Script")]
    public IDoor doorScript;

    public event System.Action OnDoorOpen;
    public event System.Action OnDoorClose;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip openSound;

    [SerializeField]
    private AudioClip closeSound;

    [SerializeField]
    private AudioClip unlockSound;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            Debug.LogError("AudioSource not found. Adding it to the game object.");
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (doorScript == null)
        {
            Debug.LogWarning(
                $"{gameObject.name}: IDoor não atribuído, tentando obter automaticamente..."
            );
            doorScript = GetComponent<IDoor>();
            if (doorScript == null)
            {
                Debug.LogWarning(
                    $"{gameObject.name}: IDoor não encontrado no mesmo GameObject, tentando obter em filhos..."
                );
                doorScript = GetComponentInChildren<IDoor>();
            }
        }

        if (previousZone != null)
        {
            previousZone.OnAllPlayersEntered += Unlock;
        }

        if (nextZone != null)
        {
            nextZone.OnAllPlayersEntered += Lock;
        }
    }

    public void OnDoorOpened()
    {
        OnDoorOpen?.Invoke();
        doorState = DoorState.Open;
        Debug.Log($"{doorName}: Porta aberta.");
    }

    public void Unlock()
    {
        if (doorState == DoorState.Locked)
        {
            doorState = DoorState.Unlocked;
            Debug.Log($"{doorName}: Porta destrancada.");

            if (previousZone.zoneState == ZoneStatus.Completed)
            {
                nextZone.gameObject.SetActive(true);

                if (nextZone.zoneState != ZoneStatus.Completed)
                    nextZone.SetZoneState(ZoneStatus.InProgress);
            }
        }
    }

    public void Lock()
    {
        if (doorState != DoorState.Locked)
        {
            doorState = DoorState.Locked;
            Debug.Log($"{doorName}: Porta trancada.");

            doorScript.CloseDoor();

            previousZone.SetZoneState(ZoneStatus.Completed);
            previousZone.gameObject.SetActive(false);

            OnDoorClose?.Invoke();
        }
    }

    public void PlayOpenSound()
    {
        if (audioSource != null && openSound != null)
            audioSource.PlayOneShot(openSound);
    }

    public void PlayCloseSound()
    {
        if (audioSource != null && closeSound != null)
            audioSource.PlayOneShot(closeSound);
    }

    public void PlayUnlockSound()
    {
        if (audioSource != null && unlockSound != null)
            audioSource.PlayOneShot(unlockSound);
    }
}
