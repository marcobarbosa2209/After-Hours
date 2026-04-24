using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public abstract class LobbyPage : MonoBehaviour
{
    [SerializeField]
    protected UIDocument _document;
    protected string _containerName = "container";
    protected float _transitionDuration = 0.5f;

    protected virtual void Awake()
    {
        _document = GetComponent<UIDocument>();

        if (_document == null)
        {
            Debug.LogError($"UIDocument not found on {gameObject.name}");
            return;
        }
    }

    protected virtual void InitializeVisuals()
    {
        if (_document == null)
            return;

        var container = _document.rootVisualElement.Q(_containerName);
        if (container != null)
        {
            // Ensure transition properties are set
            container.style.transitionProperty = new List<StylePropertyName>
            {
                new StylePropertyName("opacity"),
            };
            container.style.transitionDuration = new List<TimeValue>
            {
                new TimeValue(_transitionDuration, TimeUnit.Second),
            };
            container.style.transitionTimingFunction = new List<EasingFunction>
            {
                new EasingFunction(EasingMode.EaseInOut),
            };

            // Start transparent
            container.style.opacity = 0;
        }
    }

    protected virtual void Start() { }

    protected virtual void OnEnable()
    {
        InitializeVisuals();
        BindElements();
    }

    protected virtual void OnDisable() { }

    protected virtual void BindElements() { }

    public virtual void ToggleVisibility(bool visible)
    {
        if (_document == null)
            return;

        var container = _document.rootVisualElement.Q(_containerName);
        if (container != null)
        {
            container.style.opacity = visible ? 1 : 0;
            if (visible)
            {
                container.style.display = DisplayStyle.Flex;
            }
        }
        else
        {
            Debug.LogError($"Container {_containerName} not found on {gameObject.name}");
        }
    }

    public virtual void TransitionInto(LobbyPage nextPage, float duration = -1f)
    {
        if (duration < 0)
            duration = _transitionDuration;
        StartCoroutine(TransitionRoutine(nextPage, duration));
    }

    protected virtual IEnumerator TransitionRoutine(LobbyPage nextPage, float duration)
    {
        // Start fading out current page
        ToggleVisibility(false);

        // Start fading in next page immediately (Cross-Fade)
        if (nextPage != null)
        {
            nextPage.gameObject.SetActive(true);
            // Wait a frame to ensure layout and styles are applied
            yield return null;
            nextPage.ToggleVisibility(true);
        }

        // Wait for the transition to finish
        yield return new WaitForSeconds(duration);

        // Deactivate current page
        var container = _document.rootVisualElement.Q(_containerName);
        if (container != null)
        {
            container.style.display = DisplayStyle.None;
        }

        gameObject.SetActive(false);
    }

    public virtual void Show()
    {
        gameObject.SetActive(true);
        // Wait a frame might be needed if we just activated it
        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        yield return null;
        ToggleVisibility(true);
    }

    public virtual void Hide()
    {
        ToggleVisibility(false);
    }
}
