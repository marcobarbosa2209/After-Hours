using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class Pharmacy : Minigame
{
    [Header("--- PHARMACY SPECIFIC ---")]
    [SerializeField]
    private GameObject speaker;

    [SerializeField]
    private AudioSource audioSource;

    [SerializeField]
    private AudioClip morseCodeClip;

    [Header("Narrative Audio")]
    [SerializeField]
    private AudioClip yelenaEnterClip;

    [SerializeField]
    private AudioClip williamsEnterClip;

    [SerializeField]
    private AudioClip yelenaVentClip;

    [SerializeField]
    private AudioClip janeVentClip;

    [SerializeField]
    private AudioClip williamsVentClip;

    [SerializeField]
    private AudioClip williamsCompletionClip;

    [SerializeField]
    private AudioClip tunnelOpenSound;

    [Header("Volume Settings")]
    [SerializeField, Range(0f, 1f)]
    private float defaultVolume = 0.8f;

    [SerializeField, Range(0f, 1f)]
    private float joleVolume = 0.2f;

    [Space(8)]
    [SerializeField]
    private PharmacyComputer pharmacyComputer;

    [SerializeField]
    private GameObject tunnelDoor;

    [SerializeField]
    private PharmacySafe pharmacySafe;

    [SerializeField]
    private GameObject safeDoor;

    [SerializeField]
    private BoxCollider tunnelCollider;

    [SerializeField]
    private List<ItemPickupable> safeItems;

    [SerializeField]
    private PharmacyKeypad pharmacyKeypad;

    private Coroutine narrativeCoroutine;

    protected override void Start()
    {
        base.Start();

        // Setup audio source
        if (!audioSource)
        {
            if (!speaker)
                speaker = GetComponentInChildren<AudioSource>()?.gameObject;

            audioSource = speaker?.GetComponent<AudioSource>();

            if (!audioSource)
                Debug.LogError($"[{minigameName}] Audio source missing!");
        }

        if (audioSource)
        {
            audioSource.clip = morseCodeClip;
            audioSource.loop = true;
        }

        // Subscriptions
        pharmacyComputer.OnComputerActivated += () =>
        {
            photonView.RPC(nameof(TogglePlay), RpcTarget.AllBuffered, false);
            photonView.RPC(nameof(OpenTunnel), RpcTarget.AllBuffered);
        };

        pharmacySafe.OnSafeActivated += () =>
            photonView.RPC(nameof(OpenSafe), RpcTarget.AllBuffered);
    }

    [PunRPC]
    protected override void StartMinigameRPC()
    {
        base.StartMinigameRPC();
        TogglePlay(true);

        narrativeCoroutine = StartCoroutine(EnterNarrativeSequence());
    }

    IEnumerator EnterNarrativeSequence()
    {
        if (!PlaySound(yelenaEnterClip, CharacterType.Yelena))
            yield break;
        yield return new WaitForSeconds(yelenaEnterClip.length);

        if (!PlaySound(williamsEnterClip, CharacterType.Williams))
            yield break;
        yield return new WaitForSeconds(williamsEnterClip.length);
    }

    [PunRPC]
    private void TogglePlay(bool play)
    {
        if (!audioSource)
            return;
        audioSource.mute = !play;
        if (play && !audioSource.isPlaying)
            audioSource.Play();
    }

    [PunRPC]
    public void OpenTunnel()
    {
        tunnelDoor.GetComponent<Animator>()?.SetTrigger("OpenTunnel");
        TogglePlay(false);

        if (tunnelCollider != null)
        {
            var tunnelAudio = tunnelCollider.GetComponent<AudioSource>();
            if (tunnelAudio == null)
                tunnelAudio = tunnelCollider.gameObject.AddComponent<AudioSource>();

            if (tunnelOpenSound != null)
                tunnelAudio.PlayOneShot(tunnelOpenSound);
        }

        if (GameManager.instance.selectedCharacterType == CharacterType.Jole)
            tunnelCollider.enabled = false;

        if (narrativeCoroutine != null)
            StopCoroutine(narrativeCoroutine);
        narrativeCoroutine = StartCoroutine(JoleVentNarrative());
    }

    IEnumerator JoleVentNarrative()
    {
        if (!PlaySound(yelenaVentClip, CharacterType.Yelena))
            yield break;
        yield return new WaitForSeconds(yelenaVentClip.length);

        if (!PlaySound(janeVentClip, CharacterType.Jane))
            yield break;
        yield return new WaitForSeconds(janeVentClip.length);

        if (!PlaySound(williamsVentClip, CharacterType.Williams))
            yield break;
        yield return new WaitForSeconds(williamsVentClip.length);
    }

    [PunRPC]
    public void OpenSafe()
    {
        safeDoor.GetComponent<Animator>()?.SetTrigger("OpenSafe");

        foreach (var item in safeItems)
            item?.gameObject.SetActive(true);

        pharmacyKeypad?.EnableKeypad();
    }

    [PunRPC]
    protected override void CompleteMinigameRPC()
    {
        base.CompleteMinigameRPC();
        narrativeCoroutine = StartCoroutine(CompletionNarrative());
    }

    IEnumerator CompletionNarrative()
    {
        if (!PlaySound(williamsCompletionClip, CharacterType.Williams))
            yield break;
        yield return new WaitForSeconds(williamsCompletionClip.length);
    }

    private AudioSource GetCharacterAudio(CharacterType character)
    {
        PlayerSetup player = FindObjectsOfType<PlayerSetup>()
            .FirstOrDefault(p => p.character == character);

        return player?.GetComponentInChildren<AudioSource>();
    }

    private bool PlaySound(AudioClip clip, CharacterType character)
    {
        if (clip == null)
            return false;

        AudioSource source = GetCharacterAudio(character);
        if (source == null)
            return false;

        float volume = (character == CharacterType.Jole) ? joleVolume : defaultVolume;
        source.PlayOneShot(clip, volume);
        return true;
    }

    [PunRPC]
    public override void RestartLevel()
    {
        base.RestartLevel();

        TogglePlay(true);
        pharmacyComputer.ToggleComputerComponents(true);

        Animator tunnelDoorAnimator = tunnelDoor.GetComponent<Animator>();
        tunnelDoorAnimator.Rebind();
        tunnelDoorAnimator.Update(0f);
        tunnelCollider.enabled = true;

        Animator safeDoorAnimator = safeDoor.GetComponent<Animator>();
        safeDoorAnimator.Rebind();
        safeDoorAnimator.Update(0f);

        pharmacySafe.ToggleComponents(true);
        pharmacyKeypad?.DisableKeypad();
    }
}
