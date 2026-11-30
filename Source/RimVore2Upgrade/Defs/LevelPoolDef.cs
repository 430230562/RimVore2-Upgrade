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
