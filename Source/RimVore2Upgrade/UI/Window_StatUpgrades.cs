using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using RimWorld;

namespace RimVore2Upgrade
{
    public class Window_StatUpgrades : Window
    {
        private readonly Pawn pawn;
        private Vector2 scrollPos;

        public override Vector2 InitialSize => new Vector2(520f, 620f);

        public Window_StatUpgrades(Pawn pawn)
        {
            this.pawn = pawn;
            doCloseX = true;
            draggable = true;
            preventCameraMotion = false;
            onlyOneOfTypeAllowed = true;
            closeOnClickedOutside = true;
            StatUpgradeUtility.EnsureHediff(pawn);
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 28f),
                "RV2Upgrade_StatWindowTitle".Translate(pawn.LabelShort));
            Text.Font = GameFont.Small;

            var data = UpgradeGameComponent.Active?.TryGet(pawn);
            float up = data?.upgradePoints ?? 0f;
            float pot = data?.potential ?? 0f;
            Widgets.Label(new Rect(inRect.x, inRect.y + 30f, inRect.width, 22f),
                "RV2Upgrade_CardLine".Translate(up.ToString("F1"), pot.ToString("F1")));

            float y = inRect.y + 56f;

            // ===== 特长 =====
            y = DrawSectionHeader(inRect.x, y, inRect.width, "RV2Upgrade_SectionSpecialty".Translate());

            // Impact mitigation
            y = DrawImpactRow(inRect, y, data, ref pot);

            // Gene extraction
            y = DrawToggleSpecialty(inRect, y, "RV2Upgrade_GeneExtractionTitle".Translate(),
                "RV2Upgrade_GeneExtractionDesc".Translate(),
                data?.geneExtraction == true, SpecialtyUtility.GeneExtractionCost, pot,
                () => SpecialtyUtility.TryBuyGeneExtraction(pawn, out string r) ? null : r);

            // Psy extraction
            y = DrawToggleSpecialty(inRect, y, "RV2Upgrade_PsyExtractionTitle".Translate(),
                "RV2Upgrade_PsyExtractionDesc".Translate(),
                data?.psyExtraction == true, SpecialtyUtility.PsyExtractionCost, pot,
                () => SpecialtyUtility.TryBuyPsyExtraction(pawn, out string r) ? null : r);

            // Repair gland (requires ItemDamage_Spotless)
            y = DrawToggleSpecialty(inRect, y, "RV2Upgrade_RepairGlandTitle".Translate(),
                "RV2Upgrade_RepairGlandDesc".Translate(),
                data?.repairGland == true, SpecialtyUtility.RepairGlandCost, pot,
                () => SpecialtyUtility.TryBuyRepairGland(pawn, out string r) ? null : r);

            // Remote vore (Tail Addon only)
            if (SpecialtyUtility.TailAddonLoaded)
            {
                y = DrawToggleSpecialty(inRect, y, "RV2Upgrade_RemoteVoreTitle".Translate(),
                    "RV2Upgrade_RemoteVoreDesc".Translate(),
                    data?.remoteVore == true, SpecialtyUtility.RemoteVoreCost, pot,
                    () => SpecialtyUtility.TryBuyRemoteVore(pawn, out string r) ? null : r);

                // Nine-tail multi: only after single remote vore
                y = DrawToggleSpecialty(inRect, y, "RV2Upgrade_RemoteVoreMultiTitle".Translate(),
                    "RV2Upgrade_RemoteVoreMultiDesc".Translate(),
                    data?.remoteVoreMulti == true, SpecialtyUtility.RemoteVoreMultiCost, pot,
                    () => SpecialtyUtility.TryBuyRemoteVoreMulti(pawn, out string r) ? null : r,
                    extraRequirement: data?.remoteVore == true);
            }

            // Expanded gut
            int gutLv = data?.expandedGutLevel ?? 0;
            {
                Rect box = new Rect(inRect.x, y, inRect.width, 48f);
                Widgets.DrawMenuSection(box);
                Widgets.Label(new Rect(box.x + 6f, box.y + 4f, box.width - 100f, 40f),
                    "RV2Upgrade_ExpandedGutBlock".Translate(gutLv.ToString(), UpgradePawnData.ExpandedGutMax.ToString(), (gutLv * 25).ToString()));
                if (gutLv < UpgradePawnData.ExpandedGutMax)
                {
                    float cost = SpecialtyUtility.ExpandedGutCostPerLevel;
                    bool can = pot >= cost;
                    if (!can) GUI.color = Color.gray;
                    if (Widgets.ButtonText(new Rect(box.xMax - 90f, box.y + 10f, 80f, 28f),
                            "RV2Upgrade_StatBuy".Translate() + $" ({cost:0})") && can)
                    {
                        if (!SpecialtyUtility.TryBuyExpandedGut(pawn, out string reason) && !reason.NullOrEmpty())
                            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                    }
                    GUI.color = Color.white;
                }
                else
                    Widgets.Label(new Rect(box.xMax - 90f, box.y + 12f, 80f, 28f), "RV2Upgrade_LevelCurrent".Translate());
                y += 54f;
            }

            data = UpgradeGameComponent.Active?.TryGet(pawn);
            pot = data?.potential ?? 0f;
            up = data?.upgradePoints ?? 0f;

            y += 4f;
            Widgets.DrawLineHorizontal(inRect.x, y, inRect.width);
            y += 8f;

            // ===== 升级 =====
            y = DrawSectionHeader(inRect.x, y, inRect.width, "RV2Upgrade_SectionUpgrade".Translate());

