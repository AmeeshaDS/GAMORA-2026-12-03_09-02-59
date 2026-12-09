using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EchoesEndingScreen : MonoBehaviour
{
    [Header("Game & Choice Screen Copy")]
    public string gameTag = "ECHOES OF FREQUENCY  //  GAMORA 2026";
    public string signalHeader = "SIGNAL INTERCEPT  •  FREQ 09.4 MHz";
    public string choiceTitle = "TRANSMISSION PROTOCOL";
    public string choiceSubtitle = "Select final signal directive before relay window closes:";
    public string choiceHint = "PRESS [1] OR [2] TO LOCK DIRECTIVE";

    [Header("Ending A Copy")]
    public string endingATitle = "THE ANCHOR ECHO";
    public string endingABadge = "ENDING A  •  SIGNAL AMPLIFIED";
    [TextArea(2, 4)]
    public string endingASubtitle = "You answered Frequency 09.4. The island's relay array locks onto your coordinates as your voice merges with the transmission.";

    [Header("Ending B Copy")]
    public string endingBTitle = "SILENT HORIZON";
    public string endingBBadge = "ENDING B  •  SIGNAL SEVERED";
    [TextArea(2, 4)]
    public string endingBSubtitle = "You severed Frequency 09.4. The amplifier goes dark across the ridge while the extraction beacon ignites along the shore.";

    [Header("Voice Note & Blackout Settings")]
    public AudioSource voiceAudioSource;
    public AudioClip endingAVoiceNote;
    public AudioClip endingBVoiceNote;
    [Tooltip("Delay after ending screen appears before fading to a pure black screen (seconds).")]
    public float endScreenHoldSeconds = 4.0f;
    [Tooltip("How fast the screen fades into pure black after the hold delay.")]
    public float blackoutFadeSpeed = 1.2f;
    [Tooltip("Text shown on the black screen once the voice note finishes.")]
    public string endScreenLabel = "THE END";
    [Tooltip("How fast 'THE END' fades in after the voice note finishes.")]
    public float endLabelFadeSpeed = 1.5f;
    [Tooltip("Minimum time on the black screen before [R] can replay.")]
    public float minBlackoutHoldBeforeReplay = 1.0f;

    [Header("Footer & Team Credits")]
    public string completionHint = "PRESS [R] TO REPLAY SIMULATION";
    public string devHeader = "DEVELOPED BY TEAM GAMORA 2026";

    [Header("Trigger Settings")]
    public float triggerDistance = 4.5f;

    private EchoesPlayerController controller;
    private CanvasGroup overlayGroup;
    private CanvasGroup blackoutGroup;
    private CanvasGroup endLabelGroup;
    private GameObject endingPanel;
    private GameObject blackScreenPanel;
    private GameObject choiceContainer;
    private GameObject finalContainer;

    private Image topGlowBar;
    private Image badgeBg;
    private Image dividerLine;
    private Image pulseBarFill;

    private Text badgeLabel;
    private Text titleLabel;
    private Text subtitleLabel;
    private Text statsLabel;
    private Text actionPromptLabel;
    private Text theEndText;

    private bool isChoiceOpen;
    private bool gameEnded;
    private bool voiceStartedForEnding;
    private float fadeProgress;
    private float blackoutProgress;
    private float endLabelProgress;
    private float epilogueDuration;

    private readonly Color colAmber = new Color(0.98f, 0.68f, 0.20f, 1f);
    private readonly Color colTeal = new Color(0.16f, 0.90f, 0.78f, 1f);
    private readonly Color colCrimson = new Color(0.95f, 0.26f, 0.34f, 1f);

    private void Awake()
    {
        controller = GetComponent<EchoesPlayerController>();
        if (voiceAudioSource == null)
        {
            voiceAudioSource = GetComponent<AudioSource>();
            if (voiceAudioSource == null)
            {
                voiceAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        voiceAudioSource.playOnAwake = false;
        voiceAudioSource.loop = false;

        BuildCinematicEndUI();
    }

    private void BuildCinematicEndUI()
    {
        Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);

        GameObject cGo = new GameObject("EchoesCinematicEndCanvas", typeof(RectTransform));
        cGo.transform.SetParent(transform, false);
        Canvas canvas = cGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cGo.AddComponent<GraphicRaycaster>();

        // Fullscreen Backdrop
        endingPanel = MakeBox(cGo.transform, "EndingBackdrop", new Color(0.015f, 0.022f, 0.038f, 0.94f));
        StretchFull(endingPanel.GetComponent<RectTransform>());
        overlayGroup = endingPanel.AddComponent<CanvasGroup>();
        overlayGroup.alpha = 0f;

        // Cinematic Letterbox Bars (Top & Bottom)
        GameObject topLetterbox = MakeBox(endingPanel.transform, "TopLetterbox", new Color(0.005f, 0.008f, 0.015f, 0.98f));
        SetAnchor(topLetterbox.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 72f));

        GameObject bottomLetterbox = MakeBox(endingPanel.transform, "BottomLetterbox", new Color(0.005f, 0.008f, 0.015f, 0.98f));
        SetAnchor(bottomLetterbox.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 72f));

        // Top Letterbox Telemetry
        Text topLeftMeta = MakeText(topLetterbox.transform, "TopLeftMeta", gameTag, uiFont, 13, FontStyle.Bold, new Color(0.55f, 0.68f, 0.80f), TextAnchor.MiddleLeft);
        SetAnchor(topLeftMeta.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(500f, 30f));

        Text topRightMeta = MakeText(topLetterbox.transform, "TopRightMeta", signalHeader, uiFont, 13, FontStyle.Bold, colTeal, TextAnchor.MiddleRight);
        SetAnchor(topRightMeta.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-48f, 0f), new Vector2(500f, 30f));

        // Center Glassmorphic Main Card with Outer Border
        GameObject cardBorder = MakeBox(endingPanel.transform, "CardOuterBorder", new Color(0.20f, 0.28f, 0.38f, 0.55f));
        SetAnchor(cardBorder.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(1064f, 564f));

        GameObject mainCard = MakeBox(cardBorder.transform, "MainEndCard", new Color(0.032f, 0.048f, 0.082f, 0.98f));
        RectTransform mcRt = mainCard.GetComponent<RectTransform>();
        mcRt.anchorMin = Vector2.zero;
        mcRt.anchorMax = Vector2.one;
        mcRt.offsetMin = new Vector2(2f, 2f);
        mcRt.offsetMax = new Vector2(-2f, -2f);

        // Top Accent Bar
        GameObject topBar = MakeBox(mainCard.transform, "TopAccentBar", colAmber);
        topGlowBar = topBar.GetComponent<Image>();
        SetAnchor(topBar.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f));

        // Corner Tactical Brackets
        BuildCornerBrackets(mainCard.transform, new Color(0.45f, 0.60f, 0.75f, 0.45f));

        // Status Pill Badge
        GameObject badgeObj = MakeBox(mainCard.transform, "StatusBadge", new Color(0.16f, 0.90f, 0.78f, 0.14f));
        badgeBg = badgeObj.GetComponent<Image>();
        SetAnchor(badgeObj.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(360f, 32f));

        badgeLabel = MakeText(badgeObj.transform, "BadgeText", "FINAL TRANSMISSION", uiFont, 13, FontStyle.Bold, colTeal, TextAnchor.MiddleCenter);
        StretchFull(badgeLabel.GetComponent<RectTransform>());

        // Main Hero Title
        titleLabel = MakeText(mainCard.transform, "HeroTitle", choiceTitle, uiFont, 42, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        SetAnchor(titleLabel.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(-80f, 58f));

        // Divider Line
        GameObject divObj = MakeBox(mainCard.transform, "Divider", new Color(0.28f, 0.38f, 0.50f, 0.45f));
        dividerLine = divObj.GetComponent<Image>();
        SetAnchor(divObj.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -154f), new Vector2(680f, 2f));

        // --- CONTAINER 1: INTERACTIVE CHOICE CARDS ---
        choiceContainer = new GameObject("ChoiceContainer", typeof(RectTransform));
        choiceContainer.transform.SetParent(mainCard.transform, false);
        StretchFull(choiceContainer.GetComponent<RectTransform>());

        Text choiceLead = MakeText(choiceContainer.transform, "ChoiceLead", choiceSubtitle, uiFont, 18, FontStyle.Normal, new Color(0.82f, 0.88f, 0.95f), TextAnchor.MiddleCenter);
        SetAnchor(choiceLead.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -174f), new Vector2(-100f, 34f));

        BuildOptionCard(
            choiceContainer.transform,
            new Vector2(-235f, -36f),
            "[ 1 ]  ANSWER FREQ 09.4",
            "ENDING A  •  ANCHOR PROTOCOL",
            "Lock onto the transmission and synchronize with the island relay.",
            colTeal,
            uiFont
        );

        BuildOptionCard(
            choiceContainer.transform,
            new Vector2(235f, -36f),
            "[ 2 ]  CUT TRANSMISSION",
            "ENDING B  •  SILENT HORIZON",
            "Sever the relay power and trigger the coastal extraction beacon.",
            colCrimson,
            uiFont
        );

        // --- CONTAINER 2: FINAL ENDING NARRATIVE & TELEMETRY ---
        finalContainer = new GameObject("FinalContainer", typeof(RectTransform));
        finalContainer.transform.SetParent(mainCard.transform, false);
        StretchFull(finalContainer.GetComponent<RectTransform>());

        subtitleLabel = MakeText(finalContainer.transform, "NarrativeBody", endingASubtitle, uiFont, 21, FontStyle.Normal, new Color(0.90f, 0.94f, 0.98f), TextAnchor.MiddleCenter);
        SetAnchor(subtitleLabel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(820f, 96f));

        // Telemetry Summary Strip
        GameObject statsBox = MakeBox(finalContainer.transform, "TelemetryStrip", new Color(0.02f, 0.03f, 0.055f, 0.85f));
        SetAnchor(statsBox.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -66f), new Vector2(760f, 42f));

        statsLabel = MakeText(statsBox.transform, "StatsText", "ZONES CLEARED: 4 / 4   •   RELAY STATUS: LOCKED   •   SIGNAL INTEGRITY: 100%", uiFont, 13, FontStyle.Bold, new Color(0.66f, 0.78f, 0.88f), TextAnchor.MiddleCenter);
        StretchFull(statsLabel.GetComponent<RectTransform>());

        // Animated Signal Pulse Bar
        GameObject pulseTrack = MakeBox(finalContainer.transform, "PulseTrack", new Color(0.12f, 0.17f, 0.24f, 0.8f));
        SetAnchor(pulseTrack.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -102f), new Vector2(520f, 4f));

        GameObject pulseFill = MakeBox(pulseTrack.transform, "PulseFill", colTeal);
        pulseBarFill = pulseFill.GetComponent<Image>();
        SetAnchor(pulseFill.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(260f, 4f));

        // Bottom Action Prompt inside Card
        GameObject promptPill = MakeBox(mainCard.transform, "ActionPromptBox", new Color(1f, 1f, 1f, 0.05f));
        SetAnchor(promptPill.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(460f, 38f));

        actionPromptLabel = MakeText(promptPill.transform, "ActionPrompt", completionHint, uiFont, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        StretchFull(actionPromptLabel.GetComponent<RectTransform>());

        // --- BOTTOM LETTERBOX: CLEAN 4-COLUMN DEVELOPER CREDITS ---
        Text devTitle = MakeText(bottomLetterbox.transform, "DevHeader", devHeader, uiFont, 11, FontStyle.Bold, new Color(0.48f, 0.60f, 0.72f), TextAnchor.MiddleCenter);
        SetAnchor(devTitle.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(0f, 18f));

        BuildCreditColumn(bottomLetterbox.transform, -540f, "AMEESHA PERERA", "Scripting & Level Design", uiFont);
        BuildCreditColumn(bottomLetterbox.transform, -180f, "BUHUNI DISANSA", "3D Assets & Environment", uiFont);
        BuildCreditColumn(bottomLetterbox.transform, 180f, "THEEKSHANA DHANANJAYA", "Audio & Environment", uiFont);
        BuildCreditColumn(bottomLetterbox.transform, 540f, "SUHANYA BINALI", "Testing & Documentation", uiFont);

        // --- FULLSCREEN PURE BLACK SCREEN (AFTER ENDING) ---
        blackScreenPanel = MakeBox(cGo.transform, "EndBlankScreen", Color.black);
        StretchFull(blackScreenPanel.GetComponent<RectTransform>());
        blackoutGroup = blackScreenPanel.AddComponent<CanvasGroup>();
        blackoutGroup.alpha = 0f;
        blackoutGroup.blocksRaycasts = false;

        GameObject endLabelObj = new GameObject("TheEndLabelContainer", typeof(RectTransform));
        endLabelObj.transform.SetParent(blackScreenPanel.transform, false);
        SetAnchor(endLabelObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 140f));
        endLabelGroup = endLabelObj.AddComponent<CanvasGroup>();
        endLabelGroup.alpha = 0f;

        theEndText = MakeText(endLabelObj.transform, "TheEndText", endScreenLabel, uiFont, 54, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        StretchFull(theEndText.GetComponent<RectTransform>());

        blackScreenPanel.SetActive(false);
        endingPanel.SetActive(false);
    }

    private void BuildOptionCard(Transform parent, Vector2 offset, string keyHeader, string subTag, string desc, Color accent, Font uiFont)
    {
        GameObject border = MakeBox(parent, "OptionBorder_" + keyHeader, new Color(accent.r, accent.g, accent.b, 0.45f));
        SetAnchor(border.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), offset, new Vector2(430f, 178f));

        GameObject box = MakeBox(border.transform, "OptionInner", new Color(0.022f, 0.034f, 0.060f, 0.98f));
        RectTransform rt = box.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(2f, 2f);
        rt.offsetMax = new Vector2(-2f, -2f);

        GameObject strip = MakeBox(box.transform, "Strip", accent);
        SetAnchor(strip.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f));

        Text h = MakeText(box.transform, "KeyHeader", keyHeader, uiFont, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        SetAnchor(h.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(-30f, 34f));

        Text s = MakeText(box.transform, "SubTag", subTag, uiFont, 12, FontStyle.Bold, accent, TextAnchor.MiddleCenter);
        SetAnchor(s.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(-30f, 22f));

        Text d = MakeText(box.transform, "Desc", desc, uiFont, 14, FontStyle.Normal, new Color(0.75f, 0.82f, 0.90f), TextAnchor.MiddleCenter);
        SetAnchor(d.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-36f, 68f));
    }

    private void BuildCreditColumn(Transform parent, float xPos, string memberName, string role, Font font)
    {
        GameObject col = new GameObject("Credit_" + memberName, typeof(RectTransform));
        col.transform.SetParent(parent, false);
        SetAnchor(col.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(xPos, 8f), new Vector2(330f, 40f));

        Text nameTxt = MakeText(col.transform, "Name", memberName, font, 13, FontStyle.Bold, new Color(0.88f, 0.93f, 0.98f), TextAnchor.MiddleCenter);
        SetAnchor(nameTxt.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 20f));

        Text roleTxt = MakeText(col.transform, "Role", role, font, 11, FontStyle.Normal, new Color(0.52f, 0.65f, 0.78f), TextAnchor.MiddleCenter);
        SetAnchor(roleTxt.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 18f));
    }

    private void BuildCornerBrackets(Transform parent, Color col)
    {
        float len = 26f;
        float thick = 3f;
        // Top-Left
        SetAnchor(MakeBox(parent, "TL_H", col).GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(len, thick));
        SetAnchor(MakeBox(parent, "TL_V", col).GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(thick, len));
        // Top-Right
        SetAnchor(MakeBox(parent, "TR_H", col).GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(len, thick));
        SetAnchor(MakeBox(parent, "TR_V", col).GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(thick, len));
        // Bottom-Left
        SetAnchor(MakeBox(parent, "BL_H", col).GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 14f), new Vector2(len, thick));
        SetAnchor(MakeBox(parent, "BL_V", col).GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 14f), new Vector2(thick, len));
        // Bottom-Right
        SetAnchor(MakeBox(parent, "BR_H", col).GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 14f), new Vector2(len, thick));
        SetAnchor(MakeBox(parent, "BR_V", col).GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 14f), new Vector2(thick, len));
    }

    private void Update()
    {
        if (controller == null) return;

        // Smooth fade-in animation for Ending Screen
        if (endingPanel != null && endingPanel.activeSelf && fadeProgress < 1f)
        {
            fadeProgress = Mathf.MoveTowards(fadeProgress, 1f, Time.unscaledDeltaTime * 3.2f);
            if (overlayGroup != null) overlayGroup.alpha = Mathf.SmoothStep(0f, 1f, fadeProgress);
        }

        // Animated signal bar on final ending screen
        if (gameEnded && pulseBarFill != null)
        {
            RectTransform rt = pulseBarFill.GetComponent<RectTransform>();
            float wave = Mathf.PingPong(Time.unscaledTime * 240f, 360f);
            rt.anchoredPosition = new Vector2(wave, 0f);
            rt.sizeDelta = new Vector2(160f, 4f);
        }

        bool interactPressed = false;
        bool pick1 = false;
        bool pick2 = false;
        bool restartPressed = false;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            interactPressed |= kb.eKey.wasPressedThisFrame;
            pick1 |= kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
            pick2 |= kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
            restartPressed |= kb.rKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        interactPressed |= Input.GetKeyDown(KeyCode.E);
        pick1 |= Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
        pick2 |= Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
        restartPressed |= Input.GetKeyDown(KeyCode.R);
#endif

        if (!isChoiceOpen && !gameEnded && controller.currentBlood > 0f && controller.zone4Anchor != null)
        {
            float dist = Vector3.Distance(transform.position, controller.zone4Anchor.position);
            if (interactPressed && dist <= triggerDistance)
            {
                OpenChoiceScreen();
            }
        }

        if (isChoiceOpen)
        {
            if (pick1)
            {
                ShowFinalEnding(
                    endingATitle,
                    endingABadge,
                    endingASubtitle,
                    colTeal,
                    true,
                    endingAVoiceNote
                );
            }
            else if (pick2)
            {
                ShowFinalEnding(
                    endingBTitle,
                    endingBBadge,
                    endingBSubtitle,
                    colCrimson,
                    false,
                    endingBVoiceNote
                );
            }
        }
        else if (gameEnded)
        {
            epilogueDuration += Time.unscaledDeltaTime;

            if (voiceAudioSource != null && voiceAudioSource.isPlaying)
            {
                voiceStartedForEnding = true;
            }

            // After hold delay, fade into pure black screen while voice note can continue playing
            if (epilogueDuration >= endScreenHoldSeconds && blackScreenPanel != null)
            {
                if (!blackScreenPanel.activeSelf)
                {
                    blackScreenPanel.SetActive(true);
                }

                if (blackoutProgress < 1f)
                {
                    blackoutProgress = Mathf.MoveTowards(blackoutProgress, 1f, Time.unscaledDeltaTime * blackoutFadeSpeed);
                    if (blackoutGroup != null)
                    {
                        blackoutGroup.alpha = Mathf.SmoothStep(0f, 1f, blackoutProgress);
                    }
                }
            }

            // Once voice note has finished (or if no clip was assigned, after blackout completes), fade in "THE END"
            bool voiceFinished = !voiceStartedForEnding || (voiceAudioSource == null || !voiceAudioSource.isPlaying);
            if (blackScreenPanel != null && blackScreenPanel.activeSelf && blackoutProgress >= 1f && voiceFinished)
            {
                if (theEndText != null)
                {
                    theEndText.text = endScreenLabel;
                }

                if (endLabelProgress < 1f)
                {
                    endLabelProgress = Mathf.MoveTowards(endLabelProgress, 1f, Time.unscaledDeltaTime * endLabelFadeSpeed);
                    if (endLabelGroup != null)
                    {
                        endLabelGroup.alpha = Mathf.SmoothStep(0f, 1f, endLabelProgress);
                    }
                }
            }

            if (restartPressed && epilogueDuration > (endScreenHoldSeconds + minBlackoutHoldBeforeReplay))
            {
                ResetEndScreen();
            }
        }
    }

    public void OpenChoiceScreen()
    {
        isChoiceOpen = true;
        gameEnded = false;
        voiceStartedForEnding = false;
        fadeProgress = 0f;
        blackoutProgress = 0f;
        endLabelProgress = 0f;
        epilogueDuration = 0f;

        if (voiceAudioSource != null && voiceAudioSource.isPlaying)
        {
            voiceAudioSource.Stop();
        }

        if (endLabelGroup != null)
        {
            endLabelGroup.alpha = 0f;
        }

        if (blackScreenPanel != null)
        {
            blackScreenPanel.SetActive(false);
        }
        if (blackoutGroup != null)
        {
            blackoutGroup.alpha = 0f;
        }

        ApplyAccent(colAmber);
        if (badgeLabel != null) badgeLabel.text = "ZONE 4  •  RELAY TERMINAL ACTIVE";
        if (titleLabel != null) titleLabel.text = choiceTitle;
        if (actionPromptLabel != null) actionPromptLabel.text = choiceHint;

        if (choiceContainer != null) choiceContainer.SetActive(true);
        if (finalContainer != null) finalContainer.SetActive(false);

        if (endingPanel != null) endingPanel.SetActive(true);
        if (overlayGroup != null) overlayGroup.alpha = 0f;
    }

    public void ShowFinalEnding(string title, string badgeText, string narrative, Color accentColor, bool isEndingA, AudioClip voiceNoteClip)
    {
        isChoiceOpen = false;
        gameEnded = true;
        voiceStartedForEnding = false;
        epilogueDuration = 0f;
        fadeProgress = 0f;
        blackoutProgress = 0f;
        endLabelProgress = 0f;

        if (endLabelGroup != null)
        {
            endLabelGroup.alpha = 0f;
        }

        if (blackScreenPanel != null)
        {
            blackScreenPanel.SetActive(false);
        }
        if (blackoutGroup != null)
        {
            blackoutGroup.alpha = 0f;
        }

        PlayEndingVoiceNote(voiceNoteClip);

        ApplyAccent(accentColor);
        if (badgeLabel != null) badgeLabel.text = badgeText;
        if (titleLabel != null) titleLabel.text = title;
        if (subtitleLabel != null) subtitleLabel.text = narrative;
        if (actionPromptLabel != null) actionPromptLabel.text = completionHint;

        if (statsLabel != null)
        {
            int hp = controller != null ? Mathf.RoundToInt(controller.currentBlood) : 100;
            string relayState = isEndingA ? "SIGNAL LOCKED (09.4 MHz)" : "RELAY SEVERED • BEACON LIT";
            statsLabel.text = $"ZONES CLEARED: 4 / 4   •   {relayState}   •   VITALS: {hp}%";
        }

        if (choiceContainer != null) choiceContainer.SetActive(false);
        if (finalContainer != null) finalContainer.SetActive(true);

        if (endingPanel != null) endingPanel.SetActive(true);
        if (overlayGroup != null) overlayGroup.alpha = 0f;
    }

    private void PlayEndingVoiceNote(AudioClip clip)
    {
        if (voiceAudioSource == null) return;
        voiceAudioSource.Stop();
        if (clip != null)
        {
            voiceAudioSource.clip = clip;
            voiceAudioSource.Play();
            voiceStartedForEnding = true;
        }
    }

    public void ResetEndScreen()
    {
        isChoiceOpen = false;
        gameEnded = false;
        voiceStartedForEnding = false;
        epilogueDuration = 0f;
        fadeProgress = 0f;
        blackoutProgress = 0f;
        endLabelProgress = 0f;

        if (voiceAudioSource != null && voiceAudioSource.isPlaying)
        {
            voiceAudioSource.Stop();
        }

        if (endLabelGroup != null)
        {
            endLabelGroup.alpha = 0f;
        }

        if (blackScreenPanel != null)
        {
            blackScreenPanel.SetActive(false);
        }
        if (blackoutGroup != null)
        {
            blackoutGroup.alpha = 0f;
        }

        if (endingPanel != null) endingPanel.SetActive(false);
    }

    private void ApplyAccent(Color c)
    {
        if (topGlowBar != null) topGlowBar.color = c;
        if (badgeLabel != null) badgeLabel.color = c;
        if (badgeBg != null) badgeBg.color = new Color(c.r, c.g, c.b, 0.14f);
        if (dividerLine != null) dividerLine.color = new Color(c.r, c.g, c.b, 0.45f);
        if (pulseBarFill != null) pulseBarFill.color = c;
    }

    private void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void SetAnchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private GameObject MakeBox(Transform parent, string objName, Color col)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = col;
        return go;
    }

    private Text MakeText(Transform parent, string objName, string content, Font font, int size, FontStyle style, Color col, TextAnchor align)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text txt = go.AddComponent<Text>();
        txt.text = content;
        txt.font = font;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.color = col;
        txt.alignment = align;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        return txt;
    }
}