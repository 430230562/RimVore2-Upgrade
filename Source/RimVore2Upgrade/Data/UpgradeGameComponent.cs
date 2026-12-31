using System.Collections.Generic;
using Verse;

namespace RimVore2Upgrade
{
    public class UpgradeGameComponent : GameComponent
    {
        private Dictionary<int, UpgradePawnData> data = new Dictionary<int, UpgradePawnData>();

        /// <summary>Whole-game one-shot scan for pre-existing RV2World counters (never repeats).</summary>
        private bool priorFatalMigrationDone;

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
            Scribe_Values.Look(ref priorFatalMigrationDone, "priorFatalMigrationDone", false);
            if (data == null)
                data = new Dictionary<int, UpgradePawnData>();
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            if (Verse.Current.Game?.Maps != null)
            {
                foreach (Map map in Verse.Current.Game.Maps)
                {
                    foreach (Pawn p in map.mapPawns.AllPawns)
                        RestoreHediffIfNeeded(p);
                }
            }
            if (Verse.Current.Game?.World?.worldPawns != null)
            {
                foreach (Pawn p in Verse.Current.Game.World.worldPawns.AllPawnsAlive)
                    RestoreHediffIfNeeded(p);
            }
        }

        void RestoreHediffIfNeeded(Pawn p)
        {
            if (p == null) return;
            var d = TryGet(p);
            if (d?.statUpgradeLevels != null && d.statUpgradeLevels.Count > 0)
                StatUpgradeUtility.EnsureHediff(p);
            if (d != null && d.remoteVore)
                SpecialtyUtility.EnsureRemoteVoreAbility(p);
        }

        /// <summary>
        /// One-shot only: pawns generated before GameComponent existed, or
        /// saves that had RV2World counters before this mod was added.
        /// Never runs again after priorFatalMigrationDone is saved.
        /// Fresh generation is handled solely by Patch_PawnGenerator_PriorFatalPoints.
        /// </summary>
        public override void StartedNewGame()
        {
            base.StartedNewGame();
            TryMigratePriorFatalOnce();
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            TryMigratePriorFatalOnce();
        }

        void TryMigratePriorFatalOnce()
        {
            // Only when RV2World is loaded
            if (DefDatabase<HediffDef>.GetNamedSilentFail("RV2World_FatalHumanPreyCounter") == null)
            {
                priorFatalMigrationDone = true;
                return;
            }

            if (priorFatalMigrationDone)
                return;

            priorFatalMigrationDone = true;

            int granted = 0;
            void consider(Pawn p)
            {
                if (p == null) return;
                var d = TryGet(p);
                if (d != null && d.priorFatalPointsGranted) return;
                float beforeUp = d?.upgradePoints ?? 0f;
                Patch_PawnGenerator_PriorFatalPoints.TryGrantFromPriorFatal(p);
                var after = TryGet(p);
                if (after != null && after.priorFatalPointsGranted && after.upgradePoints > beforeUp)
                    granted++;
            }

            if (Verse.Current.Game?.Maps != null)
            {
                foreach (Map map in Verse.Current.Game.Maps)
                {
                    foreach (Pawn p in map.mapPawns.AllPawns)
                        consider(p);
                }
            }

            if (Verse.Current.Game?.World?.worldPawns != null)
            {
                foreach (Pawn p in Verse.Current.Game.World.worldPawns.AllPawnsAlive)
                    consider(p);
            }

            if (Prefs.DevMode && granted > 0)
                Log.Message($"[RV2-Upgrade] Prior-fatal migration once: granted to {granted} pawn(s).");
        }
    }
}
