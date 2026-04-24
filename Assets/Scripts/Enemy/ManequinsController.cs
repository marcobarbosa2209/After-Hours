using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class MannequinController : MonoBehaviour
{
    [Header("Enemy Management")]
    public List<MannequinFollow> mannequins = new List<MannequinFollow>();
    public float activeDuration = 15f;   // how long they move
    public float cooldownDuration = 30f; // downtime before reactivating

    void Start()
    {
        StartCoroutine(ControlLoop());
    }

    IEnumerator ControlLoop()
    {
        while (true)
        {
            // pick 1 or 2 random mannequins
            int count = Mathf.Min(mannequins.Count, Random.Range(1, 3));

            List<MannequinFollow> chosen = new List<MannequinFollow>();
            List<int> usedIndexes = new List<int>();

            while (chosen.Count < count && chosen.Count < mannequins.Count)
            {
                int rand = Random.Range(0, mannequins.Count);
                if (!usedIndexes.Contains(rand))
                {
                    usedIndexes.Add(rand);
                    chosen.Add(mannequins[rand]);
                }
            }

            // enable movement
            foreach (var m in chosen)
                m.canMove = true;

            yield return new WaitForSeconds(activeDuration);

            // disable movement
            foreach (var m in chosen)
                m.canMove = false;

            yield return new WaitForSeconds(cooldownDuration);
        }
    }
}
