using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterSafeZoneAI : MonoBehaviour
{
    public enum MonsterMode
    {
        ChasePlayer,
        RoamAroundSafeZone
    }

    [Header("References")]
    public Transform player;
    public SafeZoneBox safeZone;
    public NavMeshAgent agent;

    [Header("Optional")]
    public MonoBehaviour[] oldAIScriptsToDisable;

    [Header("Chase")]
    public float chaseRefreshInterval = 0.15f;
    public float chaseStoppingDistance = 1.4f;
    public float chaseSampleRadius = 2f;

    [Header("Safe Zone Roaming")]
    public float roamRefreshMin = 1.5f;
    public float roamRefreshMax = 4f;
    public float roamPointReachedDistance = 0.8f;
    public float safeRoamSpeedMultiplier = 0.85f;

    [Header("Movement")]
    public float normalSpeed = 3.5f;
    public float chaseSpeed = 4.5f;
    public float safeRoamSpeed = 2.5f;

    [Header("Debug")]
    public MonsterMode currentMode;
    public bool playerIsSafe;
    public bool monsterTooCloseToSafeZone;
    public bool debugLogs = false;

    private float nextChaseUpdate;
    private float nextRoamUpdate;
    private Vector3 currentRoamTarget;
    private bool hasRoamTarget;

    private void Awake()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        DisableOldAIScripts();
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject foundPlayer = GameObject.FindGameObjectWithTag("Player");

            if (foundPlayer != null)
                player = foundPlayer.transform;
        }

        if (safeZone == null)
            safeZone = FindFirstObjectByType<SafeZoneBox>();

        if (agent != null)
        {
            agent.speed = normalSpeed;
            agent.stoppingDistance = chaseStoppingDistance;
        }
    }

    private void Update()
    {
        if (agent == null)
            return;

        if (safeZone == null)
        {
            ChasePlayer();
            return;
        }

        playerIsSafe = safeZone.IsPlayerSafe(player);
        monsterTooCloseToSafeZone = safeZone.IsPointInsideMonsterKeepOutZone(transform.position);

        if (playerIsSafe)
        {
            RoamAroundSafeZone();
        }
        else
        {
            ChasePlayer();
        }
    }

    private void ChasePlayer()
    {
        currentMode = MonsterMode.ChasePlayer;
        hasRoamTarget = false;

        if (player == null)
            return;

        agent.speed = chaseSpeed;
        agent.stoppingDistance = chaseStoppingDistance;

        if (Time.time < nextChaseUpdate)
            return;

        nextChaseUpdate = Time.time + chaseRefreshInterval;

        Vector3 target = player.position;

        if (NavMesh.SamplePosition(target, out NavMeshHit hit, chaseSampleRadius, NavMesh.AllAreas))
            target = hit.position;

        agent.SetDestination(target);

        if (debugLogs)
            Debug.Log(gameObject.name + " is chasing player.");
    }

    private void RoamAroundSafeZone()
    {
        currentMode = MonsterMode.RoamAroundSafeZone;

        agent.speed = safeRoamSpeed;
        agent.stoppingDistance = 0f;

        bool needsNewTarget = false;

        if (!hasRoamTarget)
            needsNewTarget = true;

        if (!agent.hasPath)
            needsNewTarget = true;

        if (!agent.pathPending && agent.remainingDistance <= roamPointReachedDistance)
            needsNewTarget = true;

        if (Time.time >= nextRoamUpdate)
            needsNewTarget = true;

        if (monsterTooCloseToSafeZone)
            needsNewTarget = true;

        if (!needsNewTarget)
            return;

        Vector3 target;

        if (monsterTooCloseToSafeZone)
        {
            if (!safeZone.TryGetRetreatPoint(transform.position, out target))
                return;
        }
        else
        {
            if (!safeZone.TryGetRandomRoamPoint(out target))
                return;
        }

        currentRoamTarget = target;
        hasRoamTarget = true;

        agent.SetDestination(currentRoamTarget);

        nextRoamUpdate = Time.time + Random.Range(roamRefreshMin, roamRefreshMax);

        if (debugLogs)
            Debug.Log(gameObject.name + " is roaming around safe zone.");
    }

    private void DisableOldAIScripts()
    {
        if (oldAIScriptsToDisable == null)
            return;

        for (int i = 0; i < oldAIScriptsToDisable.Length; i++)
        {
            if (oldAIScriptsToDisable[i] == null)
                continue;

            if (oldAIScriptsToDisable[i] == this)
                continue;

            oldAIScriptsToDisable[i].enabled = false;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!hasRoamTarget)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawSphere(currentRoamTarget, 0.25f);
        Gizmos.DrawLine(transform.position, currentRoamTarget);
    }
}