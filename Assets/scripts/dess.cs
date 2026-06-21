using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class dess : MonoBehaviour
{
    public enum ControlMode
    {
        Auto,
        Desktop,
        VR
    }

    [Header("Mode")]
    public ControlMode controlMode = ControlMode.Auto;
    public bool lockCursorOnPlay = true;
    public int waitFramesBeforeModeCheck = 20;

    [Header("References")]
    public Transform viewCamera;
    public CharacterController characterController;
    public Transform spawnPoint;

    [Header("Spawn")]
    public bool useSpawnPoint = true;
    public bool spawnExactlyAtSpawnPoint = true;
    public bool snapToGroundAfterSpawn = false;
    public LayerMask groundMask = ~0;
    public float groundRayStartHeight = 20f;
    public float groundRayDistance = 100f;
    public float spawnHeightOffset = 0.05f;

    [Header("Desktop Movement")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 9f;
    public float gravity = -20f;
    public float jumpHeight = 1.2f;

    [Header("Desktop Mouse Look")]
    public float mouseSensitivity = 0.18f;
    public float legacyMouseSensitivity = 3.5f;
    public float minPitch = -80f;
    public float maxPitch = 80f;

    [Header("Desktop Camera")]
    public float desktopEyeHeight = 1.7f;

    [Header("VR Controller Movement")]
    public bool useVRControllerMovement = true;
    public XRNode moveController = XRNode.LeftHand;
    public XRNode turnController = XRNode.RightHand;
    public float vrMoveSpeed = 2.3f;
    public float vrTurnSpeed = 75f;
    public bool smoothTurn = true;
    public float snapTurnAngle = 30f;
    public float snapTurnCooldown = 0.35f;
    public float moveDeadzone = 0.18f;
    public float turnDeadzone = 0.35f;

    [Header("Debug")]
    public bool detectedVR;
    public bool usingDesktopMode;
    public bool usingVRMode;

    private Transform bodyRoot;
    private float yaw;
    private float pitch;
    private float verticalVelocity;
    private float snapTurnTimer;
    private bool initialized;

    private void Awake()
    {
        FindReferences();
    }

    private IEnumerator Start()
    {
        FindReferences();

        for (int i = 0; i < waitFramesBeforeModeCheck; i++)
            yield return null;

        Initialize();
    }

    private void Update()
    {
        if (!initialized)
            return;

        if (usingVRMode)
        {
            HandleVRMode();
            return;
        }

        if (usingDesktopMode)
        {
            HandleDesktopMode();
        }
    }

    private void Initialize()
    {
        FindReferences();

        detectedVR = IsVRActiveOrConnected();

        if (controlMode == ControlMode.VR)
        {
            usingVRMode = true;
            usingDesktopMode = false;
        }
        else if (controlMode == ControlMode.Desktop)
        {
            usingVRMode = false;
            usingDesktopMode = true;
        }
        else
        {
            usingVRMode = detectedVR;
            usingDesktopMode = !detectedVR;
        }

        MoveToSpawn();

        yaw = bodyRoot != null ? bodyRoot.eulerAngles.y : transform.eulerAngles.y;
        pitch = 0f;
        verticalVelocity = 0f;

        if (usingDesktopMode)
        {
            SetupDesktopCamera();

            if (lockCursorOnPlay)
                LockCursor();
        }
        else
        {
            UnlockCursor();
        }

        initialized = true;

        Debug.Log("dess initialized. VR detected: " + detectedVR + ", VR mode: " + usingVRMode + ", Desktop mode: " + usingDesktopMode);
    }

    private void FindReferences()
    {
        if (characterController == null)
            characterController = GetComponent<CharacterController>();

        if (characterController == null)
            characterController = GetComponentInParent<CharacterController>();

        if (characterController == null)
            characterController = GetComponentInChildren<CharacterController>();

        if (characterController != null)
            bodyRoot = characterController.transform;
        else
            bodyRoot = transform;

        if (viewCamera == null)
        {
            Camera cam = null;

            if (bodyRoot != null)
                cam = bodyRoot.GetComponentInChildren<Camera>(true);

            if (cam == null)
                cam = GetComponentInChildren<Camera>(true);

            if (cam == null && Camera.main != null)
                cam = Camera.main;

            if (cam != null)
                viewCamera = cam.transform;
        }
    }

    private bool IsVRActiveOrConnected()
    {
        if (XRSettings.isDeviceActive)
            return true;

        List<UnityEngine.XR.InputDevice> devices = new List<UnityEngine.XR.InputDevice>();
        UnityEngine.XR.InputDevices.GetDevices(devices);

        for (int i = 0; i < devices.Count; i++)
        {
            if (!devices[i].isValid)
                continue;

            UnityEngine.XR.InputDeviceCharacteristics c = devices[i].characteristics;

            if ((c & UnityEngine.XR.InputDeviceCharacteristics.HeadMounted) != 0)
                return true;
        }

        return false;
    }

    private void MoveToSpawn()
    {
        if (!useSpawnPoint || spawnPoint == null || bodyRoot == null)
            return;

        bool hadController = characterController != null;
        bool controllerWasEnabled = false;

        if (hadController)
        {
            controllerWasEnabled = characterController.enabled;
            characterController.enabled = false;
        }

        bodyRoot.position = spawnPoint.position;
        bodyRoot.rotation = Quaternion.Euler(0f, spawnPoint.eulerAngles.y, 0f);

        if (snapToGroundAfterSpawn && !spawnExactlyAtSpawnPoint)
            SnapToGroundNearCurrentPosition();

        if (hadController)
            characterController.enabled = controllerWasEnabled;

        Physics.SyncTransforms();
    }

    private void SnapToGroundNearCurrentPosition()
    {
        if (bodyRoot == null)
            return;

        Vector3 origin = bodyRoot.position + Vector3.up * groundRayStartHeight;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundRayDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            bodyRoot.position = new Vector3(
                bodyRoot.position.x,
                hit.point.y + spawnHeightOffset,
                bodyRoot.position.z
            );
        }
    }

    private void SetupDesktopCamera()
    {
        if (viewCamera == null || bodyRoot == null)
            return;

        if (viewCamera != bodyRoot)
        {
            viewCamera.localPosition = new Vector3(0f, desktopEyeHeight, 0f);
            viewCamera.localRotation = Quaternion.identity;
        }
    }

    private void HandleDesktopMode()
    {
        HandleCursor();
        HandleDesktopLook();
        HandleDesktopMovement();
    }

    private void HandleVRMode()
    {
        if (!useVRControllerMovement)
            return;

        HandleVRMovement();
        HandleVRTurn();
    }

    private void HandleCursor()
    {
        if (IsEscapePressed())
            UnlockCursor();

        if (IsMouseLeftPressed())
            LockCursor();
    }

    private void HandleDesktopLook()
    {
        if (viewCamera == null || bodyRoot == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        Vector2 look = ReadLookInput();

        yaw += look.x;
        pitch -= look.y;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        bodyRoot.rotation = Quaternion.Euler(0f, yaw, 0f);
        viewCamera.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleDesktopMovement()
    {
        if (bodyRoot == null)
            return;

        Vector2 input = ReadKeyboardMoveInput();

        Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);

        Vector3 move =
            yawRotation * Vector3.right * input.x +
            yawRotation * Vector3.forward * input.y;

        move.y = 0f;

        if (move.sqrMagnitude > 1f)
            move.Normalize();

        float speed = IsSprintPressed() ? sprintSpeed : walkSpeed;

        ApplyMovement(move, speed, true);
    }

    private void HandleVRMovement()
    {
        if (bodyRoot == null)
            return;

        Vector2 input = ReadXRPrimary2DAxis(moveController);

        if (Mathf.Abs(input.x) < moveDeadzone)
            input.x = 0f;

        if (Mathf.Abs(input.y) < moveDeadzone)
            input.y = 0f;

        if (input.sqrMagnitude > 1f)
            input.Normalize();

        Vector3 forward = viewCamera != null ? viewCamera.forward : bodyRoot.forward;
        Vector3 right = viewCamera != null ? viewCamera.right : bodyRoot.right;

        forward.y = 0f;
        right.y = 0f;

        if (forward.sqrMagnitude < 0.001f)
            forward = bodyRoot.forward;

        if (right.sqrMagnitude < 0.001f)
            right = bodyRoot.right;

        forward.Normalize();
        right.Normalize();

        Vector3 move = right * input.x + forward * input.y;

        if (move.sqrMagnitude > 1f)
            move.Normalize();

        ApplyMovement(move, vrMoveSpeed, false);
    }

    private void HandleVRTurn()
    {
        if (bodyRoot == null)
            return;

        snapTurnTimer -= Time.deltaTime;

        Vector2 input = ReadXRPrimary2DAxis(turnController);
        float x = input.x;

        if (Mathf.Abs(x) < turnDeadzone)
            return;

        if (smoothTurn)
        {
            RotateBodyAroundHead(x * vrTurnSpeed * Time.deltaTime);
            return;
        }

        if (snapTurnTimer > 0f)
            return;

        float direction = x > 0f ? 1f : -1f;
        RotateBodyAroundHead(snapTurnAngle * direction);
        snapTurnTimer = snapTurnCooldown;
    }

    private void RotateBodyAroundHead(float degrees)
    {
        if (bodyRoot == null)
            return;

        if (viewCamera != null)
        {
            Vector3 pivot = viewCamera.position;
            pivot.y = bodyRoot.position.y;
            bodyRoot.RotateAround(pivot, Vector3.up, degrees);
        }
        else
        {
            bodyRoot.Rotate(0f, degrees, 0f);
        }
    }

    private void ApplyMovement(Vector3 horizontalMove, float speed, bool allowJump)
    {
        if (characterController != null)
        {
            if (characterController.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

            if (allowJump && characterController.isGrounded && IsJumpPressed())
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = horizontalMove * speed;
            velocity.y = verticalVelocity;

            characterController.Move(velocity * Time.deltaTime);
            return;
        }

        bodyRoot.position += horizontalMove * speed * Time.deltaTime;
    }

    private Vector2 ReadXRPrimary2DAxis(XRNode node)
    {
        UnityEngine.XR.InputDevice device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);

        if (!device.isValid)
            return Vector2.zero;

        if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 axis))
            return axis;

        return Vector2.zero;
    }

    private Vector2 ReadKeyboardMoveInput()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            Vector2 move = Vector2.zero;

            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                move.y += 1f;

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                move.y -= 1f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                move.x -= 1f;

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                move.x += 1f;

            return Vector2.ClampMagnitude(move, 1f);
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#else
        return Vector2.zero;
#endif
    }

    private Vector2 ReadLookInput()
    {
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;

        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue();

            if (delta.sqrMagnitude > 0.0001f)
                return delta * mouseSensitivity;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(
            Input.GetAxis("Mouse X") * legacyMouseSensitivity,
            Input.GetAxis("Mouse Y") * legacyMouseSensitivity
        );
#else
        return Vector2.zero;
#endif
    }

    private bool IsSprintPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
            return keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
        return false;
#endif
    }

    private bool IsJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
            return keyboard.spaceKey.wasPressedThisFrame;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Space);
#else
        return false;
#endif
    }

    private bool IsEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
            return keyboard.escapeKey.wasPressedThisFrame;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }

    private bool IsMouseLeftPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;

        if (mouse != null)
            return mouse.leftButton.wasPressedThisFrame;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#else
        return false;
#endif
    }

    private void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}