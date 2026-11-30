using System.Collections.Generic;
using Verse;

namespace RimVore2Upgrade
{
    public class UpgradeGameComponent : GameComponent
    {
        private Dictionary<int, UpgradePawnData> data = new Dictionary<int, UpgradePawnData>();

        public UpgradeGameComponent(Game game) { }

        /// <summary>
        /// Must use Verse.Current — a property named "Current" would shadow it and break compilation.
        /// </summary>
        public static UpgradeGameComponent Active =>
            Verse.Current.Game?.GetComponent<UpgradeGameComponent>();

        public UpgradePawnData GetOrCreate(Pawn pawn)
        {
            if (pawn == null) return null;
            int id = pawn.thingIDNumber;
            if (!data.TryGetValue(id, out UpgradePawnData d))
            {
                d = new UpgradePawnData();
                data[id] = d;
            }
            return d;
        }

        public UpgradePawnData TryGet(Pawn pawn)
        {
            if (pawn == null) return null;
            data.TryGetValue(pawn.thingIDNumber, out UpgradePawnData d);
            return d;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref data, "upgradeData", LookMode.Value, LookMode.Deep);
            if (data == null)
                data = new Dictionary<int, UpgradePawnData>();
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            if (Verse.Current.Game?.Maps == null) return;
            foreach (Map map in Verse.Current.Game.Maps)
            {
                foreach (Pawn p in map.mapPawns.AllPawns)
                    RestoreHediffIfNeeded(p);
            }
        }

        void RestoreHediffIfNeeded(Pawn p)
        {
            if (p == null) return;
            var d = TryGet(p);
            if (d?.statUpgradeLevels == null || d.statUpgradeLevels.Count == 0) return;
            StatUpgradeUtility.EnsureHediff(p);
        }
    }
}
