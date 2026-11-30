using System.Collections.Generic;
using Verse;

namespace RimVore2Upgrade
{
    public class UpgradePawnData : IExposable
    {
        public float upgradePoints;
        public float potential;

        public Dictionary<string, int> statUpgradeLevels = new Dictionary<string, int>();

        /// <summary>冲击缓解等级 0–3</summary>
        public int impactMitigationLevel;

        public void ExposeData()
        {
            Scribe_Values.Look(ref upgradePoints, "upgradePoints", 0f);
            Scribe_Values.Look(ref potential, "potential", 0f);
            Scribe_Collections.Look(ref statUpgradeLevels, "statUpgradeLevels", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref impactMitigationLevel, "impactMitigationLevel", 0);
            if (statUpgradeLevels == null)
                statUpgradeLevels = new Dictionary<string, int>();
            if (impactMitigationLevel < 0) impactMitigationLevel = 0;
            if (impactMitigationLevel > 3) impactMitigationLevel = 3;
        }

        public void AddUpgradePoints(float amount)
        {
            if (amount <= 0f) return;
            upgradePoints += amount;
        }

        public void AddPotential(float amount)
        {
            if (amount <= 0f) return;
            potential += amount;
        }

        public int GetStatLevel(StatUpgradeDef def)
        {
            if (def == null || statUpgradeLevels == null) return 0;
            return statUpgradeLevels.TryGetValue(def.defName, out int lv) ? lv : 0;
        }

        public void SetStatLevel(StatUpgradeDef def, int level)
        {
            if (def == null) return;
            if (statUpgradeLevels == null)
                statUpgradeLevels = new Dictionary<string, int>();
            if (level <= 0)
                statUpgradeLevels.Remove(def.defName);
            else
                statUpgradeLevels[def.defName] = level;
        }
    }
}
