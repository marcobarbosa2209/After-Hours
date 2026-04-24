#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AfterHours;
using Photon.Pun;
using UnityEngine;

public interface IMinigame
{
    void StartMinigame();
    void CompleteMinigame();

    event Action OnMinigameCompleted;
}

[RequireComponent(typeof(PhotonView))]
public abstract class Minigame : MonoBehaviourPunCallbacks
{
    [Header("--- BASE MINIGAME SETTINGS ---")]
    [Space(16)]
    [Header("Minigame Setup")]
    [Tooltip("Drag the Minigame's Zone GameObject here")]
    public MinigameZone minigameZone;
    public string minigameName;

    [Space(8)]
    [Header("Minigame Doors")]
    [Tooltip("Optionally, also drag the enter and exit doors here")]
    public MinigameDoor? exitDoor;
    public MinigameDoor? enterDoor;

    public MinigameState minigameState = MinigameState.NotStarted;

    protected void ToggleDoors()
    {
        if (enterDoor != null)
        {
            enterDoor.gameObject.SetActive(false);
        }

        if (exitDoor != null)
        {
            exitDoor.gameObject.SetActive(true);
            exitDoor.doorScript.SemiOpenDoor();
            exitDoor.doorState = DoorState.Unlocked;
        }
    }

    [Space(8)]
    [Header("Player Spawn Point")]
    [Tooltip("Optionally, set a spawn point for players who die during the minigame")]
    public Transform? deadPlayerSpawnPoint;

    public event Action? OnMinigameStarted;
    public event Action? OnMinigameCompleted;

    [Space(8)]
    [Header("Lighting")]
    [Tooltip("Drag all the room lights here to control them during the minigame")]
    public List<GameObject> roomLights = new List<GameObject>();
    protected Transform? lightsParent;

    [SerializeField]
    public MinigameLight minigameLight;

    [SerializeField]
    public Minigame nextMinigame;

    protected void GetLightReferences()
    {
        if (roomLights == null)
        {
            if (lightsParent == null)
            {
                lightsParent = transform.Find("Lights");

                if (lightsParent == null)
                    Debug.LogError(
                        $"[{minigameName.ToUpper()}] Couldn't find lights. Please assign them or put them inside a GameObject 'Lights'."
                    );
                else
                    foreach (Transform child in lightsParent)
                    {
                        // add lights to the room lights
                        roomLights!.Add(child.gameObject);
                    }
            }
        }
    }

    public void ToggleLights(bool state)
    {
        if (minigameLight == null)
        {
            Debug.LogError($"[{minigameName.ToUpper()}] MinigameLight is null. Please assign it.");
            return;
        }

        if (state)
            minigameLight.TurnOn();
        else
            minigameLight.TurnOff();
    }

    [Space(8)]
    [Header("Items")]
    [Tooltip(
        "All of the minigame's items should go here. Also drag all item's to remove, otherwise, by default, it's just going to remove all of the items."
    )]
    public List<ItemPickupable> roomItems = new List<ItemPickupable>();
    public List<ItemPickupable> roomItemsToRemove = new List<ItemPickupable>();

    // Structure to hold initial item state
    protected struct ItemSpawnData
    {
        public Item item;
        public Vector3 position;
        public Quaternion rotation;
        public Transform parent;
        public bool isKinematic;

        public ItemSpawnData(
            Item item,
            Vector3 position,
            Quaternion rotation,
            Transform parent,
            bool isKinematic
        )
        {
            this.item = item;
            this.position = position;
            this.rotation = rotation;
            this.parent = parent;
            this.isKinematic = isKinematic;
        }
    }

    protected List<ItemSpawnData> initialItemStates = new List<ItemSpawnData>();

    protected void GetItemReferences()
    {
        if (roomItemsToRemove == null || roomItemsToRemove.Count == 0)
            roomItemsToRemove = new List<ItemPickupable>(roomItems);

        // Store initial state of items
        initialItemStates.Clear();
        foreach (var itemPickupable in roomItems)
        {
            if (itemPickupable != null && itemPickupable.item != null)
            {
                bool isKinematic = false;
                Rigidbody rb = itemPickupable.GetComponent<Rigidbody>();
                if (rb != null)
                    isKinematic = rb.isKinematic;

                initialItemStates.Add(
                    new ItemSpawnData(
                        itemPickupable.item,
                        itemPickupable.transform.position,
                        itemPickupable.transform.rotation,
                        itemPickupable.transform.parent,
                        isKinematic
                    )
                );
            }
        }
    }

    [PunRPC]
    void ClearItemsAfterCompletion()
    {
        var player = InputHandler.instance.playerController.GetComponent<Inventory>();
        if (player != null)
        {
            foreach (var item in roomItemsToRemove)
            {
                player.RemoveItemByName(item.item.name);
            }
        }
    }

