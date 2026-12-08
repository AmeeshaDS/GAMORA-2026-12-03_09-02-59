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
    public float lookSensitivity = 0.05f;
    public float lookClampAngle = 80f;

    [Header("Blood / Health System")]
    public float maxBlood = 100f;
    public float currentBlood = 100f;
    public float waterLevelY = 1.5f;
    public float waterDamagePerSec = 14f;
    public float fallDamageThreshold = 10f;
    public float fallDamageMultiplier = 2.2f;

    [Header("Dangerous Zones (4)")]
    public Transform dangerZone1Anchor;
    public float dangerZone1Radius = 25f;
    public Transform dangerZone2Anchor;
    public float dangerZone2Radius = 25f;
    public Transform dangerZone3Anchor;
    public float dangerZone3Radius = 25f;
    public Transform dangerZone4Anchor;
    public float dangerZone4Radius = 25f;
    public float dangerDamagePerSec = 16f;
    public string dangerZoneLabel = "SIGNAL INTERFERENCE / HAZARD ZONE";

    [Header("Story Card Popup")]
    public float storyCardDuration = 9f;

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
    private float peakY;
    private bool wasGrounded;
    private Vector3 respawnPos;
    private bool isDead;

    private float zoneBoostMult = 1f;
    private float zoneBoostLeft = 0f;

    private bool done1;
    private bool done2;
    private bool done3;
    private bool done4;
    private int currentStage;
    private bool awaitingEnding;

    private Transform collectedCableTransform;
    private Vector3 collectedCableScale = Vector3.one;

    private bool inActiveZoneRange;
    private bool inDangerZone;
    private float dangerAlertCooldown;
    private bool dangerLogShown;

    private string hoveredPrompt = "";
    private string alertLine = "";
    private float alertLeft;
    private float displayedBloodRatio = 1f;

    private string storyCardCode = "";
    private string storyCardTitle = "";
    private string storyCardBody = "";
    private float storyCardLeft;
    private bool storyCardPinned;

    private Canvas overlayCanvas;
    private Text[] missionLabels = new Text[4];
    private Image bloodFillImage;
    private Text bloodValueText;
    private GameObject radarContainer;
    private RectTransform radarPlotArea;
    private RectTransform selfMarker;
    private RectTransform[] zoneMarkers = new RectTransform[4];
    private RectTransform[] dangerMarkers = new RectTransform[4];
    private GameObject actionPromptPanel;
    private Text actionPromptLabel;
    private GameObject alertPanel;
    private Text alertLabel;
    private GameObject storyCardPanel;
    private Text storyCodeLabel;
    private Text storyTitleLabel;
    private Text storyBodyLabel;
    private GameObject endingPanel;

    private readonly Color glassDark = new Color(0.02f, 0.04f, 0.07f, 0.76f);
    private readonly Color signalTeal = new Color(0.18f, 0.82f, 0.88f, 0.95f);
    private readonly Color signalAmber = new Color(0.98f, 0.74f, 0.24f, 1f);
    private readonly Color vitalCrimson = new Color(0.88f, 0.16f, 0.24f, 1f);

    private void Awake()
    {
        charCtrl = GetComponent<CharacterController>();
        if (charCtrl == null) charCtrl = gameObject.AddComponent<CharacterController>();

        if (playerCamera == null && Camera.main != null) playerCamera = Camera.main.transform;
        if (characterAnimator == null) characterAnimator = GetComponentInChildren<Animator>();
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();

        currentBlood = Mathf.Clamp(currentBlood, 0f, maxBlood);
        displayedBloodRatio = maxBlood > 0f ? Mathf.Clamp01(currentBlood / maxBlood) : 1f;
        respawnPos = transform.position;
        peakY = transform.position.y;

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
            else if (lower.Contains("danger") || lower.Contains("hazard") || lower.Contains("toxic") || lower.Contains("radiation"))
            {
                if (dangerZone1Anchor == null) dangerZone1Anchor = tr;
                else if (dangerZone2Anchor == null) dangerZone2Anchor = tr;
                else if (dangerZone3Anchor == null) dangerZone3Anchor = tr;
                else if (dangerZone4Anchor == null) dangerZone4Anchor = tr;
            }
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

        // 1. Top-Left Sleek Mission & Vital HUD
        GameObject hudLeft = MakeBox(cGo.transform, "HudLeftCard", glassDark);
        RectTransform hlRt = hudLeft.GetComponent<RectTransform>();
        hlRt.anchorMin = new Vector2(0f, 1f);
        hlRt.anchorMax = new Vector2(0f, 1f);
        hlRt.pivot = new Vector2(0f, 1f);
        hlRt.anchoredPosition = new Vector2(32f, -32f);
        hlRt.sizeDelta = new Vector2(490f, 226f);

        GameObject leftAccent = MakeBox(hudLeft.transform, "LeftAccentBar", signalTeal);
        RectTransform laRt = leftAccent.GetComponent<RectTransform>();
        laRt.anchorMin = new Vector2(0f, 0f);
        laRt.anchorMax = new Vector2(0f, 1f);
        laRt.pivot = new Vector2(0f, 0.5f);
        laRt.anchoredPosition = Vector2.zero;
        laRt.sizeDelta = new Vector2(4f, 0f);

        Text subTag = MakeText(hudLeft.transform, "SubTag", "ECHOES OF FREQUENCY 09.4", uiFont, 12, FontStyle.Bold, signalTeal, TextAnchor.MiddleLeft);
        RectTransform stRt = subTag.GetComponent<RectTransform>();
        stRt.anchorMin = new Vector2(0f, 1f);
        stRt.anchorMax = new Vector2(1f, 1f);
        stRt.pivot = new Vector2(0f, 1f);
        stRt.anchoredPosition = new Vector2(18f, -10f);
        stRt.sizeDelta = new Vector2(-30f, 18f);

        Text header = MakeText(hudLeft.transform, "Header", "OBJECTIVES", uiFont, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        RectTransform hRt = header.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0f, 1f);
        hRt.anchoredPosition = new Vector2(18f, -28f);
        hRt.sizeDelta = new Vector2(-30f, 24f);

        for (int i = 0; i < 4; i++)
        {
            missionLabels[i] = MakeText(hudLeft.transform, "Task_" + i, "", uiFont, 15, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            RectTransform lRt = missionLabels[i].GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(0f, 1f);
            lRt.anchoredPosition = new Vector2(20f, -58f - i * 26f);
            lRt.sizeDelta = new Vector2(-34f, 22f);
        }

        // Sleek Vital Blood Gauge
        GameObject bloodHeaderRow = new GameObject("BloodRow");
        bloodHeaderRow.transform.SetParent(hudLeft.transform, false);
        RectTransform bhrRt = bloodHeaderRow.AddComponent<RectTransform>();
        bhrRt.anchorMin = new Vector2(0f, 1f);
        bhrRt.anchorMax = new Vector2(1f, 1f);
        bhrRt.pivot = new Vector2(0f, 1f);
        bhrRt.anchoredPosition = new Vector2(18f, -168f);
        bhrRt.sizeDelta = new Vector2(-34f, 20f);

        Text bTitle = MakeText(bloodHeaderRow.transform, "BloodTitle", "BLOOD LEVEL", uiFont, 12, FontStyle.Bold, new Color(1f, 0.45f, 0.5f), TextAnchor.MiddleLeft);
        FillRect(bTitle.GetComponent<RectTransform>());

        bloodValueText = MakeText(bloodHeaderRow.transform, "BloodPct", "100 / 100", uiFont, 13, FontStyle.Bold, Color.white, TextAnchor.MiddleRight);
        FillRect(bloodValueText.GetComponent<RectTransform>());

        GameObject bloodTrack = MakeBox(hudLeft.transform, "BloodTrack", new Color(1f, 1f, 1f, 0.12f));
        RectTransform btRt = bloodTrack.GetComponent<RectTransform>();
        btRt.anchorMin = new Vector2(0f, 1f);
        btRt.anchorMax = new Vector2(1f, 1f);
        btRt.pivot = new Vector2(0f, 1f);
        btRt.anchoredPosition = new Vector2(18f, -191f);
        btRt.sizeDelta = new Vector2(-34f, 12f);

        GameObject bloodFillGo = new GameObject("BloodFill");
        bloodFillGo.transform.SetParent(bloodTrack.transform, false);
        bloodFillImage = bloodFillGo.AddComponent<Image>();
        bloodFillImage.color = vitalCrimson;
        bloodFillImage.type = Image.Type.Filled;
        bloodFillImage.fillMethod = Image.FillMethod.Horizontal;
        bloodFillImage.fillAmount = 1f;
        FillRect(bloodFillImage.GetComponent<RectTransform>());

        // 2. Top-Right Minimalist Radar
        radarContainer = MakeBox(cGo.transform, "RadarCard", glassDark);
        RectTransform rRt = radarContainer.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(1f, 1f);
        rRt.anchorMax = new Vector2(1f, 1f);
        rRt.pivot = new Vector2(1f, 1f);
        rRt.anchoredPosition = new Vector2(-32f, -32f);
        rRt.sizeDelta = new Vector2(216f, 216f);

        GameObject rightAccent = MakeBox(radarContainer.transform, "RightAccentBar", signalTeal);
        RectTransform raRt = rightAccent.GetComponent<RectTransform>();
        raRt.anchorMin = new Vector2(1f, 0f);
        raRt.anchorMax = new Vector2(1f, 1f);
        raRt.pivot = new Vector2(1f, 0.5f);
        raRt.anchoredPosition = Vector2.zero;
        raRt.sizeDelta = new Vector2(4f, 0f);

        Text rTitle = MakeText(radarContainer.transform, "RadarTitle", "RADAR  [M]", uiFont, 13, FontStyle.Bold, signalTeal, TextAnchor.MiddleLeft);
        RectTransform rtRt = rTitle.GetComponent<RectTransform>();
        rtRt.anchorMin = new Vector2(0f, 1f);
        rtRt.anchorMax = new Vector2(1f, 1f);
        rtRt.pivot = new Vector2(0f, 1f);
        rtRt.anchoredPosition = new Vector2(14f, -10f);
        rtRt.sizeDelta = new Vector2(-28f, 20f);

        GameObject plotGo = new GameObject("PlotArea");
        plotGo.transform.SetParent(radarContainer.transform, false);
        Image plotBg = plotGo.AddComponent<Image>();
        plotBg.color = new Color(0.01f, 0.03f, 0.05f, 0.65f);
        radarPlotArea = plotGo.GetComponent<RectTransform>();
        radarPlotArea.anchorMin = Vector2.zero;
        radarPlotArea.anchorMax = Vector2.one;
        radarPlotArea.offsetMin = new Vector2(14f, 14f);
        radarPlotArea.offsetMax = new Vector2(-14f, -34f);

        GameObject hLine = MakeBox(radarPlotArea, "CrossH", new Color(signalTeal.r, signalTeal.g, signalTeal.b, 0.14f));
        RectTransform hlLineRt = hLine.GetComponent<RectTransform>();
        hlLineRt.anchorMin = new Vector2(0f, 0.5f);
        hlLineRt.anchorMax = new Vector2(1f, 0.5f);
        hlLineRt.sizeDelta = new Vector2(0f, 1f);

        GameObject vLine = MakeBox(radarPlotArea, "CrossV", new Color(signalTeal.r, signalTeal.g, signalTeal.b, 0.14f));
        RectTransform vlLineRt = vLine.GetComponent<RectTransform>();
        vlLineRt.anchorMin = new Vector2(0.5f, 0f);
        vlLineRt.anchorMax = new Vector2(0.5f, 1f);
        vlLineRt.sizeDelta = new Vector2(1f, 0f);

        Color[] dotColors = { signalAmber, new Color(0.25f, 0.9f, 1f), new Color(1f, 0.55f, 0.2f), new Color(1f, 0.28f, 0.4f) };
        string[] dotNames = { "Z1", "Z2", "Z3", "Z4" };
        for (int i = 0; i < 4; i++)
        {
            GameObject zGo = new GameObject("ZoneDot_" + i);
            zGo.transform.SetParent(radarPlotArea, false);
            zGo.AddComponent<Image>().color = dotColors[i];
            zoneMarkers[i] = zGo.GetComponent<RectTransform>();
            zoneMarkers[i].sizeDelta = new Vector2(10f, 10f);

            Text zt = MakeText(zGo.transform, "Tag", dotNames[i], uiFont, 11, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            zt.GetComponent<RectTransform>().anchoredPosition = new Vector2(15f, 0f);
            zt.GetComponent<RectTransform>().sizeDelta = new Vector2(28f, 16f);
        }

        for (int i = 0; i < 4; i++)
        {
            GameObject dGo = new GameObject("DangerDot_" + i);
            dGo.transform.SetParent(radarPlotArea, false);
            dGo.AddComponent<Image>().color = vitalCrimson;
            dangerMarkers[i] = dGo.GetComponent<RectTransform>();
            dangerMarkers[i].sizeDelta = new Vector2(10f, 10f);

            Text dt = MakeText(dGo.transform, "Tag", "H" + (i + 1), uiFont, 10, FontStyle.Bold, new Color(1f, 0.42f, 0.48f), TextAnchor.MiddleLeft);
            dt.GetComponent<RectTransform>().anchoredPosition = new Vector2(14f, 0f);
            dt.GetComponent<RectTransform>().sizeDelta = new Vector2(32f, 16f);
        }

        GameObject pGo = new GameObject("PlayerDot");
        pGo.transform.SetParent(radarPlotArea, false);
        pGo.AddComponent<Image>().color = new Color(0.22f, 1f, 0.5f, 1f);
        selfMarker = pGo.GetComponent<RectTransform>();
        selfMarker.sizeDelta = new Vector2(12f, 12f);

        // 3. Bottom-Right Recovered Story Card Popup
        storyCardPanel = MakeBox(cGo.transform, "StoryCardPopup", glassDark);
        RectTransform scRt = storyCardPanel.GetComponent<RectTransform>();
        scRt.anchorMin = new Vector2(1f, 0f);
        scRt.anchorMax = new Vector2(1f, 0f);
        scRt.pivot = new Vector2(1f, 0f);
        scRt.anchoredPosition = new Vector2(-32f, 32f);
        scRt.sizeDelta = new Vector2(540f, 152f);

        GameObject scTopBar = MakeBox(storyCardPanel.transform, "StoryTopAccent", signalAmber);
        RectTransform sctRt = scTopBar.GetComponent<RectTransform>();
        sctRt.anchorMin = new Vector2(0f, 1f);
        sctRt.anchorMax = new Vector2(1f, 1f);
        sctRt.pivot = new Vector2(0.5f, 1f);
        sctRt.anchoredPosition = Vector2.zero;
        sctRt.sizeDelta = new Vector2(0f, 3f);

        storyCodeLabel = MakeText(storyCardPanel.transform, "StoryCode", "RECOVERED LOG", uiFont, 11, FontStyle.Bold, signalTeal, TextAnchor.MiddleLeft);
        RectTransform sccRt = storyCodeLabel.GetComponent<RectTransform>();
        sccRt.anchorMin = new Vector2(0f, 1f);
        sccRt.anchorMax = new Vector2(1f, 1f);
        sccRt.pivot = new Vector2(0f, 1f);
        sccRt.anchoredPosition = new Vector2(18f, -10f);
        sccRt.sizeDelta = new Vector2(-36f, 16f);

        storyTitleLabel = MakeText(storyCardPanel.transform, "StoryTitle", "", uiFont, 17, FontStyle.Bold, signalAmber, TextAnchor.MiddleLeft);
        RectTransform sttRt = storyTitleLabel.GetComponent<RectTransform>();
        sttRt.anchorMin = new Vector2(0f, 1f);
        sttRt.anchorMax = new Vector2(1f, 1f);
        sttRt.pivot = new Vector2(0f, 1f);
        sttRt.anchoredPosition = new Vector2(18f, -28f);
        sttRt.sizeDelta = new Vector2(-36f, 24f);

        storyBodyLabel = MakeText(storyCardPanel.transform, "StoryBody", "", uiFont, 14, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
        RectTransform sbRt = storyBodyLabel.GetComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(0f, 0f);
        sbRt.anchorMax = new Vector2(1f, 1f);
        sbRt.pivot = new Vector2(0f, 1f);
        sbRt.anchoredPosition = new Vector2(18f, -58f);
        sbRt.sizeDelta = new Vector2(-36f, 68f);

        Text storyHint = MakeText(storyCardPanel.transform, "StoryHint", "[L] PIN / HIDE LOG", uiFont, 11, FontStyle.Bold, new Color(0.65f, 0.72f, 0.8f), TextAnchor.LowerRight);
        RectTransform shRt = storyHint.GetComponent<RectTransform>();
        shRt.anchorMin = Vector2.zero;
        shRt.anchorMax = Vector2.one;
        shRt.offsetMin = new Vector2(14f, 8f);
        shRt.offsetMax = new Vector2(-14f, -8f);

        storyCardPanel.SetActive(false);

        // 4. Center-Bottom Floating Action Prompt
        actionPromptPanel = MakeBox(cGo.transform, "PromptBar", glassDark);
        RectTransform apRt = actionPromptPanel.GetComponent<RectTransform>();
        apRt.anchorMin = new Vector2(0.5f, 0.22f);
        apRt.anchorMax = new Vector2(0.5f, 0.22f);
        apRt.sizeDelta = new Vector2(560f, 44f);

        GameObject promptAccent = MakeBox(actionPromptPanel.transform, "PromptAccent", signalAmber);
        RectTransform paRt = promptAccent.GetComponent<RectTransform>();
        paRt.anchorMin = new Vector2(0f, 0f);
        paRt.anchorMax = new Vector2(0f, 1f);
        paRt.pivot = new Vector2(0f, 0.5f);
        paRt.anchoredPosition = Vector2.zero;
        paRt.sizeDelta = new Vector2(4f, 0f);

        actionPromptLabel = MakeText(actionPromptPanel.transform, "PromptText", "", uiFont, 17, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        FillRect(actionPromptLabel.GetComponent<RectTransform>());
        actionPromptPanel.SetActive(false);

        // 5. Top-Center Cinematic Alert Strip
        alertPanel = MakeBox(cGo.transform, "AlertStrip", glassDark);
        RectTransform alRt = alertPanel.GetComponent<RectTransform>();
        alRt.anchorMin = new Vector2(0.5f, 0.90f);
        alRt.anchorMax = new Vector2(0.5f, 0.90f);
        alRt.sizeDelta = new Vector2(860f, 46f);

        GameObject alertLineBar = MakeBox(alertPanel.transform, "AlertBottomLine", signalAmber);
        RectTransform albRt = alertLineBar.GetComponent<RectTransform>();
        albRt.anchorMin = new Vector2(0f, 0f);
        albRt.anchorMax = new Vector2(1f, 0f);
        albRt.pivot = new Vector2(0.5f, 0f);
        albRt.anchoredPosition = Vector2.zero;
        albRt.sizeDelta = new Vector2(0f, 2.5f);

        alertLabel = MakeText(alertPanel.transform, "AlertText", "", uiFont, 17, FontStyle.Bold, signalAmber, TextAnchor.MiddleCenter);
        FillRect(alertLabel.GetComponent<RectTransform>());
        alertPanel.SetActive(false);

        // 6. Ending Choice Overlay
        endingPanel = MakeBox(cGo.transform, "EndingStrip", new Color(0.06f, 0.02f, 0.04f, 0.92f));
        RectTransform ebRt = endingPanel.GetComponent<RectTransform>();
        ebRt.anchorMin = new Vector2(0.5f, 0.52f);
        ebRt.anchorMax = new Vector2(0.5f, 0.52f);
        ebRt.sizeDelta = new Vector2(900f, 58f);

        GameObject endTop = MakeBox(endingPanel.transform, "EndTopLine", vitalCrimson);
        RectTransform etRt = endTop.GetComponent<RectTransform>();
        etRt.anchorMin = new Vector2(0f, 1f);
        etRt.anchorMax = new Vector2(1f, 1f);
        etRt.pivot = new Vector2(0.5f, 1f);
        etRt.anchoredPosition = Vector2.zero;
        etRt.sizeDelta = new Vector2(0f, 3f);

        Text enText = MakeText(endingPanel.transform, "EndingText", "[1] ANSWER FREQ 09.4 (ENDING A)     •     [2] CUT SIGNAL (ENDING B)", uiFont, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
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
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
        sh.effectDistance = new Vector2(1f, -1f);
        return t;
    }

    private void FillRect(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void ShowStoryCard(string code, string title, string body, float duration = -1f)
    {
        storyCardCode = code;
        storyCardTitle = title;
        storyCardBody = body;
        storyCardLeft = duration > 0f ? duration : storyCardDuration;
        storyCardPinned = false;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PostAlert("SIGNAL 09.4 DETECTED  •  Locate the Crate & press [E]", 6f);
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

    public void ChangeBlood(float delta, string reason = "")
    {
        if (maxBlood <= 0f) maxBlood = 100f;
        currentBlood = Mathf.Clamp(currentBlood + delta, 0f, maxBlood);

        if (currentBlood <= 0f && !isDead)
        {
            isDead = true;
            inActiveZoneRange = false;
            inDangerZone = false;
            hoveredPrompt = "";
            PostAlert("VITAL BLOOD DEPLETED  •  Press [R] to Respawn", 12f);
        }
        else if (!string.IsNullOrEmpty(reason) && !isDead)
        {
            PostAlert(reason + "  [" + Mathf.CeilToInt(currentBlood) + "/" + Mathf.CeilToInt(maxBlood) + "]", 3.5f);
        }
    }

    private void RespawnPlayer()
    {
        isDead = false;
        currentBlood = maxBlood;
        displayedBloodRatio = 1f;
        fallSpeed = 0f;
        peakY = respawnPos.y;
        inDangerZone = false;

        if (!done3 && collectedCableTransform != null)
        {
            collectedCableTransform.localScale = collectedCableScale;
        }

        if (charCtrl != null) charCtrl.enabled = false;
        transform.position = respawnPos;
        if (charCtrl != null) charCtrl.enabled = true;

        PostAlert("RESPAWNED  •  Vital Blood Restored (100/100)", 4f);
    }

    private void PollControls(out float h, out float v, out bool sprint, out bool jump, out bool actE, out bool toggleM, out bool toggleLog, out bool healKey, out bool hurtKey, out bool respawnKey, out bool pick1, out bool pick2, out Vector2 look)
    {
        h = 0f; v = 0f;
        sprint = false; jump = false; actE = false; toggleM = false; toggleLog = false;
        healKey = false; hurtKey = false; respawnKey = false;
        pick1 = false; pick2 = false;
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
            toggleLog = kb.lKey.wasPressedThisFrame;
            healKey = kb.hKey.wasPressedThisFrame;
            hurtKey = kb.kKey.wasPressedThisFrame;
            respawnKey = kb.rKey.wasPressedThisFrame;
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
        toggleLog = toggleLog || Input.GetKeyDown(KeyCode.L);
        healKey = healKey || Input.GetKeyDown(KeyCode.H);
        hurtKey = hurtKey || Input.GetKeyDown(KeyCode.K);
        respawnKey = respawnKey || Input.GetKeyDown(KeyCode.R);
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

        if (dangerAlertCooldown > 0f)
        {
            dangerAlertCooldown -= Time.deltaTime;
            if (dangerAlertCooldown < 0f) dangerAlertCooldown = 0f;
        }

        if (!storyCardPinned && storyCardLeft > 0f)
        {
            storyCardLeft -= Time.deltaTime;
            if (storyCardLeft <= 0f) storyCardLeft = 0f;
        }

        PollControls(out float h, out float v, out bool sprint, out bool jump, out bool actE, out bool toggleM, out bool toggleLog, out bool healKey, out bool hurtKey, out bool respawnKey, out bool pick1, out bool pick2, out Vector2 look);

        if (toggleM) miniMapVisible = !miniMapVisible;

        if (toggleLog && !string.IsNullOrEmpty(storyCardTitle))
        {
            if (storyCardPinned)
            {
                storyCardPinned = false;
                storyCardLeft = 0f;
            }
            else
            {
                storyCardPinned = true;
            }
        }

        if (isDead)
        {
            if (respawnKey) RespawnPlayer();
            UpdateHudDisplay();
            return;
        }

        if (healKey) ChangeBlood(25f, "BLOOD RESTORED +25");
        if (hurtKey) ChangeBlood(-25f, "BLOOD LOST -25");

        if (awaitingEnding)
        {
            if (pick1)
            {
                awaitingEnding = false; done4 = true; currentStage = 4;
                PostAlert("ENDING A  •  Frequency 09.4 Answered — Anchor Node Active", 12f);
                ShowStoryCard("TRANSMISSION // ENDING A", "THE ANCHOR ECHO", "You answered Frequency 09.4. The island's relay hums awake as your voice joins the signal.", 14f);
                UpdateHudDisplay();
                return;
            }
            if (pick2)
            {
                awaitingEnding = false; done4 = true; currentStage = 4;
                PostAlert("ENDING B  •  Signal 09.4 Cut — Escape Beacon Ready", 12f);
                ShowStoryCard("TRANSMISSION // ENDING B", "SILENT HORIZON", "You severed Frequency 09.4. The amplifier goes dark while the extraction beacon lights the shore.", 14f);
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

        bool groundedNow = charCtrl.enabled && charCtrl.isGrounded;
        if (groundedNow && fallSpeed < 0f) fallSpeed = -2f;

        Vector3 dir = transform.right * h + transform.forward * v;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        bool moving = dir.sqrMagnitude > 0.01f;
        bool running = moving && sprint;
        float spd = walkSpeed * (running ? sprintBoost : 1f) * zoneBoostMult;

        if (jump && (!charCtrl.enabled || groundedNow))
            fallSpeed = Mathf.Sqrt(jumpPower * -2f * gravityForce);

        fallSpeed += gravityForce * Time.deltaTime;
        Vector3 frameDelta = (dir * spd + Vector3.up * fallSpeed) * Time.deltaTime;

        if (charCtrl.enabled)
            charCtrl.Move(frameDelta);
        else
            transform.position += frameDelta;

        bool groundedAfterMove = charCtrl.enabled && charCtrl.isGrounded;
        if (!groundedAfterMove)
        {
            if (transform.position.y > peakY) peakY = transform.position.y;
        }
        else if (!wasGrounded && peakY > transform.position.y)
        {
            float fallDist = peakY - transform.position.y;
            if (fallDist > fallDamageThreshold)
            {
                float dmg = (fallDist - fallDamageThreshold) * fallDamageMultiplier;
                ChangeBlood(-dmg, "HARD FALL  •  Blood -" + Mathf.RoundToInt(dmg));
            }
            peakY = transform.position.y;
        }
        else
        {
            peakY = transform.position.y;
        }
        wasGrounded = groundedAfterMove;

        if (transform.position.y < waterLevelY && waterDamagePerSec > 0f)
        {
            ChangeBlood(-waterDamagePerSec * Time.deltaTime);
        }

        EvaluateDangerZone();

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

    private bool IsInsideDangerAnchor(Transform anchor, float radius)
    {
        if (anchor == null || radius <= 0f) return false;
        Vector3 delta = transform.position - anchor.position;
        delta.y = 0f;
        return delta.sqrMagnitude <= radius * radius;
    }

    private void EvaluateDangerZone()
    {
        inDangerZone = IsInsideDangerAnchor(dangerZone1Anchor, dangerZone1Radius) ||
                       IsInsideDangerAnchor(dangerZone2Anchor, dangerZone2Radius) ||
                       IsInsideDangerAnchor(dangerZone3Anchor, dangerZone3Radius) ||
                       IsInsideDangerAnchor(dangerZone4Anchor, dangerZone4Radius);

        if (inDangerZone)
        {
            if (dangerDamagePerSec > 0f)
            {
                ChangeBlood(-dangerDamagePerSec * Time.deltaTime);
            }

            if (dangerAlertCooldown <= 0f && !isDead)
            {
                PostAlert("WARNING  •  Entering " + dangerZoneLabel + "!", 2.5f);
                dangerAlertCooldown = 3f;
            }

            if (!dangerLogShown && !isDead)
            {
                dangerLogShown = true;
                ShowStoryCard(
                    "HAZARD DETECTED  //  DANGER ZONE",
                    dangerZoneLabel,
                    "High signal interference and unstable ground here. Move through quickly or clear out to stop blood loss."
                );
            }
        }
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
        if (awaitingEnding || currentStage >= 4 || isDead) return;

        if (inDangerZone)
        {
            hoveredPrompt = "DANGER ZONE  •  Blood draining! Move out quickly";
        }

        Transform activeAnchor = GetAnchorForStage(currentStage);
        if (activeAnchor == null) return;

        float dist = Vector3.Distance(transform.position, activeAnchor.position);
        int stageNumber = currentStage + 1;

        if (dist <= interactRange)
        {
            inActiveZoneRange = true;
            if (currentStage == 2)
                hoveredPrompt = "[E]   COLLECT POWER CABLE  •  " + activeAnchor.name.ToUpper();
            else
                hoveredPrompt = "[E]   COMPLETE ZONE 0" + stageNumber + "  •  " + activeAnchor.name.ToUpper();
        }
        else if (!inDangerZone && dist <= interactRange * 2.5f)
        {
            hoveredPrompt = "APPROACHING ZONE 0" + stageNumber + "  •  " + activeAnchor.name;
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
            ChangeBlood(20f, "ZONE 01 COMPLETE  •  Log #1 & Blood +20");
            ShowStoryCard(
                "RECOVERED LOG #01  //  BEACH CRATE",
                "SUPPLY MANIFEST & STATIC",
                "\"If you find this crate on the shore, cross the river bridge. The old houses still hold the power line.\""
            );
        }
        else if (stage == 2 && done1 && !done2)
        {
            zoneBoostMult = 1.4f;
            zoneBoostLeft = 25f;
            done2 = true;
            currentStage = 2;
            inActiveZoneRange = false;
            hoveredPrompt = "";
            ChangeBlood(20f, "ZONE 02 COMPLETE  •  Speed Boost & Blood +20");
            ShowStoryCard(
                "RECOVERED LOG #02  //  RIVER BRIDGE",
                "SURGE ADRENALINE",
                "Crossing the span triggers a short burst of movement speed. Follow the cables toward the abandoned settlement."
            );
        }
        else if (stage == 3 && done2 && !done3)
        {
            if (zone3Anchor != null)
            {
                collectedCableTransform = zone3Anchor;
                collectedCableScale = collectedCableTransform.localScale;
                collectedCableTransform.localScale = Vector3.zero;
            }

            done3 = true;
            currentStage = 3;
            inActiveZoneRange = false;
            hoveredPrompt = "";
            ChangeBlood(20f, "POWER CABLE COLLECTED  •  Freq 09.4 Clue & Blood +20");
            ShowStoryCard(
                "RECOVERED LOG #03  //  POWER CABLE COLLECTED",
                "FREQUENCY 09.4 TUNING",
                "You recovered the power cable from the old houses. Head to the radio anchor to tune into Frequency 09.4 and decide the signal's fate."
            );
        }
        else if (stage == 4 && done3 && !done4 && !awaitingEnding)
        {
            TriggerSfx(radioClip);
            awaitingEnding = true;
            inActiveZoneRange = false;
            hoveredPrompt = "";
            PostAlert("ZONE 04 REACHED  •  FREQUENCY 09.4 LOCKED IN", 12f);
            ShowStoryCard(
                "LIVE SIGNAL  //  FREQUENCY 09.4",
                "FINAL CHOICE AWAITS",
                "A clear voice echoes through the receiver. Press [1] to answer Frequency 09.4 or [2] to cut the signal.",
                14f
            );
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
            (done1 ? "✓ " : (currentStage == 0 ? "▸ " : "· ")) + "01. Crate  →  Log #1",
            (done2 ? "✓ " : (currentStage == 1 ? "▸ " : "· ")) + "02. Bridge  →  Speed Boost",
            (done3 ? "✓ " : (currentStage == 2 ? "▸ " : "· ")) + "03. Collect Cable  →  09.4 Clue",
            (done4 ? "✓ " : (currentStage == 3 ? "▸ " : "· ")) + "04. Radio / Amp  →  Ending A / B"
        };
        bool[] flags = { done1, done2, done3, done4 };

        for (int i = 0; i < 4; i++)
        {
            if (missionLabels[i] == null) continue;
            missionLabels[i].text = texts[i];
            missionLabels[i].fontStyle = (currentStage == i || flags[i]) ? FontStyle.Bold : FontStyle.Normal;
            missionLabels[i].color = flags[i]
                ? new Color(0.28f, 0.98f, 0.56f)
                : (currentStage == i ? Color.white : new Color(0.55f, 0.62f, 0.7f));
        }

        if (bloodFillImage != null)
        {
            float targetRatio = maxBlood > 0f ? Mathf.Clamp01(currentBlood / maxBlood) : 0f;
            displayedBloodRatio = Mathf.Lerp(displayedBloodRatio, targetRatio, Time.deltaTime * 10f);
            bloodFillImage.fillAmount = displayedBloodRatio;

            float pulse = 0.82f + 0.18f * Mathf.Sin(Time.time * 9f);
            bloodFillImage.color = (targetRatio > 0.35f && !inDangerZone)
                ? vitalCrimson
                : new Color(1f * pulse, 0.2f * pulse, 0.08f, 1f);
        }

        if (bloodValueText != null)
        {
            float ratio = maxBlood > 0f ? Mathf.Clamp01(currentBlood / maxBlood) : 0f;
            string tag = inDangerZone ? "HAZARD  •  " : (ratio <= 0.35f ? "LOW  •  " : "");
            bloodValueText.text = tag + Mathf.CeilToInt(currentBlood) + " / " + Mathf.CeilToInt(maxBlood);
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

                Transform[] dangerAnchors = { dangerZone1Anchor, dangerZone2Anchor, dangerZone3Anchor, dangerZone4Anchor };
                for (int i = 0; i < 4; i++)
                {
                    if (dangerMarkers[i] == null) continue;
                    bool hasDanger = dangerAnchors[i] != null;
                    dangerMarkers[i].gameObject.SetActive(hasDanger);
                    if (hasDanger) dangerMarkers[i].anchoredPosition = WorldToPlot(dangerAnchors[i].position);
                }

                if (selfMarker != null) selfMarker.anchoredPosition = WorldToPlot(transform.position);
            }
        }

        if (storyCardPanel != null)
        {
            bool showCard = !string.IsNullOrEmpty(storyCardTitle) && (storyCardPinned || storyCardLeft > 0f);
            storyCardPanel.SetActive(showCard);
            if (showCard)
            {
                if (storyCodeLabel != null) storyCodeLabel.text = storyCardCode + (storyCardPinned ? "  [PINNED]" : "");
                if (storyTitleLabel != null) storyTitleLabel.text = storyCardTitle;
                if (storyBodyLabel != null) storyBodyLabel.text = storyCardBody;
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

    private void DrawDangerGizmo(Transform anchor, float radius)
    {
        if (anchor == null || radius <= 0f) return;
        Gizmos.color = new Color(1f, 0.2f, 0.25f, 0.35f);
        Gizmos.DrawSphere(anchor.position, radius);
        Gizmos.color = new Color(1f, 0.2f, 0.25f, 0.9f);
        Gizmos.DrawWireSphere(anchor.position, radius);
    }

    private void OnDrawGizmosSelected()
    {
        DrawDangerGizmo(dangerZone1Anchor, dangerZone1Radius);
        DrawDangerGizmo(dangerZone2Anchor, dangerZone2Radius);
        DrawDangerGizmo(dangerZone3Anchor, dangerZone3Radius);
        DrawDangerGizmo(dangerZone4Anchor, dangerZone4Radius);
    }
}