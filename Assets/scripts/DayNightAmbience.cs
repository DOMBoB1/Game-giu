using UnityEngine;

public class DayNightAmbience : MonoBehaviour
{
    [Header("References")]
    public DayNightCycle dayNightCycle;

    [Header("Day Ambience")]
    public AudioClip[] dayLoops;

    [Header("Night Ambience")]
    public AudioClip[] nightLoops;

    [Header("Random Day Sounds")]
    public AudioClip[] dayRandomSounds;

    [Header("Random Night Sounds")]
    public AudioClip[] nightRandomSounds;

    [Header("Volume")]
    [Range(0f, 1f)]
    public float masterVolume = 1f;

    [Range(0f, 1f)]
    public float dayVolume = 0.6f;

    [Range(0f, 1f)]
    public float nightVolume = 0.85f;

    [Range(0f, 1f)]
    public float randomVolume = 0.75f;

    [Header("Fade")]
    public float fadeSpeed = 1.5f;

    [Header("Random Sounds Timing")]
    public bool useRandomSounds = true;
    public Vector2 dayRandomDelay = new Vector2(15f, 35f);
    public Vector2 nightRandomDelay = new Vector2(8f, 22f);

    [Header("Audio Sources")]
    public AudioSource daySource;
    public AudioSource nightSource;
    public AudioSource randomSource;

    [Header("Debug")]
    public bool debugLogs = false;

    private bool currentNightState;
    private bool lastNightState;
    private float nextRandomTime;

    private void Awake()
    {
        if (dayNightCycle == null)
            dayNightCycle = GetComponent<DayNightCycle>();

        CreateSourcesIfMissing();
        SetupSources();
    }

    private void Start()
    {
        if (dayNightCycle == null)
        {
            Debug.LogError("DayNightSoundController: DayNightCycle is missing.");
            enabled = false;
            return;
        }

        currentNightState = dayNightCycle.IsNightNow;
        lastNightState = currentNightState;

        StartCorrectAmbience();
        ScheduleNextRandomSound();

        ApplyInstantVolume();
    }

    private void Update()
    {
        if (dayNightCycle == null)
            return;

        currentNightState = dayNightCycle.IsNightNow;

        if (currentNightState != lastNightState)
        {
            lastNightState = currentNightState;
            OnDayNightChanged();
        }

        UpdateVolumeFade();
        UpdateRandomSounds();
    }

    private void OnDayNightChanged()
    {
        if (currentNightState)
        {
            PlayRandomLoop(nightSource, nightLoops);

            if (debugLogs)
                Debug.Log("Sound changed to night ambience.");
        }
        else
        {
            PlayRandomLoop(daySource, dayLoops);

            if (debugLogs)
                Debug.Log("Sound changed to day ambience.");
        }

        ScheduleNextRandomSound();
    }

    private void StartCorrectAmbience()
    {
        PlayRandomLoop(daySource, dayLoops);
        PlayRandomLoop(nightSource, nightLoops);
    }

    private void UpdateVolumeFade()
    {
        float targetDayVolume = currentNightState ? 0f : masterVolume * dayVolume;
        float targetNightVolume = currentNightState ? masterVolume * nightVolume : 0f;

        if (daySource != null)
        {
            daySource.volume = Mathf.MoveTowards(
                daySource.volume,
                targetDayVolume,
                fadeSpeed * Time.deltaTime
            );
        }

        if (nightSource != null)
        {
            nightSource.volume = Mathf.MoveTowards(
                nightSource.volume,
                targetNightVolume,
                fadeSpeed * Time.deltaTime
            );
        }
    }

    private void ApplyInstantVolume()
    {
        if (daySource != null)
            daySource.volume = currentNightState ? 0f : masterVolume * dayVolume;

        if (nightSource != null)
            nightSource.volume = currentNightState ? masterVolume * nightVolume : 0f;

        if (randomSource != null)
            randomSource.volume = masterVolume * randomVolume;
    }

    private void UpdateRandomSounds()
    {
        if (!useRandomSounds)
            return;

        if (randomSource == null)
            return;

        if (Time.time < nextRandomTime)
            return;

        AudioClip[] clips = currentNightState ? nightRandomSounds : dayRandomSounds;
        AudioClip clip = PickRandomClip(clips, null);

        if (clip != null)
        {
            randomSource.volume = masterVolume * randomVolume;
            randomSource.pitch = Random.Range(0.95f, 1.05f);
            randomSource.PlayOneShot(clip);
        }

        ScheduleNextRandomSound();
    }

    private void ScheduleNextRandomSound()
    {
        Vector2 delay = currentNightState ? nightRandomDelay : dayRandomDelay;

        if (delay.x < 0f)
            delay.x = 0f;

        if (delay.y < delay.x)
            delay.y = delay.x + 1f;

        nextRandomTime = Time.time + Random.Range(delay.x, delay.y);
    }

    private void PlayRandomLoop(AudioSource source, AudioClip[] clips)
    {
        if (source == null)
            return;

        AudioClip clip = PickRandomClip(clips, source.clip);

        if (clip == null)
            return;

        source.clip = clip;
        source.loop = true;
        source.spatialBlend = 0f;
        source.playOnAwake = false;

        if (!source.isPlaying)
            source.Play();
        else
            source.Play();
    }

    private AudioClip PickRandomClip(AudioClip[] clips, AudioClip avoidClip)
    {
        if (clips == null || clips.Length == 0)
            return null;

        for (int i = 0; i < 20; i++)
        {
            AudioClip clip = clips[Random.Range(0, clips.Length)];

            if (clip == null)
                continue;

            if (clips.Length > 1 && clip == avoidClip)
                continue;

            return clip;
        }

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null)
                return clips[i];
        }

        return null;
    }

    private void CreateSourcesIfMissing()
    {
        if (daySource == null)
            daySource = CreateAudioSource("Day Ambience Source", true);

        if (nightSource == null)
            nightSource = CreateAudioSource("Night Ambience Source", true);

        if (randomSource == null)
            randomSource = CreateAudioSource("Random Ambience Source", false);
    }

    private AudioSource CreateAudioSource(string objectName, bool loop)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(transform);
        obj.transform.localPosition = Vector3.zero;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;

        AudioSource source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.dopplerLevel = 0f;

        return source;
    }

    private void SetupSources()
    {
        SetupSource(daySource, true);
        SetupSource(nightSource, true);
        SetupSource(randomSource, false);
    }

    private void SetupSource(AudioSource source, bool loop)
    {
        if (source == null)
            return;

        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.volume = 0f;
    }

    private void OnValidate()
    {
        if (fadeSpeed < 0f)
            fadeSpeed = 0f;

        if (dayRandomDelay.x < 0f)
            dayRandomDelay.x = 0f;

        if (dayRandomDelay.y < dayRandomDelay.x)
            dayRandomDelay.y = dayRandomDelay.x + 1f;

        if (nightRandomDelay.x < 0f)
            nightRandomDelay.x = 0f;

        if (nightRandomDelay.y < nightRandomDelay.x)
            nightRandomDelay.y = nightRandomDelay.x + 1f;
    }
}