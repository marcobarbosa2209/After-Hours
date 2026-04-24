using System.Collections.Generic;
using System.Linq;
using System.Linq;
using AfterHours;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Interactive : MonoBehaviour
{
    public virtual void OnToolUse(Item itemUsed = null) { }

    [Header("Highlight Settings")]
    [Tooltip("Highlight will only show for Yelena")]
    [SerializeField]
    Material outlineMaterial;

    [SerializeField]
    List<Material> originalMaterials = new List<Material>();

    [SerializeField]
    Transform floatingIconPoint;

    [SerializeField]
    GameObject floatingIconPrefab;
    public GameObject floatingIconInstance;

    [SerializeField]
    bool highlightShowable = false;

    public virtual void ShowToolHighlight(bool show)
    {
        if (!highlightShowable)
            return;

        // first, show the outline by adding the outline material
        var renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            if (show)
            {
                var newMats = originalMaterials.ToList();
                newMats.Add(outlineMaterial);
                renderer.materials = newMats.ToArray();
            }
            else
            {
                renderer.materials = originalMaterials.ToArray();
            }
        }

        // next, show the floating icon if applicable
        if (show && floatingIconPoint != null && floatingIconPrefab != null)
        {
            if (floatingIconInstance == null)
            {
                floatingIconInstance = Instantiate(
                    floatingIconPrefab,
                    floatingIconPoint.position,
                    Quaternion.identity
                );

                var worldSpaceCanvas = GameObject.Find("WorldSpaceCanvas");
                if (worldSpaceCanvas != null)
                {
                    floatingIconInstance.transform.SetParent(worldSpaceCanvas.transform);
                }

                var interactiveButton = floatingIconInstance.GetComponent<InteractiveButton>();
                if (Camera.main != null)
                {
                    interactiveButton.playerCamera = Camera.main;
                }
                else if (
                    InputHandler.instance != null
                    && InputHandler.instance.playerController != null
                )
                {
                    interactiveButton.playerCamera =
                        InputHandler.instance.playerController.GetComponentInChildren<Camera>();
                }
                else
                {
                    // Fallback
                    interactiveButton.playerCamera =
                        FindFirstObjectByType<AfterHours.FPController>()
                            ?.GetComponentInChildren<Camera>();
                }
                interactiveButton.floatingIconInstance = floatingIconInstance;
            }
        }
        else if (!show && floatingIconInstance != null)
        {
            Debug.Log("Destroying floating icon.");
            Destroy(floatingIconInstance);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        // if its not a player, ignore
        if (!other.CompareTag("Player"))
            return;

        // Check if it's the local player
        var photonView = other.GetComponentInParent<Photon.Pun.PhotonView>();
        if (photonView != null && !photonView.IsMine)
            return;

        // if its not OUR player, ignore
        if (highlightShowable)
        {
            ShowToolHighlight(true);
        }
    }

    void OnTriggerExit(Collider other)
    {
        // if its not a player, ignore
        if (!other.CompareTag("Player"))
            return;

        // Check if it's the local player
        var photonView = other.GetComponentInParent<Photon.Pun.PhotonView>();
        if (photonView != null && !photonView.IsMine)
            return;

        // if its not OUR player, ignore
        if (highlightShowable)
        {
            ShowToolHighlight(false);
        }
    }

    void OnDisable()
    {
        ShowToolHighlight(false);
    }

    void Start()
    {
        // get the original materials
        var renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            originalMaterials = renderer.materials.ToList();
        }

        // fecth outline material if null
        if (outlineMaterial == null)
        {
            outlineMaterial = Resources.Load<Material>("Materials/Outline Material");
        }

        // determine if highlight is showable based on character
        highlightShowable = GameManager.instance.selectedCharacterType == CharacterType.Yelena;

        // make sure canvas is world space
        var canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.renderMode = RenderMode.WorldSpace;
        }
    }
}
