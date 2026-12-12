using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public enum UnitType
{
    Land,
    Naval
}

public enum UnitStatus
{
    None,
    OnBoard,
    Fortified,
    Clearing,
    Building,
    WorkInField,
    WorkInTown,
    Hidden,
    ToBoard
}

public class Unit : MonoBehaviour, IPointerClickHandler
{
    [SerializeField]
    protected string unitName;
    public string UnitName { get { return unitName; } }

    [SerializeField]
    protected UnitType unitType;
    public UnitType UnitType { get { return unitType; } }

    [SerializeField]
    protected UnitStatus unitStatus;
    public UnitStatus UnitStatus { get { return unitStatus; } set { unitStatus = value; } }

    [SerializeField]
    protected int strength;
    public int Strength { get { return strength; } set { strength = value; } }

    [SerializeField]
    protected int movePoint;
    public int MovePoint { get { return movePoint; } set { movePoint = value; } }

    [SerializeField]
    protected int movePointMax;
    public int MovePointMax { get { return movePointMax; } }

    [SerializeField]
    protected Faction faction;
    public Faction Faction { get { return faction; } }

    [SerializeField]
    protected int visualRange;
    public int VisualRange { get { return visualRange; } }

    [SerializeField]
    private Vector2 curPos;
    public Vector2 CurPos { get { return curPos; } set { curPos = value; } }

    [SerializeField]
    protected Hex curHex;
    public Hex CurHex { get { return curHex; } set { curHex = value; } }

    [SerializeField]
    protected Hex targetHex;
    public Hex TargetHex { get { return targetHex; } set { targetHex = value; } }

    [SerializeField]
    protected Unit targetUnit;
    public Unit TargetUnit { get { return targetUnit; } set { targetUnit = value; } }

    [SerializeField]
    protected bool isMoving = false;
    public bool IsMoving { get { return isMoving; } set { isMoving = value; } }

    [SerializeField]
    protected bool visible = false;
    public bool Visible { get { return visible; } set { visible = value; } }

    [Header("Unit")]
    [SerializeField]
    protected SpriteRenderer unitSprite;
    public SpriteRenderer UnitSprite { get { return unitSprite; } }

    [Header("Flag")]
    [SerializeField]
    protected SpriteRenderer flagSprite;

    [Header("Border")]
    [SerializeField]
    protected SpriteRenderer borderSprite;

    [Header("Status")]
    [SerializeField]
    protected SpriteRenderer statusSprite;
    public SpriteRenderer StatusSprite { get { return statusSprite; } }

    [Header("Status Sprites")]
    [SerializeField]
    private Sprite[] statusSpritesList;
    public Sprite[] StatusSpritesList { get { return statusSpritesList; } }

    [SerializeField]
    protected Hex destinationHex;
    public Hex DestinationHex { get { return destinationHex; } set { destinationHex = value; } }

    [SerializeField]
    protected GameManager gameMgr;

    [SerializeField]
    protected UIManager uiMgr;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    protected virtual void Update()
    {
        if (isMoving == true)
        {
            MoveToHex();
        }

        // My Additional
        if (Keyboard.current != null && gameMgr != null && curHex != null && Keyboard.current.enterKey.wasPressedThisFrame)
        {
            if (this == gameMgr.CurUnit && curHex.HasTown)
            {
                if (curHex.Town != null)
                    gameMgr.SetupCurrentTown(curHex.Town);
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // My Additional
        if (TutorialPanel.Blocking) return;
        //Debug.Log("Mouse Click");
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (faction == gameMgr.PlayerFaction)
            {
                // My Additional
                if (unitStatus != UnitStatus.WorkInField && !gameMgr.IsPendingDeath(this)) AudioManager.Instance?.PlaySFX(unitType == UnitType.Naval ? "Ship_Select" : "Unit_Select");
                gameMgr.SelectPlayerUnit(this);
            }
        }

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            // My Additional
            if (gameMgr == null || !gameMgr.PlayerTurn || gameMgr.CombatInProgress || gameMgr.IsPendingDeath(gameMgr.CurUnit) || gameMgr.CurUnit.CurHex == null) return;
            if (curHex == null || faction == null || gameMgr.IsPendingDeath(this)) return;
            if (gameMgr.CheckIfHexIsAdjacent(gameMgr.CurUnit.CurHex, curHex))
            {
                if (faction == gameMgr.PlayerFaction)//same side unit
                    gameMgr.CurUnit.PrepareMoveToHex(curHex);
                else//diff side unit
                {
                    Debug.Log($"{gameMgr.CurUnit} Attacks {unitName}");

                    if (curHex.MoveCost > gameMgr.CurUnit.MovePoint)
                        return;

                    if (faction.AtPeaceWithPlayer == false)//normal attack
                        gameMgr.CurUnit.AttackUnit(curHex, this);
                    else//declare war
                        gameMgr.ToAttackNationAtPeace(this);
                }
            }
        }
    }

    public void SetupPosition(Hex hex)
    {
        curHex = hex;
        curPos = hex.Pos;
    }

    public void ToggleBorder(bool flag, Color32 color)
    {
        // My Additional
        if (borderSprite != null) borderSprite.gameObject.SetActive(flag);
        // My Additional
        if (borderSprite != null) borderSprite.color = color;
    }

