using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class TechShopVent : MonoBehaviour, ITechShopVent
{
    public event Action OnVentOpened;

    public BoxCollider interactionTrigger;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip screwdriverSound;

    private AudioSource audioSource;

    void Awake()
    {
        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            interactive.enabled = false;
        }

        // Cache the interaction trigger (BoxCollider with isTrigger = true)
        BoxCollider[] boxColliders = GetComponents<BoxCollider>();
        foreach (var col in boxColliders)
        {
            if (col.isTrigger)
            {
                interactionTrigger = col;
                interactionTrigger.enabled = true; // Ensure it starts enabled
                Debug.Log($"[TechShopVent] Cached Interaction Trigger: {col.name}");
                break;
            }
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    public void OnScrewdriverUse(GameObject user)
    {
        if (interactionTrigger != null && !interactionTrigger.enabled)
            return;

        GetComponent<PhotonView>().RPC("Animate", RpcTarget.AllBuffered);

        OnVentOpened?.Invoke();

        // Call the instance method on TechShop to play vent dialogue
        var techShop = FindFirstObjectByType<TechShop>();
        techShop?.OnVentInteraction();
    }

    [PunRPC]
    public void Animate()
    {
        StartCoroutine(AnimateRoutine());
    }

    private System.Collections.IEnumerator AnimateRoutine()
    {
        if (audioSource != null && screwdriverSound != null)
        {
            audioSource.PlayOneShot(screwdriverSound);
            yield return new WaitForSeconds(screwdriverSound.length);
        }
        else
        {
            Debug.LogWarning("[TechShopVent] AudioSource or ScrewdriverSound is null.");
        }

        GetComponent<Animator>()?.SetTrigger("Open");

        if (interactionTrigger != null)
        {
            interactionTrigger.enabled = false;
        }

        foreach (var collider in GetComponents<Collider>())
        {
            if (!(collider is SphereCollider))
            {
                collider.enabled = false;
            }
        }

        ShowScrewdriverHighlight(false);

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            interactive.enabled = false;
        }
    }

    public void ShowScrewdriverHighlight(bool show) { }

    public void ResetVent()
    {
        Debug.Log("[TechShopVent] ResetVent called (Cached Trigger Fix).");

        // Reset Animator
        var animator = GetComponent<Animator>();
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        // Reset Colliders: Enable all physical colliders
        foreach (var collider in GetComponents<Collider>())
        {
            // Don't enable the trigger here, we handle it specifically below
            if (collider != interactionTrigger && !(collider is SphereCollider))
            {
                collider.enabled = true;
            }
        }

        // Disable the Interaction Trigger (User Request)
        if (interactionTrigger != null)
        {
            Debug.Log($"[TechShopVent] Disabling Interaction Trigger: {interactionTrigger.name}");
            interactionTrigger.enabled = false;
        }
        else
        {
            Debug.LogWarning("[TechShopVent] No Interaction Trigger cached!");
        }

        // Reset Interactive
        var interactive = GetComponentInChildren<Interactive>(true);
        if (interactive != null)
        {
            interactive.enabled = false;
            if (interactive.floatingIconInstance != null)
            {
                Destroy(interactive.floatingIconInstance);
            }
        }
    }
}
