using System.Collections;
using System.Collections.Generic;
using AfterHours;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[System.Serializable]
public class HallucinationSettings
{
    [Range(0f, 0.2f)]
    public float distortionStrength;

    [Range(0f, 5f)]
    public float chromaticAberration;

    [Range(0f, 1f)]
    public float vignetteIntensity;

    [Range(0f, 1f)]
    public float lensDistortionIntensity;

    [Range(0f, 1f)]
    public float filmGrainIntensity;

    [Range(0f, 1f)]
    public float bloomIntensity;

    public AudioClip hallucinationSound;
}

public class HallucinationManager : MonoBehaviour
{
    [Header("--- Sanity Phase Settings ---")]
    public HallucinationSettings lowSanitySettings;
    public HallucinationSettings veryLowSanitySettings;
    public HallucinationSettings deadSanitySettings;

    [Header("--- Transition Settings ---")]
    public float transitionDuration = 2.0f;

    [Header("--- References ---")]
    [Tooltip("The scary character prefab to spawn.")]
    public GameObject scaryCharacterPrefab;

    [Tooltip("The player transform.")]
    public Transform player;

    [Header("--- Mannequin Settings ---")]
    [Tooltip("Maximum speed of the mannequins.")]
    public float maxSpeed = 5f;

    [Tooltip("Radius around the player to spawn mannequins.")]
    public float spawnRadius = 20f;

    [Tooltip("Minimum number of mannequins to spawn.")]
    public int minSpawnCount = 5;

    [Tooltip("Maximum number of mannequins to spawn.")]
    public int maxSpawnCount = 10;

    private List<GameObject> activeMannequins = new List<GameObject>();

    [Tooltip("The Material created from the Distortion Shader Graph.")]
    public Material distortionMaterial;

    [Tooltip("The Global Volume in the scene handling Post-Processing.")]
    public Volume globalVolume;

    [Header("--- Shader Config ---")]
    [Tooltip("The exact Reference name of the property in Shader Graph.")]
    public string distortionPropertyID = "_DistortionStrength";
    public string chromaticPropertyID = "_AberrationStrength";

    // Internal variables
    private ChromaticAberration chroma;
    private Vignette vignette;
    private LensDistortion lensDistortion;
    private FilmGrain filmGrain;
    private Bloom bloom;

    private Coroutine activeTransition;
    private HallucinationSettings currentTargetSettings;
    private HallucinationSettings currentSettings;
    private HallucinationSettings zeroSettings;

    public static HallucinationManager instance;

