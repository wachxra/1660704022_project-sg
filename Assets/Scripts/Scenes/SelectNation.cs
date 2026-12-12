using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SelectNation : MonoBehaviour
{
    [SerializeField]
    private Sprite[] leaderSprites;

    [SerializeField]
    private Image leaderImage;

    [SerializeField]
    private string nextScene = "Map01";

    [SerializeField]
    private int index = 0;

    [SerializeField]
    private GameObject blackPanel;

    [SerializeField]
    private GameObject[] panels;

    // My Additional
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject nationInformationPanel;
    [SerializeField] private TMP_Text nationInformationText;
    [SerializeField] private string mainMenuScene = "MainMenu";

    // My Additional
    private void Start()
    {
        if (backButton != null)
            backButton.onClick.AddListener(Back);
        RefreshNationInformation();
    }

    // My Additional
    private void OnDestroy()
    {
        if (backButton != null)
            backButton.onClick.RemoveListener(Back);
    }

    // My Additional
    public void Back()
    {
        // My Additional
        AudioManager.Instance?.PlaySFX("UI_Back");
        SceneManager.LoadScene(mainMenuScene);
    }

    public void SelectEuropeNation(int i)
    {
        // My Additional
        AudioManager.Instance?.PlaySFX("UI_SelectNation");
        if (i < 0 || i >= 5 || leaderSprites == null || i >= leaderSprites.Length) return;
        index = i;
        Settings.playerNationId = index;

        if (leaderSprites[index] != null)
            leaderImage.sprite = leaderSprites[index];
        // My Additional
        RefreshNationInformation();
    }

    // My Additional
    private void RefreshNationInformation()
    {
        if (nationInformationText != null) nationInformationText.text = NationalTraits.Description(index);
        if (nationInformationPanel != null) nationInformationPanel.SetActive(true);
    }

    public void StartGame()
    {
        // My Additional
        Settings.playerNationId = index;
        SaveManager.Pending = null;

        // My Additional
        AudioManager.Instance?.PlaySFX("UI_StartGame");
        SceneManager.LoadScene(nextScene);
    }

    public void ShowKingsCommand()
    {
        // My Additional
        AudioManager.Instance?.PlaySFX("Event_King");
        blackPanel.SetActive(true);
        panels[0].SetActive(true);
    }

    public void ShowPrepareToLeave()
    {
        panels[0].SetActive(false);
        panels[1].SetActive(true);
    }

    public void ShowLeftThePort()
    {
        panels[1].SetActive(false);
        panels[2].SetActive(true);
    }
}