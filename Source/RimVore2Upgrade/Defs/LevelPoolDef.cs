using System.Collections.Generic;
using System.Linq;
using RimVore2;
using Verse;

namespace RimVore2Upgrade
{
    public class LevelPoolDef : Def
    {
        public LevelPoolType poolType = LevelPoolType.Graded;
        public List<LevelEntry> levels = new List<LevelEntry>();

        /// <summary>Optional: only show this pool for predators / when pawn has quirk manager, etc.</summary>
        public bool requireQuirkManager = true;

        public int LevelCount => levels?.Count ?? 0;

        private QuirkPoolDef matchingQuirkPool;
        private bool lookedUpMatchingPool;

        /// <summary>RimVore-2 quirk pool that owns most of this pool's quirks, if any.</summary>
        public QuirkPoolDef MatchingQuirkPool
        {
            get
            {
                if (!lookedUpMatchingPool)
                {
                    lookedUpMatchingPool = true;
                    matchingQuirkPool = FindMatchingQuirkPool();
                }
                return matchingQuirkPool;
            }
        }

        /// <summary>Label preferring the matching quirk pool, so it follows that pool's localization.</summary>
        public string DisplayLabel
        {
            get
            {
                QuirkPoolDef pool = MatchingQuirkPool;
                if (pool != null && !pool.label.NullOrEmpty())
                    return pool.label.CapitalizeFirst();
                return label.CapitalizeFirst();
            }
        }

        private QuirkPoolDef FindMatchingQuirkPool()
        {
            if (levels == null || levels.Count == 0)
                return null;
            QuirkDef firstQuirk = null;
            foreach (LevelEntry level in levels)
            {
                if (level?.quirk != null)
                {
                    firstQuirk = level.quirk;
                    break;
                }
            }
            if (firstQuirk == null)
                return null;

            List<QuirkPoolDef> pools = DefDatabase<QuirkPoolDef>.AllDefsListForReading;
            if (pools == null || pools.Count == 0)
                return null;
            foreach (QuirkPoolDef pool in pools)
            {
                if (pool?.quirks != null && pool.quirks.Contains(firstQuirk))
                    return pool;
            }
            return null;
        }

        public LevelEntry EntryAt(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count) return null;
            return levels[index];
        }

        public int IndexOfQuirk(QuirkDef quirk)
        {
            if (quirk == null || levels == null) return -1;
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i]?.quirk == quirk) return i;
            }
            return -1;
        }

        public int CurrentIndex(Pawn pawn)
        {
            QuirkManager qm = pawn?.QuirkManager(false);
            if (qm == null || levels == null) return -1;
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i]?.quirk != null && qm.HasQuirk(levels[i].quirk))
                    return i;
            }
            return -1;
        }

        /// <summary>All level quirks this pawn currently has from this pool (for Additive).</summary>
        public List<int> CurrentIndices(Pawn pawn)
        {
            var result = new List<int>();
            QuirkManager qm = pawn?.QuirkManager(false);
            if (qm == null || levels == null) return result;
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i]?.quirk != null && qm.HasQuirk(levels[i].quirk))
                    result.Add(i);
            }
            return result;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors())
                yield return e;

            if (levels == null || levels.Count == 0)
            {
                yield return "levels is empty";
                yield break;
            }

            for (int i = 0; i < levels.Count; i++)
            {
                foreach (string e in levels[i].ConfigErrors(defName, i))
                    yield return e;
            }

            // Duplicate quirks
            var seen = new HashSet<QuirkDef>();
            foreach (var lv in levels)
            {
                if (lv.quirk == null) continue;
                if (!seen.Add(lv.quirk))
                    yield return $"duplicate quirk {lv.quirk.defName} in levels";
            }

            if (poolType == LevelPoolType.Graded && levels.Count < 2)
                yield return "Graded pool should have at least 2 levels (ordered low → high)";
        }
    }
}
