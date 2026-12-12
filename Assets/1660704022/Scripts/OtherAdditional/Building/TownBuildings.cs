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
    [Range(0, 15)] public int exportProduct = 9;
    [Min(0)] public int exportReserve = 10;
    public bool autoExport = true;
    [Min(1)] public int specialistMultiplier = 2;
    public static TownBuildings For(Town town)
    {
        var system = town.GetComponent<TownBuildings>();
        return system != null ? system : town.gameObject.AddComponent<TownBuildings>();
    }
    public BuildingWork Get(BuildingKind kind)
    {
        var b = buildings.Find(x => x.kind == kind);
        if (b == null) { b = new BuildingWork { kind = kind, rate = DefaultRate(kind) }; buildings.Add(b); }
        return b;
    }
    public void Clean(BuildingWork b)
    {
        var town = GetComponent<Town>();
        b.workers.RemoveAll(u => u == null || u.CurHex != town.CurHex || u.Faction != town.Faction || u.UnitStatus != UnitStatus.WorkInField || (GameManager.instance != null && GameManager.instance.IsPendingDeath(u)));
    }
    public void Remove(LandUnit unit) { foreach (var b in buildings) b.workers.Remove(unit); }
    public bool Contains(LandUnit unit) { foreach (var b in buildings) if (b.workers.Contains(unit)) return true; return false; }
    public static int DefaultRate(BuildingKind k)
    {
        switch (k)
        {
            case BuildingKind.Armory: case BuildingKind.Stable: case BuildingKind.Stockade: case BuildingKind.Church: return 1;
            case BuildingKind.Carpenter: case BuildingKind.FurTrader: return 2;
            case BuildingKind.PrintingPress: case BuildingKind.Schoolhouse: case BuildingKind.TownHall: case BuildingKind.Warehouse: return 10;
            default: return 3;
        }
    }
    public static bool IsSpecialist(BuildingKind k, LandUnitType t)
    {
        switch (k)
        {
            case BuildingKind.Armory: return t == LandUnitType.Gunsmiths;
            case BuildingKind.Blacksmith: return t == LandUnitType.Blacksmiths;
            case BuildingKind.Carpenter: return t == LandUnitType.Carpenters;
            case BuildingKind.Church: return t == LandUnitType.FirebrandPreachers || t == LandUnitType.Missionaries;
            case BuildingKind.Dock: return t == LandUnitType.Fishermen;
            case BuildingKind.FurTrader: return t == LandUnitType.FurTraders;
            case BuildingKind.PrintingPress: case BuildingKind.TownHall: return t == LandUnitType.Statesmen;
            case BuildingKind.RumDistiller: return t == LandUnitType.RumDistillers;
            case BuildingKind.Stable: return t == LandUnitType.Ranchers;
            case BuildingKind.Tobacconist: return t == LandUnitType.Tobacconists;
            case BuildingKind.Weaver: return t == LandUnitType.CottonWeavers;
            case BuildingKind.Stockade: return t == LandUnitType.Gunsmiths;
            case BuildingKind.Schoolhouse: return t == LandUnitType.Statesmen;
            case BuildingKind.Warehouse: return t == LandUnitType.Carpenters;
            default: return false;
        }
    }
    public int EffectiveWorkers(BuildingKind kind)
    {
        var b = Get(kind); Clean(b);
        if (!b.enabled) return 0;
        int n = 0;
        for (int i = 0; i < Mathf.Min(b.workers.Count, Mathf.Max(0, b.capacity)); i++)
            n += IsSpecialist(kind, b.workers[i].LandUnitType) ? Mathf.Max(1, specialistMultiplier) : 1;
        return n;
    }
    public int Bonus(BuildingKind kind) { return EffectiveWorkers(kind) * Mathf.Max(0, Get(kind).rate); }
    private bool IsPlayerTown => GameManager.instance != null && GetComponent<Town>().Faction == GameManager.instance.PlayerFaction;
    public void Produce()
    {
        var town = GetComponent<Town>(); var w = town.Warehouse;
        if (w == null || w.Length < 16) return;
        int terrain = Bonus(BuildingKind.TownHall);
        for (int i = 0; i < 16; i++) w[i] += Mathf.RoundToInt(Mathf.Max(0, town.TotalYieldThisTurn[i]) * terrain / 100f);
        int foodBonus = Bonus(BuildingKind.Church) + Bonus(BuildingKind.Dock);
        w[0] += foodBonus;
        if (IsPlayerTown && foodBonus > 0) AudioManager.Instance?.PlaySFX("Production_Complete");
        Recipe(BuildingKind.Blacksmith, 14, 1, 6, 1);
        Recipe(BuildingKind.Carpenter, 13, 2, 5, 3);
        Recipe(BuildingKind.FurTrader, 12, 2, 4, 3);
        Recipe(BuildingKind.RumDistiller, 9, 1, 1, 1);
        Recipe(BuildingKind.Tobacconist, 10, 1, 2, 1);
        Recipe(BuildingKind.Weaver, 11, 1, 3, 1);
        Recipe(BuildingKind.Stable, 8, 1, 0, 4);
        Recipe(BuildingKind.Armory, 15, 1, 14, 2, 5, 1);
        Recipe(BuildingKind.Stockade, 15, 1, 5, 2, 14, 1);
        if (!autoExport || exportProduct < 0 || exportProduct >= 16 || EuropeManager.instance == null || EuropeManager.instance.EuropeStocks == null || exportProduct >= EuropeManager.instance.EuropeStocks.Length) return;
        var stock = EuropeManager.instance.EuropeStocks[exportProduct];
        if (stock == null || stock.BidPrice <= 0) return;
        int sold = Mathf.Min(Bonus(BuildingKind.CustomHouse), Mathf.Max(0, w[exportProduct] - Mathf.Max(0, exportReserve)));
        if (sold <= 0) return;
        int priceBonus = (exportProduct == 13 ? Bonus(BuildingKind.PrintingPress) : 0) + NationalTraits.TradePercent(town.Faction);
        int moneyBefore = town.Faction.Money;
        town.Faction.Money += Mathf.FloorToInt(sold * stock.BidPrice * (1f + priceBonus / 100f));
        if (GameManager.instance != null && town.Faction == GameManager.instance.PlayerFaction) AudioManager.Instance?.PlaySFX("Trade_AutoExport");
        if (IsPlayerTown && town.Faction.Money > moneyBefore) AudioManager.Instance?.PlaySFX("Trade_GoldGain");
        w[exportProduct] -= sold;
        stock.Quantity += sold;
        EuropeManager.instance.UpdateEuropePrice(exportProduct);
    }
    void Recipe(BuildingKind kind, int output, int perBatch, int input, int amount, int input2 = -1, int amount2 = 0)
    {
        var w = GetComponent<Town>().Warehouse;
        int batches = Bonus(kind) / perBatch;
        int requestedBatches = batches;
        int discount = Mathf.Clamp(Bonus(BuildingKind.Warehouse), 0, 90);
        int school = Bonus(BuildingKind.Schoolhouse) + NationalTraits.ProductionPercent(GetComponent<Town>().Faction);
        while (batches > 0)
        {
            int cost = Mathf.CeilToInt(batches * amount * (100 - discount) / 100f);
            int cost2 = Mathf.CeilToInt(batches * amount2 * (100 - discount) / 100f);
            if (w[input] >= cost && (input2 < 0 || w[input2] >= cost2))
            {
                w[input] -= cost;
                if (input2 >= 0) w[input2] -= cost2;
                w[output] += Mathf.RoundToInt(batches * perBatch * (1f + school / 100f));
                if (IsPlayerTown)
                {
                    AudioManager.Instance?.PlaySFX("Production_Complete");
                    if (batches < requestedBatches) AudioManager.Instance?.PlaySFX("Production_NoResource");
                }
                return;
            }
            batches--;
        }
        if (IsPlayerTown && requestedBatches > 0) AudioManager.Instance?.PlaySFX("Production_NoResource");
    }
}
