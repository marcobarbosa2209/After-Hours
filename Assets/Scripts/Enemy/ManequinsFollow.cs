using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

public class MannequinFollow : MonoBehaviour
{
    [Header("Movement & Damage")]
    public float speed = 3.5f;
    public int dmg = 50;
    public float stoppingDistance = 1.5f;

    [Header("Visibility / Freeze Logic")]
    public float viewAngle = 70f;
    public float viewDistance = 20f;
    public SanityManager sanityManager;

    private NavMeshAgent agent;
    private List<Transform> playerCameras = new List<Transform>();
    private List<Transform> playerBodies = new List<Transform>();

    private Transform target;
    private bool isBeingWatched = false;

    [HideInInspector] public bool canMove = false;

    IEnumerator FindPlayersRoutine()
    {
        while (true)
        {
            playerBodies.Clear();
            playerCameras.Clear();

            GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
            foreach (GameObject pl in players)
            {
                playerBodies.Add(pl.transform);
                Camera cam = pl.GetComponentInChildren<Camera>();
                if (cam != null)
                    playerCameras.Add(cam.transform);
            }

            yield return new WaitForSeconds(1f);
        }
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("MannequinFollow requires a NavMeshAgent.");
            enabled = false;
            return;
        }
    }

    void Start()
    {
        agent.speed = speed;
        agent.stoppingDistance = stoppingDistance;
        StartCoroutine(FindPlayersRoutine());
    }

    void Update()
    {
        if (!canMove) // if frozen by controller, don't move
        {
            agent.isStopped = true;
            return;
        }

        if (playerBodies.Count == 0) return;

        target = GetClosestPlayer();

        isBeingWatched = false;
        foreach (Transform cam in playerCameras)
        {
            if (IsPlayerLookingAtMe(cam))
            {
                isBeingWatched = true;
                break;
            }
        }

        if (isBeingWatched)
        {
            agent.isStopped = true;
        }
        else
        {
            agent.isStopped = false;
            if (target != null)
            {
                agent.SetDestination(target.position);
            }
        }
    }

    void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            Debug.Log("Player hit!");

            if (sanityManager != null)
            {
                sanityManager.Dmgtaken(dmg * Time.deltaTime);
            }
            else
            {
                Debug.LogWarning("SanityManager reference is null!");
            }
        }
    }

    private bool IsPlayerLookingAtMe(Transform playerCamera)
    {
        if (playerCamera == null) return false;

        Vector3 dirToMe = transform.position - playerCamera.position;
        float distanceToMe = dirToMe.magnitude;
        if (distanceToMe > viewDistance) return false;

        dirToMe.Normalize();
        float angle = Vector3.Angle(playerCamera.forward, dirToMe);
        if (angle > viewAngle * 0.5f) return false;

        if (Physics.Raycast(playerCamera.position, dirToMe, out RaycastHit hit, viewDistance))
        {
            if (hit.transform == transform)
                return true;
        }
        return false;
    }

    private Transform GetClosestPlayer()
    {
        Transform closest = null;
        float bestDist = Mathf.Infinity;
        foreach (Transform pl in playerBodies)
        {
            float d = Vector3.Distance(transform.position, pl.position);
            if (d < bestDist)
            {
                bestDist = d;
                closest = pl;
            }
        }
        return closest;
    }
}
