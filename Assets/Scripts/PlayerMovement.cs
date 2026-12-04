using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 7.0f;
    public float gravity = -20f;
    public float jumpHeight = 1.5f;

    [Header("Mouse Look Settings")]
    public float mouseSensitivity = 200f;
    public float minPitch = -35f;
    public float maxPitch = 65f;
    public bool lockCursor = true;

    [Header("References")]
    public Transform cameraTransform;
    public Animator characterAnimator;

    private CharacterController controller;
    private Vector3 velocity;
    private float cameraPitch = 10f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (characterAnimator == null)
            characterAnimator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (cameraTransform != null)
        {
            cameraPitch = cameraTransform.localEulerAngles.x;
            if (cameraPitch > 180f) cameraPitch -= 360f;
        }
    }

    void Update()
    {
        // Esc එබුවම cursor එක unlock කරන්න පහසු වෙන්න
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        HandleMouseLook();
        HandleMovement();
    }

    void HandleMouseLook()
    {
        if (lockCursor && Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        // Player_Rig එක වමට/දකුණට හරවනවා (Character + Camera එකටම)
        transform.Rotate(Vector3.up * mouseX);

        // Main Camera එක විතරක් උඩට/පහළට හරවනවා
        if (cameraTransform != null)
        {
            cameraPitch -= mouseY;
            cameraPitch = Mathf.Clamp(cameraPitch, minPitch, maxPitch);
            cameraTransform.localEulerAngles = new Vector3(cameraPitch, 0f, 0f);
        }
    }

    void HandleMovement()
    {
        bool isGrounded = controller.isGrounded;
        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 inputDir = new Vector3(horizontal, 0f, vertical).normalized;

        float currentSpeed = 0f;

        if (inputDir.magnitude >= 0.1f)
        {
            Vector3 moveDir = (transform.right * inputDir.x + transform.forward * inputDir.z).normalized;

            bool isRunning = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float targetMoveSpeed = isRunning ? runSpeed : walkSpeed;

            controller.Move(moveDir * targetMoveSpeed * Time.deltaTime);
            currentSpeed = targetMoveSpeed;
        }

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        if (characterAnimator != null)
        {
            characterAnimator.SetFloat("Speed", currentSpeed);
        }
    }
}