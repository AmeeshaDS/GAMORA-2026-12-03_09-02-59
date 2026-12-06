using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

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
    public float mouseSensitivity = 0.15f;
    public float maxLookAngle = 80f;

    [Header("Interaction")]
    public float interactRange = 7f;
    public string interactTag = "Interactable";

    [Header("Voice / Audio")]
    public AudioSource voiceAudioSource;
    public AudioClip log1VoiceClip;
    public AudioClip radioSignalClip;

    [Header("Live Mini-Map")]
    public bool showMiniMap = true;
    public bool autoCenterMapOnPlayer = true;
    public Transform zone1BeachPoint;
    public Transform zone2BridgePoint;
    public Transform zone3SettlementPoint;
    public Transform zone4RadioPoint;
    public Vector2 mapWorldCenterXZ = new Vector2(500f, 500f);
    public float mapWorldRadius = 120f;

    private CharacterController controller;
    private float verticalVelocity;
    private float pitch;

    private float speedBoostMultiplier = 1f;
    private float speedBoostTimer = 0f;

    private bool task1CrateDone = false;
    private bool task2BridgeDone = false;
    private bool task3CableDone = false;
    private bool task4RadioDone = false;

    private int missionStep = 0;
    private bool waitingForEndingChoice = false;
    private string endingResult = "";

    private Collider currentInteractTarget = null;
    private string currentPromptText = "";
    private string statusMessage = "";
    private float statusMessageTimer = 0f;

    private Texture2D solidTex;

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

        if (voiceAudioSource == null)
        {
            voiceAudioSource = GetComponent<AudioSource>();
        }

        AutoAssignMissingZonePoints();

        solidTex = new Texture2D(1, 1);
        solidTex.SetPixel(0, 0, Color.white);
        solidTex.Apply();
    }

    private void AutoAssignMissingZonePoints()
    {
        Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (Transform t in allTransforms)
        {
            if (t == null) continue;
            string n = t.name.ToLower();

            if (zone1BeachPoint == null && n.Contains("crate"))
                zone1BeachPoint = t;
            else if (zone2BridgePoint == null && n.Contains("bridge"))
                zone2BridgePoint = t;
            else if (zone3SettlementPoint == null && (n.Contains("cable") || n.Contains("oldhouse") || n.Contains("house")))
                zone3SettlementPoint = t;
            else if (zone4RadioPoint == null && n.Contains("radio"))
                zone4RadioPoint = t;
        }
    }

    private void OnDestroy()
    {
        if (solidTex != null)
        {
            Destroy(solidTex);
        }
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        ShowStatus("Mission 1: Go to Wooden Crate and press [E].", 6f);
    }

    private void ShowStatus(string msg, float duration = 6f)
    {
        statusMessage = msg;
        statusMessageTimer = duration;
        Debug.Log("[STATUS] " + msg);
    }

    private void PlayVoice(AudioClip clip)
    {
        if (voiceAudioSource != null && clip != null)
        {
            voiceAudioSource.PlayOneShot(clip);
        }
    }

    private void ReadInputs(out float h, out float v, out bool sprinting, out bool jumpPressed, out bool interactPressed, out bool mapToggle, out bool unlockCursor, out bool key1, out bool key2, out Vector2 lookDelta)
    {
        h = 0f;
        v = 0f;
        sprinting = false;
        jumpPressed = false;
        interactPressed = false;
        mapToggle = false;
        unlockCursor = false;
        key1 = false;
        key2 = false;
        lookDelta = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;

            sprinting = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            jumpPressed = kb.spaceKey.wasPressedThisFrame;
            interactPressed = kb.eKey.wasPressedThisFrame;
            mapToggle = kb.mKey.wasPressedThisFrame;
            unlockCursor = kb.escapeKey.wasPressedThisFrame;
            key1 = kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
            key2 = kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
        }
        if (mouse != null)
        {
            lookDelta = mouse.delta.ReadValue();
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Mathf.Approximately(h, 0f))
        {
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
        }
        if (Mathf.Approximately(v, 0f))
        {
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
        }
        sprinting = sprinting || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        jumpPressed = jumpPressed || Input.GetKeyDown(KeyCode.Space);
        interactPressed = interactPressed || Input.GetKeyDown(KeyCode.E);
        mapToggle = mapToggle || Input.GetKeyDown(KeyCode.M);
        unlockCursor = unlockCursor || Input.GetKeyDown(KeyCode.Escape);
        key1 = key1 || Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
        key2 = key2 || Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
        if (lookDelta == Vector2.zero)
        {
            lookDelta = new Vector2(Input.GetAxis("Mouse X") * 10f, Input.GetAxis("Mouse Y") * 10f);
        }
