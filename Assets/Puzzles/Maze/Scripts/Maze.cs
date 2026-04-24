using System.Collections.Generic;
using AfterHours;
using Photon.Pun;
using UnityEngine;

public class Maze : Minigame
{
    [Space(16)]
    [Header("--- MAZE SPECIFIC ---")]
    [SerializeField]
    List<Transform> originalSpawnPoints;

    [SerializeField]
    List<Transform> playerSpawnPoints;

    [SerializeField]
    GameObject trapdoor;

    [SerializeField]
    MazeKeypad mazeKeypad;

    protected override void Start()
    {
        base.Start();

        mazeKeypad.OnComplete += CompleteMinigame;

        playerSpawnPoints = new List<Transform>(originalSpawnPoints);
    }

    [PunRPC]
    protected override void StartMinigameRPC()
    {
        base.StartMinigameRPC();

        FindSpawnPlayerForLocalPlayer();
    }

    [PunRPC]
    protected override void CompleteMinigameRPC()
    {
        base.CompleteMinigameRPC();

        trapdoor.GetComponent<Animator>().SetTrigger("Open");

        ToggleLights(false);

        nextMinigame.StartMinigame();

        nextMinigame.minigameZone.SetZoneState(ZoneStatus.InProgress);
    }

    [PunRPC]
    public override void RestartLevel()
    {
        base.RestartLevel();

        playerSpawnPoints = new List<Transform>(originalSpawnPoints);

        StartCoroutine(SpawnPlayerWithDelay());
    }

    private System.Collections.IEnumerator SpawnPlayerWithDelay()
    {
        yield return new WaitForSeconds(0.3f);

        // FindSpawnPlayerForLocalPlayer();
    }

    public void FindSpawnPlayerForLocalPlayer()
    {
        if (playerSpawnPoints.Count == 0)
        {
            return;
        }

        int randomIndex = Random.Range(0, playerSpawnPoints.Count);

        Transform spawnPoint = playerSpawnPoints[randomIndex];

        var player = InputHandler.instance.playerController;
        if (player != null)
        {
            player.transform.position = spawnPoint.position;
        }
        else
        {
            Debug.LogWarning("[MAZE] Could not find FPController to spawn player.");
        }

        playerSpawnPoints.RemoveAt(randomIndex);
    }
}
