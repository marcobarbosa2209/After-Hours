using System;
using System.Collections;
using System.Collections.Generic;
using AfterHours;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterHours
{
    public class InputHandler : MonoBehaviour
    {
        // Singleton creation
        public static InputHandler instance;

        private void Awake()
        {
            if (instance == null)
                instance = this;
            else if (instance != this)
            {
                Destroy(instance); // Destroy the old instance if it exists
                instance = this; // Set this as the new instance
            }
        }

        // Input events
        public event Action<InputValue> onInteract;
        public event Action<InputValue> onPause;
        public event Action<InputValue> onSubmit;
        public bool interactPressed;
        public bool escapePressed;
        public bool enterPressed;

        // Player instance
        public FPController playerController;
        public Camera playerCamera;
        private Player playerInput;

        private float lastInteractTime;
        private float interactCooldown = 0.3f;

        public void SetPlayerInstance(FPController controller)
        {
            if (controller == null)
                return;

            playerController = controller;
            playerCamera = controller.GetComponentInChildren<Camera>();
            playerInput = playerController.GetComponent<Player>();

            if (playerInput != null)
            {
                // Unsubscribe first to avoid duplicates
                playerInput.onInteract -= Interact;
                playerInput.onPause -= Pause;
                playerInput.onSubmit -= Submit;

                playerInput.onInteract += Interact;
                playerInput.onPause += Pause;
                playerInput.onSubmit += Submit;

                Debug.Log($"[InputHandler] Player instance set to: {controller.name}");
            }
        }

        private void Start()
        {
            FindFirstObjectByType<DeathManager>().OnPlayerDeath += (int actorNumber) =>
            {
                interactPressed = false;
                escapePressed = false;
                enterPressed = false;
            };
        }

        private void Interact(InputValue value)
        {
            if (value.isPressed)
            {
                if (Time.time - lastInteractTime < interactCooldown)
                    return;

                lastInteractTime = Time.time;
            }

            bool isInventoryOpen = UiManager.instance != null && UiManager.instance.IsInventoryOpen;
            bool isPaused = GameManager.instance.gamePaused;

            // Only invoke interact if allowed
            if (!isPaused && !isInventoryOpen)
            {
                onInteract?.Invoke(value);
            }

            interactPressed = value.isPressed && !isPaused && !isInventoryOpen;

            Debug.Log(
                $"[InputHandler] Interact Pressed: {interactPressed} (Raw: {value.isPressed}, Paused: {isPaused}, InvOpen: {isInventoryOpen})"
            );
        }

        private void Pause(InputValue value)
        {
            Debug.Log("[InputHandler] Pause Pressed");
            onPause?.Invoke(value);
            escapePressed = value.isPressed;
        }

        private void Submit(InputValue value)
        {
            Debug.Log("[InputHandler] Submit Pressed");
            onSubmit?.Invoke(value);
            enterPressed = value.isPressed;
        }
    }
}
