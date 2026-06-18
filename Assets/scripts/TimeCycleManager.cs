using UnityEngine;

public class TimeCycleManager : MonoBehaviour
{
    public Light sunLight;
    [Tooltip("Total minutes for a full day/night cycle")]
    public float dayLengthInMinutes = 15f;

    private float degreesPerSecond;

    void Start()
    {
        degreesPerSecond = 360f / (dayLengthInMinutes * 60f);
    }

    void Update()
    {
        if (sunLight != null)
        {
            sunLight.transform.Rotate(Vector3.right, degreesPerSecond * Time.deltaTime, Space.World);

            DynamicGI.UpdateEnvironment();
        }
    }
}
