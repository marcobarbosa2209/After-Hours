using System.Collections;
using System.Linq;
using AfterHours;
using Photon.Pun;
using UnityEngine;

public class Storage : Minigame
{
    [Header("--- STORAGE SPECIFIC ---")]
    [SerializeField]
    private AudioClip williamsStartClip;

    [SerializeField]
    private AudioClip yelenaStartClip;

    [SerializeField]
    private WaterController waterController;

    private Coroutine narrativeCoroutine;

    protected override void Start()
    {
        base.Start();
        if (waterController != null)
        {
            waterController.OnWaterFull += HandleWaterFull;
        }
    }

    private void OnDestroy()
    {
        if (waterController != null)
        {
            waterController.OnWaterFull -= HandleWaterFull;
        }
    }

    private void HandleWaterFull()
    {
        // water reached top, kill my character
        if (InputHandler.instance != null && InputHandler.instance.playerController != null)
        {
            DeathManager.instance.KillPlayer(
                InputHandler.instance.playerController.GetComponent<PhotonView>().OwnerActorNr
            );
        }
    }

    [PunRPC]
    protected override void StartMinigameRPC()
    {
        base.StartMinigameRPC();

        narrativeCoroutine = StartCoroutine(StartNarrative());

        if (waterController != null)
            waterController.StartWaterRise();

        if (GameManager.instance.selectedCharacterType != CharacterType.Williams)
            InputHandler
                .instance.playerController.GetComponent<PlayerSetup>()
                .playerLight.TurnOff();

        ToggleLights(false);
    }

    IEnumerator StartNarrative()
    {
        AudioSource williamsAudio = GetCharacterAudio(CharacterType.Williams);
        AudioSource yelenaAudio = GetCharacterAudio(CharacterType.Yelena);

        if (williamsAudio != null)
            yield return StartCoroutine(
                PlaySoundAndWait(williamsStartClip, CharacterType.Williams)
            );

        if (yelenaAudio != null)
            yield return StartCoroutine(PlaySoundAndWait(yelenaStartClip, CharacterType.Yelena));
    }

    public void ActivateDoor()
    {
        CompleteMinigame();
    }

    AudioSource GetCharacterAudio(CharacterType character)
    {
        PlayerSetup player = FindObjectsOfType<PlayerSetup>()
            .FirstOrDefault(p => p.character == character);

        return player?.GetComponentInChildren<AudioSource>();
    }

    IEnumerator PlaySoundAndWait(AudioClip clip, CharacterType character)
    {
        AudioSource source = GetCharacterAudio(character);
        if (source == null || clip == null)
            yield break;

        source.clip = clip;
        source.Play();

        yield return new WaitForSeconds(clip.length);
    }

    [PunRPC]
    protected override void CompleteMinigameRPC()
    {
        base.CompleteMinigameRPC();

        if (waterController != null)
            waterController.ResetWaterLevel();

        if (GameManager.instance.selectedCharacterType != CharacterType.Williams)
            InputHandler.instance.playerController.GetComponent<PlayerSetup>().playerLight.TurnOn();
    }

    [PunRPC]
    public override void RestartLevel()
    {
        base.RestartLevel();

        if (waterController != null)
            waterController.ResetWaterLevel();
    }
}
