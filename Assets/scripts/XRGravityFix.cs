using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class XRGravityFix : MonoBehaviour
{
    [Header("Gravity")]
    public float gravity = -20f;
    public float groundedForce = -2f;

    [Header("Ground Snap")]
    public bool snapToGroundWhenClose = true;
    public float groundCheckDistance = 0.35f;
    public LayerMask groundMask = ~0;

    private CharacterController characterController;
    private float verticalVelocity;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    private void Update()
    {
        ApplyGravity();
    }

    private void ApplyGravity()
    {
        if (characterController == null)
            return;

        if (characterController.isGrounded)
        {
            if (verticalVelocity < 0f)
                verticalVelocity = groundedForce;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 velocity = Vector3.up * verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);

        if (snapToGroundWhenClose)
            SnapToGroundIfClose();
    }

    private void SnapToGroundIfClose()
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            if (!characterController.isGrounded && verticalVelocity <= 0f)
            {
                float bottomY = transform.position.y + characterController.center.y - characterController.height * 0.5f;
                float difference = bottomY - hit.point.y;

                if (difference > 0f && difference < groundCheckDistance)
                {
                    characterController.Move(Vector3.down * difference);
                    verticalVelocity = groundedForce;
                }
            }
        }
    }
}