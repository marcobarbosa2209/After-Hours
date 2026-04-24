using System.Collections.Generic;
using UnityEngine;

public class LightmapSwitcher : MonoBehaviour
{
    private static List<LightmapSwitcher> switchers = new List<LightmapSwitcher>();
    private int originalIndex = -1;

    private void Awake()
    {
        switchers.Add(this);
        Renderer ren = GetComponent<Renderer>();
        if (ren != null)
        {
            originalIndex = ren.lightmapIndex;
        }
        else
        {
            originalIndex = GetComponent<Terrain>()?.lightmapIndex ?? -1;
        }
    }

    public void ToggleLights(bool value)
    {
        if (this == null)
            return;
        Renderer ren = GetComponent<Renderer>();
        if (ren != null)
        {
            if (value)
            {
                ren.lightmapIndex = originalIndex;
            }
            else
            {
                ren.lightmapIndex = -1;
            }
        }
        else
        {
            Terrain terrain = GetComponent<Terrain>();
            if (terrain != null)
            {
                if (value)
                {
                    terrain.lightmapIndex = originalIndex;
                }
                else
                {
                    terrain.lightmapIndex = -1;
                }
            }
        }
    }

    public static void Night()
    {
        foreach (LightmapSwitcher switcher in switchers)
            switcher.ToggleLights(true);
    }

    public static void Day()
    {
        foreach (LightmapSwitcher switcher in switchers)
            switcher.ToggleLights(false);
    }
}
