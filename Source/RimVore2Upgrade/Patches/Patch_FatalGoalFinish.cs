using HarmonyLib;
using RimVore2;
using Verse;

namespace RimVore2Upgrade
{
    /// <summary>
    /// Primary hook: PostVoreUtility.ResolveVore → VoreGoalDef.IncrementRecords
    /// Fires when any vore goal fully completes (success path).
    /// We only grant points for lethal goals except Reform.
    /// </summary>
    [HarmonyPatch(typeof(VoreGoalDef), nameof(VoreGoalDef.IncrementRecords))]
    public static class Patch_VoreGoalDef_IncrementRecords
    {
        public static void Postfix(VoreGoalDef __instance, Pawn predator, Pawn prey)
        {
            try
            {
                UpgradePointUtility.TryGrantFromFatalGoal(predator, prey, __instance);
            }
            catch (System.Exception e)
            {
                Log.Error($"[RV2-Upgrade] Error granting upgrade points: {e}");
            }
        }
    }
}
