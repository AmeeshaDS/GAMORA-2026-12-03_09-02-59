using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EchoesPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 7f;
    public float sprintBoost = 1.5f;
    public float gravityForce = -20f;
    public float jumpPower = 1.4f;

    [Header("Animation")]
    public Animator characterAnimator;
    public string animSpeedParam = "Speed";
    public float animWalkValue = 3.5f;
    public float animRunValue = 6f;

    [Header("Look")]
    public Transform playerCamera;
    public float lookSensitivity = 0.15f;
    public float lookClampAngle = 80f;

    [Header("Zone Progression & Audio")]
    public float interactRange = 8f;
    public AudioSource sfxSource;
    public AudioClip log1Clip;
    public AudioClip radioClip;

    [Header("Live Mini-Map")]
    public bool miniMapVisible = true;
    public bool centerOnPlayer = true;
    public Vector2 worldMapOriginXZ = new Vector2(500f, 500f);
    public float worldMapScaleRadius = 250f;
    public Transform zone1Anchor;
    public Transform zone2Anchor;
    public Transform zone3Anchor;
    public Transform zone4Anchor;

    private CharacterController charCtrl;
    private float fallSpeed;
    private float camPitch;

    private float zoneBoostMult = 1f;
    private float zoneBoostLeft = 0f;

    private bool done1;
    private bool done2;
    private bool done3;
    private bool done4;
    private int currentStage;
    private bool awaitingEnding;

    private bool inActiveZoneRange;
    private string hoveredPrompt = "";
    private string alertLine = "";
    private float alertLeft;

    private Canvas overlayCanvas;
    private Text[] missionLabels = new Text[4];
    private GameObject radarContainer;
    private RectTransform radarPlotArea;
    private RectTransform selfMarker;
    private RectTransform[] zoneMarkers = new RectTransform[4];
    private GameObject actionPromptPanel;
    private Text actionPromptLabel;
    private GameObject alertPanel;
    private Text alertLabel;
    private GameObject endingPanel;

    private void Awake()
    {
        charCtrl = GetComponent<CharacterController>();
        if (charCtrl == null) charCtrl = gameObject.AddComponent<CharacterController>();

        if (playerCamera == null && Camera.main != null) playerCamera = Camera.main.transform;
        if (characterAnimator == null) characterAnimator = GetComponentInChildren<Animator>();
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();

        LocateZoneTransforms();
        SetupHud();
    }

    private void LocateZoneTransforms()
    {
        foreach (Transform tr in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (tr == null) continue;
            string lower = tr.name.ToLower();
            if (zone1Anchor == null && (lower.Contains("crate") || lower.Contains("zone1") || lower.Contains("zone_1"))) zone1Anchor = tr;
            else if (zone2Anchor == null && (lower.Contains("bridge") || lower.Contains("zone2") || lower.Contains("zone_2"))) zone2Anchor = tr;
            else if (zone3Anchor == null && (lower.Contains("cable") || lower.Contains("house") || lower.Contains("zone3") || lower.Contains("zone_3"))) zone3Anchor = tr;
            else if (zone4Anchor == null && (lower.Contains("radio") || lower.Contains("ampfilter") || lower.Contains("zone4") || lower.Contains("zone_4"))) zone4Anchor = tr;
        }
    }

    private Font ResolveFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return f != null ? f : Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    private void SetupHud()
    {
        Font uiFont = ResolveFont();

        GameObject cGo = new GameObject("Echoes094_Overlay");
        overlayCanvas = cGo.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 600;

        CanvasScaler cs = cGo.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cGo.AddComponent<GraphicRaycaster>();

        GameObject tasksBox = MakeBox(cGo.transform, "TasksBox", new Color(0f, 0f, 0f, 0.8f));
        RectTransform tRt = tasksBox.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0f, 1f);
        tRt.anchorMax = new Vector2(0f, 1f);
        tRt.pivot = new Vector2(0f, 1f);
        tRt.anchoredPosition = new Vector2(24f, -24f);
        tRt.sizeDelta = new Vector2(530f, 185f);

        Text header = MakeText(tasksBox.transform, "Header", "TASKS (ECHOES OF FREQUENCY 09.4)", uiFont, 18, FontStyle.Bold, new Color(1f, 0.85f, 0.25f), TextAnchor.MiddleLeft);
        RectTransform hRt = header.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0f, 1f);
        hRt.anchoredPosition = new Vector2(14f, -10f);
        hRt.sizeDelta = new Vector2(-28f, 28f);

        for (int i = 0; i < 4; i++)
        {
            missionLabels[i] = MakeText(tasksBox.transform, "Task_" + i, "", uiFont, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            RectTransform lRt = missionLabels[i].GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(0f, 1f);
            lRt.anchoredPosition = new Vector2(14f, -42f - i * 33f);
            lRt.sizeDelta = new Vector2(-28f, 28f);
        }

        radarContainer = MakeBox(cGo.transform, "RadarBox", new Color(0.05f, 0.14f, 0.19f, 0.88f));
        RectTransform rRt = radarContainer.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(1f, 1f);
        rRt.anchorMax = new Vector2(1f, 1f);
        rRt.pivot = new Vector2(1f, 1f);
        rRt.anchoredPosition = new Vector2(-24f, -24f);
        rRt.sizeDelta = new Vector2(220f, 220f);

        Text rTitle = MakeText(radarContainer.transform, "RadarTitle", "LIVE MAP [M]", uiFont, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        RectTransform rtRt = rTitle.GetComponent<RectTransform>();
        rtRt.anchorMin = new Vector2(0f, 1f);
        rtRt.anchorMax = new Vector2(1f, 1f);
        rtRt.pivot = new Vector2(0f, 1f);
        rtRt.anchoredPosition = new Vector2(10f, -6f);
        rtRt.sizeDelta = new Vector2(-20f, 22f);

        GameObject plotGo = new GameObject("PlotArea");
        plotGo.transform.SetParent(radarContainer.transform, false);
        radarPlotArea = plotGo.AddComponent<RectTransform>();
        radarPlotArea.anchorMin = Vector2.zero;
        radarPlotArea.anchorMax = Vector2.one;
        radarPlotArea.offsetMin = new Vector2(12f, 12f);
        radarPlotArea.offsetMax = new Vector2(-12f, -30f);

        Color[] dotColors = { Color.yellow, Color.cyan, new Color(1f, 0.55f, 0.2f), new Color(1f, 0.25f, 0.35f) };
        string[] dotNames = { "Z1", "Z2", "Z3", "Z4" };
        for (int i = 0; i < 4; i++)
        {
            GameObject zGo = new GameObject("ZoneDot_" + i);
            zGo.transform.SetParent(radarPlotArea, false);
            zGo.AddComponent<Image>().color = dotColors[i];
            zoneMarkers[i] = zGo.GetComponent<RectTransform>();
            zoneMarkers[i].sizeDelta = new Vector2(10f, 10f);

            Text zt = MakeText(zGo.transform, "Tag", dotNames[i], uiFont, 12, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            zt.GetComponent<RectTransform>().anchoredPosition = new Vector2(18f, 0f);
            zt.GetComponent<RectTransform>().sizeDelta = new Vector2(30f, 18f);
        }

        GameObject pGo = new GameObject("PlayerDot");
        pGo.transform.SetParent(radarPlotArea, false);
        pGo.AddComponent<Image>().color = new Color(0.2f, 1f, 0.4f, 1f);
        selfMarker = pGo.GetComponent<RectTransform>();
        selfMarker.sizeDelta = new Vector2(12f, 12f);

        actionPromptPanel = MakeBox(cGo.transform, "PromptBox", new Color(0f, 0f, 0f, 0.82f));
        RectTransform apRt = actionPromptPanel.GetComponent<RectTransform>();
        apRt.anchorMin = new Vector2(0.5f, 0.32f);
        apRt.anchorMax = new Vector2(0.5f, 0.32f);
        apRt.sizeDelta = new Vector2(620f, 52f);
        actionPromptLabel = MakeText(actionPromptPanel.transform, "PromptText", "", uiFont, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        FillRect(actionPromptLabel.GetComponent<RectTransform>());
        actionPromptPanel.SetActive(false);

        alertPanel = MakeBox(cGo.transform, "AlertBox", new Color(0.05f, 0.08f, 0.14f, 0.88f));
        RectTransform alRt = alertPanel.GetComponent<RectTransform>();
        alRt.anchorMin = new Vector2(0.5f, 0.84f);
        alRt.anchorMax = new Vector2(0.5f, 0.84f);
        alRt.sizeDelta = new Vector2(960f, 62f);
        alertLabel = MakeText(alertPanel.transform, "AlertText", "", uiFont, 20, FontStyle.Bold, new Color(1f, 0.92f, 0.45f), TextAnchor.MiddleCenter);
        FillRect(alertLabel.GetComponent<RectTransform>());
        alertPanel.SetActive(false);

        endingPanel = MakeBox(cGo.transform, "EndingBox", new Color(0.12f, 0.04f, 0.08f, 0.92f));
        RectTransform ebRt = endingPanel.GetComponent<RectTransform>();
        ebRt.anchorMin = new Vector2(0.5f, 0.52f);
        ebRt.anchorMax = new Vector2(0.5f, 0.52f);
        ebRt.sizeDelta = new Vector2(920f, 68f);
        Text enText = MakeText(endingPanel.transform, "EndingText", "Press [1] Ending A (Answer 09.4)    |    Press [2] Ending B (Cut Signal)", uiFont, 21, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        FillRect(enText.GetComponent<RectTransform>());
        endingPanel.SetActive(false);
    }

    private GameObject MakeBox(Transform parent, string n, Color col)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.AddComponent<Image>().color = col;
        return go;
    }

    private Text MakeText(Transform parent, string n, string str, Font f, int sz, FontStyle st, Color col, TextAnchor al)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(parent, false);
        Text t = go.AddComponent<Text>();
        t.text = str;
        t.font = f;
        t.fontSize = sz;
        t.fontStyle = st;
        t.color = col;
        t.alignment = al;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    private void FillRect(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PostAlert("Zone 1: Go near Zone 1 (Crate) and press [E].", 6f);
        UpdateHudDisplay();
    }

    private void PostAlert(string msg, float secs = 5f)
    {
        alertLine = msg;
        alertLeft = secs;
    }

    private void TriggerSfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);
    }

    private void PollControls(out float h, out float v, out bool sprint, out bool jump, out bool actE, out bool toggleM, out bool pick1, out bool pick2, out Vector2 look)
    {
        h = 0f; v = 0f;
        sprint = false; jump = false; actE = false; toggleM = false; pick1 = false; pick2 = false;
        look = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        var ms = Mouse.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;

            sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            jump = kb.spaceKey.wasPressedThisFrame;
            actE = kb.eKey.wasPressedThisFrame;
            toggleM = kb.mKey.wasPressedThisFrame;
            pick1 = kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
            pick2 = kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
        }
        if (ms != null) look = ms.delta.ReadValue();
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
        actE = actE || Input.GetKeyDown(KeyCode.E);
        toggleM = toggleM || Input.GetKeyDown(KeyCode.M);
        pick1 = pick1 || Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
        pick2 = pick2 || Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
        if (look == Vector2.zero)
            look = new Vector2(Input.GetAxis("Mouse X") * 10f, Input.GetAxis("Mouse Y") * 10f);
#endif
    }

    private void Update()
    {
        if (zoneBoostLeft > 0f)
        {
            zoneBoostLeft -= Time.deltaTime;
            if (zoneBoostLeft <= 0f) { zoneBoostLeft = 0f; zoneBoostMult = 1f; }
        }

        if (alertLeft > 0f)
        {
            alertLeft -= Time.deltaTime;
            if (alertLeft <= 0f) { alertLeft = 0f; alertLine = ""; }
        }

        PollControls(out float h, out float v, out bool sprint, out bool jump, out bool actE, out bool toggleM, out bool pick1, out bool pick2, out Vector2 look);

        if (toggleM) miniMapVisible = !miniMapVisible;

        if (awaitingEnding)
        {
            if (pick1)
            {
                awaitingEnding = false; done4 = true; currentStage = 4;
                PostAlert("ENDING A: Answered Frequency 09.4 — You became the anchor node.", 12f);
                UpdateHudDisplay();
                return;
            }
            if (pick2)
            {
                awaitingEnding = false; done4 = true; currentStage = 4;
                PostAlert("ENDING B: Cut Signal 09.4 — Beacon triggered for escape.", 12f);
                UpdateHudDisplay();
                return;
            }
        }

        if (playerCamera != null)
        {
            transform.Rotate(Vector3.up * (look.x * lookSensitivity));
            camPitch -= look.y * lookSensitivity;
            camPitch = Mathf.Clamp(camPitch, -lookClampAngle, lookClampAngle);
            playerCamera.localRotation = Quaternion.Euler(camPitch, 0f, 0f);
        }

        if (charCtrl.enabled && charCtrl.isGrounded && fallSpeed < 0f) fallSpeed = -2f;

        Vector3 dir = transform.right * h + transform.forward * v;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        bool moving = dir.sqrMagnitude > 0.01f;
        bool running = moving && sprint;
        float spd = walkSpeed * (running ? sprintBoost : 1f) * zoneBoostMult;

        if (jump && (!charCtrl.enabled || charCtrl.isGrounded))
            fallSpeed = Mathf.Sqrt(jumpPower * -2f * gravityForce);

        fallSpeed += gravityForce * Time.deltaTime;
        Vector3 frameDelta = (dir * spd + Vector3.up * fallSpeed) * Time.deltaTime;

        if (charCtrl.enabled)
            charCtrl.Move(frameDelta);
        else
            transform.position += frameDelta;

        if (characterAnimator != null && !string.IsNullOrEmpty(animSpeedParam))
        {
            float targetVal = moving ? (running ? animRunValue : animWalkValue) : 0f;
            float curVal = characterAnimator.GetFloat(animSpeedParam);
            characterAnimator.SetFloat(animSpeedParam, Mathf.Lerp(curVal, targetVal, Time.deltaTime * 12f));
        }

        EvaluateActiveZoneState();

        if (actE && inActiveZoneRange && currentStage < 4 && !awaitingEnding)
        {
            ExecuteStage(currentStage + 1);
        }

        UpdateHudDisplay();
    }

    private Transform GetAnchorForStage(int stageIndex)
    {
        if (stageIndex == 0) return zone1Anchor;
        if (stageIndex == 1) return zone2Anchor;
        if (stageIndex == 2) return zone3Anchor;
        if (stageIndex == 3) return zone4Anchor;
        return null;
    }

    private void EvaluateActiveZoneState()
    {
        inActiveZoneRange = false;
        hoveredPrompt = "";
        if (awaitingEnding || currentStage >= 4) return;

        Transform activeAnchor = GetAnchorForStage(currentStage);
        if (activeAnchor == null) return;

        float dist = Vector3.Distance(transform.position, activeAnchor.position);
        int stageNumber = currentStage + 1;

        if (dist <= interactRange)
        {
            inActiveZoneRange = true;
            hoveredPrompt = "Press [E] to Complete Zone " + stageNumber + " (" + activeAnchor.name + ")";
        }
        else if (dist <= interactRange * 2.5f)
        {
            hoveredPrompt = "Approaching Zone " + stageNumber + " (" + activeAnchor.name + ")...";
        }
    }

    private void ExecuteStage(int stage)
    {
        if (stage == 1 && !done1)
        {
            TriggerSfx(log1Clip);
            done1 = true;
            currentStage = 1;
            inActiveZoneRange = false;
            hoveredPrompt = "";
            PostAlert("Zone 1 Complete! Log #1 found -> Now head to Zone 2!", 6f);
        }
        else if (stage == 2 && done1 && !done2)
        {
            zoneBoostMult = 1.4f;
            zoneBoostLeft = 25f;
            done2 = true;
            currentStage = 2;
            inActiveZoneRange = false;
            hoveredPrompt = "";
            PostAlert("Zone 2 Complete! Speed Boost active -> Now head to Zone 3!", 6f);
        }
        else if (stage == 3 && done2 && !done3)
        {
            done3 = true;
            currentStage = 3;
            inActiveZoneRange = false;
            hoveredPrompt = "";
            PostAlert("Zone 3 Complete! Freq 09.4 clue found -> Now head to Zone 4!", 6f);
        }
        else if (stage == 4 && done3 && !done4 && !awaitingEnding)
        {
            TriggerSfx(radioClip);
            awaitingEnding = true;
            inActiveZoneRange = false;
            hoveredPrompt = "";
            PostAlert("Zone 4 Reached! FREQUENCY 09.4 — Press [1] Ending A or [2] Ending B", 12f);
        }
    }

    private Vector2 WorldToPlot(Vector3 worldPos)
    {
        Vector2 c = centerOnPlayer ? new Vector2(transform.position.x, transform.position.z) : worldMapOriginXZ;
        float nx = Mathf.Clamp((worldPos.x - c.x) / worldMapScaleRadius, -1f, 1f);
        float nz = Mathf.Clamp((worldPos.z - c.y) / worldMapScaleRadius, -1f, 1f);
        return new Vector2(nx * radarPlotArea.rect.width * 0.44f, nz * radarPlotArea.rect.height * 0.44f);
    }

    private void UpdateHudDisplay()
    {
        if (overlayCanvas == null) return;

        string[] texts =
        {
            (done1 ? "[✓]" : (currentStage == 0 ? "[•]" : "[🔒]")) + " 1. Zone 1 (Crate) -> Log #1",
            (done2 ? "[✓]" : (currentStage == 1 ? "[•]" : "[🔒]")) + " 2. Zone 2 (Bridge) -> Speed Boost",
            (done3 ? "[✓]" : (currentStage == 2 ? "[•]" : "[🔒]")) + " 3. Zone 3 (Cable) -> Freq 09.4 Clue",
            (done4 ? "[✓]" : (currentStage == 3 ? "[•]" : "[🔒]")) + " 4. Zone 4 (Radio) -> Ending A / B"
        };
        bool[] flags = { done1, done2, done3, done4 };

        for (int i = 0; i < 4; i++)
        {
            if (missionLabels[i] == null) continue;
            missionLabels[i].text = texts[i];
            missionLabels[i].color = flags[i] ? new Color(0.4f, 1f, 0.55f) : (currentStage == i ? Color.white : new Color(0.6f, 0.6f, 0.6f));
        }

        if (radarContainer != null)
        {
            radarContainer.SetActive(miniMapVisible);
            if (miniMapVisible && radarPlotArea != null)
            {
                Transform[] anchors = { zone1Anchor, zone2Anchor, zone3Anchor, zone4Anchor };
                for (int i = 0; i < 4; i++)
                {
                    if (zoneMarkers[i] == null) continue;
                    bool exists = anchors[i] != null && i <= currentStage;
                    zoneMarkers[i].gameObject.SetActive(exists);
                    if (exists) zoneMarkers[i].anchoredPosition = WorldToPlot(anchors[i].position);
                }
                if (selfMarker != null) selfMarker.anchoredPosition = WorldToPlot(transform.position);
            }
        }

        if (actionPromptPanel != null)
        {
            bool showP = !string.IsNullOrEmpty(hoveredPrompt);
            actionPromptPanel.SetActive(showP);
            if (showP && actionPromptLabel != null) actionPromptLabel.text = hoveredPrompt;
        }

        if (alertPanel != null)
        {
            bool showA = !string.IsNullOrEmpty(alertLine);
            alertPanel.SetActive(showA);
            if (showA && alertLabel != null) alertLabel.text = alertLine;
        }

        if (endingPanel != null) endingPanel.SetActive(awaitingEnding);
    }
}