using UnityEngine;
using UnityEngine.EventSystems;

public class OutsideSlot : MonoBehaviour, IDropHandler
{
    [SerializeField]
    private Town town;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void OnDrop(PointerEventData eventData)
    {
        GameObject unitObj = eventData.pointerDrag;
        UnitDrag unitDrag = unitObj.GetComponent<UnitDrag>();

        if (unitDrag == null)
            return;

        unitDrag.IconParent = transform;

        // My Additional
        var currentTown = GameManager.instance.CurTown;
        var buildingSystem = currentTown != null ? currentTown.GetComponent<TownBuildings>() : null;
        AudioManager.Instance?.PlaySFX(buildingSystem != null && buildingSystem.Contains(unitDrag.LandUnit) ? "Building_RemoveWorker" : "Unit_Drop");
        unitDrag.QuitOldTerrainSlot(); //old slot remove this labor
        unitDrag.LandUnit.UnitStatus = UnitStatus.None;
        // My Additional
        unitDrag.LandUnit.gameObject.SetActive(true);
        UIManager.instance.UpdateTotalFoodIcons();
    }
}