    private bool isDeadPhase = false;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        currentSettings = new HallucinationSettings();
        zeroSettings = new HallucinationSettings();
    }

    void Start()
    {
        // Ensure effects are off at start
        ResetEffects();

        // Try to get the Chromatic Aberration component from the volume profile
        if (globalVolume.profile.TryGet(out chroma))
        {
            chroma.intensity.value = 0f;
        }
        else
        {
            Debug.LogWarning("Chromatic Aberration not found in the Global Volume Profile!");
        }

        if (globalVolume.profile.TryGet(out vignette))
        {
            vignette.intensity.value = 0f;
        }
        else
        {
            Debug.LogWarning("Vignette not found in the Global Volume Profile!");
        }

        if (globalVolume.profile.TryGet(out lensDistortion))
        {
            lensDistortion.intensity.value = 0f;
        }
        else
        {
            Debug.LogWarning("Lens Distortion not found in the Global Volume Profile!");
        }

        if (globalVolume.profile.TryGet(out filmGrain))
        {
            filmGrain.intensity.value = 0f;
        }
        else
        {
            Debug.LogWarning("Film Grain not found in the Global Volume Profile!");
        }

        if (globalVolume.profile.TryGet(out bloom))
        {
            bloom.intensity.value = 0f;
        }
        else
        {
            Debug.LogWarning("Bloom not found in the Global Volume Profile!");
        }
    }

    public void StartLowSanityEffect()
    {
        Debug.Log(
            $"[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StartLowSanityEffect called. Current sanity: {InputHandler.instance.playerController.GetComponent<SanityManager>().sanityCounter}"
        );
        if (isDeadPhase)
        {
            Debug.Log(
                "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StartLowSanityEffect ignored: Already in Dead Phase."
            );
            return; // Don't downgrade if dead
        }
        if (currentTargetSettings == lowSanitySettings)
        {
            Debug.Log(
                "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StartLowSanityEffect ignored: Already targeting Low Sanity Settings."
            );
            return; // Already transitioning/active
        }
        Debug.Log(
            "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] Transitioning to Low Sanity Settings."
        );
        TransitionTo(lowSanitySettings);
        PlaySanitySound(lowSanitySettings.hallucinationSound);
    }

    public void StartVeryLowSanityEffect()
    {
        Debug.Log(
            $"[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StartVeryLowSanityEffect called. Current sanity: {InputHandler.instance.playerController.GetComponent<SanityManager>().sanityCounter}"
        );
        if (isDeadPhase)
        {
            Debug.Log(
                "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StartVeryLowSanityEffect ignored: Already in Dead Phase."
            );
            return; // Don't downgrade if dead
        }
        if (currentTargetSettings == veryLowSanitySettings)
        {
            Debug.Log(
                "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StartVeryLowSanityEffect ignored: Already targeting Very Low Sanity Settings."
            );
            return; // Already transitioning/active
        }
        Debug.Log(
            "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] Transitioning to Very Low Sanity Settings."
        );
        TransitionTo(veryLowSanitySettings);
        PlaySanitySound(veryLowSanitySettings.hallucinationSound);
    }

    public void StartDeadSanityEffect()
    {
        Debug.Log(
            $"[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StartDeadSanityEffect called. Current sanity: {InputHandler.instance.playerController.GetComponent<SanityManager>().sanityCounter}"
        );
        if (isDeadPhase)
        {
            Debug.Log(
                "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StartDeadSanityEffect ignored: Already in Dead Phase."
            );
            return; // Already dead phase
        }
        isDeadPhase = true;
        if (currentTargetSettings == deadSanitySettings)
        {
            Debug.Log(
                "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StartDeadSanityEffect ignored: Already targeting Dead Sanity Settings."
            );
            return; // Already transitioning/active
        }
        Debug.Log(
            "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] Transitioning to Dead Sanity Settings."
        );
        TransitionTo(deadSanitySettings);
        PlaySanitySound(deadSanitySettings.hallucinationSound);
        SpawnMannequins();
    }

    public void StopEffects()
    {
        Debug.Log(
            $"[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StopEffects called. Current sanity: {InputHandler.instance.playerController.GetComponent<SanityManager>().sanityCounter}"
        );
        isDeadPhase = false;
        CleanupMannequins();
        if (currentTargetSettings == zeroSettings)
        {
            Debug.Log(
                "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] StopEffects ignored: Already targeting Zero Settings."
            );
            return;
        }
        Debug.Log(
            "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] Transitioning to Zero Settings."
        );
        TransitionTo(zeroSettings); // Use cached zero settings
        StopSanitySound();
    }

    private void TransitionTo(HallucinationSettings target)
    {
        Debug.Log(
            $"[DEBUGGING HALLUCINATION] [HallucinationManager.cs] TransitionTo called. Target: {target}"
        );
        if (activeTransition != null)
        {
            Debug.Log(
                "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] Stopping active transition."
            );
            StopCoroutine(activeTransition);
        }

        currentTargetSettings = target;
        Debug.Log(
            "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] Starting new TransitionRoutine."
        );
        activeTransition = StartCoroutine(TransitionRoutine(target));
    }

    private IEnumerator TransitionRoutine(HallucinationSettings target)
    {
        Debug.Log("[DEBUGGING HALLUCINATION] [HallucinationManager.cs] TransitionRoutine started.");

        // Null safety check - ensure currentSettings is initialized
        if (currentSettings == null)
        {
            Debug.LogWarning(
                "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] currentSettings was null, initializing to zero."
            );
            currentSettings = new HallucinationSettings();
        }

        float timer = 0f;
        HallucinationSettings startSettings = new HallucinationSettings
        {
            distortionStrength = currentSettings.distortionStrength,
            chromaticAberration = currentSettings.chromaticAberration,
            vignetteIntensity = currentSettings.vignetteIntensity,
            lensDistortionIntensity = currentSettings.lensDistortionIntensity,
            filmGrainIntensity = currentSettings.filmGrainIntensity,
            bloomIntensity = currentSettings.bloomIntensity,
        };

        Debug.Log(
            $"[DEBUGGING HALLUCINATION] [HallucinationManager.cs] Start Settings: Dist={startSettings.distortionStrength}, CA={startSettings.chromaticAberration}, Vig={startSettings.vignetteIntensity}"
        );
        Debug.Log(
            $"[DEBUGGING HALLUCINATION] [HallucinationManager.cs] Target Settings: Dist={target.distortionStrength}, CA={target.chromaticAberration}, Vig={target.vignetteIntensity}"
        );

        while (timer < transitionDuration)
        {
            timer += Time.deltaTime;
            float t = timer / transitionDuration;

            // Lerp all values
            currentSettings.distortionStrength = Mathf.Lerp(
                startSettings.distortionStrength,
                target.distortionStrength,
                t
            );
            currentSettings.chromaticAberration = Mathf.Lerp(
                startSettings.chromaticAberration,
                target.chromaticAberration,
                t
            );
            currentSettings.vignetteIntensity = Mathf.Lerp(
                startSettings.vignetteIntensity,
                target.vignetteIntensity,
                t
            );
            currentSettings.lensDistortionIntensity = Mathf.Lerp(
                startSettings.lensDistortionIntensity,
                target.lensDistortionIntensity,
                t
            );
            currentSettings.filmGrainIntensity = Mathf.Lerp(
                startSettings.filmGrainIntensity,
                target.filmGrainIntensity,
                t
            );
            currentSettings.bloomIntensity = Mathf.Lerp(
                startSettings.bloomIntensity,
                target.bloomIntensity,
                t
            );

            ApplySettings(currentSettings);
            yield return null;
        }

        // Ensure final values are set
        Debug.Log(
            "[DEBUGGING HALLUCINATION] [HallucinationManager.cs] TransitionRoutine finished. Setting final values."
        );
        currentSettings.distortionStrength = target.distortionStrength;
        currentSettings.chromaticAberration = target.chromaticAberration;
        currentSettings.vignetteIntensity = target.vignetteIntensity;
        currentSettings.lensDistortionIntensity = target.lensDistortionIntensity;
        currentSettings.filmGrainIntensity = target.filmGrainIntensity;
        currentSettings.bloomIntensity = target.bloomIntensity;

        ApplySettings(currentSettings);
        activeTransition = null;
        Debug.Log("[DEBUGGING HALLUCINATION] [HallucinationManager.cs] Transition complete.");
    }

    private void ApplySettings(HallucinationSettings settings)
    {
        SetDistortion(settings.distortionStrength);
        SetChromatic(settings.chromaticAberration);
        SetVignette(settings.vignetteIntensity);
        SetLensDistortion(settings.lensDistortionIntensity);
        SetFilmGrain(settings.filmGrainIntensity);
        SetBloom(settings.bloomIntensity);
    }

    void Update()
    {
        if (isDeadPhase)
        {
            UpdateMannequins(maxSpeed);
        }
    }

    private void SpawnMannequins()
    {
        if (player == null)
        {
            if (InputHandler.instance != null && InputHandler.instance.playerController != null)
                player = InputHandler.instance.playerController.transform;

            if (player == null)
                return;
        }

        CleanupMannequins(); // Clear existing if any

        if (scaryCharacterPrefab != null)
        {
            int spawnCount = Random.Range(minSpawnCount, maxSpawnCount + 1);
            for (int i = 0; i < spawnCount; i++)
            {
                Vector2 randomCircle = Random.insideUnitCircle.normalized * spawnRadius;
                Vector3 spawnPos = player.position + new Vector3(randomCircle.x, 0, randomCircle.y);

                spawnPos.y = player.position.y;

                GameObject mannequin = Instantiate(
                    scaryCharacterPrefab,
                    spawnPos,
                    Quaternion.identity
                );
                activeMannequins.Add(mannequin);
            }
        }
    }

    void UpdateMannequins(float currentSpeed)
    {
        if (player == null)
            return;

        for (int i = activeMannequins.Count - 1; i >= 0; i--)
        {
            var mannequin = activeMannequins[i];
            if (mannequin != null)
            {
                // Move towards player
                Vector3 direction = (player.position - mannequin.transform.position).normalized;
                direction.y = 0; // Keep rotation only on Y axis

                if (direction != Vector3.zero)
                {
                    Quaternion lookRotation = Quaternion.LookRotation(direction);
                    mannequin.transform.rotation = Quaternion.Slerp(
                        mannequin.transform.rotation,
                        lookRotation,
                        Time.deltaTime * 5f
                    );
                }

                // Move
                mannequin.transform.position += direction * currentSpeed * Time.deltaTime;

                // Update Animator
                Animator anim = mannequin.GetComponent<Animator>();
                if (anim != null)
                {
                    anim.SetFloat("Forward", currentSpeed);
                }

                // Check Distance for Death
                float distance = Vector3.Distance(player.position, mannequin.transform.position);
                if (distance < 1.0f)
                {
                    Debug.Log("[HallucinationManager] Mannequin caught player! Killing...");

                    // Kill Player
                    if (DeathManager.instance != null)
                    {
                        var pv = player.GetComponent<Photon.Pun.PhotonView>();
                        if (pv != null)
                        {
                            DeathManager
                                .instance.GetComponent<Photon.Pun.PhotonView>()
                                .RPC("RPC_KillPlayer", Photon.Pun.RpcTarget.All, pv.OwnerActorNr);
                        }
                    }

                    // Stop everything to prevent multiple calls
                    StopEffects();
                    return;
                }
            }
        }
    }

    void CleanupMannequins()
    {
        foreach (var mannequin in activeMannequins)
        {
            if (mannequin != null)
            {
                Destroy(mannequin);
            }
        }
        activeMannequins.Clear();
    }

    // Helper to set distortion value
    void SetDistortion(float value)
    {
        if (distortionMaterial != null)
            distortionMaterial.SetFloat(distortionPropertyID, value);
    }

    // Helper to set chromatic aberration
    void SetChromatic(float value)
    {
        if (distortionMaterial != null)
            distortionMaterial.SetFloat(chromaticPropertyID, value);
    }

    void SetVignette(float value)
    {
        if (vignette != null)
            vignette.intensity.value = value;
    }

    void SetLensDistortion(float value)
    {
        if (lensDistortion != null)
            lensDistortion.intensity.value = value;
    }

    void SetFilmGrain(float value)
    {
        if (filmGrain != null)
            filmGrain.intensity.value = value;
    }

    void SetBloom(float value)
    {
        if (bloom != null)
            bloom.intensity.value = value;
    }

    void ResetEffects()
    {
        ApplySettings(new HallucinationSettings());
    }

    void OnApplicationQuit()
    {
        ResetEffects();
    }

    private void PlaySanitySound(AudioClip clip)
    {
        if (clip == null)
            return;

        if (InputHandler.instance == null || InputHandler.instance.playerController == null)
            return;

        var audioSource =
            InputHandler.instance.playerController.GetComponentInChildren<AudioSource>();
        if (audioSource == null)
            return;

        if (audioSource.clip == clip && audioSource.isPlaying)
            return;

        audioSource.PlayOneShot(clip);
    }

    private void StopSanitySound()
    {
        if (InputHandler.instance == null || InputHandler.instance.playerController == null)
            return;

        var audioSource =
            InputHandler.instance.playerController.GetComponentInChildren<AudioSource>();
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
    }
}
