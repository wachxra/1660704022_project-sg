using UnityEngine;

public class DialogManager : MonoBehaviour
{
    [SerializeField]
    private Dialog[] dialogs; //0 - Naval, 1 - AI move, 2 - Army, 3 - Foreign, 4 - Scout, 5 - King, 6 - Colony, 7 - Trade, 8 - Religious, 9 - Combat

    [SerializeField]
    private DialogData[] dialogData;

    [SerializeField]
    private GameObject[] eventPanels;

    public static DialogManager instance;

    // My Additional
    public bool TutorialDialogOpen { get { if (dialogs != null) foreach (var d in dialogs) if (d != null && d.gameObject.activeInHierarchy) return true; if (eventPanels != null) foreach (var p in eventPanels) if (p != null && p.activeInHierarchy) return true; return false; } }

    void Awake()
    {
        instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    // My Additional
    private void SetDialogActive(GameObject panel, bool active)
    {
        bool closing = panel.activeSelf && !active;
        panel.SetActive(active);
        if (closing) AudioManager.Instance?.PlaySFX("Event_DialogClose");
    }

    #region Naval Dialog
    public void GoToEuropeQuestion()
    {
        dialogs[0].gameObject.SetActive(true);
        dialogs[0].DialogGoToEuropeInit(dialogData[0]);
        // My Additional
        TutorialPanel.Request(TutorialPanel.Topic.TravelToEurope);
    }

    public void YesGoToEurope()
    {
        SetDialogActive(dialogs[0].gameObject, false);
        EuropeManager.instance.AllowToGoToEurope();
    }

    public void NoGoToEurope()
    {
        SetDialogActive(dialogs[0].gameObject, false);
    }

    public void ToggleNavalDialog(bool flag)
    {
        SetDialogActive(dialogs[0].gameObject, flag);
    }

    public void ShowNavalCombatResult(Unit winner, Unit loser)
    {
        dialogs[0].gameObject.SetActive(true);
        dialogs[0].DialogCombatResultInit(winner, loser);
    }
    #endregion

    #region AI move Dialog
    public void ToggleAiMoveDialog(bool flag)
    {
        if (flag)
            dialogs[1].NotiText.text = ($"Year: {GameManager.instance.Year}\nAI is moving...");

        dialogs[1].gameObject.SetActive(flag);
    }
    #endregion

    #region Army Dialog
    public void ToggleArmyDialog(bool flag)
    {
        SetDialogActive(dialogs[2].gameObject, flag);
    }

    public void WhetherToDeclareWarOnNation()
    {
        // My Additional
        AudioManager.Instance?.PlaySFX("Event_DialogOpen");
        GameManager.instance.CurForeignFaction.MetByPlayer = true;
        dialogs[2].ToDeclareWarQuestion(GameManager.instance.CurForeignFaction);
    }

    public void LetsDeclareWarOnThem()//Map with Yes (Declare war on them) button
    {
        // My Additional
        AudioManager.Instance?.PlaySFX("Diplomacy_DeclareWar");
        GameManager.instance.CurForeignFaction.AtPeaceWithPlayer = false;
        dialogs[2].YouHaveDeclaredWarByAttack(GameManager.instance.CurForeignFaction);
    }

    // My Additional
    private Unit warAttacker;
    private Unit warDefender;
    public void RememberWarAttack(Unit attacker, Unit defender)
    {
        warAttacker = attacker;
        warDefender = defender;
    }

    public void AttackAfterDeclareWar()
    {
        ToggleArmyDialog(false);
        // My Additional
        GameManager manager = GameManager.instance;
        if (manager == null) return;
        Unit attacker = warAttacker;
        Unit defender = warDefender;
        warAttacker = null;
        warDefender = null;
        if (manager.CanStartCombat(attacker, defender) && manager.CheckIfHexIsAdjacent(attacker.CurHex, defender.CurHex))
            attacker.AttackUnit(defender.CurHex, defender);
    }

    public void ShowArmyCombatResult(Unit winner, Unit loser)
    {
        dialogs[2].gameObject.SetActive(true);
        dialogs[2].DialogCombatResultInit(winner, loser);
    }
    #endregion

    #region Foreign Dialog
    public void ToggleForeignDialog(bool flag)
    {
        SetDialogActive(dialogs[3].gameObject, flag);

        if (flag)
        {
            dialogs[3].DialogFactionIntroInit(GameManager.instance.CurForeignFaction);
            // My Additional
            TutorialPanel.Request(TutorialPanel.Topic.Diplomacy);
        }
        else
            GameManager.instance.CurForeignFaction = null;
    }

    public void MakePeaceWithNation(bool flag)
    {
        GameManager.instance.CurForeignFaction.MetByPlayer = true;
        GameManager.instance.CurForeignFaction.AtPeaceWithPlayer = flag;

        if (flag)
        {
            // My Additional
            AudioManager.Instance?.PlaySFX("Diplomacy_MakePeace");
            ToggleForeignDialog(false);
        }
        else
            dialogs[3].ThisMeansWar(GameManager.instance.CurForeignFaction);
    }
    #endregion

    #region Scout Dialog
    public void ToggleScoutDialog(bool flag)
    {
        SetDialogActive(dialogs[4].gameObject, flag);
    }

    public void ShowScoutCombatResult(Unit winner, Unit loser)
    {
        dialogs[4].gameObject.SetActive(true);
        dialogs[4].DialogCombatResultInit(winner, loser);
    }

    public void ShowScoutToMakeLandFall()
    {
        dialogs[4].gameObject.SetActive(true);
        dialogs[4].NotifyAboutMakingLandFall();
    }
    #endregion

    #region King Dialog
    public void ToggleKingDialog(bool flag)
    {
        SetDialogActive(dialogs[5].gameObject, flag);
    }

    public void ShowFirstKingQuestDialogText()
    {
        ToggleKingDialog(true);
        string text = "Establish few colonies and sell these raw materials to our market: <color=yellow>Sugar</color>," +
            " <color=yellow>Tobacco</color> and <color=yellow>Cotton</color>.";
        dialogs[5].ShowNotiText(text);
    }
    #endregion

    #region Colony Dialog
    public void ToggleColonyDialog(bool flag)
    {
        SetDialogActive(dialogs[6].gameObject, flag);
    }

    public void ShowColonyClearLandText()
    {
        ToggleColonyDialog(true);
        // My Additional
        TutorialPanel.Request(TutorialPanel.Topic.PioneerCommands);
        string text = "You must build a settlement on cleared land or hill, not forest or mountain. Press <color=yellow>P</color> to clear forest.";
        dialogs[6].ShowNotiText(text);
    }

    public void ShowColonyNotEnoughToolsText(int n)
    {
        ToggleColonyDialog(true);
        string text = $"You don't have enough tools. This unit currently has only <color=yellow>{n}</color> tools." +
            $"You must have at least 20 tools. Buy more tools from Europe or get it from Blacksmith's house";
        dialogs[6].ShowNotiText(text);
    }

    public void ShowColonyHasOtherTownAround()
    {
        ToggleColonyDialog(true);
        string text = $"You can't build a settlement next to another settlement or village.";
        dialogs[6].ShowNotiText(text);
    }

    public void ShowColonyNotifyBuildSettlement()
    {
        ToggleColonyDialog(true);
        // My Additional
        AudioManager.Instance?.PlaySFX("Event_Notification");
        dialogs[6].NotifyAboutBuildingSettlement();
        // My Additional
        TutorialPanel.Request(TutorialPanel.Topic.PioneerCommands);
    }
    #endregion

    #region Trade Dialog
    public void ToggleTradeDialog(bool flag)
    {
        SetDialogActive(dialogs[7].gameObject, flag);
    }

    public void PriceChangeNotification(int id, int newPrice)
    {
        dialogs[7].gameObject.SetActive(true);

        // My Additional
        AudioManager.Instance?.PlaySFX("Trade_PriceChange");
        string productName = GameManager.instance.ProductData[id].productName;
        string newPriceString = newPrice.ToString();

        dialogs[7].PriceInEuropeChange(productName, newPriceString);
    }
    #endregion

    #region Religious Dialog
    public void ToggleReligiousDialog(bool flag)
    {
        SetDialogActive(dialogs[8].gameObject, flag);
    }

    public void ImmigrantsNotification(int id)
    {
        ToggleReligiousDialog(true);

        // My Additional
        AudioManager.Instance?.PlaySFX("Event_Immigration");
        string unitName = GameManager.instance.LandUnitData[id].unitName;
        dialogs[8].NotifyAboutImmigrantsWaiting(unitName);
        // My Additional
        TutorialPanel.Request(TutorialPanel.Topic.Immigration);
    }
    #endregion

    #region Combat Dialog
    public void CombatAnalysisInit(Unit ourUnit, Unit enemyUnit)
    {
        // My Additional
        if (dialogs == null || dialogs.Length <= 9 || dialogs[9] == null) return;
        dialogs[9].DialogCombatAnalysisInit(ourUnit, enemyUnit);
        // My Additional
        if (ourUnit.Faction == GameManager.instance.PlayerFaction || enemyUnit.Faction == GameManager.instance.PlayerFaction) TutorialPanel.Request(TutorialPanel.Topic.Combat);
    }

    public void ToggleCombatPanel(bool flag)
    {
        // My Additional
        if (dialogs == null || dialogs.Length <= 9 || dialogs[9] == null) return;
        SetDialogActive(dialogs[9].gameObject, flag);
    }
    #endregion

    #region Events
    public void ToggleNewLandEvent(bool flag)
    {
        eventPanels[0].SetActive(flag);
        // My Additional
        if (flag) TutorialPanel.Request(TutorialPanel.Topic.Exploration);
    }

    public void ToggleMakeLandfallEvent(bool flag)
    {
        eventPanels[1].SetActive(flag);
        // My Additional
        if (flag) TutorialPanel.Request(TutorialPanel.Topic.Landfall);
        if (flag) TutorialPanel.Request(TutorialPanel.Topic.PioneerCommands);
    }
    #endregion
}
