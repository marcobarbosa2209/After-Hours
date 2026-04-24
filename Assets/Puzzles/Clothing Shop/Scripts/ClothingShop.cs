using System.Collections;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class ClothingShop : Minigame
{
    [Space(16)]
    [Header("--- CLOTHING SHOP SPECIFIC ---")]
    public Register registerScript;
    public ComputerInteract computerScript;

    [Header("--- AUDIO ---")]
    [SerializeField, Range(0f, 1f)]
    private float defaultDialogueVolume = 0.60f;

    [SerializeField, Range(0f, 1f)]
    private float joleDialogueVolume = 0.20f;

    public AudioClip janeEmptyMall;
    public AudioClip yelenaSomethingFeelsOff_V1;

    public AudioClip testingUs;
    public AudioClip yelenaLooksLikeIt_V2;

    private bool hasPlayedIntroDialogue = false;
    private bool hasPlayedCompletionDialogue = false;

    protected override void Start()
    {
        base.Start();

        OnMinigameStarted += () => photonView.RPC(nameof(ActivateRegister), RpcTarget.AllBuffered);

        ToggleLights(true);
    }

    [PunRPC]
    private void ActivateRegister()
    {
        registerScript.enabled = true;
        computerScript.enabled = true;
    }

    protected override void OnItemsRespawned()
    {
        base.OnItemsRespawned();
        registerScript?.ResetRegister();
    }

    [PunRPC]
    protected override void StartMinigameRPC()
    {
        base.StartMinigameRPC();

        if (hasPlayedIntroDialogue)
            return;

        hasPlayedIntroDialogue = true;
        StartCoroutine(StartMinigameAudioSequence());
    }

    IEnumerator StartMinigameAudioSequence()
    {
        bool janePlayed = PlaySound(janeEmptyMall, CharacterType.Jane);
        if (!janePlayed)
            yield break;

        yield return new WaitForSeconds(janeEmptyMall.length);

        bool yelenaPlayed = PlaySound(yelenaSomethingFeelsOff_V1, CharacterType.Yelena);
        if (!yelenaPlayed)
            yield break;

        yield return new WaitForSeconds(yelenaSomethingFeelsOff_V1.length);
    }

    [PunRPC]
    protected override void CompleteMinigameRPC()
    {
        base.CompleteMinigameRPC();

        if (hasPlayedCompletionDialogue)
            return;

        hasPlayedCompletionDialogue = true;
        StartCoroutine(CompleteMinigameAudioSequence());
    }

    IEnumerator CompleteMinigameAudioSequence()
    {
        bool jolePlayed = PlaySound(testingUs, CharacterType.Jole);
        if (!jolePlayed)
            yield break;

        yield return new WaitForSeconds(testingUs.length);

        bool yelenaPlayed = PlaySound(yelenaLooksLikeIt_V2, CharacterType.Yelena);
        if (!yelenaPlayed)
            yield break;

        yield return new WaitForSeconds(yelenaLooksLikeIt_V2.length);
    }

    AudioSource GetCharacterAudio(CharacterType character)
    {
        PlayerSetup player = FindObjectsOfType<PlayerSetup>()
            .FirstOrDefault(p => p.character == character);

        return player != null ? player.GetComponentInChildren<AudioSource>() : null;
    }

    float GetDialogueVolume(CharacterType character)
    {
        return character == CharacterType.Jole ? joleDialogueVolume : defaultDialogueVolume;
    }

    bool PlaySound(AudioClip clip, CharacterType character)
    {
        AudioSource source = GetCharacterAudio(character);

        if (source == null || clip == null)
            return false;

        source.PlayOneShot(clip, GetDialogueVolume(character));
        return true;
    }
}
