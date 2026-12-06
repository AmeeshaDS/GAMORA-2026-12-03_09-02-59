using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class SimplePlayerMove : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 7f;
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
    public float interactRange = 400f;
    public string interactTag = "Interactable";

    [Header("Voice / Audio")]
    public AudioSource voiceAudioSource;
    public AudioClip log1VoiceClip;
    public AudioClip radioSignalClip;

    [Header("Live Mini-Map")]
    public bool showMiniMap = true;
    public bool autoCenterOnPlayer = true;
    public Vector2 mapCenterXZ = new Vector2(500f, 500f);
    public float mapRadius = 250f;
    public Transform zone1BeachPoint;
    public Transform zone2BridgePoint;
    public Transform zone3SettlementPoint;
    public Transform zone4RadioPoint;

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

    private Collider currentTarget = null;
    private string currentPrompt = "";
    private string statusBanner = "";
    private float statusTimer = 0f;

    private Texture2D pxTex;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (voiceAudioSource == null)
            voiceAudioSource = GetComponent<AudioSource>();

        AutoFindZones();

        pxTex = new Texture2D(1, 1);
        pxTex.SetPixel(0, 0, Color.white);
        pxTex.Apply();
    }

    private void OnDestroy()
    {
        if (pxTex != null) Destroy(pxTex);
    }

    private void AutoFindZones()
    {
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null) continue;
            string n = t.name.ToLower();
            if (zone1BeachPoint == null && n.Contains("crate")) zone1BeachPoint = t;
            else if (zone2BridgePoint == null && n.Contains("bridge")) zone2BridgePoint = t;
            else if (zone3SettlementPoint == null && (n.Contains("cable") || n.Contains("house"))) zone3SettlementPoint = t;
            else if (zone4RadioPoint == null && n.Contains("radio")) zone4RadioPoint = t;
        }
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetBanner("Mission 1: Go to the Crate and press [E].", 6f);
    }

    private void SetBanner(string text, float seconds = 5f)
    {
        statusBanner = text;
        statusTimer = seconds;
    }

    private void PlayClip(AudioClip clip)
    {
        if (voiceAudioSource != null && clip != null)
            voiceAudioSource.PlayOneShot(clip);
    }

    private void ReadInputs(out float h, out float v, out bool sprint, out bool jump, out bool pressE, out bool mapToggle, out bool unlockCursor, out bool key1, out bool key2, out Vector2 lookDelta)
    {
        h = 0f; v = 0f;
        sprint = false; jump = false; pressE = false; mapToggle = false; unlockCursor = false; key1 = false; key2 = false;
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

            sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            jump = kb.spaceKey.wasPressedThisFrame;
            pressE = kb.eKey.wasPressedThisFrame;
            mapToggle = kb.mKey.wasPressedThisFrame;
            unlockCursor = kb.escapeKey.wasPressedThisFrame;
            key1 = kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
            key2 = kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
        }
        if (mouse != null) lookDelta = mouse.delta.ReadValue();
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
        sprint = sprint || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        jump = jump || Input.GetKeyDown(KeyCode.Space);
        pressE = pressE || Input.GetKeyDown(KeyCode.E);
        mapToggle = mapToggle || Input.GetKeyDown(KeyCode.M);
        unlockCursor = unlockCursor || Input.GetKeyDown(KeyCode.Escape);
        key1 = key1 || Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
        key2 = key2 || Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
        if (lookDelta == Vector2.zero)
            lookDelta = new Vector2(Input.GetAxis("Mouse X") * 10f, Input.GetAxis("Mouse Y") * 10f);
