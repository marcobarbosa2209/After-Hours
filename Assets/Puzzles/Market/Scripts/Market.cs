using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class Market : Minigame
{
    [Header("--- MARKET SPECIFIC ---")]
    [SerializeField] private GameObject marketSpeaker;

    [Header("Market Audio")]
    [SerializeField] private AudioClip freshProductsClip;
    [SerializeField] private AudioClip marketAnnouncementClip;

    [Header("Narrative Audio")]
    [SerializeField] private AudioClip janeAfterPuzzleClip;
    [SerializeField] private AudioClip williamsAfterPuzzleClip;
    [SerializeField] private AudioClip joleCompletionClip;

    [SerializeField] private MarketShoppingCart marketShoppingCart;

    [Header("Volume Settings")]
    [SerializeField, Range(0f, 1f)] private float defaultVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float joleVolume = 0.2f;

    [Space(8)]
    [Header("Items")]
    [SerializeField] private ColliderEvents shoppingCartCollider;
    [SerializeField] private List<ItemPickupable> itemsInCart = new();

    private bool startedPlayingAudio = false;
    private Coroutine repeatAudioCoroutine;
    private Coroutine narrativeCoroutine;

    protected override void Start()
    {
        base.Start();

        if (shoppingCartCollider != null)
        {
            shoppingCartCollider.onTriggerEnter += ShoppingCartColliderEnter;
            shoppingCartCollider.onTriggerExit += ShoppingCartColliderExit;
        }

        if (marketShoppingCart == null)
            marketShoppingCart = FindFirstObjectByType<MarketShoppingCart>();
    }

    [PunRPC]
    protected override void StartMinigameRPC()
    {
        base.StartMinigameRPC();
        repeatAudioCoroutine = StartCoroutine(RepeatMarketAudio(5));
    }

    IEnumerator RepeatMarketAudio(int times)
    {
        if (startedPlayingAudio) yield break;

        AudioSource source = marketSpeaker?.GetComponent<AudioSource>();
        if (source == null)
        {
            Debug.LogError($"[{minigameName.ToUpper()}] Market AudioSource not found.");
            yield break;
        }

        startedPlayingAudio = true;
        source.clip = freshProductsClip;
        source.loop = false;

        for (int i = 0; i < times; i++)
        {
            source.Play();
            yield return new WaitForSeconds(source.clip.length + 3f);
        }

        narrativeCoroutine = StartCoroutine(AfterPuzzleNarrative());
    }

    IEnumerator AfterPuzzleNarrative()
    {
        if (!PlaySound(janeAfterPuzzleClip, CharacterType.Jane)) yield break;
        yield return new WaitForSeconds(janeAfterPuzzleClip.length);

        if (!PlaySound(williamsAfterPuzzleClip, CharacterType.Williams)) yield break;
        yield return new WaitForSeconds(williamsAfterPuzzleClip.length);
    }

    void ShoppingCartColliderEnter(GameObject other) => RecalculateCartItems();
    void ShoppingCartColliderExit(GameObject other) => RecalculateCartItems();

    void RecalculateCartItems()
    {
        itemsInCart.Clear();

        Collider[] overlappingColliders = Physics.OverlapBox(
            shoppingCartCollider.transform.position,
            shoppingCartCollider.GetComponent<BoxCollider>().size / 2,
            shoppingCartCollider.transform.rotation,
            LayerMask.GetMask("DroppedItem")
        );

        foreach (var collider in overlappingColliders)
        {
            ItemPickupable item = collider.GetComponent<ItemPickupable>();
            if (item != null && !item.pickedUp && !itemsInCart.Contains(item))
                itemsInCart.Add(item);
        }

        int neededCereals = 4;
        int neededWaters = 4;

        foreach (var item in itemsInCart)
        {
            if (item.item.name == "Cereal") neededCereals--;
            else if (item.item.name == "Water") neededWaters--;
            else
            {
                neededCereals = 100;
                neededWaters = 100;
            }
        }

        if (neededCereals <= 0 && neededWaters <= 0)
        {
            foreach (var item in itemsInCart)
                item.enabled = false;

            var interactive = marketShoppingCart.GetComponent<Interactive>();
            if (interactive != null)
            {
                Destroy(interactive.floatingIconInstance);
                Destroy(interactive);
            }

            CompleteMinigame();
        }
    }

    [PunRPC]
    protected override void CompleteMinigameRPC()
    {
        base.CompleteMinigameRPC();
        narrativeCoroutine = StartCoroutine(CompletionSequence());
        marketShoppingCart.ResetMaterials();
    }

    IEnumerator CompletionSequence()
    {
        AudioSource marketSource = marketSpeaker?.GetComponent<AudioSource>();
        if (marketSource != null && marketAnnouncementClip != null)
        {
            marketSource.clip = marketAnnouncementClip;
            marketSource.volume = defaultVolume;
            marketSource.Play();
            yield return new WaitForSeconds(marketAnnouncementClip.length);
        }

        AudioSource joleAudio = null;
        float waitTime = 0f;
        while (joleAudio == null && waitTime < 5f)
        {
            joleAudio = GetCharacterAudio(CharacterType.Jole);
            if (joleAudio == null)
            {
                yield return new WaitForSeconds(0.1f);
                waitTime += 0.1f;
            }
        }

        if (joleAudio != null && joleCompletionClip != null)
        {
            joleAudio.clip = joleCompletionClip;
            joleAudio.volume = joleVolume;
            joleAudio.Play();
            yield return new WaitForSeconds(joleCompletionClip.length);
        }
    }

    private AudioSource GetCharacterAudio(CharacterType character)
    {
        PlayerSetup player = FindObjectsOfType<PlayerSetup>()
            .FirstOrDefault(p => p.character == character);

        return player?.GetComponentInChildren<AudioSource>();
    }

    private bool PlaySound(AudioClip clip, CharacterType character)
    {
        if (clip == null) return false;

        AudioSource source = GetCharacterAudio(character);
        if (source == null) return false;

        float volume = (character == CharacterType.Jole) ? joleVolume : defaultVolume;
        source.PlayOneShot(clip, volume);
        return true;
    }

    [PunRPC]
    public override void RestartLevel()
    {
        base.RestartLevel();

        startedPlayingAudio = false;

        if (repeatAudioCoroutine != null)
            StopCoroutine(repeatAudioCoroutine);

        if (narrativeCoroutine != null)
            StopCoroutine(narrativeCoroutine);

        repeatAudioCoroutine = StartCoroutine(RepeatMarketAudio(5));
        marketShoppingCart.ResetCart();
    }
}
