using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DeathManager : MonoBehaviourPunCallbacks
{
    public static DeathManager instance;
    public List<GameObject> alivePlayers;
    private bool isPendingRespawn = false;

    public event Action<int> OnPlayerDeath;

    [Header("Death Screen")]
    public DeathScreen deathScreen;

    private HashSet<int> playersGivenUp = new HashSet<int>();

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (deathScreen == null)
        {
            deathScreen = FindObjectOfType<DeathScreen>();
        }

        if (deathScreen != null)
        {
            deathScreen.OnGiveUp += VoteGiveUp;
            deathScreen.OnCancelGiveUp += CancelVoteGiveUp;
        }
        else
        {
            Debug.LogError(
                "[DeathManager] DeathScreen component not found in the scene! Please create a GameObject with the DeathScreen component."
            );
        }
    }

    public void KillPlayer(int actorNumber)
    {
        photonView.RPC("RPC_KillPlayer", RpcTarget.AllBuffered, actorNumber);
    }

    [PunRPC]
    public void RPC_KillPlayer(int actorNumber)
    {
        Debug.Log($"[RPC_KillPlayer] Called for actorNumber: {actorNumber}");

        // Show Give Up UI for everyone when a player dies
        ShowGiveUpUI(true);

        PlayerSetup[] allPlayers = FindObjectsByType<PlayerSetup>(FindObjectsSortMode.None);
        Debug.Log($"[RPC_KillPlayer] Total PlayerSetups found: {allPlayers.Length}");

        PlayerSetup targetPlayerSetup = Array.Find(
            allPlayers,
            p => p.GetComponent<PhotonView>().OwnerActorNr == actorNumber
        );

        if (targetPlayerSetup == null)
        {
            Debug.LogError($"[RPC_KillPlayer] PlayerSetup not found for actorNumber {actorNumber}");
            return;
        }

        GameObject player = targetPlayerSetup.transform.parent.gameObject;
        PhotonView playerPV = player.GetComponent<PhotonView>();

        Debug.Log(
            $"[RPC_KillPlayer] Player {actorNumber}, name: {player.name}. IsMine: {playerPV.IsMine}"
        );

        if (playerPV.IsMine)
        {
            Debug.Log($"[RPC_KillPlayer] My player dying, setting pending respawn flag");

            isPendingRespawn = true;
            OnPlayerDeath?.Invoke(actorNumber);

            UpdateAlivePlayersList(actorNumber);
            StartSpectating(0);

            // Drop all items before destroying
            Inventory playerInventory = player.GetComponent<Inventory>();
            if (playerInventory != null)
            {
                Debug.Log($"[RPC_KillPlayer] Dropping all items for player {actorNumber}");
                playerInventory.DropAllItems();
            }
            else
            {
                Debug.LogWarning(
                    $"[RPC_KillPlayer] Player {actorNumber} has no Inventory component"
                );
                playerInventory = player.GetComponentInChildren<Inventory>();
                if (playerInventory != null)
                {
                    Debug.Log($"[RPC_KillPlayer] Dropping all items for player {actorNumber}");
                    playerInventory.DropAllItems();
                }
                else
                {
                    Debug.LogError(
                        $"[RPC_KillPlayer] Player {actorNumber} has no Inventory component"
                    );
                }
            }

            Debug.Log($"[RPC_KillPlayer] Destroying my player with PhotonNetwork.Destroy");
            PhotonNetwork.Destroy(player);
        }
        else
        {
            Debug.Log($"[RPC_KillPlayer] Not my player, only updating alive list");
            UpdateAlivePlayersList(actorNumber);
        }

        if (alivePlayers.Count == 0)
        {
            Debug.Log("[RPC_KillPlayer] All players are dead! Initiating level restart...");
            HandleAllPlayersDead();
        }
    }

    void HandleAllPlayersDead()
    {
        if (CutsceneManager.instance != null)
        {
            CutsceneManager.instance.PlayDeathCutscene();
        }

        // Find the active minigame
        Minigame[] allMinigames = FindObjectsByType<Minigame>(FindObjectsSortMode.None);
        Minigame activeMinigame = null;
        Minigame lastCompletedMinigame = null;

        foreach (var minigame in allMinigames)
        {
            if (minigame.minigameZone != null)
            {
                if (minigame.minigameZone.zoneState == ZoneStatus.InProgress)
                {
                    activeMinigame = minigame;
                    break;
                }
                else if (minigame.minigameZone.zoneState == ZoneStatus.Completed)
                {
                    if (
                        minigame.nextMinigame == null
                        || minigame.nextMinigame.minigameZone.zoneState == ZoneStatus.Locked
                    )
                    {
                        lastCompletedMinigame = minigame;
                    }
                }
            }
        }

        Minigame targetMinigame = activeMinigame != null ? activeMinigame : lastCompletedMinigame;

        if (targetMinigame != null)
        {
            Debug.Log(
                $"[HandleAllPlayersDead] Found target minigame: {targetMinigame.minigameName} (Active: {activeMinigame != null}). Restarting/Respawning..."
            );

            // Only restart level if it's active. If it's completed (corridor), we just respawn.
            if (activeMinigame != null && PhotonNetwork.IsMasterClient)
            {
                activeMinigame.photonView.RPC("RestartLevel", RpcTarget.All);
            }

            Transform spawnPoint = targetMinigame.deadPlayerSpawnPoint;

            // Fallback if deadPlayerSpawnPoint is missing
            if (spawnPoint == null && targetMinigame.exitDoor != null)
            {
                spawnPoint = targetMinigame.exitDoor.transform;
            }

            SpawnIfDead(spawnPoint);
        }
        else
        {
            Debug.LogWarning(
                "[HandleAllPlayersDead] No active or completed minigame found. Cannot restart/respawn automatically."
            );
        }
    }

    public void SpawnIfDead(Transform spawnPoint = null)
    {
        Debug.Log($"[SpawnIfDead] Called. isPendingRespawn: {isPendingRespawn}");

        if (!isPendingRespawn)
        {
            Debug.Log($"[SpawnIfDead] Not pending respawn, nothing to do");
            // Even if not dead, ensure UI is hidden and cursor locked if we were showing the give up UI
            ShowGiveUpUI(false);
            ResetGiveUpVotes();
            return;
        }

        Debug.Log($"[SpawnIfDead] I am pending respawn, spawning now");
        StartCoroutine(SpawnPlayerWithColliderDelay(spawnPoint));
    }

    public bool IsDead()
    {
        return isPendingRespawn;
    }

    IEnumerator SpawnPlayerWithColliderDelay(Transform spawnPoint = null)
    {
        Debug.Log($"[SpawnPlayerWithColliderDelay] Starting");

        Collider deathCollider = GameObject.Find("DeathDebugCollider")?.GetComponent<Collider>();
        if (deathCollider != null)
        {
            Debug.Log($"[SpawnPlayerWithColliderDelay] DeathDebugCollider disabled");
            deathCollider.enabled = false;
        }

        SpawnPlayer(spawnPoint);

        yield return new WaitForSeconds(2f);

        if (deathCollider != null)
        {
            Debug.Log($"[SpawnPlayerWithColliderDelay] DeathDebugCollider re-enabled");
            deathCollider.enabled = true;
        }
    }

    void SpawnPlayer(Transform spawnPoint = null)
    {
        Debug.Log($"[SpawnPlayer] Spawning player");

        StopSpectating();

        GameManager gm = GameManager.instance;
        GameObject pf = gm.playerPrefab;

        Vector3 position = spawnPoint != null ? spawnPoint.position : new Vector3(0, 0, 0);
        Quaternion rotation = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        Debug.Log($"[SpawnPlayer] PhotonNetwork.Instantiate at position: {position}");
        GameObject player = PhotonNetwork.Instantiate(pf.name, position, rotation);

        Debug.Log($"[SpawnPlayer] Player instantiated: {player.name}");

        PlayerSetup playerSetup = player.GetComponentInChildren<PlayerSetup>();
        if (playerSetup != null && player.GetComponent<PhotonView>().IsMine)
        {
            Debug.Log($"[SpawnPlayer] My player, calling IsLocalPlayer");
            playerSetup.IsLocalPlayer();

            SanityManager sm = player.GetComponent<SanityManager>();
            if (sm == null)
            {
                sm = player.GetComponentInChildren<SanityManager>();
            }

            if (sm != null)
            {
                sm.sanityCounter = 100;
            }
        }
        else
        {
            Debug.LogWarning($"[SpawnPlayer] PlayerSetup not found or not mine");
        }

        isPendingRespawn = false;
        Debug.Log($"[SpawnPlayer] Respawn complete, cleared pending flag");

        UpdateAlivePlayersListAfterSpawn();
    }

    void UpdateAlivePlayersList(int deadActorNumber)
    {
        Debug.Log(
            $"[UpdateAlivePlayersList] Updating list, excluding actorNumber: {deadActorNumber}"
        );

        alivePlayers.Clear();

        PlayerSetup[] allPlayers = FindObjectsByType<PlayerSetup>(FindObjectsSortMode.None);
        Debug.Log($"[UpdateAlivePlayersList] Total PlayerSetups found: {allPlayers.Length}");

        foreach (PlayerSetup ps in allPlayers)
        {
            PhotonView pv = ps.GetComponent<PhotonView>();
            if (pv != null && pv.OwnerActorNr != deadActorNumber)
            {
                alivePlayers.Add(ps.transform.parent.gameObject);
                Debug.Log(
                    $"[UpdateAlivePlayersList] Added alive player: {ps.transform.parent.name}, actorNr: {pv.OwnerActorNr}"
                );
            }
        }

        Debug.Log($"[UpdateAlivePlayersList] Total alive players: {alivePlayers.Count}");
    }

    void UpdateAlivePlayersListAfterSpawn()
    {
        Debug.Log($"[UpdateAlivePlayersListAfterSpawn] Updating full list");

        alivePlayers.Clear();

        PlayerSetup[] allPlayers = FindObjectsByType<PlayerSetup>(FindObjectsSortMode.None);
        Debug.Log($"[UpdateAlivePlayersListAfterSpawn] Total PlayerSetups: {allPlayers.Length}");

        foreach (PlayerSetup ps in allPlayers)
        {
            alivePlayers.Add(ps.transform.parent.gameObject);
            PhotonView pv = ps.GetComponent<PhotonView>();
            Debug.Log(
                $"[UpdateAlivePlayersListAfterSpawn] Added: {ps.transform.parent.name}, actorNr: {pv?.OwnerActorNr}"
            );
        }

        Debug.Log($"[UpdateAlivePlayersListAfterSpawn] Total alive: {alivePlayers.Count}");
    }

    void StartSpectating(int direction)
    {
        Debug.Log($"[StartSpectating] Starting spectate. Alive players: {alivePlayers.Count}");

        if (alivePlayers.Count == 0)
        {
            Debug.LogWarning($"[StartSpectating] No players to spectate");
            UiManager.instance.ActivateDeathUI();
            ShowGiveUpUI(true);
            return;
        }

        UiManager.instance.ActivateDeathUI();
        ShowGiveUpUI(true);

        int spectateIndex = 0;
        if (direction != 0)
        {
            spectateIndex = (spectateIndex + direction) % alivePlayers.Count;
            if (spectateIndex < 0)
                spectateIndex = alivePlayers.Count - 1;
        }

        Debug.Log($"[StartSpectating] Spectating index: {spectateIndex}");

        GameObject player = alivePlayers[spectateIndex];

        Camera cam = player.GetComponentInChildren<Camera>();
        AudioListener listener = player.GetComponentInChildren<AudioListener>();

        if (cam != null)
        {
            cam.enabled = true;
            Debug.Log($"[StartSpectating] Camera activated: {player.name}");
        }
        else
        {
            Debug.LogError($"[StartSpectating] Camera not found in {player.name}");
        }

        if (listener != null)
        {
            listener.enabled = true;
            Debug.Log($"[StartSpectating] AudioListener activated: {player.name}");
        }
        else
        {
            Debug.LogError($"[StartSpectating] AudioListener not found in {player.name}");
        }
    }

    void StopSpectating()
    {
        Debug.Log($"[StopSpectating] Stopping spectate");

        UiManager.instance.DeactivateDeathUI();
        photonView.RPC(nameof(ShowGiveUpUI), RpcTarget.AllBuffered, false);
        ResetGiveUpVotes();

        foreach (var player in alivePlayers)
        {
            if (player == null)
                continue;

            Camera cam = player.GetComponentInChildren<Camera>();
            AudioListener listener = player.GetComponentInChildren<AudioListener>();

            if (cam != null)
                cam.enabled = false;
            if (listener != null)
                listener.enabled = false;
        }

        Debug.Log($"[StopSpectating] All cameras and listeners disabled");
    }

    void OnAttack(InputValue inputValue)
    {
        if (alivePlayers.Count == 0)
            return;
        if (GameManager.instance.gamePaused)
            return;
        if (inputValue.isPressed)
        {
            Debug.Log($"[OnAttack] Changing spectate +1");
            StartSpectating(1);
        }
    }

    void OnAim(InputValue inputValue)
    {
        if (alivePlayers.Count == 0)
            return;
        if (GameManager.instance.gamePaused)
            return;
        if (inputValue.isPressed)
        {
            Debug.Log($"[OnAim] Changing spectate -1");
            StartSpectating(-1);
        }
    }

    // --- GIVE UP SYSTEM ---

    public void VoteGiveUp()
    {
        photonView.RPC(
            nameof(RPC_VoteGiveUp),
            RpcTarget.AllBuffered,
            PhotonNetwork.LocalPlayer.ActorNumber
        );
        // UI update handled by RPC/DeathScreen
    }

    public void CancelVoteGiveUp()
    {
        photonView.RPC(
            nameof(RPC_CancelVoteGiveUp),
            RpcTarget.AllBuffered,
            PhotonNetwork.LocalPlayer.ActorNumber
        );
        // UI update handled by RPC/DeathScreen
    }

    [PunRPC]
    public void RPC_VoteGiveUp(int actorNumber)
    {
        if (!playersGivenUp.Contains(actorNumber))
        {
            playersGivenUp.Add(actorNumber);
        }

        // If it's me, update my UI state
        if (actorNumber == PhotonNetwork.LocalPlayer.ActorNumber && deathScreen != null)
        {
            deathScreen.SetGiveUpState(true);
        }

        UpdateGiveUpUI();
        CheckGiveUpCondition();
    }

    [PunRPC]
    public void RPC_CancelVoteGiveUp(int actorNumber)
    {
        if (playersGivenUp.Contains(actorNumber))
        {
            playersGivenUp.Remove(actorNumber);
            UpdateGiveUpUI();
        }

        // If it's me, update my UI state
        if (actorNumber == PhotonNetwork.LocalPlayer.ActorNumber && deathScreen != null)
        {
            deathScreen.SetGiveUpState(false);
        }
    }

    void UpdateGiveUpUI()
    {
        if (deathScreen != null)
        {
            deathScreen.UpdateGiveUpCount(
                playersGivenUp.Count,
                PhotonNetwork.CurrentRoom.PlayerCount
            );
        }
    }

    void CheckGiveUpCondition()
    {
        if (playersGivenUp.Count >= PhotonNetwork.CurrentRoom.PlayerCount)
        {
            Debug.Log("[DeathManager] All players gave up. Restarting level...");
            HandleAllPlayersDead();

            KillPlayer(PhotonNetwork.LocalPlayer.ActorNumber);
        }
    }

    [PunRPC]
    void ShowGiveUpUI(bool show)
    {
        if (deathScreen != null)
        {
            if (show)
                deathScreen.Show();
            else
                deathScreen.Hide();

            UpdateGiveUpUI();
        }

        // Handle cursor state for alive players
        if (show)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!isPendingRespawn) // Only lock cursor if we are alive (not pending respawn/spectating)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void ResetGiveUpVotes()
    {
        playersGivenUp.Clear();
        UpdateGiveUpUI();
        if (deathScreen != null)
        {
            deathScreen.SetGiveUpState(false);
            deathScreen.Hide();
        }
    }
}
