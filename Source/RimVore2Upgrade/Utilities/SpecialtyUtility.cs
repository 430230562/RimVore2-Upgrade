using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimVore2;
using RimWorld;
using Verse;

namespace RimVore2Upgrade
{
    public static class SpecialtyUtility
    {
        public const float GeneExtractionCost = 8f;
        public const float PsyExtractionCost = 10f;
        public const float ExpandedGutCostPerLevel = 1f;
        public const float RepairGlandCost = 8f;
        public const float RemoteVoreCost = 12f;
        public const string TailAddonAbilityDefName = "RV2SJ_Ability_MagicTail";
        public const float RemoteVoreMultiCost = 12f;
        public const string TailAddonMultiAbilityDefName = "RV2SJ_Ability_MagicTail_Multi";

        public static bool TryBuyGeneExtraction(Pawn pawn, out string reason)
        {
            reason = null;
            var data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            if (data == null) { reason = "RV2Upgrade_NoData".Translate(); return false; }
            if (data.geneExtraction) { reason = "RV2Upgrade_SpecialtyOwned".Translate(); return false; }
            if (data.potential < GeneExtractionCost)
            {
                reason = "RV2Upgrade_NotEnoughPotential".Translate(data.potential.ToString("F1"), GeneExtractionCost.ToString("F0"));
                return false;
            }
            data.potential -= GeneExtractionCost;
            data.geneExtraction = true;
            Messages.Message("RV2Upgrade_GeneExtractionBought".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent, false);
            return true;
        }

        public static bool TryBuyPsyExtraction(Pawn pawn, out string reason)
        {
            reason = null;
            var data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            if (data == null) { reason = "RV2Upgrade_NoData".Translate(); return false; }
            if (data.psyExtraction) { reason = "RV2Upgrade_SpecialtyOwned".Translate(); return false; }
            if (data.potential < PsyExtractionCost)
            {
                reason = "RV2Upgrade_NotEnoughPotential".Translate(data.potential.ToString("F1"), PsyExtractionCost.ToString("F0"));
                return false;
            }
            data.potential -= PsyExtractionCost;
            data.psyExtraction = true;
            Messages.Message("RV2Upgrade_PsyExtractionBought".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent, false);
            return true;
        }

        public static bool TryBuyExpandedGut(Pawn pawn, out string reason)
        {
            reason = null;
            var data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            if (data == null) { reason = "RV2Upgrade_NoData".Translate(); return false; }
            if (data.expandedGutLevel >= UpgradePawnData.ExpandedGutMax)
            {
                reason = "RV2Upgrade_ExpandedGutMax".Translate();
                return false;
            }
            if (data.potential < ExpandedGutCostPerLevel)
            {
                reason = "RV2Upgrade_NotEnoughPotential".Translate(data.potential.ToString("F1"), ExpandedGutCostPerLevel.ToString("F0"));
                return false;
            }
            data.potential -= ExpandedGutCostPerLevel;
            data.expandedGutLevel++;
            Messages.Message(
                "RV2Upgrade_ExpandedGutBought".Translate(pawn.LabelShort, data.expandedGutLevel.ToString(), (data.expandedGutLevel * 25).ToString()),
                pawn, MessageTypeDefOf.PositiveEvent, false);
            return true;
        }


        public static bool TryBuyRepairGland(Pawn pawn, out string reason)
        {
            reason = null;
            var data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            if (data == null) { reason = "RV2Upgrade_NoData".Translate(); return false; }
            if (data.repairGland) { reason = "RV2Upgrade_SpecialtyOwned".Translate(); return false; }

            QuirkManager qm = pawn.QuirkManager(false);
            QuirkDef spotless = DefDatabase<QuirkDef>.GetNamedSilentFail("ItemDamage_Spotless");
            if (spotless == null || qm == null || !qm.HasQuirk(spotless))
            {
                reason = "RV2Upgrade_NeedSpotless".Translate();
                return false;
            }

            if (data.potential < RepairGlandCost)
            {
                reason = "RV2Upgrade_NotEnoughPotential".Translate(data.potential.ToString("F1"), RepairGlandCost.ToString("F0"));
                return false;
            }

            data.potential -= RepairGlandCost;
            data.repairGland = true;
            Messages.Message("RV2Upgrade_RepairGlandBought".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent, false);
            return true;
        }

