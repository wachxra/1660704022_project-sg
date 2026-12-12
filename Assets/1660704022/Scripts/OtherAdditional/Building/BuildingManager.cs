using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class BuildingManager : MonoBehaviour
{
    [SerializeField] Transform buildingsRoot;
    [SerializeField] BuildingInformationPanel informationPanel;
    [SerializeField] Button armory;
    [SerializeField] Button blacksmith;
    [SerializeField] Button carpenter;
    [SerializeField] Button church;
    [SerializeField] Button dock;
    [SerializeField] Button furTrader;
    [SerializeField] Button printingPress;
    [SerializeField] Button rumDistiller;
    [SerializeField] Button schoolhouse;
    [SerializeField] Button stable;
    [SerializeField] Button tobacconist;
    [SerializeField] Button townHall;
    [SerializeField] Button warehouse;
    [SerializeField] Button weaver;
    [SerializeField] Button stockade;
    [SerializeField] Button customHouse;
    [SerializeField] Button backButton;
    [Header("Building Information Sprites")]
    [SerializeField] Sprite armoryInformation;
    [SerializeField] Sprite blacksmithInformation;
    [SerializeField] Sprite carpenterInformation;
    [SerializeField] Sprite churchInformation;
    [SerializeField] Sprite dockInformation;
    [SerializeField] Sprite furTraderInformation;
    [SerializeField] Sprite printingPressInformation;
    [SerializeField] Sprite rumDistillerInformation;
    [SerializeField] Sprite schoolhouseInformation;
    [SerializeField] Sprite stableInformation;
    [SerializeField] Sprite tobacconistInformation;
    [SerializeField] Sprite townHallInformation;
    [SerializeField] Sprite warehouseInformation;
    [SerializeField] Sprite weaverInformation;
    [SerializeField] Sprite stockadeInformation;
    [SerializeField] Sprite customHouseInformation;
    BuildingSlot selectedSlot;
    readonly Dictionary<Button, UnityAction> listeners = new Dictionary<Button, UnityAction>();
    readonly Dictionary<BuildingKind, BuildingSlot> slots = new Dictionary<BuildingKind, BuildingSlot>();

    void OnEnable()
    {
        if (buildingsRoot == null)
        {
            Debug.LogWarning("BuildingManager: assign Buildings Root.", this);
            return;
        }
        foreach (var slot in buildingsRoot.GetComponentsInChildren<BuildingSlot>(true))
        {
            if (slots.ContainsKey(slot.Kind))
            {
                Debug.LogWarning("Duplicate BuildingSlot: " + slot.Kind, this);
                continue;
            }
            slots.Add(slot.Kind, slot);
        }
        Bind(armory, BuildingKind.Armory);
        Bind(blacksmith, BuildingKind.Blacksmith);
        Bind(carpenter, BuildingKind.Carpenter);
        Bind(church, BuildingKind.Church);
        Bind(dock, BuildingKind.Dock);
        Bind(furTrader, BuildingKind.FurTrader);
        Bind(printingPress, BuildingKind.PrintingPress);
        Bind(rumDistiller, BuildingKind.RumDistiller);
        Bind(schoolhouse, BuildingKind.Schoolhouse);
        Bind(stable, BuildingKind.Stable);
        Bind(tobacconist, BuildingKind.Tobacconist);
        Bind(townHall, BuildingKind.TownHall);
        Bind(warehouse, BuildingKind.Warehouse);
        Bind(weaver, BuildingKind.Weaver);
        Bind(stockade, BuildingKind.Stockade);
        Bind(customHouse, BuildingKind.CustomHouse);
        if (backButton != null) backButton.onClick.AddListener(CloseSelection);
        CloseSelection();
    }

    void Bind(Button button, BuildingKind kind)
    {
        if (button == null || !slots.TryGetValue(kind, out var slot))
        {
            Debug.LogWarning("Missing button or slot: " + kind, this);
            return;
        }
        if (listeners.ContainsKey(button))
        {
            Debug.LogWarning("Duplicate building button: " + kind, this);
            return;
        }
        UnityAction action = () => Select(slot);
        listeners.Add(button, action);
        button.onClick.AddListener(action);
    }

    public BuildingKind? AudioSelectedKind => selectedSlot != null ? (BuildingKind?)selectedSlot.Kind : null;

    void Select(BuildingSlot slot)
    {
        if (slot == null || !slot.IsBoundToCurrentTown) return;
        UIManager.instance?.PrepareBuildingSelection();
        foreach (var item in slots.Values)
            if (item != null) item.gameObject.SetActive(item == slot);
        AudioManager.Instance?.PlaySFX("Building_Select");
        AudioManager.Instance?.PlaySFX(ProductionPreview(slot.Kind));
        selectedSlot = slot;
        TutorialPanel.Request(TutorialPanel.Topic.BuildingWorkers);
        TutorialPanel.Request(TutorialPanel.Topic.Specialists);
        TutorialPanel.Request(TutorialPanel.Topic.ProductionChain);
        if (slot.Kind == BuildingKind.CustomHouse) TutorialPanel.Request(TutorialPanel.Topic.AutoExport);
        slot.Refresh();
        if (informationPanel != null) informationPanel.Show(GetInformationSprite(slot.Kind));
        if (backButton != null) backButton.gameObject.SetActive(true);
    }

    string ProductionPreview(BuildingKind kind)
    {
        switch (kind)
        {
            case BuildingKind.Armory: case BuildingKind.Stockade: return "Production_Musket";
            case BuildingKind.Blacksmith: return "Production_Tools";
            case BuildingKind.Carpenter: return "Production_Carpenter";
            case BuildingKind.Dock: return "Production_Fish";
            case BuildingKind.FurTrader: return "Production_Coats";
            case BuildingKind.RumDistiller: return "Production_Rum";
            case BuildingKind.Tobacconist: return "Production_Cigar";
            case BuildingKind.Weaver: return "Production_Clothes";
            case BuildingKind.Stable: return "Production_Horse";
            default: return null;
        }
    }
    Sprite GetInformationSprite(BuildingKind kind)
    {
        switch (kind)
        {
            case BuildingKind.Armory: return armoryInformation;
            case BuildingKind.Blacksmith: return blacksmithInformation;
            case BuildingKind.Carpenter: return carpenterInformation;
            case BuildingKind.Church: return churchInformation;
            case BuildingKind.Dock: return dockInformation;
            case BuildingKind.FurTrader: return furTraderInformation;
            case BuildingKind.PrintingPress: return printingPressInformation;
            case BuildingKind.RumDistiller: return rumDistillerInformation;
            case BuildingKind.Schoolhouse: return schoolhouseInformation;
            case BuildingKind.Stable: return stableInformation;
            case BuildingKind.Tobacconist: return tobacconistInformation;
            case BuildingKind.TownHall: return townHallInformation;
            case BuildingKind.Warehouse: return warehouseInformation;
            case BuildingKind.Weaver: return weaverInformation;
            case BuildingKind.Stockade: return stockadeInformation;
            case BuildingKind.CustomHouse: return customHouseInformation;
            default: return null;
        }
    }

    public void CloseSelection()
    {
        if (selectedSlot != null) AudioManager.Instance?.PlaySFX("Building_Close");
        selectedSlot = null;
        if (buildingsRoot != null)
            foreach (var slot in buildingsRoot.GetComponentsInChildren<BuildingSlot>(true))
                slot.gameObject.SetActive(false);
        if (informationPanel != null) informationPanel.Close();
        if (backButton != null) backButton.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (selectedSlot != null && !selectedSlot.IsBoundToCurrentTown) CloseSelection();
        foreach (var slot in slots.Values)
            if (slot != null) slot.RefreshStatus();
    }

    void OnDisable()
    {
        if (backButton != null) backButton.onClick.RemoveListener(CloseSelection);
        CloseSelection();
        foreach (var pair in listeners)
            if (pair.Key != null) pair.Key.onClick.RemoveListener(pair.Value);
        listeners.Clear();
        slots.Clear();
    }
}
