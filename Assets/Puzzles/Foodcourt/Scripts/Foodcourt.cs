using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class Foodcourt : Minigame
{
    [Space(16)]
    [Header("--- FOODCOURT SPECIFIC ---")]
    [Header("Food Trays")]
    [Tooltip("Assign all 4 food trays in order: Yelena, Joel, Williams, Jane")]
    public List<FoodTrayInteractable> foodTrays = new List<FoodTrayInteractable>();

    [Header("Audio (SFX)")]
    [SerializeField]
    private AudioSource audioSource;

    [SerializeField]
    private AudioClip wrongItemClip;

    [SerializeField]
    private AudioClip notLikeUsClip;

    [SerializeField]
    private AudioClip dinnerServedClip;

    [Header("Narrative Audio")]
    [SerializeField]
    private AudioClip janeFoodcourtStart;

    [SerializeField]
    private AudioClip yelenaFoodcourtStart;

    [SerializeField]
    private AudioClip williamsFoodcourtEnd;

    [Header("Table Proximity")]
    [Tooltip("Trigger collider around the table to detect when all players are nearby")]
    public ColliderEvents tableProximityTrigger;

    [SerializeField]
    private MinigameLight tableLight;

    private HashSet<GameObject> playersNearTable = new HashSet<GameObject>();

    protected override void Start()
    {
        base.Start();

        if (foodTrays.Count == 0)
        {
            Debug.LogError($"[{minigameName.ToUpper()}] Food trays not assigned!");
        }
        else
        {
            foreach (var tray in foodTrays)
            {
                tray.OnItemPlaced += OnItemPlacedOnTray;
            }
        }

        if (tableProximityTrigger != null)
        {
            tableProximityTrigger.onTriggerEnter += OnPlayerEnteredTableArea;
            tableProximityTrigger.onTriggerExit += OnPlayerLeftTableArea;
        }

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    [PunRPC]
    protected override void StartMinigameRPC()
    {
        base.StartMinigameRPC();

        ToggleLights(false);

        tableLight.TurnOn();

        StartCoroutine(StartMinigameAudioSequence());
    }

    IEnumerator StartMinigameAudioSequence()
    {
        AudioSource janeAudio = GetCharacterAudio(CharacterType.Jane);
        AudioSource yelenaAudio = GetCharacterAudio(CharacterType.Yelena);

        if (janeAudio == null)
            yield break;

        yield return StartCoroutine(PlaySoundAndWait(janeFoodcourtStart, CharacterType.Jane));

        if (yelenaAudio != null)
        {
            yield return StartCoroutine(
                PlaySoundAndWait(yelenaFoodcourtStart, CharacterType.Yelena)
            );
        }
    }

    [PunRPC]
    protected override void CompleteMinigameRPC()
    {
        base.CompleteMinigameRPC();
        StartCoroutine(CompleteMinigameAudioSequence());
    }

    IEnumerator CompleteMinigameAudioSequence()
    {
        ToggleLights(false);
        tableLight.TurnOff();
        nextMinigame.ToggleLights(true);
        nextMinigame.minigameZone.SetZoneState(ZoneStatus.Completed);

        var ikeaDoor = FindFirstObjectByType<IkeaDoor>();
        if (ikeaDoor != null)
        {
            ikeaDoor.enabled = true;
        }
        else
        {
            Debug.LogError($"[{minigameName.ToUpper()}] Ikea door not found!");
        }

        audioSource.PlayOneShot(dinnerServedClip);
        yield return new WaitForSeconds(dinnerServedClip.length);

        AudioSource williamsAudio = GetCharacterAudio(CharacterType.Williams);

        if (williamsAudio != null)
        {
            yield return StartCoroutine(
                PlaySoundAndWait(williamsFoodcourtEnd, CharacterType.Williams)
            );
        }
        else
        {
            yield return new WaitForSeconds(3f);
        }
    }

    void OnItemPlacedOnTray(Item item, bool isCorrect)
    {
        if (minigameZone.zoneState == ZoneStatus.Completed)
            return;

        if (!isCorrect)
        {
            bool isRequiredItem = foodTrays.Any(tray => tray != null && tray.requiredItem == item);

            PlayAudio(isRequiredItem ? wrongItemClip : notLikeUsClip);
        }
        else
        {
            CheckPuzzleCompletion();
        }
    }

    void OnPlayerEnteredTableArea(GameObject player)
    {
        if (!player.CompareTag("Player"))
            return;

        playersNearTable.Add(player);
        CheckPuzzleCompletion();
    }

    void OnPlayerLeftTableArea(GameObject player)
    {
        if (player.CompareTag("Player"))
        {
            playersNearTable.Remove(player);
        }
    }

    void CheckPuzzleCompletion()
    {
        if (minigameZone.zoneState == ZoneStatus.Completed)
            return;

        bool allTraysCorrect = foodTrays.All(tray => tray != null && tray.hasCorrectItem);

        if (!allTraysCorrect)
            return;

        CompleteMinigame();
    }

    void PlayAudio(AudioClip clip)
    {
        if (audioSource == null || clip == null)
            return;

        audioSource.PlayOneShot(clip);
    }

    AudioSource GetCharacterAudio(CharacterType character)
    {
        PlayerSetup player = FindObjectsOfType<PlayerSetup>()
            .FirstOrDefault(p => p.character == character);

        return player != null ? player.GetComponentInChildren<AudioSource>() : null;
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
    public override void RestartLevel()
    {
        base.RestartLevel();

        foreach (var tray in foodTrays)
        {
            tray.RPC_ClearTrayState();
        }
    }
}