#endif
    }

    private void Update()
    {
        if (speedBoostTimer > 0f)
        {
            speedBoostTimer -= Time.deltaTime;
            if (speedBoostTimer <= 0f)
            {
                speedBoostTimer = 0f;
                speedBoostMultiplier = 1f;
            }
        }

        if (statusMessageTimer > 0f)
        {
            statusMessageTimer -= Time.deltaTime;
            if (statusMessageTimer <= 0f)
            {
                statusMessageTimer = 0f;
                statusMessage = "";
            }
        }

        ReadInputs(out float h, out float v, out bool sprinting, out bool jumpPressed, out bool interactPressed, out bool mapToggle, out bool unlockCursor, out bool key1, out bool key2, out Vector2 delta);

        if (unlockCursor)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (mapToggle)
        {
            showMiniMap = !showMiniMap;
        }

        if (waitingForEndingChoice)
        {
            if (key1)
            {
                waitingForEndingChoice = false;
                task4RadioDone = true;
                missionStep = 4;
                endingResult = "ENDING A: ANSWERED FREQUENCY 09.4 — Vault unlocked. You are the new anchor node.";
                ShowStatus(endingResult, 12f);
                return;
            }
            if (key2)
            {
                waitingForEndingChoice = false;
                task4RadioDone = true;
                missionStep = 4;
                endingResult = "ENDING B: CUT THE SIGNAL & ESCAPE — Power severed, Signal 09.4 cut, and raft escape triggered.";
                ShowStatus(endingResult, 12f);
                return;
            }
        }

        if (cameraTransform != null)
        {
            float mouseX = delta.x * mouseSensitivity;
            float mouseY = delta.y * mouseSensitivity;

            transform.Rotate(Vector3.up * mouseX);
            pitch -= mouseY;
            pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        bool isGrounded = controller.isGrounded;
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        Vector3 moveDir = transform.right * h + transform.forward * v;
        if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

        bool isMoving = moveDir.sqrMagnitude > 0.01f;
        bool isRunning = isMoving && sprinting;
        float speed = moveSpeed * (isRunning ? sprintMultiplier : 1f) * speedBoostMultiplier;

        if (jumpPressed && isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move((moveDir * speed + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (animator != null && !string.IsNullOrEmpty(speedParameterName))
        {
            float targetAnim = 0f;
            if (isMoving) targetAnim = isRunning ? runAnimSpeed : walkAnimSpeed;
            float currentAnim = animator.GetFloat(speedParameterName);
            animator.SetFloat(speedParameterName, Mathf.Lerp(currentAnim, targetAnim, Time.deltaTime * 12f));
        }

        UpdateInteractTarget();

        if (interactPressed)
        {
            Debug.Log("[E PRESSED] Target: " + (currentInteractTarget != null ? currentInteractTarget.name : "NONE"));
            if (currentInteractTarget != null)
            {
                HandleTargetInteraction(currentInteractTarget);
            }
            else if (!string.IsNullOrEmpty(currentPromptText))
            {
                CompleteCurrentMissionFallback();
            }
        }
    }

    private void CompleteCurrentMissionFallback()
    {
        if (!task1CrateDone)
        {
            PlayVoice(log1VoiceClip);
            task1CrateDone = true;
            missionStep = 1;
            ShowStatus("Log #1: \"09.4 is not a rescue signal—it's calling back.\" | Reward: Log #1 Unlocked", 6f);
        }
        else if (!task2BridgeDone)
        {
            ApplyBridgeSpeedBoost(1.4f, 25f);
            task2BridgeDone = true;
            missionStep = 2;
            ShowStatus("Mission 2 Complete! Reward: Speed Boost (1.4x) Unlocked!", 6f);
        }
        else if (!task3CableDone)
        {
            task3CableDone = true;
            missionStep = 3;
            ShowStatus("Mission 3 Complete! Reward: Frequency 09.4 Clue Unlocked!", 6f);
        }
        else if (!task4RadioDone)
        {
            PlayVoice(radioSignalClip);
            waitingForEndingChoice = true;
            ShowStatus("FREQUENCY 09.4 ACTIVE — Choose [1] Ending A or [2] Ending B", 12f);
        }
    }

    private void UpdateInteractTarget()
    {
        currentInteractTarget = null;
        currentPromptText = "";

        if (waitingForEndingChoice || missionStep >= 4) return;

        Vector3 center = transform.position + Vector3.up * 1.0f;
        Collider[] hits = Physics.OverlapSphere(center, interactRange);
        float bestDist = float.MaxValue;

        foreach (Collider col in hits)
        {
            if (col == null) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

            string objName = col.name.ToLower();
            bool hasTag = false;
            if (!string.IsNullOrEmpty(interactTag))
            {
                try { hasTag = col.CompareTag(interactTag); }
                catch { hasTag = false; }
            }

            if (objName.Contains("crate") || objName.Contains("bridge") ||
                objName.Contains("cable") || objName.Contains("radio") ||
                objName.Contains("house") || hasTag)
            {
                float d = Vector3.Distance(center, col.ClosestPoint(center));
                if (d < bestDist)
                {
                    bestDist = d;
                    currentInteractTarget = col;

                    if (objName.Contains("crate"))
                        currentPromptText = "Press [E] to Search Crate";
                    else if (objName.Contains("bridge"))
                        currentPromptText = "Press [E] to Inspect Bridge";
                    else if (objName.Contains("cable") || objName.Contains("house"))
                        currentPromptText = "Press [E] to Follow Power Cable";
                    else if (objName.Contains("radio"))
                        currentPromptText = "Press [E] to Tune Frequency 09.4";
                    else
                        currentPromptText = "Press [E] to Interact";
                }
            }
        }
    }

    private void HandleTargetInteraction(Collider target)
    {
        string objName = target.name.ToLower();

        if (objName.Contains("crate"))
        {
            PlayVoice(log1VoiceClip);
            task1CrateDone = true;
            if (missionStep < 1) missionStep = 1;
            ShowStatus("Log #1: \"09.4 is not a rescue signal—it's calling back.\" | Reward: Log #1 Unlocked", 6f);
        }
        else if (objName.Contains("bridge"))
        {
            ApplyBridgeSpeedBoost(1.4f, 25f);
            task2BridgeDone = true;
            if (missionStep < 2) missionStep = 2;
            ShowStatus("Mission 2 Complete! Reward: Speed Boost (1.4x) Unlocked!", 6f);
        }
        else if (objName.Contains("cable") || objName.Contains("house"))
        {
            task3CableDone = true;
            if (missionStep < 3) missionStep = 3;
            ShowStatus("Mission 3 Complete! Reward: Frequency 09.4 Clue Unlocked!", 6f);
        }
        else if (objName.Contains("radio"))
        {
            PlayVoice(radioSignalClip);
            waitingForEndingChoice = true;
            ShowStatus("FREQUENCY 09.4 ACTIVE — Choose [1] Ending A or [2] Ending B", 12f);
        }
        else
        {
            ShowStatus("Interacted with " + target.name, 3f);
        }
    }

    public void ApplyBridgeSpeedBoost(float multiplier = 1.4f, float duration = 20f)
    {
        speedBoostMultiplier = multiplier;
        speedBoostTimer = duration;
    }

    private string FormatTaskLine(bool done, bool active, string title, string reward)
    {
        string mark = done ? "[✓]" : (active ? "[•]" : "[ ]");
        string suffix = done ? " (DONE)" : (" -> " + reward);
        return $"{mark} {title}{suffix}";
    }

    private void DrawAlwaysOnTaskPanel()
    {
        float x = 20f;
        float y = 20f;
        float w = 440f;
        float h = 152f;

        Color prevColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(new Rect(x, y, w, h), solidTex);
        GUI.color = prevColor;

        GUIStyle headerStyle = new GUIStyle(GUI.skin.label);
        headerStyle.fontSize = 15;
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.normal.textColor = new Color(1f, 0.82f, 0.3f);

        GUIStyle taskStyle = new GUIStyle(GUI.skin.label);
        taskStyle.fontSize = 13;
        taskStyle.fontStyle = FontStyle.Bold;

        GUI.Label(new Rect(x + 12f, y + 8f, w - 24f, 22f), "MISSIONS & REWARDS (ECHOES 09.4)", headerStyle);

        string[] lines = new string[]
        {
            FormatTaskLine(task1CrateDone, missionStep == 0, "1. Search Beach Crate [E]", "Log #1"),
            FormatTaskLine(task2BridgeDone, missionStep == 1, "2. Inspect River Bridge [E]", "Speed Boost"),
            FormatTaskLine(task3CableDone, missionStep == 2, "3. Trace Settlement Cable [E]", "Freq 09.4 Clue"),
            FormatTaskLine(task4RadioDone, missionStep == 3, "4. Tune Summit Radio [E]", "Ending A / B")
        };

        bool[] doneFlags = new bool[] { task1CrateDone, task2BridgeDone, task3CableDone, task4RadioDone };

        for (int i = 0; i < lines.Length; i++)
        {
            taskStyle.normal.textColor = doneFlags[i]
                ? new Color(0.45f, 1f, 0.55f)
                : (missionStep == i ? Color.white : new Color(0.75f, 0.75f, 0.75f));

            GUI.Label(new Rect(x + 12f, y + 32f + i * 27f, w - 24f, 24f), lines[i], taskStyle);
        }
    }

    private Vector2 GetActiveMapCenter()
    {
        if (autoCenterMapOnPlayer)
        {
            return new Vector2(transform.position.x, transform.position.z);
        }
        return mapWorldCenterXZ;
    }

    private Vector2 WorldToMapPos(Vector3 worldPos, Rect mapRect)
    {
        Vector2 centerXZ = GetActiveMapCenter();
        float nx = Mathf.Clamp((worldPos.x - centerXZ.x) / mapWorldRadius, -1f, 1f);
        float nz = Mathf.Clamp((worldPos.z - centerXZ.y) / mapWorldRadius, -1f, 1f);

        float px = mapRect.x + mapRect.width * 0.5f + nx * (mapRect.width * 0.44f);
        float py = mapRect.y + mapRect.height * 0.5f - nz * (mapRect.height * 0.44f);
        return new Vector2(px, py);
    }

    private void DrawMiniMap()
    {
        if (!showMiniMap) return;

        float size = 185f;
        float x = Screen.width - size - 20f;
        float y = 20f;
        Rect mapRect = new Rect(x, y, size, size);

        Color prevColor = GUI.color;

        GUI.color = new Color(0.06f, 0.14f, 0.18f, 0.88f);
        GUI.DrawTexture(mapRect, solidTex);

        GUI.color = new Color(0.4f, 0.7f, 0.8f, 0.22f);
        GUI.DrawTexture(new Rect(x + size * 0.5f, y + 20f, 1f, size - 24f), solidTex);
        GUI.DrawTexture(new Rect(x + 6f, y + 20f + (size - 24f) * 0.5f, size - 12f, 1f), solidTex);

        GUI.color = new Color(0.7f, 0.85f, 0.9f, 0.65f);
        GUI.DrawTexture(new Rect(x, y, size, 2f), solidTex);
        GUI.DrawTexture(new Rect(x, y + size - 2f, size, 2f), solidTex);
        GUI.DrawTexture(new Rect(x, y, 2f, size), solidTex);
        GUI.DrawTexture(new Rect(x + size - 2f, y, 2f, size), solidTex);

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 11;
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(x + 6f, y + 4f, size - 12f, 18f), "LIVE MAP [M]", labelStyle);

        DrawZoneBlip(zone1BeachPoint, new Color(0.95f, 0.85f, 0.3f), "Z1", mapRect, labelStyle);
        DrawZoneBlip(zone2BridgePoint, new Color(0.35f, 0.8f, 1f), "Z2", mapRect, labelStyle);
        DrawZoneBlip(zone3SettlementPoint, new Color(1f, 0.55f, 0.25f), "Z3", mapRect, labelStyle);
        DrawZoneBlip(zone4RadioPoint, new Color(1f, 0.25f, 0.35f), "Z4", mapRect, labelStyle);

        Vector2 pPos = WorldToMapPos(transform.position, mapRect);
        GUI.color = new Color(0.2f, 1f, 0.4f, 1f);
        GUI.DrawTexture(new Rect(pPos.x - 5f, pPos.y - 5f, 10f, 10f), solidTex);

        Vector2 dir2D = new Vector2(transform.forward.x, -transform.forward.z).normalized;
        Vector2 tipPos = pPos + dir2D * 10f;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(tipPos.x - 2.5f, tipPos.y - 2.5f, 5f, 5f), solidTex);

        GUI.color = prevColor;
    }

    private void DrawZoneBlip(Transform target, Color color, string tag, Rect mapRect, GUIStyle style)
    {
        if (target == null) return;
        Vector2 pos = WorldToMapPos(target.position, mapRect);
        GUI.color = color;
        GUI.DrawTexture(new Rect(pos.x - 4f, pos.y - 4f, 8f, 8f), solidTex);
        GUI.color = Color.white;
        GUI.Label(new Rect(pos.x + 5f, pos.y - 7f, 28f, 16f), tag, style);
    }

    private void OnGUI()
    {
        DrawAlwaysOnTaskPanel();
        DrawMiniMap();

        GUIStyle promptStyle = new GUIStyle(GUI.skin.box);
        promptStyle.fontSize = 20;
        promptStyle.fontStyle = FontStyle.Bold;
        promptStyle.alignment = TextAnchor.MiddleCenter;

        if (currentInteractTarget != null && !string.IsNullOrEmpty(currentPromptText))
        {
            GUI.Box(new Rect((Screen.width - 380f) * 0.5f, Screen.height * 0.65f, 380f, 48f), currentPromptText, promptStyle);
        }

        if (waitingForEndingChoice)
        {
            GUI.Box(
                new Rect((Screen.width - 760f) * 0.5f, Screen.height * 0.45f, 760f, 64f),
                "Press [1] Answer Frequency 09.4 (Ending A)    |    Press [2] Cut Signal & Escape (Ending B)",
                promptStyle
            );
        }

        if (!string.IsNullOrEmpty(statusMessage))
        {
            GUIStyle msgStyle = new GUIStyle(GUI.skin.box);
            msgStyle.fontSize = 18;
            msgStyle.fontStyle = FontStyle.Bold;
            msgStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Box(new Rect((Screen.width - 860f) * 0.5f, Screen.height * 0.14f, 860f, 60f), statusMessage, msgStyle);
        }
    }
}