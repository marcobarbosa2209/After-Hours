using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using AfterHours;
using Photon.Pun;
using Photon.Voice;
using Photon.Voice.PUN;
using Photon.Voice.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public class CharacterPrefabPair
{
    public Character character;
    public GameObject prefab;
}

public enum CharacterType
{
    Yelena,
    Jole,
    Jane,
    Williams,
}

public class GameManager : MonoBehaviour
{
    public static GameManager instance;
    public bool gamePaused { get; private set; }
    public bool isSinglePlayer { get; set; }

    public GameObject playerPrefab;

    [SerializeField]
    Transform spawnPosition;

    public string mainSceneName = "Main Game";
    public string spawnTag = "PlayerSpawn";
    public bool spawnOnLoad = false;

    public Character selectedCharacter;
    public CharacterType selectedCharacterType;
    public List<CharacterPrefabPair> characterPrefabs = new List<CharacterPrefabPair>();

    void Awake()
    {
        Debug.Log("Debugging Death Respawn: GameManager.Awake - Start");
        if (instance == null)
        {
            Debug.Log(
                "Debugging Death Respawn: GameManager.Awake - instance is null, setting instance"
            );
            instance = this;
            Debug.Log("Debugging Death Respawn: GameManager.Awake - DontDestroyOnLoad");
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Debug.Log(
                "Debugging Death Respawn: GameManager.Awake - instance exists, destroying gameObject"
            );
            Destroy(gameObject);
        }

        Debug.Log("Debugging Death Respawn: GameManager.Awake - subscribing to sceneLoaded");
        SceneManager.sceneLoaded += OnSceneLoaded;
        Debug.Log("Debugging Death Respawn: GameManager.Awake - End");
    }

    public void PrepareMultiplayerSpawn()
    {
        Debug.Log("Debugging Death Respawn: GameManager.PrepareMultiplayerSpawn - Start");
        isSinglePlayer = false;
        Debug.Log(
            "Debugging Death Respawn: GameManager.PrepareMultiplayerSpawn - isSinglePlayer set to false"
        );
        spawnOnLoad = true;
        Debug.Log(
            "Debugging Death Respawn: GameManager.PrepareMultiplayerSpawn - spawnOnLoad set to true"
        );
        Debug.Log("Debugging Death Respawn: GameManager.PrepareMultiplayerSpawn - End");
    }

    public void PrepareSingleplayerSpawn()
    {
        Debug.Log("Debugging Death Respawn: GameManager.PrepareSingleplayerSpawn - Start");
        isSinglePlayer = true;
        Debug.Log(
            "Debugging Death Respawn: GameManager.PrepareSingleplayerSpawn - isSinglePlayer set to true"
        );
        spawnOnLoad = true;
        Debug.Log(
            "Debugging Death Respawn: GameManager.PrepareSingleplayerSpawn - spawnOnLoad set to true"
        );
        Debug.Log("Debugging Death Respawn: GameManager.PrepareSingleplayerSpawn - End");
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log(
            $"Debugging Death Respawn: GameManager.OnSceneLoaded - Start. Scene: {scene.name}, Mode: {mode}"
        );
        if (scene.name != mainSceneName)
        {
            Debug.Log(
                $"Debugging Death Respawn: GameManager.OnSceneLoaded - Scene is not {mainSceneName}, returning"
            );
            return;
        }

        Debug.Log($"Debugging Death Respawn: GameManager.OnSceneLoaded - Scene is {mainSceneName}");
        if (!spawnOnLoad)
        {
            Debug.Log(
                "Debugging Death Respawn: GameManager.OnSceneLoaded - spawnOnLoad is false, returning"
            );
            return;
        }

        Debug.Log(
            "Debugging Death Respawn: GameManager.OnSceneLoaded - spawnOnLoad is true, proceeding"
        );

        Transform pos = null;
        if (SpawnManager.instance != null)
        {
            pos = SpawnManager.instance.GetSpawnPoint();
            if (pos != null)
            {
                Debug.Log($"[GameManager] Got spawn position from SpawnManager: {pos}");
            }
        }
        else
        {
            Debug.LogWarning(
                "[GameManager] SpawnManager instance not found! Falling back to tag search."
            );
            var spawn = GameObject.FindWithTag(spawnTag);
            Debug.Log(
                $"Debugging Death Respawn: GameManager.OnSceneLoaded - Found spawn object: {spawn}"
            );
            pos = spawn.transform;
        }

        Debug.Log($"Debugging Death Respawn: GameManager.OnSceneLoaded - Spawn position: {pos}");

        Debug.Log(
            "Debugging Death Respawn: GameManager.OnSceneLoaded - Starting SpawnWhenReady coroutine"
        );
        StartCoroutine(SpawnWhenReady(pos));

        Debug.Log(
            $"Debugging Death Respawn: GameManager.OnSceneLoaded - CurrentRoom Name: {PhotonNetwork.CurrentRoom?.Name}"
        );
        Debug.Log("Debugging Death Respawn: GameManager.OnSceneLoaded - End");
    }

