using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIDebugManager : MonoBehaviour
{
    public static UIDebugManager instance;

    [SerializeField]
    private GameObject logButtonPrefab;

    [SerializeField]
    private Transform logContainer;

    [SerializeField]
    private int maxLogs = 20;

    private List<GameObject> activeLogs = new List<GameObject>();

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

    public void Log(string message)
    {
        if (logButtonPrefab == null || logContainer == null)
            return;

        // Create log button
        GameObject logObj = Instantiate(logButtonPrefab, logContainer);
        logObj.transform.SetAsFirstSibling(); // Newest at top

        // Setup text
        TextMeshProUGUI textComp = logObj.GetComponentInChildren<TextMeshProUGUI>();
        if (textComp != null)
            textComp.text = message;

        // Setup button
        Button btn = logObj.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.AddListener(() =>
            {
                GUIUtility.systemCopyBuffer = message;
                DestroyLog(logObj);
            });
        }

        activeLogs.Add(logObj);

        // Limit logs
        if (activeLogs.Count > maxLogs)
        {
            GameObject toRemove = activeLogs[0]; // Oldest (since we add to list end but UI top? Wait. List order matters)
            // Actually if we SetAsFirstSibling, the visual order is reversed.
            // Let's just remove the oldest created.
            activeLogs.RemoveAt(0);
            Destroy(toRemove);
        }
    }

    public void DestroyLog(GameObject logObj)
    {
        if (activeLogs.Contains(logObj))
        {
            activeLogs.Remove(logObj);
        }
        Destroy(logObj);
    }
}
