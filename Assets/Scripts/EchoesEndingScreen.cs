using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EchoesEndingScreen : MonoBehaviour
{
    [Header("End Screen Copy")]
    public string gameTag = "GAMORA  //  FREQUENCY 09.4";
    public string choiceTitle = "CHOOSE THE SIGNAL'S FATE";
    public string choiceSubtitle = "[1] ANSWER FREQ 09.4 (ENDING A)     •     [2] CUT SIGNAL (ENDING B)";
    public string choiceHint = "AWAITING TRANSMISSION CHOICE";

    [Header("Ending A Copy")]
    public string endingATitle = "ENDING A  •  THE ANCHOR ECHO";
    [TextArea(2, 4)]
    public string endingASubtitle = "You answered Frequency 09.4.\nThe island's relay hums awake as your voice joins the signal.";

    [Header("Ending B Copy")]
    public string endingBTitle = "ENDING B  •  SILENT HORIZON";
    [TextArea(2, 4)]
    public string endingBSubtitle = "You severed Frequency 09.4.\nThe amplifier goes dark while the extraction beacon lights the shore.";

    [Header("Footer & Credits")]
    public string completionHint = "OBJECTIVES 4/4 COMPLETE  •  PRESS [R] TO PLAY AGAIN";
    public string teamCreditLine = "DEVELOPED BY TEAM GAMORA  •  UNITY 6 PROTOTYPE";

    [Header("Trigger Settings")]
    public float triggerDistance = 4.2f;

    private EchoesPlayerController controller;
    private GameObject endingPanel;
    private Image topAccentLine;
    private Text titleLabel;
    private Text subtitleLabel;
    private Text hintLabel;

    private bool isChoiceOpen;
    private bool gameEnded;
    private float epilogueDuration;

    private readonly Color signalAmber = new Color(0.95f, 0.65f, 0.20f, 1f);
    private readonly Color signalTeal = new Color(0.24f, 0.85f, 0.78f, 1f);
    private readonly Color signalCrimson = new Color(0.90f, 0.28f, 0.30f, 1f);

    private void Awake()
    {
        controller = GetComponent<EchoesPlayerController>();
        BuildEndScreenUI();
    }

    private void BuildEndScreenUI()
    {
        Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);

        GameObject cGo = new GameObject("EchoesEndScreenCanvas");
        cGo.transform.SetParent(transform, false);
        Canvas canvas = cGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;

        CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cGo.AddComponent<GraphicRaycaster>();

        endingPanel = MakeBox(cGo.transform, "EndingScreenOverlay", new Color(0.02f, 0.03f, 0.05f, 0.94f));
        RectTransform ebRt = endingPanel.GetComponent<RectTransform>();
        ebRt.anchorMin = Vector2.zero;
        ebRt.anchorMax = Vector2.one;
        ebRt.offsetMin = Vector2.zero;
        ebRt.offsetMax = Vector2.zero;

        GameObject endCard = MakeBox(endingPanel.transform, "EndingCard", new Color(0.04f, 0.06f, 0.10f, 0.97f));
        RectTransform ecRt = endCard.GetComponent<RectTransform>();
        ecRt.anchorMin = new Vector2(0.5f, 0.5f);
        ecRt.anchorMax = new Vector2(0.5f, 0.5f);
        ecRt.sizeDelta = new Vector2(860f, 380f);

        GameObject topLineObj = MakeBox(endCard.transform, "EndTopLine", signalAmber);
        topAccentLine = topLineObj.GetComponent<Image>();
        RectTransform etRt = topLineObj.GetComponent<RectTransform>();
        etRt.anchorMin = new Vector2(0f, 1f);
        etRt.anchorMax = new Vector2(1f, 1f);
        etRt.pivot = new Vector2(0.5f, 1f);
        etRt.anchoredPosition = Vector2.zero;
        etRt.sizeDelta = new Vector2(0f, 4f);

        Text tagText = MakeText(endCard.transform, "EndingTag", gameTag, uiFont, 14, FontStyle.Bold, signalTeal, TextAnchor.MiddleCenter);
        RectTransform tagRt = tagText.GetComponent<RectTransform>();
        tagRt.anchorMin = new Vector2(0f, 1f);
        tagRt.anchorMax = new Vector2(1f, 1f);
        tagRt.pivot = new Vector2(0.5f, 1f);
        tagRt.anchoredPosition = new Vector2(0f, -26f);
        tagRt.sizeDelta = new Vector2(-40f, 24f);

        titleLabel = MakeText(endCard.transform, "EndingTitle", choiceTitle, uiFont, 30, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        RectTransform titleRt = titleLabel.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -68f);
        titleRt.sizeDelta = new Vector2(-60f, 46f);

        subtitleLabel = MakeText(endCard.transform, "EndingSubtitle", choiceSubtitle, uiFont, 18, FontStyle.Normal, signalAmber, TextAnchor.MiddleCenter);
        RectTransform subRt = subtitleLabel.GetComponent<RectTransform>();
        subRt.anchorMin = new Vector2(0f, 0.5f);
        subRt.anchorMax = new Vector2(1f, 0.5f);
        subRt.pivot = new Vector2(0.5f, 0.5f);
        subRt.anchoredPosition = new Vector2(0f, 4f);
        subRt.sizeDelta = new Vector2(-80f, 108f);

        hintLabel = MakeText(endCard.transform, "EndingHint", choiceHint, uiFont, 14, FontStyle.Bold, new Color(0.75f, 0.83f, 0.92f), TextAnchor.MiddleCenter);
        RectTransform hintRt = hintLabel.GetComponent<RectTransform>();
        hintRt.anchorMin = new Vector2(0f, 0f);
        hintRt.anchorMax = new Vector2(1f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f);
        hintRt.anchoredPosition = new Vector2(0f, 54f);
        hintRt.sizeDelta = new Vector2(-60f, 26f);

        Text creditText = MakeText(endCard.transform, "TeamCredits", teamCreditLine, uiFont, 12, FontStyle.Normal, new Color(0.48f, 0.58f, 0.68f), TextAnchor.MiddleCenter);
        RectTransform credRt = creditText.GetComponent<RectTransform>();
        credRt.anchorMin = new Vector2(0f, 0f);
        credRt.anchorMax = new Vector2(1f, 0f);
        credRt.pivot = new Vector2(0.5f, 0f);
        credRt.anchoredPosition = new Vector2(0f, 22f);
        credRt.sizeDelta = new Vector2(-60f, 22f);

        endingPanel.SetActive(false);
    }

    private void Update()
    {
        if (controller == null) return;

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

        // Detect when player activates Zone 4 Military Radio after Zone 3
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
                    endingASubtitle.Replace("\\n", "\n"),
                    signalTeal
                );
            }
            else if (pick2)
            {
                ShowFinalEnding(
                    endingBTitle,
                    endingBSubtitle.Replace("\\n", "\n"),
                    signalCrimson
                );
            }
        }
        else if (gameEnded)
        {
            epilogueDuration += Time.deltaTime;
            if (restartPressed && epilogueDuration > 0.4f)
            {
                ResetEndScreen();
            }
        }
    }

    public void OpenChoiceScreen()
    {
        isChoiceOpen = true;
        gameEnded = false;
        if (topAccentLine != null) topAccentLine.color = signalAmber;
        if (titleLabel != null) titleLabel.text = choiceTitle;
        if (subtitleLabel != null) subtitleLabel.text = choiceSubtitle;
        if (hintLabel != null) hintLabel.text = choiceHint;
        if (endingPanel != null) endingPanel.SetActive(true);
    }

    public void ShowFinalEnding(string title, string subtitle, Color accentColor)
    {
        isChoiceOpen = false;
        gameEnded = true;
        epilogueDuration = 0f;
        if (topAccentLine != null) topAccentLine.color = accentColor;
        if (titleLabel != null) titleLabel.text = title;
        if (subtitleLabel != null) subtitleLabel.text = subtitle;
        if (hintLabel != null) hintLabel.text = completionHint;
        if (endingPanel != null) endingPanel.SetActive(true);
    }

    public void ResetEndScreen()
    {
        isChoiceOpen = false;
        gameEnded = false;
        epilogueDuration = 0f;
        if (endingPanel != null) endingPanel.SetActive(false);
    }

    private GameObject MakeBox(Transform parent, string objName, Color col)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = col;
        return go;
    }

    private Text MakeText(Transform parent, string objName, string content, Font font, int size, FontStyle style, Color col, TextAnchor align)
    {
        GameObject go = new GameObject(objName);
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