    IEnumerator SpawnWhenReady(Transform spawnPoint)
    {
        Debug.Log("Debugging Death Respawn: GameManager.SpawnWhenReady - Start");
        float timeout = 10f;
        float t0 = Time.time;
        Debug.Log(
            $"Debugging Death Respawn: GameManager.SpawnWhenReady - Timeout: {timeout}, StartTime: {t0}"
        );

        while (
            !(PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom) && Time.time - t0 < timeout
        )
        {
            Debug.Log("[GameManager] esperando Photon ficar ready para spawn...");
            Debug.Log(
                $"Debugging Death Respawn: GameManager.SpawnWhenReady - Waiting for Photon... ConnectedAndReady: {PhotonNetwork.IsConnectedAndReady}, InRoom: {PhotonNetwork.InRoom}, TimeElapsed: {Time.time - t0}"
            );
            yield return null;
        }

        Debug.Log("Debugging Death Respawn: GameManager.SpawnWhenReady - Finished waiting loop");

        if (!(PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom))
        {
            Debug.LogError("[GameManager] Photon nunca ficou ready - abortando spawn.");
            Debug.Log(
                "Debugging Death Respawn: GameManager.SpawnWhenReady - Photon not ready after timeout, aborting"
            );
            yield return null;
        }

        Debug.Log(
            $"Debugging Death Respawn: GameManager.SpawnWhenReady - Instantiating player. Prefab: {selectedCharacter.prefab.name}, Pos: {spawnPoint.position}, Rot: {spawnPoint.rotation}"
        );
        var go = PhotonNetwork.Instantiate(
            selectedCharacter.prefab.name,
            spawnPoint.position,
            spawnPoint.rotation
        );
        Debug.Log("Debugging Death Respawn: GameManager.SpawnWhenReady - Player instantiated");

        playerPrefab = selectedCharacter.prefab;
        Debug.Log("Debugging Death Respawn: GameManager.SpawnWhenReady - playerPrefab updated");

        if (go.GetComponent<PhotonView>().IsMine)
        {
            Debug.Log("Debugging Death Respawn: GameManager.SpawnWhenReady - IsMine is true");
            go.GetComponentInChildren<PlayerSetup>()?.IsLocalPlayer();
            Debug.Log("Debugging Death Respawn: GameManager.SpawnWhenReady - Called IsLocalPlayer");
            Debug.Log(
                $"Debugging Death Respawn: GameManager.SpawnWhenReady - Renamed to {go.name}"
            );
        }
        else
        {
            Debug.Log("Debugging Death Respawn: GameManager.SpawnWhenReady - IsMine is false");
            go.GetComponentInChildren<PlayerSetup>()?.IsRemotePlayer();
            Debug.Log(
                "Debugging Death Respawn: GameManager.SpawnWhenReady - Called IsRemotePlayer"
            );
            go.name = $"RemotePlayer: {go.GetComponent<PhotonView>().Owner.NickName}";
            Debug.Log(
                $"Debugging Death Respawn: GameManager.SpawnWhenReady - Renamed to {go.name}"
            );
        }

        // spawnOnLoad = false;
        // Debug.Log("Debugging Death Respawn: GameManager.SpawnWhenReady - spawnOnLoad set to false");

        Debug.Log(
            $"[GameManager] Player instanciado: {go.name}, PhotonView.IsMine: {go.GetComponent<PhotonView>()?.IsMine}"
        );
        Debug.Log(
            $"[GameManager] Total players na cena: {FindObjectsOfType<PlayerSetup>().Length}"
        );
        Debug.Log("Debugging Death Respawn: GameManager.SpawnWhenReady - End");
    }

