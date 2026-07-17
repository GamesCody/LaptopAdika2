using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class NPCPatrol : MonoBehaviour
{
    public string npcID = "NPC_1";
    public Transform[] patrolPoints;
    public float waitTime = 2f;

    [SerializeField] private bool restoreSavedStateOnStart = false;

    private NavMeshAgent agent;
    private int currentPointIndex = 0;
    private float waitTimer;
    private bool playerInRange = false;
    private Transform player;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (restoreSavedStateOnStart && PlayerPositionManager.Instance != null)
            PlayerPositionManager.Instance.RestoreNPCTransform(npcID, transform);

        StartCoroutine(StartPatrolNextFrame());
    }

    private IEnumerator StartPatrolNextFrame()
    {
        yield return null;
        GoToNextPoint();
    }

    private void Update()
    {
        if (agent == null || !enabled)
            return;

        if (playerInRange && player != null)
        {
            agent.isStopped = true;

            Vector3 direction = player.position - transform.position;
            direction.y = 0f;
            if (direction.magnitude > 0.1f)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 5f);
            }
        }
        else
        {
            if (agent.remainingDistance < 0.2f && !agent.pathPending)
            {
                waitTimer += Time.deltaTime;
                if (waitTimer >= waitTime)
                {
                    GoToNextPoint();
                    waitTimer = 0f;
                }
            }
        }
    }

    private void GoToNextPoint()
    {
        if (agent == null || patrolPoints == null || patrolPoints.Length == 0)
            return;

        agent.isStopped = false;
        agent.SetDestination(patrolPoints[currentPointIndex].position);
        currentPointIndex = (currentPointIndex + 1) % patrolPoints.Length;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInRange = true;
        player = other.transform;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInRange = false;
        player = null;
        GoToNextPoint();
    }

    public void SaveState()
    {
        if (PlayerPositionManager.Instance != null)
            PlayerPositionManager.Instance.SaveNPCTransform(npcID, transform);
    }
}
