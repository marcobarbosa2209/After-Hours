using System;
using Photon.Pun;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace AfterHours
{
    [RequireComponent(typeof(CharacterController))]
    public class FPController : MonoBehaviour
    {
        [Header("Animation Parameters")]
        public AnimatorManager AnimatorManager;
        public float VerticalVelocity = 0f;
        public Vector3 CurrentVelocity { get; private set; }
        public float CurrentSpeed { get; private set; }
        public bool Jumping { get; private set; }
        private bool wasGrounded = false;
        public bool IsGrounded => characterController.isGrounded;

        [Header("Movement Parameters")]
        public float Acceleration = 15f;

        [SerializeField]
        float WalkSpeed = 3f;

        [SerializeField]
        float SprintSpeed = 8f;

        [SerializeField]
        float CrouchSpeed = 1.8f;

        [SerializeField]
        float ProneSpeed = 0.9f;

        [SerializeField]
        float JumpHeight = 2f;

        [Header("Stance / Collider")]
        [SerializeField]
        public float StandingHeight = 2f;

        [SerializeField]
        public float CrouchHeight = 1.2f;

        [SerializeField]
        public float ProneHeight = 0.6f;

        [SerializeField]
        float StanceTransitionSpeed = 10f;

        [Header("Camera Stance Offsets")]
        [SerializeField]
        public float CameraStandingLocalY = 0.9f;

        [SerializeField]
        public float CameraCrouchLocalY = 0.5f;

        [SerializeField]
        public float CameraProneLocalY = 0.2f;

        public bool SprintInput;
        public bool CrouchInput;
        public bool ProneInput;

        public bool Sprinting => SprintInput && !CrouchInput && !ProneInput;
        public bool Crouching => CrouchInput;
        public bool Proning => ProneInput;

        [Header("Camera Parameters")]
        [SerializeField]
        float CameraNormalFOV = 60f;

        [SerializeField]
        float CameraSprintFOV = 70f;

        [SerializeField]
        float CameraFOVSmoothing = 6f;

        [Header("Physics Parameters")]
        [SerializeField]
        float GravityScale = 3f;

        [Header("Looking Parameters")]
        public Vector2 LookSensitivity = new Vector2(0.1f, 0.1f);
        public float PitchLimit = 85f;

        [SerializeField]
        float currentPitch = 0f;
        public float CurrentPitch
        {
            get => currentPitch;
            set => currentPitch = Mathf.Clamp(value, -PitchLimit, PitchLimit);
        }

        [Header("Inputs")]
        public Vector2 MoveInput;
        public Vector2 LookInput;

        [Header("Components")]
        public CinemachineCamera fpCamera;

        [SerializeField]
        CharacterController characterController;

        [Header("Events")]
        public UnityEvent Landed;

        [HideInInspector]
        public bool canStand = true;

        [HideInInspector]
        public bool canCrouch = true;

        #region Unity Methods

        private void OnValidate()
        {
            if (characterController == null)
                characterController = GetComponent<CharacterController>();
        }

        private void Start()
        {
            if (characterController != null)
            {
                characterController.height = StandingHeight;
                Vector3 c = characterController.center;
                c.y = characterController.height / 2f;
                characterController.center = c;
            }

            canStand = true;
            canCrouch = true;
        }

        private void Update()
        {
            if (GameManager.instance != null && GameManager.instance.gamePaused)
            {
                CurrentVelocity = Vector3.zero;
                CurrentSpeed = 0f;
                return;
            }

            HandleStance();
            MoveUpdate();
            LookUpdate();
            CameraUpdate();

            // Reset jump se aterrissou
            if (!wasGrounded && IsGrounded)
            {
                Landed?.Invoke();
                Jumping = false;
                AnimatorManager?.SetJump(false);
            }

            // Reset jump se está caindo
            if (VerticalVelocity < 0 && Jumping)
            {
                Jumping = false;
                AnimatorManager?.SetJump(false);
            }

            wasGrounded = IsGrounded;

            AnimatorManager?.UpdateAnimationParameters();
        }

        #endregion

        #region Movement / Look

        public void TryJump()
        {
            if (!IsGrounded || Crouching || Proning)
                return;

            VerticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Physics.gravity.y * GravityScale);

            Jumping = true;
            AnimatorManager?.SetJump(true);
        }

        private void MoveUpdate()
        {
            Vector3 motion = transform.forward * MoveInput.y + transform.right * MoveInput.x;
            motion.y = 0f;
            motion.Normalize();

            if (motion.sqrMagnitude >= 0.01f)
                CurrentVelocity = Vector3.MoveTowards(
                    CurrentVelocity,
                    motion * MaxSpeed,
                    Acceleration * Time.deltaTime
                );
            else
            {
                CurrentVelocity = Vector3.Lerp(
                    CurrentVelocity,
                    Vector3.zero,
                    Acceleration * Time.deltaTime * 2
                );
                if (CurrentVelocity.sqrMagnitude < 0.01f)
                    CurrentVelocity = Vector3.zero;
            }

            if (IsGrounded && VerticalVelocity <= 0.01f)
                VerticalVelocity = -3f;
            else
                VerticalVelocity += Physics.gravity.y * GravityScale * Time.deltaTime;

            Vector3 fullVelocity = new Vector3(
                CurrentVelocity.x,
                VerticalVelocity,
                CurrentVelocity.z
            );
            CollisionFlags flags = characterController.Move(fullVelocity * Time.deltaTime);

            if ((flags & CollisionFlags.Above) != 0 && VerticalVelocity > 0f)
                VerticalVelocity = 0f;

            CurrentSpeed = CurrentVelocity.magnitude;
        }

        private void LookUpdate()
        {
            Vector2 input = new Vector2(
                LookInput.x * LookSensitivity.x,
                LookInput.y * LookSensitivity.y
            );
            CurrentPitch -= input.y;
            fpCamera.transform.localRotation = Quaternion.Euler(currentPitch, 0f, 0f);
            transform.Rotate(Vector3.up * input.x);
        }

        private void CameraUpdate()
        {
            float targetFov = Sprinting
                ? Mathf.Lerp(CameraNormalFOV, CameraSprintFOV, CurrentSpeed / SprintSpeed)
                : CameraNormalFOV;
            fpCamera.Lens.FieldOfView = Mathf.Lerp(
                fpCamera.Lens.FieldOfView,
                targetFov,
                CameraFOVSmoothing * Time.deltaTime
            );

            float targetCamY = CameraStandingLocalY;
            if (Proning)
                targetCamY = CameraProneLocalY;
            else if (Crouching)
                targetCamY = CameraCrouchLocalY;

            Vector3 camLocal = fpCamera.transform.localPosition;
            camLocal.y = Mathf.Lerp(camLocal.y, targetCamY, StanceTransitionSpeed * Time.deltaTime);
            fpCamera.transform.localPosition = camLocal;
        }

        #endregion

        #region Stance Handling

        private void HandleStance()
        {
            UpdateStanceFlags();

            float targetHeight = characterController.height;

            if (ProneInput)
            {
                targetHeight = ProneHeight;
                AnimatorManager?.SetProne(true);
            }
            else
            {
                AnimatorManager?.SetProne(false);
            }

            if (CrouchInput)
            {
                targetHeight = canCrouch ? CrouchHeight : ProneHeight;
                if (!canCrouch)
                    ProneInput = true;
            }
            else if (!ProneInput)
            {
                if (canStand)
                {
                    targetHeight = StandingHeight;
                    CrouchInput = false;
                    ProneInput = false;
                }
                else if (canCrouch)
                {
                    targetHeight = CrouchHeight;
                    CrouchInput = true;
                }
                else
                {
                    targetHeight = ProneHeight;
                    ProneInput = true;
                }
            }

            characterController.height = Mathf.Lerp(
                characterController.height,
                targetHeight,
                StanceTransitionSpeed * Time.deltaTime
            );
            Vector3 center = characterController.center;
            center.y = Mathf.Lerp(
                center.y,
                characterController.height / 2f,
                StanceTransitionSpeed * Time.deltaTime
            );
            characterController.center = center;
        }

        private void UpdateStanceFlags()
        {
            canStand = CheckStanceClearRay(StandingHeight);
            canCrouch = CheckStanceClearRay(CrouchHeight);
        }

        private bool CheckStanceClearRay(float targetHeight)
        {
            Vector3 origin = transform.position + Vector3.up * characterController.height / 2f;
            float distance = targetHeight - characterController.height / 2f;
            if (distance <= 0f)
                return true;

            int layerMask = ~LayerMask.GetMask("Player");
            return !Physics.Raycast(
                origin,
                Vector3.up,
                distance,
                layerMask,
                QueryTriggerInteraction.Ignore
            );
        }

        public float MaxSpeed
        {
            get
            {
                if (Proning)
                    return ProneSpeed;
                if (Crouching)
                    return CrouchSpeed;
                return Sprinting ? SprintSpeed : WalkSpeed;
            }
        }

        #endregion
    }
}
