using System.Collections.Generic;
using System.Linq;
using ExitGames.Client.Photon.StructWrapping;
using Photon.Pun;
using UnityEngine;

public class StorageKeypad : MonoBehaviourPunCallbacks, IInteractable
{
    [SerializeField]
    private Storage storageZone;

    [SerializeField]
    private GameObject keypadChild;

    [SerializeField]
    private MeshRenderer buttonMeshRenderer;

    [SerializeField]
    private Material successMaterial;

    [SerializeField]
    private Material failureMaterial;

    [SerializeField]
    private List<Material> buttonMaterials;

    [SerializeField]
    private Item requiredItem;

    void Start()
    {
        if (buttonMeshRenderer == null && keypadChild != null)
        {
            buttonMeshRenderer = keypadChild.GetComponent<MeshRenderer>();
        }

        if (buttonMeshRenderer != null)
        {
            buttonMaterials = new List<Material>(buttonMeshRenderer.materials);
        }
    }

    public bool OnToolUse(Item i)
    {
        if (i != requiredItem)
        {
            UIDebugManager.instance?.Log(
                $"[StorageKeypad] Invalid item: {i?.name}. Required: {requiredItem?.name}"
            );
            return false;
        }

        UIDebugManager.instance?.Log($"[StorageKeypad] Success! Opening door.");
        GetComponent<PhotonView>().RPC("RPC_OpenDoor", RpcTarget.AllBuffered);
        photonView.RPC("SetButtonSuccess", RpcTarget.AllBuffered, true);

        return true;
    }

    [PunRPC]
    public void RPC_OpenDoor()
    {
        storageZone.ActivateDoor();
        GetComponent<Collider>().enabled = false;

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            Destroy(interactive.floatingIconInstance);
            Destroy(interactive);
        }
    }

    public void ShowToolHighlight(bool show) { }

    [PunRPC]
    public void SetButtonSuccess(bool success)
    {
        if (buttonMeshRenderer == null)
            return;

        buttonMeshRenderer.materials = success
            ? new Material[] { successMaterial }
            : new Material[] { failureMaterial };
    }

    [PunRPC]
    public void ResetButton()
    {
        if (buttonMeshRenderer == null)
            return;
    }
}
