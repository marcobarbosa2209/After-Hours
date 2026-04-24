using System;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterHours
{
    [RequireComponent(typeof(FPController))]
    public class Player : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField]
        private FPController fPController;

        private PhotonView photonView;

        #region Input Handling

        private void Awake()
        {
            if (fPController == null)
                fPController = GetComponent<FPController>();

            photonView = GetComponent<PhotonView>();
        }

        void OnMove(InputValue value)
        {
            if (!photonView.IsMine || GameManager.instance.gamePaused)
            {
                fPController.MoveInput = Vector2.zero;
                return;
            }
            fPController.MoveInput = value.Get<Vector2>();
        }

        void OnLook(InputValue value)
        {
            if (!photonView.IsMine || GameManager.instance.gamePaused)
            {
                fPController.LookInput = Vector2.zero;
                return;
            }
            fPController.LookInput = value.Get<Vector2>();
        }

        void OnSprint(InputValue value)
        {
            if (!photonView.IsMine || GameManager.instance.gamePaused)
            {
                fPController.SprintInput = false;
                return;
            }
            fPController.SprintInput = value.isPressed;
        }

        void OnJump(InputValue value)
        {
            if (!photonView.IsMine || GameManager.instance.gamePaused)
                return;

            if (value.isPressed)
                fPController.TryJump();
        }

        void OnCrouch(InputValue value)
        {
            if (!photonView.IsMine || GameManager.instance.gamePaused)
            {
                fPController.CrouchInput = false;
                return;
            }
            fPController.CrouchInput = value.isPressed;
        }

        void OnProne(InputValue value)
        {
            if (!photonView.IsMine || GameManager.instance.gamePaused)
            {
                fPController.ProneInput = false;
                return;
            }
            fPController.ProneInput = value.isPressed;
        }

        void OnInventory(InputValue value)
        {
            if (!photonView.IsMine || !value.isPressed)
                return;
            UiManager.instance?.ToggleInventory();
        }

        void OnPause(InputValue value)
        {
            if (!photonView.IsMine)
                return;
            if (value.isPressed)
                UiManager.instance?.TogglePause();
            onPause?.Invoke(value);
        }

        void OnSubmit(InputValue value)
        {
            if (!photonView.IsMine)
                return;
            onSubmit?.Invoke(value);
        }

        void OnAttack(InputValue value)
        {
            if (
                !photonView.IsMine
                || GameManager.instance.gamePaused
                || UiManager.instance.IsInventoryOpen
            )
                return;

            if (!value.isPressed)
                return;
            var hand = GetComponent<PlayerHand>();
            hand?.UsePrimary();
        }

        public event Action<InputValue> onInteract;
        public event Action<InputValue> onPause;
        public event Action<InputValue> onSubmit;

        void OnInteract(InputValue value)
        {
            if (!photonView.IsMine)
                return;
            onInteract?.Invoke(value);
        }

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            if (fPController == null)
                fPController = GetComponent<FPController>();
        }

        private void Start()
        {
            if (!photonView.IsMine)
                return;

            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }

        #endregion
    }
}
