using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class DroppedItem : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] float enabledPickupDelay = 3.0f;

    [Header("State")]
    public Item item;
    public bool pickedUp = false;

    [Header("Material")]
    public Material outline;
    public List<Material> startingMaterial;

    private GameObject visualInstance;
    private PhotonView pv;

    public event Action onPickUp;

    void Awake()
    {
        pv = GetComponent<PhotonView>();
        Debug.Log($"[DROPPEDITEM] Awake -> GO={gameObject.name}, ViewID={pv.ViewID}, IsMine={pv.IsMine}, Owner={pv.Owner?.NickName ?? "<none>"}");
    }

    void Start()
    {
        if (item != null && visualInstance == null)
        {
            Debug.Log($"[DROPPEDITEM] Start() fallback -> item={item.name}, IsMine={pv.IsMine}");
            RPC_CreateVisual(item.name, item.prefab.name);
        }
    }

    public void Initialize(Item newItem)
    {
        item = newItem;
    StartCoroutine(WaitForOwnershipAndInit());
    }

    private IEnumerator WaitForOwnershipAndInit()
    {
        yield return null;
        if (!pv.IsMine)
        {
            Debug.LogWarning($"[DROPPEDITEM] WaitForOwnershipAndInit abortado (IsMine={pv.IsMine})");
            yield break;
        }

        Debug.Log($"[DROPPEDITEM] Initialize() confirmada -> enviando RPC (item={item?.name}, prefab={item?.prefab?.name})");
        pv.RPC("RPC_CreateVisual", RpcTarget.AllBuffered, item.name, item.prefab.name);
    }

    [PunRPC]
    void RPC_CreateVisual(string itemName, string prefabName)
    {
        Debug.Log($"[DROPPEDITEM] RPC_CreateVisual recebido -> item={itemName}, prefab={prefabName}, player={PhotonNetwork.LocalPlayer.NickName}");

        if (item == null)
        {
            item = ItemDatabase.Instance.GetItemByName(itemName);
            if (item == null)
            {
                Debug.LogError($"[DROPPEDITEM] ItemDatabase não contém '{itemName}'!");
                return;
            }
        }

        var prefab = Resources.Load<GameObject>(prefabName);
        if (prefab == null)
        {
            Debug.LogError($"[DROPPEDITEM] Resources.Load falhou para '{prefabName}'. Certifica‑te que está em Assets/Resources/");
            return;
        }

        if (visualInstance != null)
        {
            Destroy(visualInstance);
            Debug.Log("[DROPPEDITEM] visualInstance anterior destruída para evitar duplicação.");
        }

        visualInstance = Instantiate(prefab, transform);
        visualInstance.name = prefabName;
        visualInstance.transform.localPosition = Vector3.zero;
        visualInstance.transform.localRotation = Quaternion.identity;

        var renderer = visualInstance.GetComponentInChildren<MeshRenderer>();
        if (renderer != null)
        {
            startingMaterial = renderer.materials.ToList();
        }

        Debug.Log($"[DROPPEDITEM] '{itemName}' criado localmente por {PhotonNetwork.LocalPlayer.NickName}.");

        StartCoroutine(EnablePickup(enabledPickupDelay));
    }

    IEnumerator EnablePickup(float delay)
    {
        yield return new WaitForSeconds(delay);

        var colliders = GetComponentsInChildren<Collider>();
        foreach (var c in colliders)
            c.enabled = true;

        Debug.Log($"[DROPPEDITEM] Colliders ativados ({colliders.Length}) após {delay}s delay.");
    }

    public void ToggleOutline(bool show)
    {
        if (show && GameManager.instance.selectedCharacterType != CharacterType.Yelena) return;

        if (visualInstance == null) return;

        var renderer = visualInstance.GetComponentInChildren<MeshRenderer>();
        if (renderer == null) return;

        var mats = renderer.materials.ToList();
        if (show)
        {
            if (!mats.Contains(outline))
            {
                mats.Add(outline);
                renderer.materials = mats.ToArray();
            }
        }
        else if (startingMaterial != null && startingMaterial.Count > 0)
        {
            renderer.materials = startingMaterial.ToArray();
        }
    }

    public void PickUp() 
    {
        Debug.Log($"[DROPPEDITEM] PickUp chamado para item {item?.name ?? "<null>"}");

        if (pickedUp) return;

        Debug.Log($"[DROPPEDITEM] Item {item?.name ?? "<null>"} marcado como pickado");
        
        pickedUp = true;
        onPickUp?.Invoke();
    }
}