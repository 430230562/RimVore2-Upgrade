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

            if (Prefs.DevMode)
            {
                Log.Message($"[RV2-Upgrade] {predator.LabelShort} gained {upgradeGain:F2} upgrade pts" +
                            (potentialGain > 0f ? $" + {potentialGain:F2} potential" : "") +
                            $" from fatal goal {goal.defName} on {prey.LabelShort} (BodySize={bodySize:F2}, humanoid={HumanoidUtility.IsHumanoid(prey)})");
            }

            if (predator.Faction == Faction.OfPlayer)
            {
                string msg = "RV2Upgrade_GainedPoints".Translate(
                    predator.LabelShort,
                    upgradeGain.ToString("F1"),
                    potentialGain.ToString("F1"));
                Messages.Message(msg, predator, MessageTypeDefOf.PositiveEvent, historical: false);
            }
        }
    }
}
