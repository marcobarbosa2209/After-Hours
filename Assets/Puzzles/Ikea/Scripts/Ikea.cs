using Photon.Pun;
using UnityEngine;

public class Ikea : Minigame
{
    [Space(16)]
    [Header("--- IKEA SPECIFIC ---")]
    public IkeaDoor ikeaDoor;

    protected override void Start()
    {
        base.Start();

        if (ikeaDoor != null)
        {
            ikeaDoor.OnDoorOpen += CompleteMinigame;
        }

        minigameZone.OnZoneStateChanged += OnZoneStateChanged;
    }

    private void Update()
    {
        Debug.Log($"[{minigameName.ToUpper()}] Ikea door enabled: {ikeaDoor.enabled}");
    }

    [PunRPC]
    protected override void StartMinigameRPC()
    {
        base.StartMinigameRPC();

        ikeaDoor.enabled = true;
        Debug.Log($"[{minigameName.ToUpper()}] Ikea door enabled!");
    }

    void OnZoneStateChanged(ZoneStatus newState)
    {
        if (newState == ZoneStatus.Completed)
        {
            Debug.Log($"[{minigameName.ToUpper()}] Ikea door disabled");

            if (nextMinigame)
            {
                nextMinigame.StartMinigame();
            }
        }
    }

    [PunRPC]
    protected override void CompleteMinigameRPC()
    {
        base.CompleteMinigameRPC();

        nextMinigame.minigameZone.SetZoneState(ZoneStatus.InProgress);
    }
}
