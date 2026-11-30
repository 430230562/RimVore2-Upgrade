using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    public class Hediff_UpgradeStatBoosts : Hediff
    {
        public override bool Visible => false;

        public override float GetStatOffset(StatDef stat)
        {
            float offset = StatUpgradeUtility.GetOffset(pawn, stat);

            if (stat == StatDefOf.IncomingDamageFactor)
                offset += ImpactMitigationUtility.GetIncomingDamageOffset(pawn);

            return offset;
        }

        public override string TipStringExtra
        {
            get
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                var data = UpgradeGameComponent.Active?.TryGet(pawn);

                if (data?.statUpgradeLevels != null)
                {
                    foreach (var kv in data.statUpgradeLevels)
                    {
                        if (kv.Value <= 0) continue;
                        StatUpgradeDef def = DefDatabase<StatUpgradeDef>.GetNamedSilentFail(kv.Key);
                        if (def == null) continue;
                        sb.AppendLine($"{def.label}: +{def.OffsetAtLevel(kv.Value):0.###} (Lv {kv.Value})");
                    }
                }

                if (data != null && data.impactMitigationLevel > 0)
                {
                    float off = ImpactMitigationUtility.GetIncomingDamageOffset(pawn);
                    sb.AppendLine("RV2Upgrade_ImpactTip".Translate(
                        data.impactMitigationLevel.ToString(),
                        (ImpactMitigationUtility.FactorForLevel(data.impactMitigationLevel) * 100f).ToString("F0"),
                        off.ToString("P1")));
                }

                string s = sb.ToString().TrimEnd();
                return s.NullOrEmpty() ? null : s;
            }
        }
    }
}
