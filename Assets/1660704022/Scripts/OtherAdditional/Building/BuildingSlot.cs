using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class BuildingSlot : MonoBehaviour, IDropHandler
{
    [SerializeField] BuildingKind kind;
    [SerializeField] Transform workerParent;
    [SerializeField] int capacity = 3;
    [SerializeField] int rate = 3;
    [SerializeField] bool useRecommendedRate = true;
    [SerializeField, Range(0.1f, 3f)] float workerScale = 0.6f;
    public float WorkerScale => Mathf.Clamp(workerScale, 0.1f, 3f);
    [SerializeField] bool available = true;
    [SerializeField] TMP_Text countText;
    [SerializeField] Image statusImage;
    [SerializeField] Sprite workerStatusSprite;
    [SerializeField] Sprite specialistStatusSprite;
    [SerializeField] Sprite mixedStatusSprite;
    public bool IsBoundToCurrentTown => town != null && work != null && GameManager.instance != null && GameManager.instance.CurTown == town;
    public void RefreshStatus()
    {
        bool hasWorker = false;
        bool hasSpecialist = false;
        if (IsBoundToCurrentTown)
        {
            foreach (var unit in work.workers)
            {
                if (unit == null || unit.CurHex != town.CurHex || unit.Faction != town.Faction || unit.UnitStatus != UnitStatus.WorkInField || GameManager.instance.IsPendingDeath(unit)) continue;
                if (TownBuildings.IsSpecialist(kind, unit.LandUnitType)) hasSpecialist = true;
                else hasWorker = true;
            }
        }
        if (statusImage == null) return;

        Sprite selectedSprite = null;
        if (hasWorker && hasSpecialist)
            selectedSprite = mixedStatusSprite;
        else if (hasSpecialist)
            selectedSprite = specialistStatusSprite;
        else if (hasWorker)
            selectedSprite = workerStatusSprite;

        statusImage.sprite = selectedSprite;
        statusImage.enabled = selectedSprite != null;
    }
    public BuildingKind Kind => kind;
    Town town;
    BuildingWork work;
    public void Bind(Town current, GameObject prefab, UIManager ui)
    {
        town = current;
        if (workerParent == null) return;
        var system = TownBuildings.For(town);
        work = system.Get(kind);
        work.capacity = Mathf.Max(0, capacity); work.rate = useRecommendedRate ? TownBuildings.DefaultRate(kind) : Mathf.Max(0, rate); work.enabled = available;
        system.Clean(work);
        foreach (var unit in work.workers)
        {
            var obj = Instantiate(prefab, workerParent);
            ui.AllUnitDrags.Add(obj);
            var drag = obj.GetComponent<UnitDrag>();
            drag.UnitInit(unit); drag.IconParent = workerParent;
        }
        Refresh();
    }
    public void OnDrop(PointerEventData e)
    {
        if (!isActiveAndEnabled || town == null || work == null || workerParent == null || !available || !GameManager.instance.PlayerTurn || GameManager.instance.CurTown != town || e.pointerDrag == null) return;
        var drag = e.pointerDrag.GetComponent<UnitDrag>();
        if (drag == null || drag.LandUnit == null) return;
        var u = drag.LandUnit;
        if (u.CurHex != town.CurHex || u.Faction != town.Faction || u.IsMoving || GameManager.instance.IsPendingDeath(u)) return;
        if (u.UnitStatus != UnitStatus.None && u.UnitStatus != UnitStatus.WorkInField) return;
        var system = TownBuildings.For(town); system.Clean(work);
        if (work.workers.Contains(u) || work.workers.Count >= work.capacity) return;
        drag.QuitOldTerrainSlot();
        AudioManager.Instance?.PlaySFX(TownBuildings.IsSpecialist(kind, u.LandUnitType) ? "Building_AssignSpecialist" : "Building_AssignWorker");
        work.workers.Add(u);
        u.UnitStatus = UnitStatus.WorkInField; u.DestinationHex = null;
        drag.IconParent = workerParent;
        u.gameObject.SetActive(false);
        UIManager.instance.UpdateTotalFoodIcons();
        RefreshAll();
    }
    public void Refresh() { RefreshStatus(); if (countText != null && work != null) countText.text = work.workers.Count + "/" + work.capacity; }
    public static void RefreshAll()
    {
        var ui = UIManager.instance;
        if (ui == null || ui.TownPanel == null) return;
        foreach (var slot in ui.TownPanel.GetComponentsInChildren<BuildingSlot>(true)) slot.Refresh();
    }
}
