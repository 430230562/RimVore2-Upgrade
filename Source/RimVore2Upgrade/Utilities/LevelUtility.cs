using System.Collections.Generic;
using System.Linq;
using RimVore2;
using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    public static class LevelUtility
    {
        /// <summary>Downgrade / remove always costs this many upgrade points (design default = 1).</summary>
        public const float RemoveOrDowngradeUpgradeCost = 1f;

        public static IEnumerable<LevelPoolDef> AllPools =>
            DefDatabase<LevelPoolDef>.AllDefsListForReading;

        public static bool TryGetData(Pawn pawn, out UpgradePawnData data)
        {
            data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            return data != null;
        }

        public static bool CanPay(UpgradePawnData data, float upCost, float potCost)
        {
            if (data == null) return false;
            return data.upgradePoints >= upCost && data.potential >= potCost;
        }

        public static void Pay(UpgradePawnData data, float upCost, float potCost)
        {
            data.upgradePoints -= upCost;
            data.potential -= potCost;
            if (data.upgradePoints < 0f) data.upgradePoints = 0f;
            if (data.potential < 0f) data.potential = 0f;
        }

        public static void Refund(UpgradePawnData data, float upCost, float potCost)
        {
            data.upgradePoints += upCost;
            data.potential += potCost;
        }

        // ---------- Parallel ----------
        /// <summary>Switch to any level in the pool. Cost = target level costs.</summary>
        public static bool TrySetParallel(Pawn pawn, LevelPoolDef pool, int targetIndex, out string reason)
        {
            reason = null;
            if (!Validate(pawn, pool, targetIndex, out QuirkManager qm, out UpgradePawnData data, out reason))
                return false;

            LevelEntry target = pool.EntryAt(targetIndex);
            int current = pool.CurrentIndex(pawn);
            if (current == targetIndex)
            {
                reason = "RV2Upgrade_LevelAlreadyActive".Translate(target.Label);
                return false;
            }

            float up = target.upgradePointCost;
            float pot = target.potentialPointCost;
            if (!CanPay(data, up, pot))
            {
                reason = NotEnough(data, up, pot);
                return false;
            }

            Pay(data, up, pot);
            // Remove all other pool quirks, then add target
            if (!ReplaceExclusive(qm, pool, targetIndex, out reason))
            {
                Refund(data, up, pot);
                return false;
            }

            NotifySuccess(pawn, pool, target, up, pot);
            return true;
        }

        // ---------- Additive ----------
        public static bool TryAddAdditive(Pawn pawn, LevelPoolDef pool, int targetIndex, out string reason)
        {
            reason = null;
            if (!Validate(pawn, pool, targetIndex, out QuirkManager qm, out UpgradePawnData data, out reason))
                return false;

            LevelEntry target = pool.EntryAt(targetIndex);
            if (qm.HasQuirk(target.quirk))
            {
                reason = "RV2Upgrade_LevelAlreadyActive".Translate(target.Label);
                return false;
            }

            float up = target.upgradePointCost;
            float pot = target.potentialPointCost;
            if (!CanPay(data, up, pot))
            {
                reason = NotEnough(data, up, pot);
                return false;
            }

            Pay(data, up, pot);
            if (!qm.TryPostInitAddQuirk(target.quirk, out reason))
            {
                Refund(data, up, pot);
                return false;
            }

            NotifySuccess(pawn, pool, target, up, pot);
            return true;
        }

        public static bool TryRemoveAdditive(Pawn pawn, LevelPoolDef pool, int targetIndex, out string reason)
        {
            reason = null;
            if (!Validate(pawn, pool, targetIndex, out QuirkManager qm, out UpgradePawnData data, out reason))
                return false;

            LevelEntry target = pool.EntryAt(targetIndex);
            if (!qm.HasQuirk(target.quirk))
            {
                reason = "RV2Upgrade_LevelNotOwned".Translate(target.Label);
                return false;
            }

            float up = RemoveOrDowngradeUpgradeCost;
            if (!CanPay(data, up, 0f))
            {
                reason = NotEnough(data, up, 0f);
                return false;
            }

            Pay(data, up, 0f);
            qm.RemovePersistentQuirk(target.quirk);
            Messages.Message(
                "RV2Upgrade_LevelRemoved".Translate(pawn.LabelShort, target.Label, up.ToString("F0")),
                pawn, MessageTypeDefOf.NeutralEvent, historical: false);
            return true;
        }

        // ---------- Graded ----------
        public static bool TrySetGraded(Pawn pawn, LevelPoolDef pool, int targetIndex, out string reason)
        {
            reason = null;
            if (!Validate(pawn, pool, targetIndex, out QuirkManager qm, out UpgradePawnData data, out reason))
                return false;

            int current = pool.CurrentIndex(pawn);
            // If none, allow acquiring the lowest (index 0) only, or any if we treat -1 as free entry to adjacent of 0?
            // Rule: with no level, only index 0 is reachable (as "upgrade from none").
            if (current < 0)
            {
                if (targetIndex != 0)
                {
                    reason = "RV2Upgrade_LevelGradedMustStartLowest".Translate();
                    return false;
                }
            }
            else if (System.Math.Abs(targetIndex - current) != 1)
            {
                reason = "RV2Upgrade_LevelGradedAdjacentOnly".Translate();
                return false;
            }

            LevelEntry target = pool.EntryAt(targetIndex);
            bool isUpgrade = current < 0 || targetIndex > current;
            float up, pot;
            if (isUpgrade)
            {
                up = target.upgradePointCost;
                pot = target.potentialPointCost;
            }
            else
            {
                up = RemoveOrDowngradeUpgradeCost;
                pot = 0f;
            }

            if (!CanPay(data, up, pot))
            {
                reason = NotEnough(data, up, pot);
                return false;
            }

            Pay(data, up, pot);
            if (!ReplaceExclusive(qm, pool, targetIndex, out reason))
            {
                Refund(data, up, pot);
                return false;
            }

            NotifySuccess(pawn, pool, target, up, pot);
            return true;
        }

        // ---------- dispatch ----------
        public static bool TryApply(Pawn pawn, LevelPoolDef pool, int targetIndex, out string reason)
        {
            switch (pool.poolType)
            {
                case LevelPoolType.Parallel:
                    return TrySetParallel(pawn, pool, targetIndex, out reason);
                case LevelPoolType.Additive:
                    return TryAddAdditive(pawn, pool, targetIndex, out reason);
                case LevelPoolType.Graded:
                    return TrySetGraded(pawn, pool, targetIndex, out reason);
                default:
                    reason = "unknown poolType";
                    return false;
            }
        }

        // ---------- helpers ----------
        static bool Validate(Pawn pawn, LevelPoolDef pool, int targetIndex,
            out QuirkManager qm, out UpgradePawnData data, out string reason)
        {
            qm = null;
            data = null;
            reason = null;
            if (pawn == null || pool == null)
            {
                reason = "null";
                return false;
            }
            if (pool.EntryAt(targetIndex) == null)
            {
                reason = "invalid level index";
                return false;
            }
            qm = pawn.QuirkManager(true);
            if (qm == null)
            {
                reason = "RV2Upgrade_NoQuirkManager".Translate();
                return false;
            }
            if (!TryGetData(pawn, out data))
            {
                reason = "RV2Upgrade_NoData".Translate();
                return false;
            }
            return true;
        }

        /// <summary>Remove every quirk in the pool from the pawn, then add the target.</summary>
        static bool ReplaceExclusive(QuirkManager qm, LevelPoolDef pool, int targetIndex, out string reason)
        {
            reason = null;
            LevelEntry target = pool.EntryAt(targetIndex);
            foreach (var lv in pool.levels)
            {
                if (lv?.quirk == null) continue;
                if (qm.HasQuirk(lv.quirk))
                    qm.RemovePersistentQuirk(lv.quirk);
            }
            if (qm.HasQuirk(target.quirk))
                return true;
            if (!qm.TryPostInitAddQuirk(target.quirk, out reason))
                return false;
            return true;
        }

        static string NotEnough(UpgradePawnData data, float up, float pot)
        {
            return "RV2Upgrade_LevelNotEnough".Translate(
                data.upgradePoints.ToString("F1"), data.potential.ToString("F1"),
                up.ToString("F1"), pot.ToString("F1"));
        }

        static void NotifySuccess(Pawn pawn, LevelPoolDef pool, LevelEntry target, float up, float pot)
        {
            Messages.Message(
                "RV2Upgrade_LevelChanged".Translate(
                    pawn.LabelShort, pool.DisplayLabel, target.Label,
                    up.ToString("F0"), pot.ToString("F0")),
                pawn, MessageTypeDefOf.PositiveEvent, historical: false);
        }
    }
}
