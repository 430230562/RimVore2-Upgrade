using HarmonyLib;
using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    [HarmonyPatch(typeof(Need_Food), "get_MaxLevel")]
    public static class Patch_Need_Food_MaxLevel
    {
        public static void Postfix(Need_Food __instance, ref float __result)
        {
            Pawn pawn = __instance.pawn;
            if (pawn == null) return;
            float factor = SpecialtyUtility.FoodMaxFactor(pawn);
            if (factor > 1.001f)
                __result *= factor;
        }
    }
}