    public void ShowHideSprite(bool flag)
    {
        // My Additional
        if (unitSprite != null) unitSprite.gameObject.SetActive(flag);
        // My Additional
        if (flagSprite != null) flagSprite.gameObject.SetActive(flag);
    }

    public void SetUnitToFrontLayerOrder()
    {
        // My Additional
        if (unitSprite != null) unitSprite.sortingOrder = 5;
        // My Additional
        if (flagSprite != null) flagSprite.sortingOrder = 6;
    }

    public void SetUnitToNormalLayerOrder()
    {
        // My Additional
        if (unitSprite != null) unitSprite.sortingOrder = 2;
        // My Additional
        if (flagSprite != null) flagSprite.sortingOrder = 3;
    }

    public virtual void PrepareMoveToHex(Hex target) //Begin to move by RC or AI auto movement
    {
        // My Additional
        if (unitStatus == UnitStatus.WorkInField) return;
        //Debug.Log($"MoveCost-{target.MoveCost}");
        //Debug.Log($"UnitMovementP-{movePoint}");

        if (target.MoveCost > movePoint)
            return;

        // My Additional
        if (faction == gameMgr.PlayerFaction) AudioManager.Instance?.PlaySFX(unitType == UnitType.Naval ? "Ship_Move" : "Unit_Move");
        isMoving = true;
        targetHex = target;
        //Debug.Log($"Target Pos:{targetHex.transform.position.x},{targetHex.transform.position.y}");

        if (faction == gameMgr.PlayerFaction)
            gameMgr.LeaveSeenFogAroundUnit(this);

        gameMgr.ShowOtherLandUnits(this);
    }

    public virtual void StayOnHex(Hex targetHex)
    {
        //Old Hex
        curHex.UnitsInHex.Remove(this);

        isMoving = false;
        curHex = targetHex;
        targetHex = null;
        transform.position = curHex.transform.position; //confirm position to match this hex

        //New Hex
        curHex.UnitsInHex.Add(this);

        if (faction == gameMgr.PlayerFaction)
        {
            gameMgr.ClearDarkFogAroundUnit(this);
            ToggleBorder(true, Color.green);
        }
        gameMgr.HideOtherLandUnits(this);
    }

    private void MoveToHex()
    {
        ToggleBorder(false, Color.green);
        //Debug.Log($"CurPos-{curPos.x}:{curPos.y}");
        //Debug.Log(targetHex);

        transform.position = Vector2.MoveTowards(curPos, targetHex.transform.position, 4 * Time.deltaTime);
        curPos = transform.position;

        if (curPos == targetHex.Pos) //Reach Destination
        {
            // My Additional
            if (faction == gameMgr.PlayerFaction) AudioManager.Instance?.PlaySFX(unitType == UnitType.Naval ? "Ship_Arrive" : "Unit_MoveComplete");
            movePoint -= targetHex.MoveCost;
            StayOnHex(targetHex);

            if (faction == gameMgr.PlayerFaction)
                gameMgr.ClearDarkFogAroundEveryUnit(faction);
        }
    }

    public void AttackUnit(Hex target, Unit defender) //Begin to Attack
    {
        // My Additional
        if (unitStatus == UnitStatus.WorkInField) return;
        //Debug.Log($"MoveCost-{target.MoveCost}");
        //Debug.Log($"UnitMovementP-{movePoint}");
        //Debug.Log("Attack");

        // My Additional
        if (target == null || gameMgr == null || !gameMgr.CanStartCombat(this, defender))
            return;

        if (target.MoveCost > movePoint)
            return;

        //isMoving = true;
        targetHex = target;
        targetUnit = defender;
        //Debug.Log($"Target Pos:{targetHex.transform.position.x},{targetHex.transform.position.y}");

        //Attack Animation

        gameMgr.StartCombat(this, defender);
    }

    public void ChangeStatusIcon()
    {
        if (statusSprite == null)
            return;

        switch (unitStatus)
        {
            case UnitStatus.Clearing:
                statusSprite.gameObject.SetActive(true);
                // My Additional
                statusSprite.sprite = statusSpritesList != null && statusSpritesList.Length > 0 ? statusSpritesList[0] : null;
                break;
            case UnitStatus.Building:
                statusSprite.gameObject.SetActive(true);
                // My Additional
                statusSprite.sprite = statusSpritesList != null && statusSpritesList.Length > 1 ? statusSpritesList[1] : null;
                break;
            default:
                statusSprite.gameObject.SetActive(false);
                statusSprite.sprite = null;
                break;
        }
    }

    public void CheckMoveToDestination()
    {
        if (destinationHex == null)
            return;

        Hex nextHex = null;

        //Find destination hex

        //Debug.Log($"dest:{destinationHex.X}, {destinationHex.Y}");
        nextHex = HexCalculator.FindNextHexToGo(this, CurHex, destinationHex, gameMgr.AllHexes);

        if (nextHex == null)
            return;

        PrepareMoveToHex(nextHex);
    }

    public void SetUnitDestination(Hex hex)
    {
        destinationHex = hex;
    }
}
