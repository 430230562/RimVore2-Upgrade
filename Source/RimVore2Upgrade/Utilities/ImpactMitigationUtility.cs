using RimVore2;
using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    /// <summary>
    /// 冲击缓解：承伤系数减免 =
    ///   (当前猎物 BodySize 之和 / 捕食者 BodySize) × 等级系数
    /// 等级 1/2/3 → 8% / 10% / 12%，升到该级花费潜力 3 / 5 / 7
    /// </summary>
    public static class ImpactMitigationUtility
    {
        public const int MaxLevel = 3;

        public static readonly float[] PotentialCostToReachLevel = { 0f, 3f, 5f, 7f };
        public static readonly float[] RatioFactorByLevel = { 0f, 0.08f, 0.10f, 0.12f };

        public static float CostForNextLevel(int currentLevel)
        {
            int next = currentLevel + 1;
            if (next < 1 || next > MaxLevel) return float.MaxValue;
            return PotentialCostToReachLevel[next];
        }

        public static float FactorForLevel(int level)
        {
            if (level < 1 || level > MaxLevel) return 0f;
            return RatioFactorByLevel[level];
        }

        public static float TotalPreyBodySize(Pawn predator)
        {
            if (predator == null) return 0f;

            PawnData pd = predator.PawnData(false);
            VoreTracker tracker = pd?.VoreTracker;
            if (tracker?.VoreTrackerRecords == null || tracker.VoreTrackerRecords.Count == 0)
                return 0f;

            float sum = 0f;
            foreach (VoreTrackerRecord record in tracker.VoreTrackerRecords)
            {
                Pawn prey = record?.Prey;
                if (prey == null || prey.Dead) continue;
                sum += prey.BodySize;
            }
            return sum;
        }

        public static float GetIncomingDamageOffset(Pawn predator)
        {
            var data = UpgradeGameComponent.Active?.TryGet(predator);
            if (data == null || data.impactMitigationLevel <= 0) return 0f;

            float predSize = predator.BodySize;
            if (predSize <= 0.01f) predSize = 0.01f;

            float ratio = TotalPreyBodySize(predator) / predSize;
            float reduction = ratio * FactorForLevel(data.impactMitigationLevel);
            if (reduction > 0.75f) reduction = 0.75f;
            return -reduction;
        }

        public static bool TryBuyNextLevel(Pawn pawn, out string reason)
        {
            reason = null;
            var data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            if (data == null)
            {
                reason = "RV2Upgrade_NoData".Translate();
                return false;
            }

            if (data.impactMitigationLevel >= MaxLevel)
            {
                reason = "RV2Upgrade_ImpactMax".Translate();
                return false;
            }

            float cost = CostForNextLevel(data.impactMitigationLevel);
            if (data.potential < cost)
            {
                reason = "RV2Upgrade_NotEnoughPotential".Translate(
                    data.potential.ToString("F1"), cost.ToString("F1"));
                return false;
            }

            data.potential -= cost;
            data.impactMitigationLevel++;
            StatUpgradeUtility.EnsureHediff(pawn);

            Messages.Message(
                "RV2Upgrade_ImpactPurchased".Translate(
                    pawn.LabelShort,
                    data.impactMitigationLevel.ToString(),
                    (FactorForLevel(data.impactMitigationLevel) * 100f).ToString("F0"),
                    cost.ToString("F0")),
                pawn, MessageTypeDefOf.PositiveEvent, historical: false);
            return true;
        }
    }
}
