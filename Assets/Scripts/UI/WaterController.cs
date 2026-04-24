using System;
using AfterHours;
using UnityEngine;
using UnityEngine.Rendering;

public class WaterController : MonoBehaviour
{
    [Header("References")]
    public Volume underwaterVolume;
    public GameObject waterLevel;

    [Header("Particles")]
    public GameObject bubbleParticleSystem;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip underwaterSound;
    private bool isUnderwaterSoundPlaying = false;
    private bool isDistorted = false;

    [Header("Distortion Settings")]
    public Material distortionMaterial;
    public float underwaterDistortionStrength = 0.5f;
    public string distortionPropertyID = "_DistortionStrength";

    [Header("Settings")]
    public float minWaterLevel = 0f;
    public float maxWaterLevel = 1f;
    public float waterLevelTime = 120f;

    [Header("State")]
    public float currentWaterLevel = 0f;
    public bool isWaterActive = false;

    public event Action OnWaterFull;

    private void Start()
    {
        underwaterVolume.gameObject.SetActive(false);

        ResetWaterLevel();
    }

    private void Update()
    {
        if (waterLevel == null)
            return;

        // Handle Water Rising
        if (isWaterActive && currentWaterLevel < maxWaterLevel)
        {
            currentWaterLevel += Time.deltaTime / waterLevelTime;

            // Apply position
            Vector3 pos = waterLevel.transform.localPosition;
            pos.y = currentWaterLevel;
            waterLevel.transform.localPosition = pos;

            // Check for completion
            if (currentWaterLevel >= maxWaterLevel)
            {
                OnWaterFull?.Invoke();
            }
        }

        // Handle Underwater Effect
        if (isWaterActive)
        {
            if (
                InputHandler.instance.playerCamera.transform.position.y
                < waterLevel.transform.position.y
            )
            {
                if (underwaterVolume != null && underwaterVolume.weight != 1f)
                    underwaterVolume.weight = 1f;

                SetDistortion(underwaterDistortionStrength);
                isDistorted = true;

                if (bubbleParticleSystem != null && !bubbleParticleSystem.activeSelf)
                    bubbleParticleSystem.SetActive(true);

                // Play Underwater Sound
                if (!isUnderwaterSoundPlaying && underwaterSound != null)
                {
                    var audioSource =
                        InputHandler.instance.playerController.GetComponentInChildren<AudioSource>();
                    if (audioSource != null)
                    {
                        audioSource.clip = underwaterSound;
                        audioSource.loop = true;
                        audioSource.Play();
                        isUnderwaterSoundPlaying = true;
                    }
                }
            }
            else
            {
                if (underwaterVolume != null && underwaterVolume.weight != 0f)
                    underwaterVolume.weight = 0f;

                if (isDistorted)
                {
                    SetDistortion(0f);
                    isDistorted = false;
                }

                if (bubbleParticleSystem != null && bubbleParticleSystem.activeSelf)
                    bubbleParticleSystem.SetActive(false);

                // Stop Underwater Sound
                if (isUnderwaterSoundPlaying)
                {
                    var audioSource =
                        InputHandler.instance.playerController.GetComponentInChildren<AudioSource>();
                    if (audioSource != null && audioSource.clip == underwaterSound)
                    {
                        audioSource.Stop();
                        audioSource.loop = false;
                        audioSource.clip = null;
                    }
                    isUnderwaterSoundPlaying = false;
                }
            }
        }
        else
        {
            // Ensure normal profile when water is inactive
            if (underwaterVolume != null && underwaterVolume.weight != 0f)
                underwaterVolume.weight = 0f;

            if (isDistorted)
            {
                SetDistortion(0f);
                isDistorted = false;
            }

            if (bubbleParticleSystem != null && bubbleParticleSystem.activeSelf)
                bubbleParticleSystem.SetActive(false);

            // Stop Underwater Sound (Safety check)
            if (isUnderwaterSoundPlaying)
            {
                var audioSource =
                    InputHandler.instance.playerController.GetComponentInChildren<AudioSource>();
                if (audioSource != null && audioSource.clip == underwaterSound)
                {
                    audioSource.Stop();
                    audioSource.loop = false;
                    audioSource.clip = null;
                }
                isUnderwaterSoundPlaying = false;
            }
        }
    }

    private void SetDistortion(float value)
    {
        if (distortionMaterial != null)
        {
            distortionMaterial.SetFloat(distortionPropertyID, value);
        }
    }

    public void StartWaterRise()
    {
        underwaterVolume.gameObject.SetActive(true);
        isWaterActive = true;

        if (bubbleParticleSystem != null)
        {
            var follower = bubbleParticleSystem.GetComponent<ParticleFollowTarget>();
            if (
                follower != null
                && InputHandler.instance != null
                && InputHandler.instance.playerController != null
            )
            {
                follower.target = InputHandler.instance.playerController.transform;
            }
        }
    }

    public void StopWaterRise()
    {
        underwaterVolume.gameObject.SetActive(false);
        isWaterActive = false;
    }

    public void ResetWaterLevel()
    {
        underwaterVolume.gameObject.SetActive(false);
        isWaterActive = false;
        currentWaterLevel = minWaterLevel;

        if (waterLevel != null)
        {
            Vector3 pos = waterLevel.transform.localPosition;
            pos.y = currentWaterLevel;
            waterLevel.transform.localPosition = pos;
        }

        if (underwaterVolume != null)
            underwaterVolume.weight = 0f;

        if (isDistorted)
        {
            SetDistortion(0f);
            isDistorted = false;
        }

        if (bubbleParticleSystem != null)
            bubbleParticleSystem.SetActive(false);
    }
}
