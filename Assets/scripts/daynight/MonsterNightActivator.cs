using UnityEngine;

public class MonsterNightActivator : MonoBehaviour
{
    [Header("References")]
    public DayNightCycle dayNightCycle;
    public GameObject monsterObject;

    [Header("Activation")]
    public int appearOnNight = 1;
    public bool activateOnlyOnce = true;
    public bool deactivateOnDay = true;
    public bool startDisabled = true;

    [Header("Debug")]
    public bool activatedAlready = false;

    private void Awake()
    {
        if (startDisabled && monsterObject != null)
            monsterObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (dayNightCycle == null)
            dayNightCycle = FindFirstObjectByType<DayNightCycle>();

        if (dayNightCycle != null)
        {
            dayNightCycle.OnNightStarted += HandleNightStarted;
            dayNightCycle.OnDayStarted += HandleDayStarted;
        }
    }

    private void Start()
    {
        if (dayNightCycle == null)
            return;

        if (dayNightCycle.IsCurrentlyNight && dayNightCycle.currentNight == appearOnNight)
            ActivateMonster();
    }

    private void OnDisable()
    {
        if (dayNightCycle != null)
        {
            dayNightCycle.OnNightStarted -= HandleNightStarted;
            dayNightCycle.OnDayStarted -= HandleDayStarted;
        }
    }

    private void HandleNightStarted(int nightNumber)
    {
        if (nightNumber != appearOnNight)
            return;

        if (activateOnlyOnce && activatedAlready)
            return;

        ActivateMonster();
    }

    private void HandleDayStarted(int dayNumber)
    {
        if (!deactivateOnDay)
            return;

        DeactivateMonster();
    }

    private void ActivateMonster()
    {
        if (monsterObject == null)
            return;

        monsterObject.SetActive(true);
        activatedAlready = true;
    }

    private void DeactivateMonster()
    {
        if (monsterObject == null)
            return;

        monsterObject.SetActive(false);
    }
}