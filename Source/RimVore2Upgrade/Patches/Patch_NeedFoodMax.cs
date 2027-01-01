using HarmonyLib;
using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    [HarmonyPatch(typeof(Need_Food), "get_MaxLevel")]
    public static class Patch_Need_Food_MaxLevel
    {
        public static void Postfix(Pawn ___pawn, ref float __result)
        {
            if (___pawn == null) return;
            float factor = SpecialtyUtility.FoodMaxFactor(___pawn);
            if (factor > 1.001f)
                __result *= factor;
        }
    }
}
