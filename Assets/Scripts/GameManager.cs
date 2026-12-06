using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI missionText;
    public TextMeshProUGUI rewardPopupText;
    public GameObject radioChoicePanel; // Ending A / B buttons තියෙන Panel එක
    public GameObject endingScreenPanel;
    public TextMeshProUGUI endingTitleText;
    public TextMeshProUGUI endingDescriptionText;

    [Header("Player Rewards")]
    public Light playerFlashlight; // Player_Rig එකට දාන Spot Light එකක්
    public SimplePlayerMove playerMoveScript;

    private int currentMission = 1;

    void Start()
    {
        if (playerFlashlight != null) playerFlashlight.enabled = false;
        if (radioChoicePanel != null) radioChoicePanel.SetActive(false);
        if (endingScreenPanel != null) endingScreenPanel.SetActive(false);
        UpdateMissionUI("Mission 1: Search the Wooden Crate on the beach.");
    }

    // Mission 1 Complete: Wooden Crate [E]
    public void CompleteMission1_Crate()
    {
        if (currentMission != 1) return;
        currentMission = 2;
        if (playerFlashlight != null) playerFlashlight.enabled = true; // Reward 1: Flashlight
        ShowReward("REWARD UNLOCKED: Survival Flashlight + Log #1 ('09.4 is calling back')");
        UpdateMissionUI("Mission 2: Follow the trail inland and inspect the Wooden Bridge.");
    }

    // Mission 2 Complete: Bridge [E]
    public void CompleteMission2_Bridge()
    {
        if (currentMission != 2) return;
        currentMission = 3;
        // Reward 2: Speed/Stamina Boost (SimplePlayerMove එකේ speed variable එකට අනුව වෙනස් කරන්න)
        ShowReward("REWARD UNLOCKED: Adrenaline Boost (Movement Speed Increased!)");
        UpdateMissionUI("Mission 3: Enter the Abandoned Settlement and trace the Power Cable.");
    }

    // Mission 3 Complete: Power Cable [E]
    public void CompleteMission3_Cable()
    {
        if (currentMission != 3) return;
        currentMission = 4;
        ShowReward("REWARD UNLOCKED: Signal Frequency Key (09.4) - Follow cable to Summit!");
        UpdateMissionUI("Mission 4: Reach the Summit Bunker and access the Military Radio.");
    }

    // Mission 4 Trigger: Military Radio [E]
    public void OpenRadioDecision()
    {
        if (radioChoicePanel != null)
        {
            radioChoicePanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    // Ending A Button Click
    public void SelectEndingA()
    {
        radioChoicePanel.SetActive(false);
        endingScreenPanel.SetActive(true);
        endingTitleText.text = "ENDING A: ANSWERED FREQUENCY 09.4";
        endingDescriptionText.text = "You broadcast back into the loop. The island's containment vault unlocks—marking you as the new anchor node.";
    }

    // Ending B Button Click
    public void SelectEndingB()
    {
        radioChoicePanel.SetActive(false);
        endingScreenPanel.SetActive(true);
        endingTitleText.text = "ENDING B: SIGNAL SEVERED";
        endingDescriptionText.text = "You cut the power line and destroyed the console. An emergency raft beacon activates—you escape alive, leaving the mystery buried.";
    }

    void UpdateMissionUI(string text)
    {
        if (missionText != null) missionText.text = text;
    }

    void ShowReward(string msg)
    {
        if (rewardPopupText != null)
        {
            rewardPopupText.text = msg;
            CancelInvoke(nameof(ClearReward));
            Invoke(nameof(ClearReward), 5f);
        }
    }

    void ClearReward()
    {
        if (rewardPopupText != null) rewardPopupText.text = "";
    }
}