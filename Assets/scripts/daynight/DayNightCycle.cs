using System;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public event Action<int> OnNightStarted;
    public event Action<int> OnDayStarted;

    [Header("Time")]
    [Range(0f, 1f)]
    public float timeOfDay = 0.30f;

    public float dayLengthMinutes = 5f;
    public float nightLengthMinutes = 5f;
    public bool cycleEnabled = true;

    [Header("Start Settings")]
    public bool resetTimeOnPlay = true;

    [Range(0f, 1f)]
    public float startTimeOfDay = 0.30f;

    public bool resetCountersOnPlay = true;

    [Header("Day Counter")]
    public int currentDay = 1;
    public int currentNight = 0;
    public int daysPassed = 0;
    public int nightsPassed = 0;

    [Header("Sun")]
    public Light sun;
    public float sunYaw = -30f;

    [Header("Skyboxes")]
    public Material nightSkybox;
    public Material sunriseSkybox;
    public Material daySkybox;
    public Material sunsetSkybox;

    [Header("Lighting")]
    public Gradient sunColor;
    public Gradient ambientColor;
    public Gradient fogColor;

    public AnimationCurve sunIntensity;
    public AnimationCurve ambientIntensity;

    [Header("Fog")]
    public bool useFog = true;
    public float dayFogDensity = 0.006f;
    public float nightFogDensity = 0.018f;

    [Header("Skybox Rotation")]
    public bool rotateSkybox = true;
    public float skyboxRotationSpeed = 1.5f;

    private Material currentSkybox;
    private Material runtimeNightSkybox;
    private Material runtimeSunriseSkybox;
    private Material runtimeDaySkybox;
    private Material runtimeSunsetSkybox;

    private float skyboxRotation;
    private float giTimer;
    private bool wasNight;

    private const float SunriseStart = 0.25f;
    private const float SunriseEnd = 0.35f;
    private const float SunsetStart = 0.65f;
    private const float NightStart = 0.75f;

    public bool IsCurrentlyNight
    {
        get { return IsNight(timeOfDay); }
    }

    public bool IsCurrentlyDay
    {
        get { return !IsNight(timeOfDay); }
    }

    private void Reset()
    {
        timeOfDay = 0.30f;
        startTimeOfDay = 0.30f;
        dayLengthMinutes = 5f;
        nightLengthMinutes = 5f;
        resetTimeOnPlay = true;
        resetCountersOnPlay = true;

        sunIntensity = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.20f, 0.00f),
            new Keyframe(0.30f, 0.55f),
            new Keyframe(0.50f, 1.25f),
            new Keyframe(0.70f, 0.65f),
            new Keyframe(0.80f, 0.00f),
            new Keyframe(1.00f, 0.00f)
        );

        ambientIntensity = new AnimationCurve(
            new Keyframe(0.00f, 0.18f),
            new Keyframe(0.25f, 0.35f),
            new Keyframe(0.50f, 1.00f),
            new Keyframe(0.75f, 0.45f),
            new Keyframe(1.00f, 0.18f)
        );

        sunColor = new Gradient();
        sunColor.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.20f, 0.28f, 0.55f), 0.00f),
                new GradientColorKey(new Color(1.00f, 0.55f, 0.28f), 0.25f),
                new GradientColorKey(new Color(1.00f, 0.94f, 0.80f), 0.50f),
                new GradientColorKey(new Color(1.00f, 0.45f, 0.20f), 0.75f),
                new GradientColorKey(new Color(0.20f, 0.28f, 0.55f), 1.00f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            }
        );

        ambientColor = new Gradient();
        ambientColor.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.05f, 0.07f, 0.16f), 0.00f),
                new GradientColorKey(new Color(0.55f, 0.42f, 0.35f), 0.25f),
                new GradientColorKey(new Color(0.80f, 0.86f, 1.00f), 0.50f),
                new GradientColorKey(new Color(0.60f, 0.34f, 0.25f), 0.75f),
                new GradientColorKey(new Color(0.05f, 0.07f, 0.16f), 1.00f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            }
        );

        fogColor = new Gradient();
        fogColor.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.02f, 0.03f, 0.08f), 0.00f),
                new GradientColorKey(new Color(0.62f, 0.48f, 0.38f), 0.25f),
                new GradientColorKey(new Color(0.70f, 0.80f, 0.95f), 0.50f),
                new GradientColorKey(new Color(0.55f, 0.30f, 0.24f), 0.75f),
                new GradientColorKey(new Color(0.02f, 0.03f, 0.08f), 1.00f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            }
        );
    }

    private void Awake()
    {
        runtimeNightSkybox = CloneMaterial(nightSkybox);
        runtimeSunriseSkybox = CloneMaterial(sunriseSkybox);
        runtimeDaySkybox = CloneMaterial(daySkybox);
        runtimeSunsetSkybox = CloneMaterial(sunsetSkybox);
    }

    private void Start()
    {
        InitializeStartState();
        ApplyCycle(true);

        if (wasNight)
        {
            if (currentNight <= 0)
                currentNight = 1;

            if (nightsPassed <= 0)
                nightsPassed = 1;

            OnNightStarted?.Invoke(currentNight);
        }
    }

    private void Update()
    {
        UpdateTime();
        CheckDayNightChange();
        ApplyCycle(false);
    }

    private void InitializeStartState()
    {
        if (resetTimeOnPlay)
            timeOfDay = startTimeOfDay;

        if (resetCountersOnPlay)
        {
            currentDay = 1;
            currentNight = 0;
            daysPassed = 0;
            nightsPassed = 0;
        }

        wasNight = IsNight(timeOfDay);
    }

    private void UpdateTime()
    {
        if (!cycleEnabled)
            return;

        bool night = IsNight(timeOfDay);

        float segmentLength = 0.5f;
        float segmentMinutes = night ? nightLengthMinutes : dayLengthMinutes;

        if (segmentMinutes <= 0f)
            return;

        timeOfDay += Time.deltaTime * segmentLength / (segmentMinutes * 60f);

        if (timeOfDay > 1f)
            timeOfDay -= 1f;
    }

    private void CheckDayNightChange()
    {
        bool isNightNow = IsNight(timeOfDay);

        if (!wasNight && isNightNow)
        {
            currentNight++;
            nightsPassed = currentNight;

            OnNightStarted?.Invoke(currentNight);
        }

        if (wasNight && !isNightNow)
        {
            daysPassed++;
            currentDay++;

            OnDayStarted?.Invoke(currentDay);
        }

        wasNight = isNightNow;
    }

    private void ApplyCycle(bool forceSkyboxUpdate)
    {
        UpdateSun();
        UpdateEnvironment();
        UpdateSkybox(forceSkyboxUpdate);
    }

    private void UpdateSun()
    {
        if (sun == null)
            return;

        float sunAngle = timeOfDay * 360f - 90f;

        sun.transform.rotation = Quaternion.Euler(sunAngle, sunYaw, 0f);
        sun.color = sunColor.Evaluate(timeOfDay);
        sun.intensity = Mathf.Max(0f, sunIntensity.Evaluate(timeOfDay));

        sun.enabled = !IsNight(timeOfDay);
    }

    private void UpdateEnvironment()
    {
        RenderSettings.ambientLight = ambientColor.Evaluate(timeOfDay);
        RenderSettings.ambientIntensity = Mathf.Max(0f, ambientIntensity.Evaluate(timeOfDay));

        RenderSettings.fog = useFog;
        RenderSettings.fogColor = fogColor.Evaluate(timeOfDay);

        float fogT = IsNight(timeOfDay) ? 1f : 0f;
        float sunsetBoost = Mathf.InverseLerp(0.60f, 0.75f, timeOfDay) * Mathf.InverseLerp(0.85f, 0.75f, timeOfDay);

        float density = Mathf.Lerp(dayFogDensity, nightFogDensity, fogT);
        density += sunsetBoost * 0.004f;

        RenderSettings.fogDensity = density;
    }

    private void UpdateSkybox(bool force)
    {
        Material selected = GetSkyboxForTime();

        if (selected != null && (force || selected != currentSkybox))
        {
            currentSkybox = selected;
            RenderSettings.skybox = currentSkybox;
            DynamicGI.UpdateEnvironment();
        }

        if (rotateSkybox && currentSkybox != null && currentSkybox.HasProperty("_Rotation"))
        {
            skyboxRotation += skyboxRotationSpeed * Time.deltaTime;
            currentSkybox.SetFloat("_Rotation", skyboxRotation);
        }

        giTimer += Time.deltaTime;

        if (giTimer >= 8f)
        {
            giTimer = 0f;
            DynamicGI.UpdateEnvironment();
        }
    }

    private Material GetSkyboxForTime()
    {
        if (timeOfDay < SunriseStart)
            return runtimeNightSkybox;

        if (timeOfDay < SunriseEnd)
            return runtimeSunriseSkybox != null ? runtimeSunriseSkybox : runtimeDaySkybox;

        if (timeOfDay < SunsetStart)
            return runtimeDaySkybox;

        if (timeOfDay < NightStart)
            return runtimeSunsetSkybox != null ? runtimeSunsetSkybox : runtimeDaySkybox;

        return runtimeNightSkybox;
    }

    private bool IsNight(float t)
    {
        return t < SunriseStart || t >= NightStart;
    }

    public bool IsNightNow
    {
        get { return IsNight(timeOfDay); }
    }

    public bool IsDayNow
    {
        get { return !IsNightNow; }
    }

    private Material CloneMaterial(Material source)
    {
        if (source == null)
            return null;

        return new Material(source);
    }
}