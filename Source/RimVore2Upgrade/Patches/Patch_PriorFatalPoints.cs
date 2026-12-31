using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimVore2Upgrade
{
    /// <summary>
    /// Soft RV2World integration. Grants prior-fatal points at most once per pawn.
    /// Only runs meaningfully when RV2World is loaded (hediff def exists).
    /// </summary>
    [HarmonyPatch(typeof(PawnGenerator), nameof(PawnGenerator.GeneratePawn), new Type[] { typeof(PawnGenerationRequest) })]
    [HarmonyPriority(Priority.Last)]
    public static class Patch_PawnGenerator_PriorFatalPoints
    {
        private const string CounterDefName = "RV2World_FatalHumanPreyCounter";

        public static void Postfix(Pawn __result)
        {
            try
            {
                // Only when RV2World is present
                if (DefDatabase<HediffDef>.GetNamedSilentFail(CounterDefName) == null)
                    return;

                TryGrantFromPriorFatal(__result);
            }
            catch (Exception e)
            {
                Log.Warning($"[RV2-Upgrade] Prior fatal points grant failed: {e.Message}");
            }
        }

        /// <summary>
        /// Grant at most once per pawn (priorFatalPointsGranted). Safe to call repeatedly.
        /// </summary>
        public static void TryGrantFromPriorFatal(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Destroyed || pawn.health?.hediffSet == null)
                return;

            if (DefDatabase<HediffDef>.GetNamedSilentFail(CounterDefName) == null)
                return;

            var comp = UpgradeGameComponent.Active;
            if (comp == null)
                return;

            var data = comp.GetOrCreate(pawn);
            if (data == null)
                return;

            // Already granted — never again
            if (data.priorFatalPointsGranted)
                return;

            int count = ReadPriorFatalCount(pawn);
            if (count <= 0)
                return;

            // Mark first, then add points (re-entrancy / double Postfix safe)
            data.priorFatalPointsGranted = true;

            var settings = RV2UpgradeMod.Settings;
            float factor = Mathf.Max(0f, settings.priorFatalPointFactor);
            if (factor <= 0f)
                return;

            float upgradeGain = count * settings.upgradePointMultiplier * settings.humanoidMultiplier * factor;
            float potentialGain = count * settings.potentialMultiplier * factor;

            if (upgradeGain > 0f)
                data.AddUpgradePoints(upgradeGain);
            if (potentialGain > 0f)
                data.AddPotential(potentialGain);

            if (Prefs.DevMode)
            {
                Log.Message(
                    $"[RV2-Upgrade] Prior fatal ×{count} → {pawn.LabelShort}: " +
                    $"+{upgradeGain:F2} UP, +{potentialGain:F2} pot (once)");
            }
        }

        static int ReadPriorFatalCount(Pawn pawn)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(CounterDefName);
            if (def == null)
                return 0;

            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff == null)
                return 0;

            FieldInfo field = AccessTools.Field(hediff.GetType(), "fatalHumanPreyCount");
            if (field != null && field.FieldType == typeof(int))
                return Math.Max(0, (int)field.GetValue(hediff));

            return Math.Max(0, Mathf.RoundToInt(hediff.Severity));
        }
    }
}
