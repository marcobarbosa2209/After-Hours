using System;
using UnityEngine;
using Photon.Pun;

namespace AfterHours
{
    [RequireComponent(typeof(Animator))]
    public class AnimatorManager : MonoBehaviourPun
    {
        [Header("Components")]
        [SerializeField] private Animator animator;
        [SerializeField] private FPController controller;

        [Header("Animation Settings")]
        private float speedSmoothTime = 0.1f;

        // Hashes do Animator
        private int yVelHash;
        private int xVelHash;
        private int zVelHash;
        private int groundHash;
        private int crouchHash;
        private int proneHash;
        private int jumpHash;
        private int landHash;

        private float currentAnimXSpeed;
        private float currentAnimYSpeed;
        private float xSpeedVelocity;
        private float ySpeedVelocity;

        private PhotonView photonView;

        private void OnValidate()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (controller == null) controller = GetComponentInParent<FPController>();
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            controller = GetComponentInParent<FPController>();
            photonView = GetComponentInParent<PhotonView>();

            // Configura hashes
            yVelHash = Animator.StringToHash("Y_Velocity");
            xVelHash = Animator.StringToHash("X_Velocity");
            zVelHash = Animator.StringToHash("Z_Velocity");
            groundHash = Animator.StringToHash("Grounded");
            crouchHash = Animator.StringToHash("Crouch");
            proneHash = Animator.StringToHash("Proning");
            jumpHash = Animator.StringToHash("Jump");
            landHash = Animator.StringToHash("Land");
        }

        private void Update()
        {
            // Apenas o player local atualiza parâmetros de input
            if (photonView != null && !photonView.IsMine) return;
            if (controller == null) return;

            UpdateAnimationParameters();

        }

        public void UpdateAnimationParameters()
        {
            float maxSpeed = controller.MaxSpeed;
            float targetX = controller.MoveInput.x * maxSpeed;
            float targetY = controller.MoveInput.y * maxSpeed;

            currentAnimXSpeed = Mathf.SmoothDamp(currentAnimXSpeed, targetX, ref xSpeedVelocity, speedSmoothTime);
            currentAnimYSpeed = Mathf.SmoothDamp(currentAnimYSpeed, targetY, ref ySpeedVelocity, speedSmoothTime);

            animator.SetFloat(xVelHash, currentAnimXSpeed);
            animator.SetFloat(yVelHash, currentAnimYSpeed);
            animator.SetFloat(zVelHash, controller.VerticalVelocity);

            bool isGrounded = controller.IsGrounded;
            animator.SetBool(groundHash, isGrounded);
            animator.SetBool(crouchHash, controller.Crouching);
            animator.SetBool(proneHash, controller.Proning);

            // Jump bool sincronizado
            animator.SetBool(jumpHash, controller.Jumping);
        }

        #region Jump / Land RPCs

        public void SetJump(bool isJumping)
        {
            if (photonView != null && photonView.IsMine)
            {
                animator.SetBool(jumpHash, isJumping);
                photonView.RPC(nameof(RPC_SetJump), RpcTarget.Others, isJumping);
            }
        }

        [PunRPC]
        private void RPC_SetJump(bool isJumping)
        {
            animator.SetBool(jumpHash, isJumping);
        }

        public void TriggerLand()
        {
            if (photonView != null && photonView.IsMine)
            {
                animator.SetTrigger(landHash);
                photonView.RPC(nameof(RPC_TriggerLand), RpcTarget.Others);
            }
        }

        [PunRPC]
        private void RPC_TriggerLand()
        {
            animator.SetTrigger(landHash);
        }

        #endregion

        #region Prone / Crouch RPCs

        public void SetProne(bool isProning)
        {
            if (photonView != null && photonView.IsMine)
            {
                animator.SetBool(proneHash, isProning);
                photonView.RPC(nameof(RPC_SetProne), RpcTarget.Others, isProning);
            }
        }

        [PunRPC]
        private void RPC_SetProne(bool isProning)
        {
            animator.SetBool(proneHash, isProning);
        }

        #endregion

        public void SetAnimationSpeed(float speed)
        {
            animator.speed = speed;
        }
    }
}