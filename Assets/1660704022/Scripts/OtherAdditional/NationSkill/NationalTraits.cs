using UnityEngine;

public static class NationalTraits
{
    public static int RecruitCost(Faction f, int cost) => Mathf.Max(1, Mathf.CeilToInt(cost * (Has(f, Nation.England) ? 0.75f : 1f)));
    public static int TerrainPercent(Faction f) => Has(f, Nation.France) ? 20 : 0;
    public static int ProductionPercent(Faction f) => Has(f, Nation.Spain) ? 20 : 0;
    public static int TradePercent(Faction f) => Has(f, Nation.Netherland) ? 20 : 0;
    public static int NavalMovement(Faction f) => Has(f, Nation.Portugal) ? 1 : 0;
    public static int LandMovement(Faction f) => Has(f, Nation.Portugal) ? 1 : 0;
    private static bool Has(Faction f, Nation n) => f != null && f.Nation == n;
    public static string Description(int index)
    {
        switch ((Nation)index)
        {
            case Nation.England: return "Colonial Expansion\nTown recruitment costs 25% less Food.";
            case Nation.France: return "Agricultural Prosperity\nTerrain production +20%.";
            case Nation.Spain: return "Industrial Prosperity\nProcessed goods output +20%.";
            case Nation.Netherland: return "Merchant Empire\nGoods sale revenue +20%.";
            case Nation.Portugal: return "Expeditionary Mobility\nAll land and naval units gain +1 Movement Point per turn.";
            default: return "";
        }
    }
}