#endif
    }

    private void Update()
    {
        if (speedBoostTimer > 0f)
        {
            speedBoostTimer -= Time.deltaTime;
            if (speedBoostTimer <= 0f) { speedBoostTimer = 0f; speedBoostMultiplier = 1f; }
        }

        if (statusTimer > 0f)
        {
            statusTimer -= Time.deltaTime;
            if (statusTimer <= 0f) { statusTimer = 0f; statusBanner = ""; }
        }

        ReadInputs(out float h, out float v, out bool sprint, out bool jump, out bool pressE, out bool mapToggle, out bool unlockCursor, out bool key1, out bool key2, out Vector2 d);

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
                endingResult = "ENDING A: Answered Frequency 09.4 — You became the anchor node.";
                SetBanner(endingResult, 12f);
                return;
            }
            if (key2)
            {
                waitingForEndingChoice = false;
                task4RadioDone = true;
                missionStep = 4;
                endingResult = "ENDING B: Cut Signal 09.4 — Beacon triggered for escape.";
                SetBanner(endingResult, 12f);
                return;
            }
        }

        if (cameraTransform != null)
        {
            transform.Rotate(Vector3.up * (d.x * mouseSensitivity));
            pitch -= d.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        Vector3 move = transform.right * h + transform.forward * v;
        if (move.sqrMagnitude > 1f) move.Normalize();

        bool moving = move.sqrMagnitude > 0.01f;
        bool running = moving && sprint;
        float spd = moveSpeed * (running ? sprintMultiplier : 1f) * speedBoostMultiplier;

        if (jump && controller.isGrounded)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move((move * spd + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (animator != null && !string.IsNullOrEmpty(speedParameterName))
        {
            float targetAnim = moving ? (running ? runAnimSpeed : walkAnimSpeed) : 0f;
            float curAnim = animator.GetFloat(speedParameterName);
            animator.SetFloat(speedParameterName, Mathf.Lerp(curAnim, targetAnim, Time.deltaTime * 12f));
        }

        FindInteractTarget();

        if (pressE)
        {
            if (currentTarget != null)
                TriggerInteraction(currentTarget);
            else
                AdvanceNextMissionDirectly();
        }
    }

    private void FindInteractTarget()
    {
        currentTarget = null;
        currentPrompt = "";

        if (waitingForEndingChoice || missionStep >= 4) return;

        Vector3 origin = transform.position + Vector3.up * 1.0f;
        Collider[] cols = Physics.OverlapSphere(origin, interactRange);
        float best = float.MaxValue;

        foreach (Collider c in cols)
        {
            if (c == null || c.transform == transform || c.transform.IsChildOf(transform)) continue;
            string n = c.name.ToLower();
            bool tagged = false;
            if (!string.IsNullOrEmpty(interactTag))
            {
                try { tagged = c.CompareTag(interactTag); } catch { tagged = false; }
            }

            if (n.Contains("crate") || n.Contains("bridge") || n.Contains("cable") || n.Contains("radio") || n.Contains("house") || tagged)
            {
                float dist = Vector3.Distance(origin, c.ClosestPoint(origin));
                if (dist < best)
                {
                    best = dist;
                    currentTarget = c;
                    if (n.Contains("crate")) currentPrompt = "Press [E] to Search Crate";
                    else if (n.Contains("bridge")) currentPrompt = "Press [E] to Inspect Bridge";
                    else if (n.Contains("cable") || n.Contains("house")) currentPrompt = "Press [E] to Trace Power Cable";
                    else if (n.Contains("radio")) currentPrompt = "Press [E] to Tune Radio 09.4";
                    else currentPrompt = "Press [E] to Interact";
                }
            }
        }
    }

    private void TriggerInteraction(Collider col)
    {
        string n = col.name.ToLower();
        if (n.Contains("crate")) CompleteStep1();
        else if (n.Contains("bridge")) CompleteStep2();
        else if (n.Contains("cable") || n.Contains("house")) CompleteStep3();
        else if (n.Contains("radio")) CompleteStep4();
        else AdvanceNextMissionDirectly();
    }

    private void AdvanceNextMissionDirectly()
    {
        if (!task1CrateDone) CompleteStep1();
        else if (!task2BridgeDone) CompleteStep2();
        else if (!task3CableDone) CompleteStep3();
        else if (!task4RadioDone) CompleteStep4();
    }

    private void CompleteStep1()
    {
        PlayClip(log1VoiceClip);
        task1CrateDone = true;
        if (missionStep < 1) missionStep = 1;
        SetBanner("Log #1: \"09.4 is not a rescue signal—it's calling back.\"", 6f);
    }

    private void CompleteStep2()
    {
        speedBoostMultiplier = 1.4f;
        speedBoostTimer = 25f;
        task2BridgeDone = true;
        if (missionStep < 2) missionStep = 2;
        SetBanner("Mission 2 Complete! Speed Boost Unlocked!", 6f);
    }

    private void CompleteStep3()
    {
        task3CableDone = true;
        if (missionStep < 3) missionStep = 3;
        SetBanner("Mission 3 Complete! Frequency 09.4 Clue Found!", 6f);
    }

    private void CompleteStep4()
    {
        PlayClip(radioSignalClip);
        waitingForEndingChoice = true;
        SetBanner("FREQUENCY 09.4 — Press [1] Ending A or [2] Ending B", 12f);
    }

    private Vector2 WorldToMiniMap(Vector3 worldPos, Rect box)
    {
        Vector2 c = autoCenterOnPlayer ? new Vector2(transform.position.x, transform.position.z) : mapCenterXZ;
        float nx = Mathf.Clamp((worldPos.x - c.x) / mapRadius, -1f, 1f);
        float nz = Mathf.Clamp((worldPos.z - c.y) / mapRadius, -1f, 1f);
        float mx = box.x + box.width * 0.5f + nx * (box.width * 0.43f);
        float my = box.y + box.height * 0.5f - nz * (box.height * 0.43f);
        return new Vector2(mx, my);
    }

    private void DrawBlip(Transform t, Color col, string tag, Rect box, GUIStyle lbl)
    {
        if (t == null) return;
        Vector2 p = WorldToMiniMap(t.position, box);
        GUI.color = col;
        GUI.DrawTexture(new Rect(p.x - 4f, p.y - 4f, 8f, 8f), pxTex);
        GUI.color = Color.white;
        GUI.Label(new Rect(p.x + 5f, p.y - 7f, 32f, 18f), tag, lbl);
    }

    private void OnGUI()
    {
        if (pxTex == null) return;
        Color oldCol = GUI.color;

        float tx = 20f, ty = 20f, tw = 430f, th = 148f;
        GUI.color = new Color(0f, 0f, 0f, 0.78f);
        GUI.DrawTexture(new Rect(tx, ty, tw, th), pxTex);
        GUI.color = oldCol;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
        titleStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);
        GUI.Label(new Rect(tx + 12f, ty + 8f, tw - 24f, 22f), "TASKS (ECHOES OF FREQUENCY 09.4)", titleStyle);

        string[] tasks =
        {
            (task1CrateDone ? "[✓]" : (missionStep == 0 ? "[•]" : "[ ]")) + " 1. Search Crate [E] -> Log #1",
            (task2BridgeDone ? "[✓]" : (missionStep == 1 ? "[•]" : "[ ]")) + " 2. Inspect Bridge [E] -> Speed Boost",
            (task3CableDone ? "[✓]" : (missionStep == 2 ? "[•]" : "[ ]")) + " 3. Trace Cable [E] -> Freq 09.4 Clue",
            (task4RadioDone ? "[✓]" : (missionStep == 3 ? "[•]" : "[ ]")) + " 4. Tune Radio [E] -> Ending A / B"
        };
        bool[] done = { task1CrateDone, task2BridgeDone, task3CableDone, task4RadioDone };

        for (int i = 0; i < 4; i++)
        {
            GUIStyle row = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };
            row.normal.textColor = done[i] ? new Color(0.4f, 1f, 0.55f) : (missionStep == i ? Color.white : Color.gray);
            GUI.Label(new Rect(tx + 12f, ty + 32f + i * 26f, tw - 24f, 22f), tasks[i], row);
        }

        if (showMiniMap)
        {
            float ms = 190f;
            float mx = Screen.width - ms - 20f;
            float my = 20f;
            Rect mapBox = new Rect(mx, my, ms, ms);

            GUI.color = new Color(0.05f, 0.12f, 0.16f, 0.88f);
            GUI.DrawTexture(mapBox, pxTex);

            GUI.color = new Color(0.7f, 0.9f, 1f, 0.6f);
            GUI.DrawTexture(new Rect(mx, my, ms, 2f), pxTex);
            GUI.DrawTexture(new Rect(mx, my + ms - 2f, ms, 2f), pxTex);
            GUI.DrawTexture(new Rect(mx, my, 2f, ms), pxTex);
            GUI.DrawTexture(new Rect(mx + ms - 2f, my, 2f, ms), pxTex);

            GUIStyle mLbl = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold };
            mLbl.normal.textColor = Color.white;
            GUI.Label(new Rect(mx + 6f, my + 4f, ms - 12f, 18f), "LIVE MAP [M]", mLbl);

            DrawBlip(zone1BeachPoint, Color.yellow, "Z1", mapBox, mLbl);
            DrawBlip(zone2BridgePoint, Color.cyan, "Z2", mapBox, mLbl);
            DrawBlip(zone3SettlementPoint, new Color(1f, 0.55f, 0.2f), "Z3", mapBox, mLbl);
            DrawBlip(zone4RadioPoint, new Color(1f, 0.25f, 0.35f), "Z4", mapBox, mLbl);

            Vector2 pp = WorldToMiniMap(transform.position, mapBox);
            GUI.color = new Color(0.2f, 1f, 0.4f, 1f);
            GUI.DrawTexture(new Rect(pp.x - 5f, pp.y - 5f, 10f, 10f), pxTex);

            GUI.color = oldCol;
        }

        GUIStyle boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

        if (currentTarget != null && !string.IsNullOrEmpty(currentPrompt))
            GUI.Box(new Rect((Screen.width - 380f) * 0.5f, Screen.height * 0.65f, 380f, 46f), currentPrompt, boxStyle);

        if (waitingForEndingChoice)
            GUI.Box(new Rect((Screen.width - 740f) * 0.5f, Screen.height * 0.45f, 740f, 58f), "Press [1] Ending A (Answer 09.4)   |   Press [2] Ending B (Cut Signal)", boxStyle);

        if (!string.IsNullOrEmpty(statusBanner))
            GUI.Box(new Rect((Screen.width - 840f) * 0.5f, Screen.height * 0.14f, 840f, 54f), statusBanner, boxStyle);
    }
}