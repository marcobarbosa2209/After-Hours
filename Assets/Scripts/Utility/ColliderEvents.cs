using System;
using UnityEngine;

/// <summary>
/// Converts Unity's OnTriggerEnter/OnTriggerExit callbacks into C# events
/// Attach this to any GameObject with a Collider to expose trigger events
/// </summary>
[RequireComponent(typeof(Collider))]
public class ColliderEvents : MonoBehaviour
{
    public event Action<GameObject> onTriggerEnter;
    public event Action<GameObject> onTriggerExit;
    public event Action<GameObject> onTriggerStay;

    void OnTriggerEnter(Collider other)
    {
        onTriggerEnter?.Invoke(other.gameObject);
    }

    void OnTriggerExit(Collider other)
    {
        onTriggerExit?.Invoke(other.gameObject);
    }

    void OnTriggerStay(Collider other)
    {
        onTriggerStay?.Invoke(other.gameObject);
    }
}