    [Space(16)]
    [Header("Minigame Overrides")]
    [Tooltip("If minigame has special overrides, set them here")]
    public MinigameOverrides minigameOverrides = new MinigameOverrides(sameDoor: false);

    void Awake()
    {
        GetLightReferences();
        GetItemReferences();
    }

    protected virtual void Start()
    {
        minigameZone.OnAllPlayersEntered += StartMinigame;

        if (minigameOverrides.toggleOffLightsOffAtStart)
            ToggleLights(false);

        if (enterDoor)
            enterDoor.OnDoorClose += () => ToggleLights(false);

        if (!deadPlayerSpawnPoint)
        {
            deadPlayerSpawnPoint = transform.Find("DeadPlayerSpawnPoint");
            if (!deadPlayerSpawnPoint)
                Debug.LogError(
                    $"[{minigameName.ToUpper()}] Couldn't find the DeadPlayerSpawnPoint transform. Please assign it or change the name of the current spawn point to exactly 'DeadPlayerSpawnPoint'."
                );
        }

        // only activate items at startminigame
        foreach (var item in roomItems)
        {
            if (item != null)
                item.GetComponent<ItemPickupable>().enabled = false;
        }

        if (minigameLight == null)
        {
            minigameLight = GetComponentInChildren<MinigameLight>();
            if (minigameLight == null)
            {
                Debug.LogError(
                    $"[{minigameName.ToUpper()}] Couldn't find the MinigameLight component. Please assign it or change the name of the current light to exactly 'MinigameLight'."
                );
            }
            else
            {
                minigameLight.TurnOff();
            }
        }
    }

    public virtual void StartMinigame()
    {
        if (
            minigameZone.zoneState != ZoneStatus.InProgress
            || minigameState == MinigameState.InProgress
        )
            return;

        photonView.RPC(nameof(StartMinigameRPC), RpcTarget.AllBuffered);
    }

    [PunRPC]
    protected virtual void StartMinigameRPC()
    {
        minigameState = MinigameState.InProgress;

        OnMinigameStarted?.Invoke();

        // enable items for pickup
        foreach (var item in roomItems)
        {
            if (item != null)
                item.GetComponent<ItemPickupable>().enabled = true;
        }
    }

    public void CompleteMinigame()
    {
        photonView.RPC(nameof(CompleteMinigameRPC), RpcTarget.AllBuffered);
    }

    [PunRPC]
    protected virtual void CompleteMinigameRPC()
    {
        minigameState = MinigameState.Completed;

        DeathManager.instance.SpawnIfDead(deadPlayerSpawnPoint ?? exitDoor?.transform);

        // invoke the on minigame completed
        OnMinigameCompleted?.Invoke();

        // activate next zone
        if (exitDoor)
        {
            // turn on next zone and check if its supposed to start as completed
            // for example, corridors don't have minigame, so they are just auto completed
            MinigameZone zone = exitDoor.nextZone;

            zone.gameObject.SetActive(true);
            zone.SetZoneState(zone.startCompleted ? ZoneStatus.Completed : ZoneStatus.InProgress);
        }

        // deactivate current zone
        minigameZone.SetZoneState(ZoneStatus.Completed);
        minigameZone.gameObject.SetActive(false);

        // open exit door and close enter door
        if (minigameOverrides.sameDoor)
            ToggleDoors();

        // Toggle next minigame's lights on (if not overriden)
        if (nextMinigame != null && minigameOverrides.toggleNextLightsOnComplete)
        {
            if (nextMinigame.enterDoor != null)
                if (nextMinigame.enterDoor.doorScript != null)
                    nextMinigame.enterDoor.doorScript.SemiOpenDoor();
                else
                    Debug.LogWarning(
                        $"[{minigameName.ToUpper()}] Next minigame's enter door script is not assigned."
                    );
            else
                Debug.LogWarning(
                    $"[{minigameName.ToUpper()}] Next minigame's enter door is not assigned."
                );

            nextMinigame.ToggleLights(true);
        }
        else if (nextMinigame == null)
        {
            Debug.LogError(
                $"[{minigameName.ToUpper()}] Next minigame not assigned. Please assign in inspector."
            );
        }

        // Clear items on completion
        if (!minigameOverrides.dontClearItems)
            ClearItemsAfterCompletion();
    }

    [PunRPC]
    public virtual void RestartLevel()
    {
        StartCoroutine(RestartLevelRoutine());
    }

    private System.Collections.IEnumerator RestartLevelRoutine()
    {
        Debug.Log($"[{minigameName}] Restarting Level (Routine started)...");

        // Wait for network messages (dropped items) to propagate
        yield return new WaitForSeconds(0.2f);

        // Clear local references on non-master clients
        // Master Client needs the list to destroy the items in RespawnItems
        if (!PhotonNetwork.IsMasterClient)
        {
            roomItems.Clear();
        }

        if (PhotonNetwork.IsMasterClient)
        {
            ClearPlayerDroppedItems();
            RespawnItems();
        }
        else
        {
            // Clients need to reset local state of scene objects (like Vents, Registers)
            // even if they don't manage the item spawning.
            OnItemsRespawned();
        }
    }

