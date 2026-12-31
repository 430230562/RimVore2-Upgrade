using System.Collections.Generic;
using Verse;

namespace RimVore2Upgrade
{
    public class UpgradePawnData : IExposable
    {
        public float upgradePoints;
        public float potential;

        public Dictionary<string, int> statUpgradeLevels = new Dictionary<string, int>();

        public int impactMitigationLevel;

        /// <summary>基因提取（一次性）</summary>
        public bool geneExtraction;

        /// <summary>灵能提取（一次性）</summary>
        public bool psyExtraction;

        /// <summary>拓展肠道 0–5，每级 +25% 食物需求上限</summary>
        public int expandedGutLevel;

        /// <summary>修复腺体：吞噬后衣物/装备满耐久并去污</summary>
        public bool repairGland;

        /// <summary>已根据 RV2World 生成时的致命计数发放过点数</summary>
        public bool priorFatalPointsGranted;

        /// <summary>Tail Addon：永久远程吞噬（魔法尾巴能力）</summary>
        public bool remoteVore;

        /// <summary>Tail Addon：九尾范围远程吞噬（需已有 remoteVore）</summary>
        public bool remoteVoreMulti;

        public const int ExpandedGutMax = 5;

        public void ExposeData()
        {
            Scribe_Values.Look(ref upgradePoints, "upgradePoints", 0f);
            Scribe_Values.Look(ref potential, "potential", 0f);
            Scribe_Collections.Look(ref statUpgradeLevels, "statUpgradeLevels", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref impactMitigationLevel, "impactMitigationLevel", 0);
            Scribe_Values.Look(ref geneExtraction, "geneExtraction", false);
            Scribe_Values.Look(ref psyExtraction, "psyExtraction", false);
            Scribe_Values.Look(ref expandedGutLevel, "expandedGutLevel", 0);
            Scribe_Values.Look(ref repairGland, "repairGland", false);
            Scribe_Values.Look(ref priorFatalPointsGranted, "priorFatalPointsGranted", false);
            Scribe_Values.Look(ref remoteVore, "remoteVore", false);
            Scribe_Values.Look(ref remoteVoreMulti, "remoteVoreMulti", false);
            if (statUpgradeLevels == null)
                statUpgradeLevels = new Dictionary<string, int>();
            if (impactMitigationLevel < 0) impactMitigationLevel = 0;
            if (impactMitigationLevel > 3) impactMitigationLevel = 3;
            if (expandedGutLevel < 0) expandedGutLevel = 0;
            if (expandedGutLevel > ExpandedGutMax) expandedGutLevel = ExpandedGutMax;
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
