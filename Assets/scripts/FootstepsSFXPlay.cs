using UnityEngine;

public class FootstepsSFXPlay : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip grassStepSound;
    public float stepInterval = 0.6f;
    public float movementThreshold = 0.05f;

    private Vector3 lastPosition;
    private float stepTimer;

    void Start()
    {
        lastPosition = transform.position;
    }

    void Update()
    {
        Vector3 currentPosition = transform.position;
        Vector3 displacement = currentPosition - lastPosition;
        displacement.y = 0; 

        float speed = displacement.magnitude / Time.deltaTime;

        if (speed > movementThreshold)
        {
            stepTimer += Time.deltaTime;
            if (stepTimer >= stepInterval)
            {
                PlayFootstep();
                stepTimer = 0f;
            }
        }
        else
        {
            stepTimer = stepInterval;
        }

        lastPosition = currentPosition;
    }

    void PlayFootstep()
    {
        if (audioSource != null && grassStepSound != null)
        {
            audioSource.pitch = Random.Range(0.85f, 1.15f);
            audioSource.PlayOneShot(grassStepSound);
        }
    }
}
