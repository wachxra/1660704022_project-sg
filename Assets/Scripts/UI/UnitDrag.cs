using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class UnitDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [SerializeField]
    private Image unitImage;

    [SerializeField]
    private LandUnit landUnit;
    public LandUnit LandUnit { get { return landUnit; } set { landUnit = value; } }

    [SerializeField]
    private Transform iconParent;
    public Transform IconParent { get { return iconParent; } set { iconParent = value; } }

    [SerializeField]
    private TerrainSlot terrainSlot;

    [SerializeField]
    private Image statusIcon;

    [SerializeField]
    private UIManager uiMgr;

    // My Additional
    private Vector3 originalLocalScale;
    private bool scaleInitialized;

    private void CaptureOriginalScale()
    {
        if (scaleInitialized) return;
        originalLocalScale = transform.localScale;
        scaleInitialized = true;
    }

    private void ApplySlotScale(Transform target)
    {
        CaptureOriginalScale();
        var building = target != null ? target.GetComponentInParent<BuildingSlot>(true) : null;
        transform.localScale = originalLocalScale * (building != null ? building.WorkerScale : 1f);
    }

    void Awake()
    {
        uiMgr = UIManager.instance;
        // My Additional
        CaptureOriginalScale();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (landUnit.UnitStatus == UnitStatus.None || landUnit.UnitStatus == UnitStatus.ToBoard
    || landUnit.UnitStatus == UnitStatus.Hidden)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                uiMgr.CurLandUnit = landUnit;
                uiMgr.CurUnitIcon = this;
                uiMgr.ToggleOrderPanel(true);
            }
        }
    }

    public void UnitInit(LandUnit landUnit)
    {
        unitImage.sprite = landUnit.UnitSprite.sprite;
        this.landUnit = landUnit;
        // My Additional
        ApplySlotScale(transform.parent);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (uiMgr.InEurope)
            return;

        // My Additional
        AudioManager.Instance?.PlaySFX("Unit_Drag");
        iconParent = transform.parent;
        transform.SetParent(transform.root);
        transform.SetAsLastSibling();
        unitImage.raycastTarget = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (uiMgr.InEurope)
            return;

        transform.position = Mouse.current.position.value;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (uiMgr.InEurope)
            return;

        // My Additional
        transform.SetParent(iconParent, false);
        ApplySlotScale(iconParent);
        unitImage.raycastTarget = true;
    }

    public void QuitOldTerrainSlot()
    {
        // My Additional
        var town = GameManager.instance.CurTown;
        if (town != null)
        {
            var buildings = town.GetComponent<TownBuildings>();
            if (buildings != null) buildings.Remove(landUnit);
            BuildingSlot.RefreshAll();
        }
        if (terrainSlot != null)
        {
            terrainSlot.Hex.Labor = null;
            terrainSlot.ReduceTownYield();
            terrainSlot.RemoveYieldIcons();
            terrainSlot.Hex.YieldID = -1;//no yield
            terrainSlot = null;
        }
    }

    public void WorkAtNewTerrainSlot(TerrainSlot terrainSlot)
    {
        this.terrainSlot = terrainSlot;
    }

    public void CheckStatusIcon()
    {
        if (statusIcon == null)
            return;

        switch (landUnit.UnitStatus)
        {
            case UnitStatus.ToBoard:
                statusIcon.gameObject.SetActive(true);
                statusIcon.sprite = landUnit.StatusSpritesList[2];
                break;
            default:
                statusIcon.gameObject.SetActive(false);
                break;
        }
    }
}
