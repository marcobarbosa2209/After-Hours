using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class TechShop : Minigame
{
    [Header("--- TECH SHOP SPECIFIC ---")]
    [SerializeField]
    private Dispenser dispenserScript;

    [SerializeField]
    private GameObject dispenserKey;

    [SerializeField]
    private TechShopRegister registerScript;

    [SerializeField]
    private GameObject screwdriverItem;

    [SerializeField]
    private TechShopVent vent;
    public GameObject keypadObject;

    private List<Collider> keypadObjectColliders;

    private string dispenserKeyName;
    private string screwdriverItemName;

    [SerializeField]
    private Vector3 initialScrewdriverLocalPosition;

    [SerializeField]
    private Quaternion initialScrewdriverLocalRotation;

    [Header("Narrative Audio")]
    [SerializeField]
    private AudioClip joleEnterClip;

    [SerializeField]
    private AudioClip yelenaEnterClip;

    [SerializeField]
    private AudioClip joleEnterReplyClip;

    [SerializeField]
    private AudioClip joleVentClip;

    [Header("Dialogue Volume")]
    [SerializeField, Range(0f, 1f)]
    private float defaultDialogueVolume = 0.8f;

    [SerializeField, Range(0f, 1f)]
    private float joleDialogueVolume = 0.2f;

    private bool hasPlayedEnterDialogue = false;
    private bool ventDialoguePlayed = false;

    protected override void Start()
    {
        base.Start();

        if (dispenserKey != null)
            dispenserKeyName = dispenserKey.name;
        if (registerScript == null)
            registerScript = FindFirstObjectByType<TechShopRegister>();

        if (screwdriverItem == null)
        {
            foreach (var item in roomItems)
            {
                if (item.name.Contains("Screwdriver"))
                {
                    screwdriverItem = item.gameObject;
                    break;
                }
            }
        }

        registerScript.GetComponent<Interactive>().enabled = false;

        if (screwdriverItem != null)
        {
            screwdriverItemName = screwdriverItem.name;
            initialScrewdriverLocalPosition = screwdriverItem.transform.localPosition;
            initialScrewdriverLocalRotation = screwdriverItem.transform.localRotation;

            dispenserScript.ToggleDispenser(true);
            dispenserScript.OnDispenserFinished += () =>
                photonView.RPC(nameof(SpawnKeyAtDispenser), RpcTarget.AllBuffered);

            dispenserKey?.SetActive(false);
            screwdriverItem?.SetActive(false);
        }

        keypadObjectColliders = keypadObject.GetComponents<Collider>().ToList();
        ToggleKeypadColliders(false);

        vent.OnVentOpened += () => photonView.RPC(nameof(ActivateKeypad), RpcTarget.AllBuffered);
        registerScript.OnRegisterOpen += () =>
        {
            vent.GetComponent<Interactive>().enabled = true;
            vent.interactionTrigger.enabled = true;
        };
    }

    private void ToggleKeypadColliders(bool on)
    {
        foreach (Collider collider in keypadObjectColliders)
            if (collider.isTrigger)
                collider.enabled = on;
    }

    public override void StartMinigame()
    {
        base.StartMinigame();

        if (!hasPlayedEnterDialogue)
        {
            hasPlayedEnterDialogue = true;
            StartCoroutine(EnterNarrativeSequence());
        }
    }

    IEnumerator EnterNarrativeSequence()
    {
        // Play Jole entry
        if (!PlaySound(joleEnterClip, CharacterType.Jole))
            yield break;
        yield return new WaitForSeconds(joleEnterClip.length);

        // Play Yelena response
        if (!PlaySound(yelenaEnterClip, CharacterType.Yelena))
            yield break;
        yield return new WaitForSeconds(yelenaEnterClip.length);

        // Play Jole reply
        if (!PlaySound(joleEnterReplyClip, CharacterType.Jole))
            yield break;
        yield return new WaitForSeconds(joleEnterReplyClip.length);
    }

    public void OnVentInteraction()
    {
        if (ventDialoguePlayed)
            return;
        ventDialoguePlayed = true;

        StartCoroutine(PlayVentAudio());
    }

    private IEnumerator PlayVentAudio()
    {
        if (!PlaySound(joleVentClip, CharacterType.Jole))
            yield break;
        yield return new WaitForSeconds(joleVentClip.length);
    }

    private AudioSource GetCharacterAudio(CharacterType character)
    {
        PlayerSetup player = FindObjectsOfType<PlayerSetup>()
            .FirstOrDefault(p => p.character == character);

        return player?.GetComponentInChildren<AudioSource>();
    }

    private float GetDialogueVolume(CharacterType character)
    {
        return character == CharacterType.Jole ? joleDialogueVolume : defaultDialogueVolume;
    }

    private bool PlaySound(AudioClip clip, CharacterType character)
    {
        if (clip == null)
            return false;

        AudioSource source = GetCharacterAudio(character);
        if (source == null)
            return false;

        source.PlayOneShot(clip, GetDialogueVolume(character));
        return true;
    }

    [PunRPC]
    public void SpawnKeyAtDispenser()
    {
        dispenserKey?.SetActive(true);
        registerScript.GetComponent<Interactive>().enabled = true;
    }

    [PunRPC]
    public void ActivateKeypad()
    {
        ToggleKeypadColliders(true);
    }

    protected override void OnItemsRespawned()
    {
        base.OnItemsRespawned();

        vent?.ResetVent();

        foreach (var item in roomItems)
        {
            if (!string.IsNullOrEmpty(dispenserKeyName) && item.name.Contains(dispenserKeyName))
            {
                dispenserKey = item.gameObject;
                dispenserKey.SetActive(false);
            }

            if (
                !string.IsNullOrEmpty(screwdriverItemName)
                && item.name.Contains(screwdriverItemName)
            )
            {
                screwdriverItem = item.gameObject;
                screwdriverItem.SetActive(false);
                screwdriverItem.transform.localPosition = initialScrewdriverLocalPosition;
                screwdriverItem.transform.localRotation = initialScrewdriverLocalRotation;
            }
        }

        dispenserScript?.ResetDispenser();
        dispenserScript?.ToggleDispenser(true);

        registerScript?.ResetRegister();
        if (screwdriverItem != null)
            registerScript?.SetScrewdriver(screwdriverItem);

        registerScript.GetComponent<Interactive>().enabled = false;

        UniqueItemManager.instance?.ResetUniqueItem("Screwdriver");
        FindFirstObjectByType<ScrewdriverAbility>()?.DisableScrewdriver();
        FindFirstObjectByType<TechShopKeypad>()?.ResetKeypad();

        vent.GetComponent<Interactive>().enabled = false;
        vent.interactionTrigger.enabled = false;

        // Reset vent dialogue so player can retry vent if needed
        ventDialoguePlayed = false;
    }
}
