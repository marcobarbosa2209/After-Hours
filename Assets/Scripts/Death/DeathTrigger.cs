using System.Collections;
using Photon.Pun;
using UnityEngine;

public class DeathTrigger : MonoBehaviourPunCallbacks
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Player has entered the death trigger");

            PhotonView pv = other.GetComponent<PhotonView>();
            if (pv != null)
            {
                Debug.Log($"Player {pv.OwnerActorNr} has entered the death trigger");
                DeathManager.instance.KillPlayer(pv.OwnerActorNr);
            }

            StartCoroutine(WaitAndReenableCollider());
        }
    }

    IEnumerator WaitAndReenableCollider()
    {
        GetComponent<Collider>().enabled = false;
        yield return new WaitForSeconds(2f);
        GetComponent<Collider>().enabled = true;
    }
}
