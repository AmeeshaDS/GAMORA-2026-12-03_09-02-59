using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SimplePlayerMove : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float sprintMultiplier = 1.5f;
    public float gravity = -20f;
    public float jumpHeight = 1.4f;

    [Header("Animation")]
    public Animator animator;
    public string speedParameterName = "Speed";
    public float walkAnimSpeed = 3.5f;
    public float runAnimSpeed = 6f;

    [Header("Look")]
    public Transform cameraTransform;
    public float mouseSensitivity = 2f;
    public float maxLookAngle = 80f;

    [Header("Interaction")]
    public float interactRange = 3.5f;
    public KeyCode interactKey = KeyCode.E;

    private CharacterController controller;
    private float verticalVelocity;
    private float pitch;

    private float speedBoostMultiplier = 1f;
    private float speedBoostTimer = 0f;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleSpeedBoostTimer();
        HandleLook();
        HandleMove();
        HandleInteract();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void HandleSpeedBoostTimer()
    {
        if (speedBoostTimer > 0f)
        {
            speedBoostTimer -= Time.deltaTime;
            if (speedBoostTimer <= 0f)
            {
                speedBoostTimer = 0f;
                speedBoostMultiplier = 1f;
                Debug.Log("Reward #2 Speed Boost ended.");
            }
        }
    }

    // Mission 2 (Bridge) complete වෙද්දි මේ method එක call කරන්න
    public void ApplyBridgeSpeedBoost(float multiplier = 1.4f, float duration = 20f)
    {
        speedBoostMultiplier = multiplier;
        speedBoostTimer = duration;
        Debug.Log("Reward #2 Unlocked: Speed Boost (" + multiplier + "x for " + duration + "s)!");
    }

    private void HandleLook()
    {
        if (cameraTransform == null) return;

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleMove()
    {
        bool isGrounded = controller.isGrounded;
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        Vector3 moveDir = (transform.right * h + transform.forward * v);
        if (moveDir.sqrMagnitude > 1f)
        {
            moveDir.Normalize();
        }

        bool isSprinting = Input.GetKey(KeyCode.LeftShift) && moveDir.sqrMagnitude > 0.01f;
        float currentMoveSpeed = moveSpeed * (isSprinting ? sprintMultiplier : 1f) * speedBoostMultiplier;

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDir * currentMoveSpeed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        UpdateAnimatorSpeed(moveDir.magnitude, isSprinting);
    }

    private void UpdateAnimatorSpeed(float inputMagnitude, bool isSprinting)
    {
        if (animator == null || string.IsNullOrEmpty(speedParameterName)) return;

        float targetAnimSpeed = 0f;
        if (inputMagnitude > 0.01f)
        {
            targetAnimSpeed = isSprinting ? runAnimSpeed : walkAnimSpeed;
        }

        float currentParam = animator.GetFloat(speedParameterName);
        float smoothed = Mathf.Lerp(currentParam, targetAnimSpeed, Time.deltaTime * 12f);
        animator.SetFloat(speedParameterName, smoothed);
    }

    private void HandleInteract()
    {
        if (!Input.GetKeyDown(interactKey)) return;

        Vector3 origin = cameraTransform != null ? cameraTransform.position : transform.position + Vector3.up * 1.5f;
        Vector3 direction = cameraTransform != null ? cameraTransform.forward : transform.forward;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, interactRange))
        {
            if (hit.collider.CompareTag("Interactable") || hit.collider.name.Contains("Crate"))
            {
                Debug.Log("Searched: " + hit.collider.name + " -> Found Logbook #1 clue!");
            }
            else
            {
                Debug.Log("Interacted with: " + hit.collider.name);
            }
        }
    }
}