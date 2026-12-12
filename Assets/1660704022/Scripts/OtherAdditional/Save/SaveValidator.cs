using System;
using System.Collections.Generic;

public static class SaveValidator
{
    private static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException("Invalid save: " + message);
    }

    private static bool Index(int i, int count) => i >= 0 && i < count;
    private static bool Optional(int i, int count) => i == -1 || Index(i, count);

    public static void Validate(SaveManager.State s, GameManager g)
    {
        Require(s != null && s.version == 3, "version");
        Require(s.cells != null && s.cells.Count == GameManager.WIDTH * GameManager.HEIGHT, "map size");
        Require(s.oceanEdge >= 3 && s.oceanEdge + 3 < GameManager.WIDTH, "ocean edge");
        Require(s.factions != null && s.units != null && s.towns != null && s.stocks != null && s.ships != null && s.immigrants != null && s.toEurope != null && s.fromEurope != null, "missing lists");
        Require(Index(s.nation, 5) && Index(s.nation, s.factions.Count), "nation");
        if (g != null) Require(s.factions.Count == g.Factions.Length && s.stocks.Length == g.ProductData.Length, "asset counts");
        foreach (var f in s.factions) Require(f != null, "faction");
        foreach (var stock in s.stocks) Require(stock != null, "stock");
        foreach (var c in s.cells)
        {
            Require(c != null && c.data >= 0 && c.resources != null && Optional(c.labor, s.units.Count) && Optional(c.town, s.towns.Count), "cell");
            if (g != null) Require(Index(c.data, g.HexData.Length) && c.resources.Length == g.HexData[c.data].resourceYield.Length && Optional(c.terrain, g.HexData[c.data].terrainSprites.Length) && Optional(c.forest, g.HexData[c.data].forestSprites.Length), "terrain data");
        }
        for (int i = 0; i < s.towns.Count; i++)
        {
            var t = s.towns[i];
            Require(t != null, $"town[{i}] missing");
            Require(Index(t.faction, s.factions.Count), $"town[{i}] faction={t.faction}");
            Require(Index(t.cell, s.cells.Count), $"town[{i}] cell={t.cell}");
            Require(t.warehouse != null && t.warehouse.Length == 16, $"town[{i}] warehouse length={t.warehouse?.Length ?? -1}");
            Require(t.production != null && t.production.Length == 16, $"town[{i}] production length={t.production?.Length ?? -1}");
        }
        foreach (var u in s.units)
        {
            Require(u != null && Index(u.faction, s.factions.Count) && Optional(u.cell, s.cells.Count) && Optional(u.destination, s.cells.Count) && Optional(u.ship, s.units.Count) && u.data >= 0 && Enum.IsDefined(typeof(UnitStatus), u.status), "unit");
            Require(!u.listed || u.cell >= 0, "unit cell");
            if (g != null) Require(Index(u.data, u.naval ? g.NavalUnitData.Length : g.LandUnitData.Length), "unit data");
        }
        var buildingWorkers = new HashSet<int>();
        var terrainWorkers = new HashSet<int>();
        foreach (var c in s.cells) if (c.labor >= 0) terrainWorkers.Add(c.labor);
        foreach (var t in s.towns)
        {
            var b = t.buildingState;
            if (b == null) continue;
            Require(b.entries != null && Index(b.exportProduct, 16) && b.exportReserve >= 0 && b.specialistMultiplier >= 1, "building settings");
            var kinds = new HashSet<BuildingKind>();
            foreach (var entry in b.entries)
            {
                Require(entry != null && Enum.IsDefined(typeof(BuildingKind), entry.kind) && kinds.Add(entry.kind) && entry.capacity >= 0 && entry.rate >= 0 && entry.workers != null, "building entry");
                foreach (int i in entry.workers)
                {
                    Require(Index(i, s.units.Count) && buildingWorkers.Add(i) && !terrainWorkers.Contains(i), "building worker reference");
                    var u = s.units[i];
                    Require(!u.naval && u.faction == t.faction && u.cell == t.cell && u.status == UnitStatus.WorkInField && u.ship == -1, "building worker state");
                }
            }
        }
        var passengers = new HashSet<int>();
        for (int i = 0; i < s.units.Count; i++)
        {
            var u = s.units[i];
            if (u.ship >= 0) Require(!u.naval && s.units[u.ship].naval, "transport reference");
            if (!u.naval) continue;
            if (u.passengers != null) foreach (int j in u.passengers)
                Require(Index(j, s.units.Count) && !s.units[j].naval && passengers.Add(j) && s.units[j].ship == i, "passenger reference");
            if (u.cargo != null) foreach (var c in u.cargo) Require(c != null && Index(c.ProductID, s.stocks.Length), "cargo");
        }
        var ships = new HashSet<int>();
        foreach (int i in s.ships) Require(Index(i, s.units.Count) && s.units[i].naval && ships.Add(i), "Europe ship");
        foreach (var t in s.toEurope) Require(t != null && Index(t.unit, s.units.Count) && s.units[t.unit].naval && ships.Add(t.unit) && t.turns > 0, "outbound ship");
        foreach (var t in s.fromEurope) Require(t != null && Index(t.unit, s.units.Count) && s.units[t.unit].naval && ships.Add(t.unit) && t.turns > 0, "returning ship");
        foreach (int i in s.immigrants) Require(Index(i, s.units.Count) && !s.units[i].naval, "immigrant");
    }
}
