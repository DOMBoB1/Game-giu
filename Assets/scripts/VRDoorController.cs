using UnityEngine;

public class VRDoorController : MonoBehaviour
{
    [Header("Door")]
    public Transform doorPivot;
    public float openAngle = 90f;
    public float openSpeed = 3f;

    [Header("Interaction")]
    public bool playerInRange = false;

    private bool isOpen = false;
    private Quaternion closedRotation;
    private Quaternion openRotation;

    void Start()
    {
        if (doorPivot == null)
        {
            doorPivot = transform;
        }

        closedRotation = doorPivot.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
    }

    void Update()
    {
        Quaternion targetRotation = isOpen ? openRotation : closedRotation;

        doorPivot.localRotation = Quaternion.Slerp(
            doorPivot.localRotation,
            targetRotation,
            Time.deltaTime * openSpeed
        );
    }

    public void ToggleDoor()
    {
        if (!playerInRange)
            return;

        isOpen = !isOpen;
    }

    public void OpenDoor()
    {
        if (!playerInRange)
            return;

        isOpen = true;
    }

    public void CloseDoor()
    {
        if (!playerInRange)
            return;

        isOpen = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.CompareTag("MainCamera") || other.CompareTag("Controller"))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || other.CompareTag("MainCamera") || other.CompareTag("Controller"))
        {
            playerInRange = false;
        }
    }
}