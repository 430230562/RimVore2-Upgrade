using RimVore2;
using System.Collections.Generic;
using Verse;

namespace RimVore2Upgrade
{
    /// <summary>
    /// One rank inside a LevelPool. Bound to a QuirkDef and priced in upgrade/potential points.
    /// </summary>
    public class LevelEntry
    {
        public QuirkDef quirk;
        public float upgradePointCost = 0f;
        public float potentialPointCost = 0f;

        public string Label => quirk?.label ?? "(null quirk)";

        public IEnumerable<string> ConfigErrors(string parentDefName, int index)
        {
            if (quirk == null)
                yield return $"{parentDefName}.levels[{index}]: quirk is null";
        }
    }
}
