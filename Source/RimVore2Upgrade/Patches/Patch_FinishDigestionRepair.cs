using System;
using System.Reflection;
using HarmonyLib;
using RimVore2;
using Verse;

namespace RimVore2Upgrade
{
    /// <summary>
    /// After RV2 finishes digesting equipment, fully repair apparel/weapons and clear corpse-taint
    /// if the predator has the Repair Gland specialty.
    /// </summary>
    [HarmonyPatch]
    public static class Patch_VoreContainer_FinishDigestion
    {
        static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(VoreContainer), nameof(VoreContainer.FinishDigestion));
        }

        public static void Postfix(VoreContainer __instance, Pawn prey)
        {
            try
            {
                FieldInfo predField = AccessTools.Field(typeof(VoreContainer), "predator");
                Pawn predator = predField?.GetValue(__instance) as Pawn;
                SpecialtyUtility.TryRepairEquipmentAfterDigest(predator, __instance);
            }
            catch (Exception e)
            {
                Log.Error($"[RV2-Upgrade] Repair gland post-digest error: {e}");
            }
        }
    }
}
