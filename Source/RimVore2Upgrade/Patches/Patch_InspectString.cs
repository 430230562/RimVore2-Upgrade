using HarmonyLib;
using Verse;

namespace RimVore2Upgrade
{
    /// <summary>
    /// Append upgrade / potential to the inspect pane when a pawn is selected.
    /// </summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetInspectString))]
    public static class Patch_Pawn_GetInspectString
    {
        public static void Postfix(Pawn __instance, ref string __result)
        {
            if (__instance == null) return;

            var data = UpgradeGameComponent.Active?.TryGet(__instance);
            // Only clutter the inspect string if this pawn actually has points
            if (data == null) return;
            if (data.upgradePoints <= 0f && data.potential <= 0f) return;

            string line = "RV2Upgrade_InspectLine".Translate(
                data.upgradePoints.ToString("F1"),
                data.potential.ToString("F1"));

            if (__result.NullOrEmpty())
                __result = line;
            else
                __result = __result.TrimEnd() + "\n" + line;
        }
    }
}
