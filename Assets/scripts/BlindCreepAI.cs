using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class BlindMonsterAI : MonoBehaviour
{
    [Header("Setup")]
    public Transform player;
    public float hearingRadius = 20f;
    public float attackDistance = 2.5f;

    [Header("Wandering Settings")]
    public float wanderRadius = 15f;
    public float minWaitTime = 2f;
    public float maxWaitTime = 6f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip alertSound;
    public AudioClip attackSound;

    private NavMeshAgent agent;
    private Animator anim;
    private Vector3 targetSoundPosition;
    private bool hearsPlayer = false;
    private bool playedAlert = false;
    private bool isWandering = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();

        StartCoroutine(WanderRoutine());
    }

    void Update()
    {
        if (player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        bool playerIsMakingNoise = (distanceToPlayer < hearingRadius && Input.GetKey(KeyCode.LeftShift))
                                   || (distanceToPlayer < 4f);

        if (playerIsMakingNoise)
        {
            if (!hearsPlayer)
            {
                isWandering = false;
                StopAllCoroutines();
            }

            hearsPlayer = true;
            targetSoundPosition = player.position;

            anim.SetBool("Alerted", true);

            if (!playedAlert && alertSound != null)
            {
                audioSource.PlayOneShot(alertSound);
                playedAlert = true;
            }
        }

        if (hearsPlayer)
        {
            if (distanceToPlayer <= attackDistance)
            {
                agent.isStopped = true;
                anim.SetBool("IsAttacking", true);
                anim.SetFloat("Speed", 0);

                if (!audioSource.isPlaying && attackSound != null)
                    audioSource.PlayOneShot(attackSound);
            }
            else
            {
                agent.isStopped = false;
                agent.SetDestination(targetSoundPosition);
                anim.SetFloat("Speed", agent.velocity.magnitude / agent.speed);
                anim.SetBool("IsAttacking", false);

                if (Vector3.Distance(transform.position, targetSoundPosition) < 1.5f)
                {
                    hearsPlayer = false;
                    playedAlert = false;

                    anim.SetBool("Alerted", false);
                    StartCoroutine(WanderRoutine());
                }
            }
        }
        else if (!isWandering)
        {
            agent.isStopped = true;
            anim.SetFloat("Speed", 0);
            anim.SetBool("IsAttacking", false);
        }
    }

    IEnumerator WanderRoutine()
    {
        while (true)
        {
            isWandering = true;

            anim.SetBool("Alerted", false);

            yield return new WaitForSeconds(Random.Range(minWaitTime, maxWaitTime));

            Vector3 randomDirection = Random.insideUnitSphere * wanderRadius;
            randomDirection += transform.position;
            NavMeshHit navHit;

            if (NavMesh.SamplePosition(randomDirection, out navHit, wanderRadius, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(navHit.position);

                while (agent.remainingDistance > agent.stoppingDistance + 0.5f)
                {
                    anim.SetFloat("Speed", agent.velocity.magnitude / agent.speed);
                    yield return null;
                }

                agent.isStopped = true;
                anim.SetFloat("Speed", 0);
            }
        }
    }
}