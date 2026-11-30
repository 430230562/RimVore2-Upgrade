using System.Collections.Generic;
using System.Linq;
using RimVore2;
using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    public static class UnlockUtility
    {
        /// <summary>
        /// Only path/goal enablers: selector must set voreGoal or voreType.
        /// Excludes dietary / race enablers (selector uses raceType, e.g. Mechanoid prey).
        /// </summary>
        public static bool IsPathOrGoalEnabler(QuirkDef q)
        {
            if (q == null || !q.HasComp<QuirkComp_VoreEnabler>())
                return false;

            bool anyGoalOrType = false;
            foreach (QuirkComp_VoreEnabler comp in q.GetComps<QuirkComp_VoreEnabler>())
            {
                if (comp?.selector == null)
                    continue;

                // Race / diet enablers (e.g. DietaryPreference_*_Mechanoids)
                if (comp.selector.raceType != RaceType.Invalid)
                    return false;

                if (comp.selector.voreGoal != null || comp.selector.voreType != null)
                    anyGoalOrType = true;
            }
            return anyGoalOrType;
        }

        public static IEnumerable<QuirkDef> AllPathOrGoalEnablerQuirks()
        {
            return DefDatabase<QuirkDef>.AllDefsListForReading
                .Where(IsPathOrGoalEnabler);
        }

        public static IEnumerable<QuirkDef> MissingEnablersFor(Pawn pawn)
        {
            if (pawn == null) yield break;
            QuirkManager qm = pawn.QuirkManager(false);
            if (qm == null) yield break;

            foreach (QuirkDef def in AllPathOrGoalEnablerQuirks())
            {
                if (qm.HasQuirk(def)) continue;
                yield return def;
            }
        }

        public static float UnlockCost => RV2UpgradeMod.Settings?.potentialUnlockCost ?? 2f;

        public static bool CanAfford(Pawn pawn)
        {
            var data = UpgradeGameComponent.Active?.TryGet(pawn);
            if (data == null) return false;
            return data.potential >= UnlockCost;
        }

        public static bool TryUnlock(Pawn pawn, QuirkDef enabler, out string reason)
        {
            reason = null;
            if (pawn == null || enabler == null)
            {
                reason = "null pawn/enabler";
                return false;
            }

            if (!IsPathOrGoalEnabler(enabler))
            {
                reason = "RV2Upgrade_NotPathGoalEnabler".Translate();
                return false;
            }

            QuirkManager qm = pawn.QuirkManager(true);
            if (qm == null)
            {
                reason = "RV2Upgrade_NoQuirkManager".Translate();
                return false;
            }

            if (qm.HasQuirk(enabler))
            {
                reason = "RV2Upgrade_AlreadyHasEnabler".Translate(enabler.label);
                return false;
            }

            if (!qm.CanPostInitAddQuirk(enabler, out reason))
                return false;

            var data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            if (data == null)
            {
                reason = "RV2Upgrade_NoData".Translate();
                return false;
            }

            float cost = UnlockCost;
            if (data.potential < cost)
            {
                reason = "RV2Upgrade_NotEnoughPotential".Translate(
                    data.potential.ToString("F1"), cost.ToString("F1"));
                return false;
            }

            data.potential -= cost;
            if (!qm.TryPostInitAddQuirk(enabler, out reason))
            {
                data.potential += cost;
                return false;
            }

            reason = null;
            Messages.Message(
                "RV2Upgrade_Unlocked".Translate(pawn.LabelShort, enabler.label, cost.ToString("F0")),
                pawn,
                MessageTypeDefOf.PositiveEvent,
                historical: false);
            return true;
        }
    }
}
