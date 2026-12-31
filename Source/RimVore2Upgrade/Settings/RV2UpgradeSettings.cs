using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RimVore2Upgrade
{
    public class RV2UpgradeSettings : ModSettings
    {
        public float upgradePointMultiplier = 1f;
        public float humanoidMultiplier = 3f;
        public float potentialMultiplier = 1f;
        public float potentialUnlockCost = 2f;

        /// <summary>
        /// When RV2World spawns a pawn with prior fatal-prey count N, grant
        /// N × (BodySize 1 humanoid reward) × this factor.
        /// Default 0.5 = “partial” history points.
        /// </summary>
        public float priorFatalPointFactor = 0.5f;

        /// <summary>
        /// Fraction of prey's upgrade/potential points gained when fatally digesting them.
        /// Default 0.2.
        /// </summary>
        public float preyPointsAbsorbFactor = 0.2f;

        public List<string> extraHumanoidRaceDefNames = new List<string>();

        public override void ExposeData()
        {
            Scribe_Values.Look(ref upgradePointMultiplier, "upgradePointMultiplier", 1f);
            Scribe_Values.Look(ref humanoidMultiplier, "humanoidMultiplier", 3f);
            Scribe_Values.Look(ref potentialMultiplier, "potentialMultiplier", 1f);
            Scribe_Values.Look(ref potentialUnlockCost, "potentialUnlockCost", 2f);
            Scribe_Values.Look(ref priorFatalPointFactor, "priorFatalPointFactor", 0.5f);
            Scribe_Values.Look(ref preyPointsAbsorbFactor, "preyPointsAbsorbFactor", 0.2f);
            Scribe_Collections.Look(ref extraHumanoidRaceDefNames, "extraHumanoidRaceDefNames", LookMode.Value);
            if (extraHumanoidRaceDefNames == null)
                extraHumanoidRaceDefNames = new List<string>();
        }

        private string bufferExtraRaces;

        public void DoWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label("RV2Upgrade_UpgradePointMultiplier".Translate() + ": " + upgradePointMultiplier.ToString("F2"));
            upgradePointMultiplier = listing.Slider(upgradePointMultiplier, 0f, 10f);

            listing.GapLine();
            listing.Label("RV2Upgrade_HumanoidMultiplier".Translate() + ": " + humanoidMultiplier.ToString("F2"));
            humanoidMultiplier = listing.Slider(humanoidMultiplier, 0f, 20f);

            listing.GapLine();
            listing.Label("RV2Upgrade_PotentialMultiplier".Translate() + ": " + potentialMultiplier.ToString("F2"));
            potentialMultiplier = listing.Slider(potentialMultiplier, 0f, 10f);

            listing.GapLine();
            listing.Label("RV2Upgrade_PotentialUnlockCost".Translate() + ": " + potentialUnlockCost.ToString("F0"));
            potentialUnlockCost = Mathf.Round(listing.Slider(potentialUnlockCost, 0f, 20f));

            listing.GapLine();
            listing.Label("RV2Upgrade_PriorFatalFactor".Translate() + ": " + priorFatalPointFactor.ToString("F2"));
            listing.Label("RV2Upgrade_PriorFatalFactorHint".Translate());
            priorFatalPointFactor = listing.Slider(priorFatalPointFactor, 0f, 2f);

            listing.GapLine();
            listing.Label("RV2Upgrade_PreyAbsorbFactor".Translate() + ": " + preyPointsAbsorbFactor.ToString("F2"));
            listing.Label("RV2Upgrade_PreyAbsorbFactorHint".Translate());
            preyPointsAbsorbFactor = listing.Slider(preyPointsAbsorbFactor, 0f, 2f);

            listing.GapLine();
            listing.Label("RV2Upgrade_ExtraHumanoidRaces".Translate());
            listing.Label("RV2Upgrade_ExtraHumanoidRacesHint".Translate());
            if (bufferExtraRaces == null)
                bufferExtraRaces = string.Join(",", extraHumanoidRaceDefNames);
            bufferExtraRaces = listing.TextEntry(bufferExtraRaces, 3);
            if (listing.ButtonText("RV2Upgrade_ApplyRaceList".Translate()))
            {
                extraHumanoidRaceDefNames.Clear();
                foreach (string part in bufferExtraRaces.Split(new[] { ',', '\n', '\r', ';' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    string trimmed = part.Trim();
                    if (!trimmed.NullOrEmpty() && !extraHumanoidRaceDefNames.Contains(trimmed))
                        extraHumanoidRaceDefNames.Add(trimmed);
                }
            }

            listing.Gap();
            listing.Label("RV2Upgrade_FormulaHelp".Translate());

            listing.End();
        }
    }
}