        public static void TryExtractOnFatalDigest(Pawn predator, Pawn prey, RimVore2.VoreGoalDef goal)
        {
            if (predator == null || prey == null || goal == null) return;
            if (!goal.IsLethal || goal.defName == "Reform") return;

            var data = UpgradeGameComponent.Active?.TryGet(predator);
            if (data == null) return;

            if (data.geneExtraction)
                TrySpawnGenepack(predator, prey);
            if (data.psyExtraction)
                TryPsyReward(predator, prey);
        }

        static void TrySpawnGenepack(Pawn predator, Pawn prey)
        {
            if (!ModsConfig.BiotechActive) return;
            if (predator.Map == null) return;
            if (!HumanoidUtility.IsHumanoid(prey)) return;
            if (prey.genes == null) return;

            List<GeneDef> pool = new List<GeneDef>();
            foreach (Gene g in prey.genes.GenesListForReading)
            {
                if (g?.def == null) continue;
                if (g.def.endogeneCategory == EndogeneCategory.Melanin) continue;
                if (g.def.endogeneCategory == EndogeneCategory.HairColor) continue;
                if (!pool.Contains(g.def))
                    pool.Add(g.def);
            }
            if (pool.Count == 0) return;

            int take = (pool.Count >= 2 && Rand.Bool) ? 2 : 1;
            List<GeneDef> picked = pool.InRandomOrder().Take(take).ToList();

            try
            {
                Thing thing = ThingMaker.MakeThing(ThingDefOf.Genepack);
                if (!(thing is Genepack pack)) return;

                GeneSet set = new GeneSet();
                foreach (GeneDef gd in picked)
                    set.AddGene(gd);

                MethodInfo init = typeof(Genepack).GetMethod("Initialize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (init != null)
                    init.Invoke(pack, new object[] { set });
                else
                {
                    FieldInfo fi = typeof(Genepack).GetField("geneSet", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    fi?.SetValue(pack, set);
                }

                if (GenPlace.TryPlaceThing(pack, predator.PositionHeld, predator.MapHeld, ThingPlaceMode.Near))
                {
                    Messages.Message(
                        "RV2Upgrade_GenePackDropped".Translate(predator.LabelShort, prey.LabelShort),
                        pack, MessageTypeDefOf.PositiveEvent, false);
                }
            }
            catch (System.Exception e)
            {
                Log.Warning($"[RV2-Upgrade] Genepack spawn failed: {e.Message}");
            }
        }

        static void TryPsyReward(Pawn predator, Pawn prey)
        {
            if (!ModsConfig.RoyaltyActive) return;
            if (predator.MapHeld == null) return;
            if (!PreyHasPsylink(prey)) return;
            if (!Rand.Chance(0.5f)) return;

            try
            {
                // Vanilla Royalty: 启灵装置 = Psylink neuroformer
                ThingDef itemDef = DefDatabase<ThingDef>.GetNamedSilentFail("PsylinkNeuroformer");
                if (itemDef == null)
                    itemDef = DefDatabase<ThingDef>.GetNamedSilentFail("PsychicAmplifier");
                if (itemDef == null)
                {
                    Log.Warning("[RV2-Upgrade] PsylinkNeuroformer ThingDef not found.");
                    return;
                }

                Thing item = ThingMaker.MakeThing(itemDef);
                if (GenPlace.TryPlaceThing(item, predator.PositionHeld, predator.MapHeld, ThingPlaceMode.Near))
                {
                    Messages.Message(
                        "RV2Upgrade_PsylinkItemDropped".Translate(predator.LabelShort, prey.LabelShort),
                        item, MessageTypeDefOf.PositiveEvent, false);
                }
            }
            catch (System.Exception e)
            {
                Log.Warning($"[RV2-Upgrade] Psy extraction failed: {e.Message}");
            }
        }

        static bool PreyHasPsylink(Pawn prey)
        {
            if (prey?.health?.hediffSet == null) return false;
            try
            {
                if (prey.GetPsylinkLevel() > 0) return true;
            }
            catch { /* Royalty API */ }
            foreach (Hediff h in prey.health.hediffSet.hediffs)
            {
                if (h is Hediff_Psylink) return true;
                if (h.def != null &&
                    (h.def.defName.IndexOf("PsychicAmplifier") >= 0 || h.def.defName.IndexOf("Psylink") >= 0))
                    return true;
            }
            return false;
        }



        /// <summary>
        /// Soft dependency on kayurin.RV2SkipJavelin (Tail Addon): permanent remote vore ability.
        /// </summary>
        public static bool TailAddonLoaded =>
            DefDatabase<AbilityDef>.GetNamedSilentFail(TailAddonAbilityDefName) != null;

        public static bool TryBuyRemoteVore(Pawn pawn, out string reason)
        {
            reason = null;
            if (!TailAddonLoaded)
            {
                reason = "RV2Upgrade_NeedTailAddon".Translate();
                return false;
            }

            var data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            if (data == null) { reason = "RV2Upgrade_NoData".Translate(); return false; }
            if (data.remoteVore) { reason = "RV2Upgrade_SpecialtyOwned".Translate(); return false; }

            if (data.potential < RemoteVoreCost)
            {
                reason = "RV2Upgrade_NotEnoughPotential".Translate(data.potential.ToString("F1"), RemoteVoreCost.ToString("F0"));
                return false;
            }

            data.potential -= RemoteVoreCost;
            data.remoteVore = true;
            EnsureRemoteVoreAbility(pawn);
            Messages.Message("RV2Upgrade_RemoteVoreBought".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent, false);
            return true;
        }


        public static bool TryBuyRemoteVoreMulti(Pawn pawn, out string reason)
        {
            reason = null;
            if (!TailAddonLoaded)
            {
                reason = "RV2Upgrade_NeedTailAddon".Translate();
                return false;
            }

            AbilityDef multiDef = DefDatabase<AbilityDef>.GetNamedSilentFail(TailAddonMultiAbilityDefName);
            if (multiDef == null)
            {
                reason = "RV2Upgrade_NeedTailAddon".Translate();
                return false;
            }

            var data = UpgradeGameComponent.Active?.GetOrCreate(pawn);
            if (data == null) { reason = "RV2Upgrade_NoData".Translate(); return false; }
            if (!data.remoteVore)
            {
                reason = "RV2Upgrade_NeedRemoteVoreFirst".Translate();
                return false;
            }
            if (data.remoteVoreMulti) { reason = "RV2Upgrade_SpecialtyOwned".Translate(); return false; }

            if (data.potential < RemoteVoreMultiCost)
            {
                reason = "RV2Upgrade_NotEnoughPotential".Translate(data.potential.ToString("F1"), RemoteVoreMultiCost.ToString("F0"));
                return false;
            }

            data.potential -= RemoteVoreMultiCost;
            data.remoteVoreMulti = true;
            EnsureRemoteVoreAbility(pawn);
            Messages.Message("RV2Upgrade_RemoteVoreMultiBought".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent, false);
            return true;
        }

        public static void EnsureRemoteVoreAbility(Pawn pawn)
        {
            if (pawn == null || pawn.abilities == null) return;
            if (!TailAddonLoaded) return;

            var data = UpgradeGameComponent.Active?.TryGet(pawn);
            if (data == null) return;

            if (data.remoteVore)
            {
                AbilityDef def = DefDatabase<AbilityDef>.GetNamedSilentFail(TailAddonAbilityDefName);
                if (def != null && pawn.abilities.GetAbility(def) == null)
                    pawn.abilities.GainAbility(def);
            }

            if (data.remoteVoreMulti)
            {
                AbilityDef multi = DefDatabase<AbilityDef>.GetNamedSilentFail(TailAddonMultiAbilityDefName);
                if (multi != null && pawn.abilities.GetAbility(multi) == null)
                    pawn.abilities.GainAbility(multi);
            }
        }

        public static void TryRepairEquipmentAfterDigest(Pawn predator, VoreContainer container)
        {
            if (predator == null || container == null) return;
            var data = UpgradeGameComponent.Active?.TryGet(predator);
            if (data == null || !data.repairGland) return;

            int repaired = 0;
            foreach (Thing thing in container.ThingsInContainerAndProductContainer.ToList())
            {
                if (thing == null || thing.Destroyed) continue;
                bool isGear = thing is Apparel || thing.def.IsWeapon;
                if (!isGear) continue;

                if (thing.MaxHitPoints > 0 && thing.HitPoints < thing.MaxHitPoints)
                {
                    thing.HitPoints = thing.MaxHitPoints;
                    repaired++;
                }
                if (thing is Apparel apparel && apparel.WornByCorpse)
                {
                    apparel.WornByCorpse = false;
                    repaired++;
                }
            }

            if (repaired > 0 && predator.Faction == Faction.OfPlayer)
            {
                Messages.Message(
                    "RV2Upgrade_RepairGlandTriggered".Translate(predator.LabelShort),
                    predator, MessageTypeDefOf.PositiveEvent, false);
            }
        }

        public static float FoodMaxFactor(Pawn pawn)
        {
            var data = UpgradeGameComponent.Active?.TryGet(pawn);
            if (data == null || data.expandedGutLevel <= 0) return 1f;
            return 1f + 0.25f * data.expandedGutLevel;
        }
    }
}
