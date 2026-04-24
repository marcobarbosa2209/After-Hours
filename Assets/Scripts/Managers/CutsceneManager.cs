using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

public class CutsceneManager : MonoBehaviour
{
    public static CutsceneManager instance;

    [Header("Components")]
    public VideoPlayer videoPlayer;
    public RawImage videoDisplay; // The UI element showing the video
    public Canvas cutsceneCanvas; // Reference to the Canvas holding the UI

    [Header("Cutscenes")]
    public VideoClip startCutscene;
    public VideoClip endCutscene;
    public VideoClip deathCutscene;

    private bool isPlayingCutscene = false;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished;
            videoPlayer.errorReceived += OnVideoError;
        }

        PlayStartCutscene();
    }

    void Update()
    {
        if (isPlayingCutscene)
        {
            // Skip cutscene on Space press
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                Debug.Log("[CutsceneManager] Skipping cutscene via Space.");
                StopCutscene();
            }
        }
    }

    public void PlayStartCutscene()
    {
        PlayCutscene(startCutscene);
    }

    public void PlayEndCutscene()
    {
        PlayCutscene(endCutscene);
    }

    public void PlayDeathCutscene()
    {
        PlayCutscene(deathCutscene);
    }

    public void PlayCutscene(VideoClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("[CutsceneManager] VideoClip is null!");
            return;
        }

        if (videoPlayer == null)
        {
            Debug.LogError("[CutsceneManager] VideoPlayer reference is missing!");
            return;
        }

        Debug.Log($"[CutsceneManager] Playing cutscene: {clip.name}. Duration: {clip.length}");

        isPlayingCutscene = true;

        // Pause the game (freezes player input via GameManager)
        if (GameManager.instance != null)
        {
            GameManager.instance.SetPaused(true);
        }

        // Show UI
        if (cutsceneCanvas != null)
        {
            Debug.Log("[CutsceneManager] Activating cutscene canvas");
            cutsceneCanvas.gameObject.SetActive(true);
            cutsceneCanvas.sortingOrder = 9999; // Ensure it's on top of everything
        }
        else
        {
            Debug.LogError("[CutsceneManager] Cutscene canvas is null!");
        }

        if (videoDisplay != null)
        {
            Debug.Log("[CutsceneManager] Activating video display");
            videoDisplay.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogError("[CutsceneManager] Video display is null!");
        }

        // Prepare and Play Video
        videoPlayer.gameObject.SetActive(true); // Ensure the GameObject is active
        videoPlayer.Stop(); // Reset state
        videoPlayer.time = 0; // Reset time
        videoPlayer.clip = clip;
        videoPlayer.Play();
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        Debug.Log(
            $"[CutsceneManager] Video finished naturally. Time: {vp.time}, Frame: {vp.frame}, FrameCount: {vp.frameCount}"
        );
        StopCutscene();
    }

    private void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError($"[CutsceneManager] Video Error: {message}");
        StopCutscene();
    }

    private void StopCutscene()
    {
        if (!isPlayingCutscene)
            return;

        Debug.Log("[CutsceneManager] Stopping cutscene.");
        isPlayingCutscene = false;

        if (videoPlayer != null)
        {
            videoPlayer.Stop();
            if (videoPlayer.targetTexture != null)
            {
                videoPlayer.targetTexture.Release();
            }
        }

        if (videoDisplay != null)
        {
            videoDisplay.gameObject.SetActive(false);
        }

        if (cutsceneCanvas != null)
        {
            cutsceneCanvas.gameObject.SetActive(false);
        }

        // Unpause the game
        if (GameManager.instance != null)
        {
            GameManager.instance.SetPaused(false);
        }
    }
}
