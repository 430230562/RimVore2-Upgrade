using RimVore2;
using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    public static class UpgradePointUtility
    {
        public static bool IsExcludedGoal(VoreGoalDef goal)
        {
            if (goal == null) return true;
            if (goal.defName == "Reform") return true;
            return false;
        }

        public static bool ShouldGrantPoints(VoreGoalDef goal)
        {
            if (goal == null) return false;
            if (!goal.IsLethal) return false;
            if (IsExcludedGoal(goal)) return false;
            return true;
        }

        public static void TryGrantFromFatalGoal(Pawn predator, Pawn prey, VoreGoalDef goal)
        {
            if (predator == null || prey == null) return;
            if (!ShouldGrantPoints(goal)) return;

            var comp = UpgradeGameComponent.Active;
            if (comp == null)
            {
                Log.Warning("[RV2-Upgrade] UpgradeGameComponent missing – cannot grant points.");
                return;
            }

            var settings = RV2UpgradeMod.Settings;
            float bodySize = prey.BodySize;
            float upMult = settings.upgradePointMultiplier;
            float humMult = settings.humanoidMultiplier;
            float potMult = settings.potentialMultiplier;

            float upgradeGain;
            float potentialGain = 0f;

            if (HumanoidUtility.IsHumanoid(prey))
            {
                upgradeGain = bodySize * upMult * humMult;
                potentialGain = potMult;
            }
            else
            {
                upgradeGain = bodySize * upMult;
            }

            var data = comp.GetOrCreate(predator);
            data.AddUpgradePoints(upgradeGain);
            if (potentialGain > 0f)
                data.AddPotential(potentialGain);

            // Absorb a fraction of the prey's existing upgrade / potential points
            float absorbUp = 0f;
            float absorbPot = 0f;
            float absorbFactor = settings.preyPointsAbsorbFactor;
            if (absorbFactor > 0f)
            {
                var preyData = comp.TryGet(prey);
                if (preyData != null)
                {
                    if (preyData.upgradePoints > 0f)
                    {
                        absorbUp = preyData.upgradePoints * absorbFactor;
                        data.AddUpgradePoints(absorbUp);
                    }
                    if (preyData.potential > 0f)
                    {
                        absorbPot = preyData.potential * absorbFactor;
                        data.AddPotential(absorbPot);
                    }
                }
            }

            float totalUp = upgradeGain + absorbUp;
            float totalPot = potentialGain + absorbPot;

            if (Prefs.DevMode)
            {
                Log.Message($"[RV2-Upgrade] {predator.LabelShort} gained {totalUp:F2} upgrade pts" +
                            (totalPot > 0f ? $" + {totalPot:F2} potential" : "") +
                            $" from fatal goal {goal.defName} on {prey.LabelShort}" +
                            $" (base={upgradeGain:F2}/{potentialGain:F2}, absorb={absorbUp:F2}/{absorbPot:F2}, factor={absorbFactor:F2})");
            }

            SpecialtyUtility.TryExtractOnFatalDigest(predator, prey, goal);

            if (predator.Faction == Faction.OfPlayer)
            {
                string msg;
                if (absorbUp > 0.01f || absorbPot > 0.01f)
                {
                    msg = "RV2Upgrade_GainedPointsWithAbsorb".Translate(
                        predator.LabelShort,
                        totalUp.ToString("F1"),
                        totalPot.ToString("F1"),
                        absorbUp.ToString("F1"),
                        absorbPot.ToString("F1"));
                }
                else
                {
                    msg = "RV2Upgrade_GainedPoints".Translate(
                        predator.LabelShort,
                        totalUp.ToString("F1"),
                        totalPot.ToString("F1"));
                }
                Messages.Message(msg, predator, MessageTypeDefOf.PositiveEvent, historical: false);
            }
        }
    }
}
