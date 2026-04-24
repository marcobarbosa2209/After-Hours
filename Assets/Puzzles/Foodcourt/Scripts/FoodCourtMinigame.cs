using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class FoodCourtMinigame : MonoBehaviourPunCallbacks, IMinigame
{
    [Header("Minigame Setup")]
    public MinigameZone foodCourtZone;

    [Tooltip("The next zone's lights (no exit/enter doors for this minigame)")]
    public GameObject nextZoneLights;

    [SerializeField]
    MinigameZone nextZone;

    public Transform deadPlayerSpawnPoint;

    public event Action OnMinigameCompleted;

    [Header("Food Trays")]
    [Tooltip("Assign all 4 food trays in order: Jelena, Joel, Williams, Jane")]
    public FoodTrayInteractable[] foodTrays = new FoodTrayInteractable[4];

    [Header("Audio")]
    [SerializeField]
    private AudioSource audioSource;

    [SerializeField]
    private AudioClip wrongItemClip;

    [SerializeField]
    private AudioClip notLikeUsClip;

    [SerializeField]
    private AudioClip dinnerServedClip;

    [Header("Lighting")]
    public List<GameObject> roomLights = new List<GameObject>();
    private Transform lightsParent;

    void Awake()
    {
        lightsParent = transform.Find("Lights");
        roomLights.Clear();
        if (lightsParent != null)
        {
            foreach (Transform child in lightsParent)
            {
                roomLights.Add(child.gameObject);
                child.gameObject.SetActive(false);
            }
        }
    }

    [Header("Table Proximity")]
    [Tooltip("Trigger collider around the table to detect when all players are nearby")]
    public ColliderEvents tableProximityTrigger;
    private HashSet<GameObject> playersNearTable = new HashSet<GameObject>();

    [Header("Items")]
    [Tooltip("All food court items that should be removed from inventory on completion")]
    public List<ItemPickupable> allFoodCourtItems;

    private bool minigameStarted = false;
    private bool minigameCompleted = false;

    private void OnZoneStateChanged(ZoneStatus newState)
    {
        if (newState == ZoneStatus.InProgress)
        {
            foreach (var light in roomLights)
            {
                light.SetActive(true);
            }
        }
        else if (newState == ZoneStatus.Completed)
        {
            foreach (var light in roomLights)
            {
                light.SetActive(false);
            }
        }
    }

    void Start()
    {
        if (foodCourtZone != null)
        {
            foodCourtZone.OnAllPlayersEntered += StartMinigame;
            foodCourtZone.OnZoneStateChanged += OnZoneStateChanged;
        }
        foreach (var tray in foodTrays)
        {
            if (tray != null)
            {
                tray.OnItemPlaced += OnItemPlacedOnTray;
            }
        }

        if (tableProximityTrigger != null)
        {
            tableProximityTrigger.onTriggerEnter += OnPlayerEnteredTableArea;
            tableProximityTrigger.onTriggerExit += OnPlayerLeftTableArea;
        }

        if (nextZoneLights != null)
        {
            nextZoneLights.SetActive(false);
        }
    }

    public void StartMinigame()
    {
        if (minigameStarted)
            return;

        minigameStarted = true;
        Debug.Log("[FOODCOURTMINIGAME] Minigame started");
    }

    void OnItemPlacedOnTray(Item item, bool isCorrect)
    {
        if (minigameCompleted)
            return;

        Debug.Log($"[FOODCOURTMINIGAME] Item '{item.name}' placed on tray. Correct? {isCorrect}");

        if (!isCorrect)
        {
            bool isOneOfTheRequiredItems = false;
            foreach (var tray in foodTrays)
            {
                if (tray != null && tray.requiredItem == item)
                {
                    isOneOfTheRequiredItems = true;
                    break;
                }
            }

            if (isOneOfTheRequiredItems)
            {
                PlayAudio(wrongItemClip);
            }
            else
            {
                PlayAudio(notLikeUsClip);
            }
        }
        else
        {
            CheckPuzzleCompletion();
        }
    }

    FoodTrayInteractable GetTrayWithItem(Item item)
    {
        foreach (var tray in foodTrays)
        {
            if (tray != null && tray.spawnedItemPrefab != null)
            {
                var pickupable = tray.spawnedItemPrefab.GetComponent<ItemPickupable>();
                if (pickupable != null && pickupable.item == item)
                {
                    return tray;
                }
            }
        }
        return null;
    }

    void OnPlayerEnteredTableArea(GameObject player)
    {
        if (player.CompareTag("Player"))
        {
            playersNearTable.Add(player);
            string msg = $"[FOODCOURT] Player entered table. Count: {playersNearTable.Count}";
            Debug.Log(msg);
            UIDebugManager.instance?.Log(msg);
            CheckPuzzleCompletion();
        }
    }

    void OnPlayerLeftTableArea(GameObject player)
    {
        if (player.CompareTag("Player"))
        {
            playersNearTable.Remove(player);
            string msg = $"[FOODCOURT] Player left table. Count: {playersNearTable.Count}";
            Debug.Log(msg);
            UIDebugManager.instance?.Log(msg);
        }
    }

    void CheckPuzzleCompletion()
    {
        if (minigameCompleted)
            return;

        bool allTraysCorrect = true;
        foreach (var tray in foodTrays)
        {
            if (tray == null || !tray.hasCorrectItem)
            {
                allTraysCorrect = false;
                break;
            }
        }

        if (!allTraysCorrect)
        {
            Debug.Log("[FOODCOURTMINIGAME] Not all trays have correct items yet");
            return;
        }

        int totalPlayers =
            PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 1;
        bool allPlayersNearTable = playersNearTable.Count >= totalPlayers;

        // Table proximity check removed as per user request
        /*
        if (!allPlayersNearTable)
        {
            string msg =
                $"[FOODCOURT] Waiting for players. Near: {playersNearTable.Count}/{totalPlayers}";
            Debug.Log(msg);
            UIDebugManager.instance?.Log(msg);
            return;
        }
        */

        Debug.Log("[FOODCOURTMINIGAME] All conditions met! Completing minigame...");
        CompleteMinigame();
    }

    public void CompleteMinigame()
    {
        if (minigameCompleted)
            return;

        DeathManager.instance.SpawnIfDead(
            deadPlayerSpawnPoint != null ? deadPlayerSpawnPoint : transform
        );
        photonView.RPC("CompleteMinigameRPC", RpcTarget.AllBuffered);
    }

    [PunRPC]
    public void CompleteMinigameRPC()
    {
        if (minigameCompleted)
            return;
        minigameCompleted = true;

        Debug.Log("[FOODCOURTMINIGAME] Minigame completed!");

        // Play the "dinner is served" audio
        PlayAudio(dinnerServedClip);

        // Start the completion sequence
        StartCoroutine(CompletionSequence());

        OnMinigameCompleted?.Invoke();

        if (foodCourtZone != null)
        {
            foodCourtZone.SetZoneState(ZoneStatus.Completed);
            foodCourtZone.gameObject.SetActive(false);
        }

        RemovePuzzleItemsFromInventories();
    }

    IEnumerator CompletionSequence()
    {
        // Wait for "dinner is served" audio to finish playing
        if (audioSource != null && dinnerServedClip != null)
        {
            Debug.Log(
                $"[FOODCOURTMINIGAME] Waiting for audio to finish ({dinnerServedClip.length}s)..."
            );
            yield return new WaitForSeconds(dinnerServedClip.length);
        }
        else
        {
            yield return new WaitForSeconds(3f);
        }

        // Turn off food court lights and turn on next zone lights
        foreach (var light in roomLights)
        {
            light.SetActive(false);
        }

        Debug.Log("[FOODCOURTMINIGAME] Lights transitioned. Next zone activated.");

        nextZone.gameObject.SetActive(true);
        nextZone.SetZoneState(ZoneStatus.InProgress);
    }

    void RemovePuzzleItemsFromInventories()
    {
        foreach (var player in FindObjectsByType<Inventory>(FindObjectsSortMode.None))
        {
            Debug.Log(
                $"[FOODCOURTMINIGAME] Removing puzzle items from player inventory: {player.gameObject.name}"
            );

            foreach (var item in allFoodCourtItems)
            {
                if (item != null && item.item != null)
                {
                    player.RemoveItemByName(item.item.name);
                    Debug.Log($"[FOODCOURTMINIGAME] Removed item: {item.item.name}");
                }
            }
        }
    }

    void PlayAudio(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
            Debug.Log($"[FOODCOURTMINIGAME] Playing audio: {clip.name}");
        }
    }
}
