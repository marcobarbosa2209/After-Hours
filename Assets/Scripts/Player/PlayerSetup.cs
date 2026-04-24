using System.Collections.Generic;
using System.Linq;
using AfterHours;
using Photon.Pun;
using Photon.Voice;
using Photon.Voice.PUN;
using Photon.Voice.Unity;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class PlayerSetup : MonoBehaviourPun
{
    public FPController fPController;
    public Player player;
    public GameObject camera,
        cinemachineCamera;
    public Collider collider;
    public Inventory inventory;
    public PlayerHand hand;
    public SanityManager sanity;
    public PlayerInput playerInput;
    public CharacterController characterController;
    public Recorder voiceRecorder;
    public CharacterType character;
    public MinigameLight playerLight;

    public List<SkinnedMeshRenderer> skinnedMeshRenderers;

    void Awake()
    {
        // Force PhotonView to observe PhotonTransformView if not already doing so
        if (photonView != null)
        {
            var transformView = GetComponent<PhotonTransformView>();
            if (transformView != null)
            {
                if (!photonView.ObservedComponents.Contains(transformView))
                {
                    Debug.LogWarning(
                        $"[PlayerSetup] PhotonView was not observing PhotonTransformView. Fixing it via code."
                    );
                    photonView.ObservedComponents.Add(transformView);
                }
            }
        }

        if (playerLight == null)
            playerLight = GameObject.Find("Player Light").GetComponent<MinigameLight>();
    }

    void Start()
    {
        if (photonView.IsMine)
            IsLocalPlayer();
        else
            IsRemotePlayer();
    }

    public void IsLocalPlayer()
    {
        // Enable local player components
        fPController.enabled = true;
        player.enabled = true;
        camera.SetActive(true);
        cinemachineCamera.SetActive(true);
        inventory.enabled = true;
        hand.enabled = true;
        collider.enabled = true;
        sanity.enabled = true;
        characterController.enabled = true;
        playerInput.enabled = true;

        // Set canvas to use local camera
        GameObject.Find("WorldSpaceCanvas").GetComponent<Canvas>().worldCamera =
            camera.GetComponent<Camera>();

        // Initial character height
        characterController.height = fPController.StandingHeight;

        // Skinned mesh shadows
        skinnedMeshRenderers = GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
        foreach (SkinnedMeshRenderer mesh in skinnedMeshRenderers)
            mesh.enabled = false;

        // Name the local player
        transform.parent.gameObject.name = "LocalPlayer: " + PhotonNetwork.NickName;

        // Initialize stance flags
        fPController.canStand = true;
        fPController.canCrouch = true;

        CameraFollow camFollow = camera.GetComponent<CameraFollow>();
        if (camFollow == null)
            camFollow = camera.AddComponent<CameraFollow>();
        camFollow.target = characterController.transform;
        camFollow.fpController = fPController;
        camFollow.followSpeed = 10f;

        // Disable scene AudioListener to prevent duplicates
        var sceneListeners = FindObjectsOfType<AudioListener>();
        foreach (var listener in sceneListeners)
        {
            if (listener.gameObject != camera)
            {
                listener.enabled = false;
            }
        }

        // Register with InputHandler
        if (InputHandler.instance != null)
        {
            InputHandler.instance.SetPlayerInstance(fPController);
        }
    }

    public void IsRemotePlayer()
    {
        Debug.Log("[PlayerSetup] Configurando como jogador REMOTO");

        // Disable local-only components
        fPController.enabled = false;
        player.enabled = false;
        camera.SetActive(true);
        camera.GetComponent<Camera>().enabled = false;
        camera.GetComponent<AudioListener>().enabled = false;
        camera.GetComponent<UniversalAdditionalCameraData>().enabled = false;
        camera.GetComponent<CinemachineBrain>().enabled = false;

        cinemachineCamera.SetActive(false);
        inventory.enabled = true;
        hand.enabled = true;
        collider.enabled = true;
        characterController.enabled = false;
        playerInput.enabled = false;
        sanity.enabled = false;

        characterController.height = 1.75f;

        playerLight.light.enabled = false;
        playerLight.enabled = false;

        // Enable shadows for remote player
        skinnedMeshRenderers = GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
        foreach (SkinnedMeshRenderer mesh in skinnedMeshRenderers)
            mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

        transform.parent.gameObject.name = "RemotePlayer: " + photonView.Owner.NickName;
    }
}
