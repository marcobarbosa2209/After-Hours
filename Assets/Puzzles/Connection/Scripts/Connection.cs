using Photon.Pun;

public class Connection : Minigame
{
    [PunRPC]
    protected override void StartMinigameRPC()
    {
        base.StartMinigameRPC();

        CompleteMinigame();
    }

    [PunRPC]
    public override void RestartLevel()
    {
        base.RestartLevel();

        CompleteMinigame();
    }

    [PunRPC]
    protected override void CompleteMinigameRPC()
    {
        base.CompleteMinigameRPC();

        nextMinigame.ToggleLights(true);
    }
}
