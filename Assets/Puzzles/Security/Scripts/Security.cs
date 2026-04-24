using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

[Serializable]
public class CameraPair
{
    public Camera camera;
    public GameObject gameObject;
}

public class Security : Minigame
{
    [Space(16)]
    [Header("--- SECURITY SPECIFIC ---")]
    [SerializeField]
    private GameObject endGameUI;

    [SerializeField]
    private SecurityDoorInteractable securityDoor;

    [SerializeField]
    private List<CameraPair> securityCamPairs;

    [Header("Narrative Audio")]
    [SerializeField]
    private AudioClip joleStartClip;

    private Coroutine cameraCoroutine;
    private Coroutine narrativeCoroutine;

    protected override void Start()
    {
        base.Start();
        securityDoor.OnDoorUsed += CompleteMinigame;
    }

    [PunRPC]
    protected override void StartMinigameRPC()
    {
        base.StartMinigameRPC();

        Debug.Log($"[{minigameName.ToUpper()}] Starting Security Minigame RPC");

        // Start camera sequence
        cameraCoroutine = StartCoroutine(SecurityCamRoutine());

        narrativeCoroutine = StartCoroutine(StartNarrative());

        ToggleLights(true);
    }

    IEnumerator StartNarrative()
    {
        yield return StartCoroutine(PlaySoundAndWait(joleStartClip, CharacterType.Jole));
    }

    [PunRPC]
    protected override void CompleteMinigameRPC()
    {
        base.CompleteMinigameRPC();

        // Stop camera coroutine safely
        if (cameraCoroutine != null)
            StopCoroutine(cameraCoroutine);

        // Disable all cameras
        foreach (var pair in securityCamPairs)
        {
            pair.camera.gameObject.SetActive(false);
            pair.gameObject.SetActive(false);
        }

        GameManager.instance.SetPaused(true);

        CutsceneManager.instance.PlayEndCutscene();

        Destroy(GameObject.Find("UI Toolkit"));
    }

    IEnumerator SecurityCamRoutine()
    {
        while (true)
        {
            foreach (var pair in securityCamPairs)
            {
                pair.camera.gameObject.SetActive(true);
                pair.gameObject.SetActive(true);

                yield return new WaitForSeconds(12f);

                pair.camera.gameObject.SetActive(false);
                pair.gameObject.SetActive(false);
            }
        }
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
}
