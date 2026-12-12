using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SaveManager
{
    [Serializable]
    public class State
    {
        public int version = 3, nation, turn, year, oceanEdge;
        public string menuScene;
        public string scene;
        public bool found, landed;
        public string[] completedTutorials;
        public List<Cell> cells = new List<Cell>();
        public List<People> factions = new List<People>();
        public List<Pawn> units = new List<Pawn>();
        public List<Settlement> towns = new List<Settlement>();
        public List<Transit> toEurope = new List<Transit>(), fromEurope = new List<Transit>();
        public int[] ships, immigrants;
        public EUStock[] stocks;
    }
    [Serializable] public class Cell { public int data, terrain, forest, cost, yield, labor, town; public int[] resources; public bool hasForest, river, special, visible, dark, fog; }
    [Serializable] public class People { public int money; public bool met, peace; }
    [Serializable] public class Pawn { public int faction, data, cell, destination, strength, move, ship, tools, muskets, horses; public Vector2 position; public bool naval, active, visible, sprite, listed, armed, musket, horse; public UnitStatus status; public List<Cargo> cargo; public int[] passengers; }
    [Serializable] public class Settlement { public int faction, cell, cross, bell; public int[] warehouse, production; public BuildingState buildingState; }
    [Serializable] public class BuildingState { public int exportProduct, exportReserve, specialistMultiplier; public bool autoExport; public List<BuildingEntry> entries = new List<BuildingEntry>(); }
    [Serializable] public class BuildingEntry { public BuildingKind kind; public int capacity, rate; public bool enabled; public int[] workers; }
    private static BuildingState CaptureBuildings(Town town, List<Unit> units)
    {
        var system = town.GetComponent<TownBuildings>();
        if (system == null) return null;
        var state = new BuildingState { exportProduct = system.exportProduct, exportReserve = system.exportReserve, specialistMultiplier = system.specialistMultiplier, autoExport = system.autoExport };
        foreach (var b in system.buildings)
        {
            system.Clean(b);
            state.entries.Add(new BuildingEntry { kind = b.kind, capacity = b.capacity, rate = b.rate, enabled = b.enabled, workers = b.workers.Select(u => units.IndexOf(u)).ToArray() });
        }
        return state;
    }
    private static void RestoreBuildings(Town town, BuildingState state, List<Unit> units)
    {
        if (state == null) return;
        var system = TownBuildings.For(town);
        system.exportProduct = state.exportProduct; system.exportReserve = state.exportReserve;
        system.specialistMultiplier = state.specialistMultiplier; system.autoExport = state.autoExport;
        system.buildings.Clear();
        foreach (var b in state.entries)
            system.buildings.Add(new BuildingWork { kind = b.kind, capacity = b.capacity, rate = b.rate, enabled = b.enabled, workers = b.workers.Select(i => (LandUnit)units[i]).ToList() });
    }
    [Serializable] public class Transit { public int unit, turns; }
    public static State Pending;
    public static bool Restored;
    private static string menuScene;
    public static void FailLoad(Exception ex)
    {
        Debug.LogError("Load failed: " + ex); Pending = null; Restored = false;
        if (!string.IsNullOrEmpty(menuScene) && Application.CanStreamedLevelBeLoaded(menuScene)) SceneManager.LoadScene(menuScene); else SceneManager.LoadScene(0);
    }
    private static string PathName => Path.Combine(Application.persistentDataPath, "civitas-save.json");
    private static State ReadFile(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var s = JsonUtility.FromJson<State>(File.ReadAllText(path));
            if (s == null || s.version != 3 || s.cells == null || s.cells.Count != GameManager.WIDTH * GameManager.HEIGHT || s.nation < 0 || s.nation >= 5 || !Application.CanStreamedLevelBeLoaded(s.scene)) return null;
            SaveValidator.Validate(s, null);
            return s;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); return null; }
    }
    private static State Read() => ReadFile(PathName) ?? ReadFile(PathName + ".backup");
    public static bool HasSave => Read() != null;
    public static void LoadGame()
    {
        var s = Read(); if (s == null) return;
        menuScene = SceneManager.GetActiveScene().name; Pending = s; Settings.playerNationId = s.nation; SceneManager.LoadScene(s.scene);
    }
    private static int CellId(Hex h) => h == null ? -1 : h.X * GameManager.HEIGHT + h.Y;
    private static Hex At(GameManager g, int i) => i < 0 ? null : g.AllHexes[i / GameManager.HEIGHT, i % GameManager.HEIGHT];
    public static void Save(GameManager g)
    {
        try
        {
            if (g.HasPendingActions()) return;
            var e = EuropeManager.instance;
            var s = new State { oceanEdge = g.OceanEdgeIndex, nation = Settings.playerNationId, turn = g.GameTurn, year = g.Year, scene = SceneManager.GetActiveScene().name, found = g.FoundNewLand, landed = g.FirstTimeMakeLandfall, stocks = e.EuropeStocks };
            s.completedTutorials = TutorialPanel.Capture();
            var towns = g.Factions.SelectMany(f => f.Towns).ToList();
            var units = g.Factions.SelectMany(f => f.Units).Where(u => u != null).ToList();
            foreach (var h in g.AllHexes)
            {
                int d = Array.FindIndex(g.HexData, x => x.type == h.HexType);
                var data = g.HexData[d];
                s.cells.Add(new Cell { data = d, terrain = Array.IndexOf(data.terrainSprites, h.TerrainSprite.sprite), forest = Array.IndexOf(data.forestSprites, h.ForestSprite.sprite), cost = h.MoveCost, yield = h.YieldID, labor = units.IndexOf(h.Labor), town = towns.IndexOf(h.Town), resources = h.ResourceYield, hasForest = h.HasForest, river = h.HasRiver, special = h.SpecialHex, visible = h.Visible, dark = h.SaveDark, fog = h.SaveFog });
            }
            foreach (var f in g.Factions)
            {
                s.factions.Add(new People { money = f.Money, met = f.MetByPlayer, peace = f.AtPeaceWithPlayer });
                foreach (var t in f.Towns) s.towns.Add(new Settlement { faction = Array.IndexOf(g.Factions, f), cell = CellId(t.CurHex), cross = t.CrossNum, bell = t.BellNum, warehouse = t.Warehouse, production = t.TotalYieldThisTurn, buildingState = CaptureBuildings(t, units) });
            }
            foreach (var u in units)
            {
                var p = new Pawn { position = u.CurPos, faction = Array.IndexOf(g.Factions, u.Faction), cell = CellId(u.CurHex), destination = CellId(u.DestinationHex), strength = u.Strength, move = u.MovePoint, status = u.UnitStatus, active = u.gameObject.activeSelf, visible = u.Visible, sprite = u.UnitSprite.gameObject.activeSelf, listed = u.CurHex != null && u.CurHex.UnitsInHex.Contains(u), ship = -1 };
                if (u is NavalUnit n) { p.naval = true; p.data = Array.FindIndex(g.NavalUnitData, d => d.navalUnitType == n.NavalUnitType); p.cargo = n.CargoList; p.passengers = n.Passengers.Select(x => units.IndexOf(x)).ToArray(); }
                else if (u is LandUnit l) { p.data = Array.FindIndex(g.LandUnitData, d => d.landUnitType == l.LandUnitType); p.ship = units.IndexOf(l.TransportShip); p.tools = l.ToolsNum; p.muskets = l.MusketsNum; p.horses = l.HorseNum; p.armed = l.Armed; p.musket = l.HasMusket; p.horse = l.HasHorse; }
                s.units.Add(p);
            }
            s.ships = e.ShipsInEurope.Select(x => units.IndexOf(x)).ToArray(); s.immigrants = e.LandUnitsInEurope.Select(x => units.IndexOf(x)).ToArray();
            foreach (var t in e.ShipsToEurope) s.toEurope.Add(new Transit { unit = units.IndexOf(t.Ship), turns = t.TurnLeft });
            foreach (var t in e.ShipsFromEurope) s.fromEurope.Add(new Transit { unit = units.IndexOf(t.Ship), turns = t.TurnLeft });
            SaveValidator.Validate(s, g);
            File.WriteAllText(PathName + ".tmp", JsonUtility.ToJson(s));
            if (File.Exists(PathName)) File.Replace(PathName + ".tmp", PathName, ReadFile(PathName) != null ? PathName + ".backup" : null); else File.Move(PathName + ".tmp", PathName);
        }
        catch (Exception ex) { Debug.LogError("Auto Save failed: " + ex); }
    }
    public static void Restore(GameManager g, Grid grid, GameObject hexPrefab, Transform parent, GameObject landPrefab, GameObject navalPrefab)
    {
        var s = Pending;
        SaveValidator.Validate(s, g);
        Pending = null; Restored = false;
        g.OceanEdgeIndex = s.oceanEdge;
        g.GameTurn = s.turn; g.Year = s.year; g.FoundNewLand = s.found; g.FirstTimeMakeLandfall = s.landed;
        for (int x = 0; x < GameManager.WIDTH; x++) for (int y = 0; y < GameManager.HEIGHT; y++)
        {
            var c = s.cells[x * GameManager.HEIGHT + y]; var pos = grid.GetCellCenterWorld(new Vector3Int(x, y));
            var h = UnityEngine.Object.Instantiate(hexPrefab, pos, Quaternion.identity, parent).GetComponent<Hex>();
            h.HexInit(x, y, pos, g, c.data); g.AllHexes[x, y] = h;
            h.HasForest = c.hasForest; h.HasRiver = c.river; h.SpecialHex = c.special; h.MoveCost = c.cost; h.YieldID = c.yield; h.ResourceYield = c.resources; h.Visible = c.visible; h.RestoreVisual(c.terrain, c.forest, c.dark, c.fog);
        }
        for (int i = 0; i < s.factions.Count; i++) { var f = g.Factions[i]; var p = s.factions[i]; f.Money = p.money; f.MetByPlayer = p.met; f.AtPeaceWithPlayer = p.peace; }
        var restoredTowns = new List<Town>();
        foreach (var t in s.towns) { g.GenerateTown(g.Factions[t.faction], At(g, t.cell)); var town = g.CurTown; town.Warehouse = t.warehouse; town.TotalYieldThisTurn = t.production; town.CrossNum = t.cross; town.BellNum = t.bell; restoredTowns.Add(town); }
        for (int i = 0; i < s.cells.Count; i++) { var h = At(g, i); h.Town = s.cells[i].town < 0 ? null : restoredTowns[s.cells[i].town]; h.HasTown = h.Town != null; }
        var units = new List<Unit>();
        foreach (var p in s.units)
        {
            var f = g.Factions[p.faction]; var h = At(g, p.cell); var pos = h == null ? Vector2.zero : h.Pos;
            var obj = UnityEngine.Object.Instantiate(p.naval ? navalPrefab : landPrefab, pos, Quaternion.identity, f.UnitParent); var u = obj.GetComponent<Unit>();
            if (u is NavalUnit n) { n.UnitInit(g, f, g.NavalUnitData[p.data]); n.CargoList = p.cargo ?? new List<Cargo>(); }
            else if (u is LandUnit l) { l.UnitInit(g, UIManager.instance, f, g.LandUnitData[p.data]); l.ToolsNum = p.tools; l.MusketsNum = p.muskets; l.HorseNum = p.horses; l.Armed = p.armed; l.HasMusket = p.musket; l.HasHorse = p.horse; }
            if (h != null) u.SetupPosition(h); else { u.CurHex = null; u.CurPos = p.position; }
            u.DestinationHex = At(g, p.destination); u.Strength = p.strength; u.MovePoint = p.move; u.UnitStatus = p.status; u.Visible = p.visible; u.ShowHideSprite(p.sprite); u.ChangeStatusIcon(); u.ToggleBorder(false, Color.green); f.Units.Add(u); units.Add(u); if (p.listed && h != null && !h.UnitsInHex.Contains(u)) h.UnitsInHex.Add(u);
        }
        for (int i = 0; i < units.Count; i++)
        {
            var p = s.units[i]; var u = units[i];
            if (u is NavalUnit n && p.passengers != null) foreach (int j in p.passengers) if (j >= 0) { var l = (LandUnit)units[j]; n.Passengers.Add(l); l.TransportShip = n; l.transform.SetParent(n.PassengerParent.transform, true); }
            if (u is LandUnit land && p.ship >= 0) land.TransportShip = (NavalUnit)units[p.ship];
            u.gameObject.SetActive(p.active);
        }
        for (int i = 0; i < s.cells.Count; i++) if (s.cells[i].labor >= 0) At(g, i).Labor = units[s.cells[i].labor];
        for (int i = 0; i < restoredTowns.Count; i++) RestoreBuildings(restoredTowns[i], s.towns[i].buildingState, units);
        var e = EuropeManager.instance; e.EuropeStocks = s.stocks; e.ShipsInEurope = s.ships.Where(i => i >= 0).Select(i => (NavalUnit)units[i]).ToList(); e.LandUnitsInEurope = s.immigrants.Where(i => i >= 0).Select(i => (LandUnit)units[i]).ToList();
        e.ShipsToEurope = s.toEurope.Where(t => t.unit >= 0).Select(t => new ShipInTransit((NavalUnit)units[t.unit], t.turns)).ToList(); e.ShipsFromEurope = s.fromEurope.Where(t => t.unit >= 0).Select(t => new ShipInTransit((NavalUnit)units[t.unit], t.turns)).ToList();
        foreach (var ship in units.OfType<NavalUnit>())
            ship.SynchronizePassengers(ship.CurHex);
        TutorialPanel.Restore(s.completedTutorials);
        Restored = true;
        g.PlayerTurn = true;
        var first = g.PlayerFaction.Units.FirstOrDefault(u => u.gameObject.activeInHierarchy && u.CurHex != null && u.UnitStatus != UnitStatus.Hidden && u.UnitStatus != UnitStatus.OnBoard);
        if (first != null) g.SelectPlayerUnit(first);
    }
}
