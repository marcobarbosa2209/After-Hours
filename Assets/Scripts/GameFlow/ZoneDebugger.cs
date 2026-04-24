using UnityEngine;

public class ZoneDebugger : MonoBehaviour
{
    void Awake()
    {
        Debug.Log($"[AWAKE] {gameObject.name} está ATIVO");
    }

    void OnDisable()
    {
        Debug.LogError($"⚠️ {gameObject.name} FOI DESATIVADO!");
        Debug.LogError($"Stack Trace:\n{System.Environment.StackTrace}");
    }
}