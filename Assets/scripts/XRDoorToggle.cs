using UnityEngine;

public class XRDoorToggle : MonoBehaviour
{
    [Header("Door")]
    public bool isOpen = false;
    public bool locked = false;

    [Header("Rotation")]
    public float openAngle = 90f;
    public float openSpeed = 180f;
    public Vector3 localRotationAxis = Vector3.up;

    [Header("Audio Optional")]
    public AudioSource audioSource;
    public AudioClip openSound;
    public AudioClip closeSound;
    public AudioClip lockedSound;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Quaternion targetRotation;

    private void Awake()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.AngleAxis(openAngle, localRotationAxis.normalized);
        targetRotation = isOpen ? openRotation : closedRotation;

        transform.localRotation = targetRotation;
    }

    private void Update()
    {
        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            targetRotation,
            openSpeed * Time.deltaTime
        );
    }

    public void ToggleDoor()
    {
        if (locked)
        {
            PlaySound(lockedSound);
            return;
        }

        if (isOpen)
            CloseDoor();
        else
            OpenDoor();
    }

    public void OpenDoor()
    {
        if (locked)
        {
            PlaySound(lockedSound);
            return;
        }

        isOpen = true;
        targetRotation = openRotation;
        PlaySound(openSound);
    }

    public void CloseDoor()
    {
        if (locked)
        {
            PlaySound(lockedSound);
            return;
        }

        isOpen = false;
        targetRotation = closedRotation;
        PlaySound(closeSound);
    }

    public void LockDoor()
    {
        locked = true;
    }

    public void UnlockDoor()
    {
        locked = false;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource == null || clip == null)
            return;

        audioSource.PlayOneShot(clip);
    }
}