    public void TrySpawnPendingNetworkPlayer()
    {
        Debug.Log("Debugging Death Respawn: GameManager.TrySpawnPendingNetworkPlayer - Start");
        if (!spawnOnLoad)
        {
            Debug.Log(
                "Debugging Death Respawn: GameManager.TrySpawnPendingNetworkPlayer - spawnOnLoad is false, returning"
            );
            return;
        }
        if (SceneManager.GetActiveScene().name != mainSceneName)
        {
            Debug.Log(
                $"Debugging Death Respawn: GameManager.TrySpawnPendingNetworkPlayer - Scene is {SceneManager.GetActiveScene().name} (not {mainSceneName}), returning"
            );
            return;
        }
        if (!(PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom))
        {
            Debug.Log(
                "Debugging Death Respawn: GameManager.TrySpawnPendingNetworkPlayer - Photon not ready/in room, returning"
            );
            return;
        }

        Debug.Log(
            "Debugging Death Respawn: GameManager.TrySpawnPendingNetworkPlayer - Conditions met, spawning"
        );
        Transform spawn = SpawnManager.instance.GetSpawnPoint();
        Debug.Log(
            $"Debugging Death Respawn: GameManager.TrySpawnPendingNetworkPlayer - Found spawn: {spawn}"
        );
        StartCoroutine(SpawnWhenReady(spawn));
        Debug.Log("Debugging Death Respawn: GameManager.TrySpawnPendingNetworkPlayer - End");
    }

    public void StartSingleplayerGame()
    {
        Debug.Log("Debugging Death Respawn: GameManager.StartSingleplayerGame - Start");
        isSinglePlayer = true;
        Debug.Log(
            "Debugging Death Respawn: GameManager.StartSingleplayerGame - isSinglePlayer set to true"
        );
        spawnOnLoad = true;
        Debug.Log(
            "Debugging Death Respawn: GameManager.StartSingleplayerGame - spawnOnLoad set to true"
        );

        if (RoomManager.instance != null)
        {
            Debug.Log(
                "Debugging Death Respawn: GameManager.StartSingleplayerGame - RoomManager.instance is not null, calling JoinRoomButtonPressed"
            );
            RoomManager.instance.JoinRoomButtonPressed();
        }
        else
        {
            Debug.Log(
                "Debugging Death Respawn: GameManager.StartSingleplayerGame - RoomManager.instance is null"
            );
        }
        Debug.Log("Debugging Death Respawn: GameManager.StartSingleplayerGame - End");
    }

    public void StartMultiplayerGame()
    {
        Debug.Log("Debugging Death Respawn: GameManager.StartMultiplayerGame - Start");
        if (RoomManager.instance != null)
        {
            Debug.Log(
                "Debugging Death Respawn: GameManager.StartMultiplayerGame - RoomManager.instance is not null, calling JoinRoomButtonPressed"
            );
            RoomManager.instance.JoinRoomButtonPressed();
        }
        else
        {
            Debug.LogError("[GameManager] RoomManager.instance is null.");
            Debug.Log(
                "Debugging Death Respawn: GameManager.StartMultiplayerGame - RoomManager.instance is null"
            );
        }
        Debug.Log("Debugging Death Respawn: GameManager.StartMultiplayerGame - End");
    }

    public void SetPaused(bool paused)
    {
        Debug.Log($"Debugging Death Respawn: GameManager.SetPaused - Start. Paused: {paused}");
        gamePaused = paused;
        Debug.Log("Debugging Death Respawn: GameManager.SetPaused - End");
    }

    public void PauseGame()
    {
        Debug.Log("Debugging Death Respawn: GameManager.PauseGame - Start");
        SetPaused(!gamePaused);
        Debug.Log("Debugging Death Respawn: GameManager.PauseGame - End");
    }

    public void TitleScreen()
    {
        Destroy(FindFirstObjectByType<PunVoiceClient>()?.gameObject);

        Debug.Log("Debugging Death Respawn: GameManager.TitleScreen - Start");
        gamePaused = false;
        Debug.Log("Debugging Death Respawn: GameManager.TitleScreen - gamePaused set to false");
        isSinglePlayer = false;
        Debug.Log("Debugging Death Respawn: GameManager.TitleScreen - isSinglePlayer set to false");

        Time.timeScale = 1;
        Debug.Log("Debugging Death Respawn: GameManager.TitleScreen - Time.timeScale set to 1");

        Debug.Log("Debugging Death Respawn: GameManager.TitleScreen - Leaving Room");
        PhotonNetwork.LeaveRoom();
        Debug.Log("Debugging Death Respawn: GameManager.TitleScreen - Leaving Lobby");
        PhotonNetwork.LeaveLobby();
        Debug.Log("Debugging Death Respawn: GameManager.TitleScreen - Loading Lobby Scene");
        SceneManager.LoadScene("Lobby");
        Debug.Log("Debugging Death Respawn: GameManager.TitleScreen - End");
    }
}
