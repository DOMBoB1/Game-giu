using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class NPCMumbleSpeaker : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip[] mumbleClips;

    [Header("Repeat")]
    public bool playOnStart = true;
    public Vector2 delayBetweenMumbles = new Vector2(8f, 18f);

    [Header("Player Distance")]
    public bool onlyWhenPlayerIsNear = true;
    public Transform player;
    public float talkDistance = 6f;

    [Header("Sound Settings")]
    [Range(0f, 1f)]
    public float volume = 1f;

    public bool use3DSound = true;
    public bool randomPitch = true;
    public Vector2 pitchRange = new Vector2(0.92f, 1.08f);

    private AudioSource audioSource;
    private float nextTalkTime;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.volume = volume;

        if (use3DSound)
        {
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 1.5f;
            audioSource.maxDistance = 12f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
        }
        else
        {
            audioSource.spatialBlend = 0f;
        }
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject foundPlayer = GameObject.FindGameObjectWithTag("Player");

            if (foundPlayer != null)
                player = foundPlayer.transform;
        }

        if (playOnStart)
            nextTalkTime = Time.time + 0.5f;
        else
            ScheduleNextMumble();
    }

    private void Update()
    {
        if (mumbleClips == null || mumbleClips.Length == 0)
            return;

        if (audioSource.isPlaying)
            return;

        if (Time.time < nextTalkTime)
            return;

        if (onlyWhenPlayerIsNear && !IsPlayerNear())
            return;

        PlayMumble();
    }

    private void PlayMumble()
    {
        AudioClip clip = mumbleClips[Random.Range(0, mumbleClips.Length)];

        if (clip == null)
        {
            ScheduleNextMumble();
            return;
        }

        audioSource.volume = volume;

        if (randomPitch)
            audioSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
        else
            audioSource.pitch = 1f;

        audioSource.clip = clip;
        audioSource.Play();

        float delay = Random.Range(delayBetweenMumbles.x, delayBetweenMumbles.y);
        nextTalkTime = Time.time + clip.length + delay;
    }

    private void ScheduleNextMumble()
    {
        nextTalkTime = Time.time + Random.Range(delayBetweenMumbles.x, delayBetweenMumbles.y);
    }

    private bool IsPlayerNear()
    {
        if (player == null)
            return true;

        float distance = Vector3.Distance(transform.position, player.position);
        return distance <= talkDistance;
    }
}