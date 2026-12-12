using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField]
    private string nextScene;
    // My Additional
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject confirmNewGamePanel;
    // My Additional
    [SerializeField] private bool alwaysConfirmNewGame = true;
    [SerializeField] private Button loadGameButton;
    // My Additional
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button exitGameButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Button confirmNewGameButton;
    [SerializeField] private Button cancelNewGameButton;

    // My Additional
    void Start()
    {
        Back();
        if (loadGameButton != null) loadGameButton.interactable = SaveManager.HasSave;
        if (newGameButton != null) newGameButton.onClick.AddListener(NewGame);
        if (loadGameButton != null) loadGameButton.onClick.AddListener(LoadGame);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (exitGameButton != null) exitGameButton.onClick.AddListener(ExitGame);
        if (backButton != null) backButton.onClick.AddListener(Back);
        if (confirmNewGameButton != null) confirmNewGameButton.onClick.AddListener(ConfirmNewGame);
        if (cancelNewGameButton != null) cancelNewGameButton.onClick.AddListener(CancelNewGame);
    }

    // My Additional
    void OnDestroy()
    {
        if (newGameButton != null) newGameButton.onClick.RemoveListener(NewGame);
        if (loadGameButton != null) loadGameButton.onClick.RemoveListener(LoadGame);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
        if (exitGameButton != null) exitGameButton.onClick.RemoveListener(ExitGame);
        if (backButton != null) backButton.onClick.RemoveListener(Back);
        if (confirmNewGameButton != null) confirmNewGameButton.onClick.RemoveListener(ConfirmNewGame);
        if (cancelNewGameButton != null) cancelNewGameButton.onClick.RemoveListener(CancelNewGame);
    }

    // My Additional
    public void CancelNewGame()
    {
        // My Additional
        AudioManager.Instance?.PlaySFX("UI_Back");
        if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
    }

    // My Additional
    public void LoadNextScene() { NewGame(); }
    public void NewGame()
    {
        if (!alwaysConfirmNewGame && !SaveManager.HasSave)
        {
            ConfirmNewGame();
            return;
        }
        // My Additional
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(true);
        else Debug.LogError("Confirm New Game Panel is not assigned.");
    }
    public void ConfirmNewGame() { /* My Additional */ AudioManager.Instance?.PlaySFX("UI_Confirm"); SaveManager.Pending = null; Settings.playerNationId = 0; SceneManager.LoadScene(nextScene); }
    public void LoadGame() { /* My Additional */ AudioManager.Instance?.PlaySFX(SaveManager.HasSave ? "UI_LoadGame" : "UI_Error"); SaveManager.LoadGame(); }
    public void OpenSettings() { /* My Additional */ AudioManager.Instance?.PlaySFX("UI_PanelOpen"); if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false); if (settingsPanel != null) settingsPanel.SetActive(true); }
    public void Back() { if (settingsPanel != null) settingsPanel.SetActive(false); if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false); }
    public void ExitGame() { Application.Quit(); }
}
