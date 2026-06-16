using UnityEngine;
using UnityEngine.InputSystem;

public class VRDoorInteractor : MonoBehaviour
{
    [Header("Input")]
    public InputActionProperty interactAction;

    [Header("Raycast")]
    public float interactDistance = 3f;
    public LayerMask doorLayer;

    void Update()
    {
        if (interactAction.action.WasPressedThisFrame())
        {
            TryInteract();
        }
    }

    private void TryInteract()
    {
        Ray ray = new Ray(transform.position, transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, doorLayer))
        {
            VRDoorController door = hit.collider.GetComponentInParent<VRDoorController>();

            if (door != null)
            {
                door.ToggleDoor();
            }
        }
    }
}