    private void ClearPlayerDroppedItems()
    {
        Debug.Log($"[{minigameName}] Clearing player dropped items...");
        ItemPickupable[] allItems = FindObjectsByType<ItemPickupable>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
        foreach (var item in allItems)
        {
            if (item.isPlayerDropped)
            {
                Debug.Log($"[{minigameName}] Destroying player dropped item: {item.name}");
                if (item.photonView.IsMine)
                {
                    Debug.Log(
                        $"[{minigameName}] Destroying player dropped item (Master Client): {item.name}"
                    );
                    PhotonNetwork.Destroy(item.gameObject);
                }
                else
                {
                    Debug.Log(
                        $"[{minigameName}] Destroying player dropped item (RPC): {item.name}"
                    );
                    item.photonView.RPC("DestroySelf", item.photonView.Owner);
                }
            }
        }
    }

    protected virtual void RespawnItems()
    {
        Debug.Log($"[DEBUG] [{minigameName}] Respawning Items (Master Client)...");
        Debug.Log(
            $"[DEBUG] [{minigameName}] roomItems count before destruction: {roomItems.Count}"
        );

        // 1. Destroy current networked items (only those belonging to this minigame)
        foreach (var item in roomItems)
        {
            if (item != null && !item.isPlayerDropped)
            {
                if (item.photonView.IsMine)
                {
                    Debug.Log(
                        $"[DEBUG] [{minigameName}] Destroying level item: {item.name} (ViewID: {item.photonView.ViewID})"
                    );
                    PhotonNetwork.Destroy(item.gameObject);
                }
                else
                {
                    Debug.Log(
                        $"[DEBUG] [{minigameName}] Destroying level item (RPC): {item.name} (ViewID: {item.photonView.ViewID})"
                    );
                    item.photonView.RPC("DestroySelf", item.photonView.Owner);
                }
            }
            else
            {
                if (item == null)
                    Debug.Log($"[DEBUG] [{minigameName}] Item in roomItems is null");
                else if (item.isPlayerDropped)
                    Debug.Log(
                        $"[DEBUG] [{minigameName}] Item {item.name} is player dropped, skipping destruction."
                    );
            }
        }
        roomItems.Clear();
        Debug.Log($"[DEBUG] [{minigameName}] roomItems cleared.");

        // 2. Respawn items from initial state
        Debug.Log($"[DEBUG] [{minigameName}] initialItemStates count: {initialItemStates.Count}");
        foreach (var state in initialItemStates)
        {
            if (state.item != null && state.item.prefab != null)
            {
                // Use PhotonNetwork.InstantiateRoomObject so they belong to the room
                GameObject newItemObj = PhotonNetwork.InstantiateRoomObject(
                    state.item.prefab.name,
                    state.position,
                    state.rotation,
                    0,
                    new object[] { false, state.isKinematic }
                );

                if (state.parent != null)
                {
                    newItemObj.transform.SetParent(state.parent);
                }

                ItemPickupable newPickupable = newItemObj.GetComponent<ItemPickupable>();
                if (newPickupable != null)
                {
                    roomItems.Add(newPickupable);
                    Debug.Log(
                        $"[DEBUG] [{minigameName}] Respawned and tracked item: {newPickupable.name}"
                    );
                }
                else
                {
                    Debug.LogWarning(
                        $"[DEBUG] [{minigameName}] Respawned item {newItemObj.name} has no ItemPickupable component!"
                    );
                }
            }
            else
            {
                Debug.LogWarning(
                    $"[DEBUG] [{minigameName}] Cannot respawn item: Prefab is missing in Item data."
                );
            }
        }

        Debug.Log($"[DEBUG] [{minigameName}] roomItems count after respawn: {roomItems.Count}");
        OnItemsRespawned();
    }

    protected virtual void OnItemsRespawned() { }
}

[Serializable]
public enum MinigameState
{
    NotStarted,
    InProgress,
    Completed,
}

[Serializable]
public class MinigameOverrides
{
    public bool sameDoor = false;
    public bool dontClearItems = false;
    public bool toggleNextLightsOnComplete = true;
    public bool toggleOffLightsOffAtStart = true;

    public MinigameOverrides(
        bool sameDoor = false,
        bool dontClearItems = false,
        bool toggleNextLightsOnComplete = true,
        bool toggleOffLightsOffAtStart = true
    )
    {
        this.sameDoor = sameDoor;
        this.dontClearItems = dontClearItems;
        this.toggleNextLightsOnComplete = toggleNextLightsOnComplete;
        this.toggleOffLightsOffAtStart = toggleOffLightsOffAtStart;
    }
}