            List<StatUpgradeDef> defs = StatUpgradeUtility.AllDefs.OrderBy(d => d.label).ToList();
            Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.yMax - y);
            if (defs.Count == 0)
            {
                Widgets.Label(listRect, "RV2Upgrade_NoStatUpgrades".Translate());
                return;
            }

            float rowH = 48f;
            Rect view = new Rect(0, 0, listRect.width - 20f, defs.Count * rowH);
            Widgets.BeginScrollView(listRect, ref scrollPos, view);

            for (int i = 0; i < defs.Count; i++)
            {
                StatUpgradeDef def = defs[i];
                int lv = data?.GetStatLevel(def) ?? 0;
                Rect row = new Rect(0, i * rowH, view.width, rowH - 2f);

                Widgets.Label(new Rect(row.x, row.y, row.width - 90f, row.height),
                    $"{def.label.CapitalizeFirst()}  ({lv}/{def.maxLevel})\n" +
                    "RV2Upgrade_StatRowInfo".Translate(
                        def.OffsetAtLevel(1).ToString("+0.###;-0.###"),
                        def.upgradePointCostPerLevel.ToString("F0"),
                        def.potentialPointCostPerLevel.ToString("F0"),
                        def.OffsetAtLevel(lv).ToString("+0.###;-0.###;0")));

                bool underMax = lv < def.maxLevel;
                bool canAfford = underMax && up >= def.upgradePointCostPerLevel && pot >= def.potentialPointCostPerLevel;
                if (!(underMax && canAfford)) GUI.color = Color.gray;
                if (Widgets.ButtonText(new Rect(row.xMax - 85f, row.y + 10f, 80f, 26f), "RV2Upgrade_StatBuy".Translate())
                    && underMax && canAfford)
                {
                    if (!StatUpgradeUtility.TryBuyLevel(pawn, def, out string reason) && !reason.NullOrEmpty())
                        Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                    data = UpgradeGameComponent.Active?.TryGet(pawn);
                    up = data?.upgradePoints ?? 0f;
                    pot = data?.potential ?? 0f;
                }
                GUI.color = Color.white;
            }
            Widgets.EndScrollView();
        }

        float DrawImpactRow(Rect inRect, float y, UpgradePawnData data, ref float pot)
        {
            int imLv = data?.impactMitigationLevel ?? 0;
            Rect imBox = new Rect(inRect.x, y, inRect.width, 72f);
            Widgets.DrawMenuSection(imBox);
            Widgets.Label(new Rect(imBox.x + 6f, imBox.y + 4f, imBox.width - 100f, 64f),
                "RV2Upgrade_ImpactBlock".Translate(
                    imLv.ToString(), ImpactMitigationUtility.MaxLevel.ToString(),
                    (ImpactMitigationUtility.FactorForLevel(imLv) * 100f).ToString("F0"),
                    ImpactMitigationUtility.TotalPreyBodySize(pawn).ToString("F2"),
                    pawn.BodySize.ToString("F2"),
                    ImpactMitigationUtility.GetIncomingDamageOffset(pawn).ToString("P1")));
            if (imLv < ImpactMitigationUtility.MaxLevel)
            {
                float cost = ImpactMitigationUtility.CostForNextLevel(imLv);
                bool can = pot >= cost;
                if (!can) GUI.color = Color.gray;
                if (Widgets.ButtonText(new Rect(imBox.xMax - 90f, imBox.y + 22f, 80f, 28f),
                        "RV2Upgrade_StatBuy".Translate() + $" ({cost:0})") && can)
                {
                    if (!ImpactMitigationUtility.TryBuyNextLevel(pawn, out string reason) && !reason.NullOrEmpty())
                        Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                    pot = UpgradeGameComponent.Active?.TryGet(pawn)?.potential ?? 0f;
                }
                GUI.color = Color.white;
            }
            else
                Widgets.Label(new Rect(imBox.xMax - 90f, imBox.y + 24f, 80f, 28f), "RV2Upgrade_LevelCurrent".Translate());
            return y + 78f;
        }

        float DrawToggleSpecialty(Rect inRect, float y, string title, string desc, bool owned, float cost, float pot,
            System.Func<string> tryBuy, bool extraRequirement = true)
        {
            Rect box = new Rect(inRect.x, y, inRect.width, 48f);
            Widgets.DrawMenuSection(box);
            Widgets.Label(new Rect(box.x + 6f, box.y + 4f, box.width - 100f, 40f), title + "\n" + desc);
            if (owned)
                Widgets.Label(new Rect(box.xMax - 90f, box.y + 12f, 80f, 28f), "RV2Upgrade_LevelCurrent".Translate());
            else
            {
                bool can = extraRequirement && pot >= cost;
                if (!can) GUI.color = Color.gray;
                if (Widgets.ButtonText(new Rect(box.xMax - 90f, box.y + 10f, 80f, 28f),
                        "RV2Upgrade_StatBuy".Translate() + $" ({cost:0})") && can)
                {
                    string reason = tryBuy();
                    if (!reason.NullOrEmpty())
                        Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                }
                GUI.color = Color.white;
            }
            return y + 54f;
        }

        static float DrawSectionHeader(float x, float y, float width, string title)
        {
            GUI.color = new Color(0.9f, 0.85f, 0.55f);
            Widgets.Label(new Rect(x, y, width, 22f), title);
            GUI.color = Color.white;
            y += 22f;
            Widgets.DrawLineHorizontal(x, y, width);
            y += 6f;
            return y;
        }
    }
}
