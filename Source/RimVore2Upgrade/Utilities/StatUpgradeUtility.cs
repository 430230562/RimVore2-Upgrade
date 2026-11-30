using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    public static class StatUpgradeUtility
    {
        public static IEnumerable<StatUpgradeDef> AllDefs =>
            DefDatabase<StatUpgradeDef>.AllDefsListForReading;

        public static float GetOffset(Pawn pawn, StatDef stat)
        {
            if (pawn == null || stat == null) return 0f;
            var data = UpgradeGameComponent.Active?.TryGet(pawn);
            if (data?.statUpgradeLevels == null || data.statUpgradeLevels.Count == 0)
                return 0f;

            float total = 0f;
            foreach (var kv in data.statUpgradeLevels)
            {
                if (kv.Value <= 0) continue;
                StatUpgradeDef def = DefDatabase<StatUpgradeDef>.GetNamedSilentFail(kv.Key);
                if (def?.stat != stat) continue;
                total += def.OffsetAtLevel(kv.Value);
            }
            return total;
        }

        public static bool TryBuyLevel(Pawn pawn, StatUpgradeDef def, out string reason)
        {
            reason = null;
            if (pawn == null || def == null)
            {
                reason = "null";
                return false;
            }

            var data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            if (data == null)
            {
                reason = "RV2Upgrade_NoData".Translate();
                return false;
            }

            int cur = data.GetStatLevel(def);
            if (cur >= def.maxLevel)
            {
                reason = "RV2Upgrade_StatMaxLevel".Translate(def.label, def.maxLevel);
                return false;
            }

            float upCost = def.upgradePointCostPerLevel;
            float potCost = def.potentialPointCostPerLevel;
            if (data.upgradePoints < upCost || data.potential < potCost)
            {
                reason = "RV2Upgrade_LevelNotEnough".Translate(
                    data.upgradePoints.ToString("F1"), data.potential.ToString("F1"),
                    upCost.ToString("F1"), potCost.ToString("F1"));
                return false;
            }

            data.upgradePoints -= upCost;
            data.potential -= potCost;
            data.SetStatLevel(def, cur + 1);
            EnsureHediff(pawn);

            Messages.Message(
                "RV2Upgrade_StatPurchased".Translate(
                    pawn.LabelShort, def.label, (cur + 1).ToString(),
                    upCost.ToString("F0"), potCost.ToString("F0")),
                pawn, MessageTypeDefOf.PositiveEvent, historical: false);
            return true;
        }

        public static void EnsureHediff(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return;
            HediffDef hDef = DefDatabase<HediffDef>.GetNamedSilentFail("RV2Upgrade_StatBoosts");
            if (hDef == null) return;
            if (!pawn.health.hediffSet.HasHediff(hDef))
                pawn.health.AddHediff(hDef);
        }
    }
}
