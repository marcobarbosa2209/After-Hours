using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class SpawnManager : MonoBehaviourPun
{
    public static SpawnManager instance;

    [SerializeField]
    private List<Transform> spawnPoints = new List<Transform>();

    private void Awake()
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

    public Transform GetSpawnPoint()
    {
        if (spawnPoints.Count == 0)
        {
            Debug.LogError("[SpawnManager] No spawn points available!");
            return transform; // Return self as fallback
        }

        // Pick a random index
        int index = Random.Range(0, spawnPoints.Count);
        Transform selectedPoint = spawnPoints[index];

        // Remove it for everyone so no one else picks it
        photonView.RPC(nameof(RemoveSpawnPointRPC), RpcTarget.AllBuffered, index);

        return selectedPoint;
    }

    [PunRPC]
    private void RemoveSpawnPointRPC(int index)
    {
        if (index >= 0 && index < spawnPoints.Count)
        {
            Debug.Log(
                $"[SpawnManager] Removing spawn point at index {index}. Remaining: {spawnPoints.Count - 1}"
            );
            spawnPoints.RemoveAt(index);
        }
    }
}
