using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    /// <summary>
    /// XML-defined permanent stat boost purchasable with upgrade points.
    /// </summary>
    public class StatUpgradeDef : Def
    {
        public StatDef stat;
        public float valuePerLevel = 0.05f;
        public float upgradePointCostPerLevel = 3f;
        public int maxLevel = 10;
        /// <summary>Optional potential cost per level (default 0).</summary>
        public float potentialPointCostPerLevel = 0f;

        public float OffsetAtLevel(int level)
        {
            if (level <= 0) return 0f;
            return valuePerLevel * level;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors())
                yield return e;
            if (stat == null)
                yield return "stat is null";
            if (maxLevel < 1)
                yield return "maxLevel must be >= 1";
            if (upgradePointCostPerLevel < 0f)
                yield return "upgradePointCostPerLevel must be >= 0";
        }
    }
}
