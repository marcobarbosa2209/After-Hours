using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class TechShopRegister : MonoBehaviourPunCallbacks, IInteractable
{
    [SerializeField]
    private GameObject screwdriverObject;

    [SerializeField]
    private Item validItem;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip openSound;

    private AudioSource audioSource;

    public event System.Action OnRegisterOpen;

    void Start()
    {
        screwdriverObject.SetActive(false);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    public bool OnToolUse(Item i)
    {
        if (i != validItem)
        {
            return false;
        }

        photonView.RPC("RPC_OpenRegister", RpcTarget.AllBuffered);
        return true;
    }

    [PunRPC]
    public void RPC_OpenRegister()
    {
        Debug.Log("Register opened via tool interaction.");
        GetComponent<Animator>().SetTrigger("Open");

        screwdriverObject.SetActive(true);

        enabled = false;

        OnRegisterOpen?.Invoke();

        if (audioSource != null && openSound != null)
        {
            audioSource.PlayOneShot(openSound);
        }

        GetComponent<Interactive>().enabled = false;
        GetComponent<BoxCollider>().enabled = false;
    }

    public void ShowToolHighlight(bool show)
    {
        // Highlight handled by Interactive component
    }

    public void ResetRegister()
    {
        // Reset Animator
        var animator = GetComponent<Animator>();
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        // Reset Screwdriver Object
        if (screwdriverObject != null)
        {
            screwdriverObject.SetActive(false);
        }

        // Reset Materials
        ShowToolHighlight(false);

        // Reset Script State
        enabled = true;

        GetComponent<Interactive>().enabled = true;
        GetComponent<BoxCollider>().enabled = true;
    }

    public void SetScrewdriver(GameObject newScrewdriver)
    {
        screwdriverObject = newScrewdriver;
        if (screwdriverObject != null)
        {
            screwdriverObject.SetActive(false);
        }
    }
}
