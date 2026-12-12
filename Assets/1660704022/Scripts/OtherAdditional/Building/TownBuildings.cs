using System;
using System.Collections.Generic;
using UnityEngine;

public enum BuildingKind { Armory, Blacksmith, Carpenter, Church, Dock, FurTrader, PrintingPress, RumDistiller, Schoolhouse, Stable, Tobacconist, TownHall, Warehouse, Weaver, Stockade, CustomHouse }

[Serializable]
public class BuildingWork
{
    public BuildingKind kind;
    public int capacity = 3;
    public int rate = 3;
    public bool enabled = true;
    public List<LandUnit> workers = new List<LandUnit>();
}

public class TownBuildings : MonoBehaviour
{
    public List<BuildingWork> buildings = new List<BuildingWork>();
    public int constructionPoints, educationPoints, storagePoints, defensePoints;
    public int exportProduct = 9;
    public int exportReserve = 10;
    public bool autoExport;
    public static TownBuildings For(Town town)
    {
        var system = town.GetComponent<TownBuildings>();
        return system != null ? system : town.gameObject.AddComponent<TownBuildings>();
    }
    public BuildingWork Get(BuildingKind kind)
    {
        var b = buildings.Find(x => x.kind == kind);
        if (b == null) { b = new BuildingWork { kind = kind }; buildings.Add(b); }
        return b;
    }
    public void Clean(BuildingWork b)
    {
        var town = GetComponent<Town>();
        b.workers.RemoveAll(u => u == null || u.CurHex != town.CurHex || u.Faction != town.Faction || u.UnitStatus != UnitStatus.WorkInField || GameManager.instance.IsPendingDeath(u));
    }
    public void Remove(LandUnit unit)
    {
        foreach (var b in buildings) b.workers.Remove(unit);
    }
    public bool Contains(LandUnit unit)
    {
        foreach (var b in buildings) if (b.workers.Contains(unit)) return true;
        return false;
    }
    public void Produce()
    {
        var town = GetComponent<Town>();
        var w = town.Warehouse;
        town.CrossNum = 0; town.BellNum = 0;
        storagePoints = 0; defensePoints = 0;
        foreach (BuildingKind kind in Enum.GetValues(typeof(BuildingKind)))
        {
            var b = Get(kind); Clean(b);
            if (!b.enabled) continue;
            int n = Mathf.Min(b.workers.Count, Mathf.Max(0, b.capacity)) * Mathf.Max(0, b.rate);
            if (n == 0) continue;
            switch (kind)
            {
                case BuildingKind.Armory: Convert(w, 14, 15, n); break;
                case BuildingKind.Blacksmith: Convert(w, 6, 14, n); break;
                case BuildingKind.Carpenter: constructionPoints += Take(w, 5, n); break;
                case BuildingKind.Church: town.CrossNum += n; break;
                case BuildingKind.Dock: w[0] += n; break;
                case BuildingKind.FurTrader: Convert(w, 4, 12, n); break;
                case BuildingKind.PrintingPress: town.BellNum += n; break;
                case BuildingKind.RumDistiller: Convert(w, 1, 9, n); break;
                case BuildingKind.Schoolhouse: educationPoints += n; break;
                case BuildingKind.Stable: Convert(w, 0, 8, n); break;
                case BuildingKind.Tobacconist: Convert(w, 2, 10, n); break;
                case BuildingKind.TownHall: town.BellNum += n; break;
                case BuildingKind.Warehouse: storagePoints += n; break;
                case BuildingKind.Weaver: Convert(w, 3, 11, n); break;
                case BuildingKind.Stockade: defensePoints += n; break;
                case BuildingKind.CustomHouse:
                    if (autoExport && exportProduct >= 0 && exportProduct < w.Length && EuropeManager.instance != null && EuropeManager.instance.EuropeStocks != null && exportProduct < EuropeManager.instance.EuropeStocks.Length)
                    {
                        int sold = Mathf.Min(n, Mathf.Max(0, w[exportProduct] - Mathf.Max(0, exportReserve)));
                        w[exportProduct] -= sold;
                        town.Faction.Money += sold * EuropeManager.instance.EuropeStocks[exportProduct].BidPrice;
                    }
                    break;
            }
        }
    }
    static int Take(int[] w, int id, int n) { int used = Mathf.Min(Mathf.Max(0, w[id]), n); w[id] -= used; return used; }
    static void Convert(int[] w, int input, int output, int n) { w[output] += Take(w, input, n); }
}
