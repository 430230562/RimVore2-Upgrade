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
        private Vector2 specialtyScrollPos;

        private const float SpecialtyMaxHeight = 190f;
        private const float SpecialtyRowGap = 4f;
        private const float SpecialtyButtonWidth = 88f;
        private const float SpecialtyButtonHeight = 26f;
        private const float SpecialtyTextPadding = 4f;

        private sealed class SpecialtyRow
        {
            public string text;
            public bool owned;
            public bool available = true;
            public float cost;
            public System.Func<string> buy;
        }

        public override Vector2 InitialSize => new Vector2(520f, 640f);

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
            y = DrawSpecialtySection(inRect, y, data, ref pot);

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

        float DrawSpecialtySection(Rect inRect, float y, UpgradePawnData data, ref float pot)
        {
            List<SpecialtyRow> rows = BuildSpecialtyRows(data);

            float viewWidth = inRect.width - 20f;
            float textWidth = viewWidth - SpecialtyButtonWidth - 7f;
            float contentHeight = 0f;
            var rowHeights = new float[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                rowHeights[i] = Mathf.Max(SpecialtyButtonHeight,
                    Text.CalcHeight(rows[i].text, textWidth) + SpecialtyTextPadding);
                contentHeight += rowHeights[i] + SpecialtyRowGap;
            }
            contentHeight = Mathf.Max(0f, contentHeight - SpecialtyRowGap);

            Rect area = new Rect(inRect.x, y, inRect.width, Mathf.Min(contentHeight, SpecialtyMaxHeight));
            Rect view = new Rect(0f, 0f, viewWidth, contentHeight);

            Widgets.BeginScrollView(area, ref specialtyScrollPos, view);
            float rowY = 0f;
            for (int i = 0; i < rows.Count; i++)
            {
                SpecialtyRow row = rows[i];
                Rect rowRect = new Rect(0f, rowY, viewWidth, rowHeights[i]);
                Widgets.Label(new Rect(rowRect.x, rowRect.y, textWidth, rowRect.height), row.text);

                Rect buttonRect = new Rect(rowRect.xMax - SpecialtyButtonWidth, rowRect.y + (rowRect.height - SpecialtyButtonHeight) * 0.5f,
                    SpecialtyButtonWidth, SpecialtyButtonHeight);
                if (row.owned)
                {
                    Widgets.Label(buttonRect, "RV2Upgrade_LevelCurrent".Translate());
                }
                else
                {
                    bool can = row.available && pot >= row.cost;
                    if (!can) GUI.color = Color.gray;
                    if (Widgets.ButtonText(buttonRect, "RV2Upgrade_StatBuy".Translate() + $" ({row.cost:0})") && can)
                    {
                        string reason = row.buy?.Invoke();
                        if (!reason.NullOrEmpty())
                            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                        pot = UpgradeGameComponent.Active?.TryGet(pawn)?.potential ?? 0f;
                    }
                    GUI.color = Color.white;
                }
                rowY += rowHeights[i] + SpecialtyRowGap;
            }
            Widgets.EndScrollView();
            return y + area.height + 4f;
        }

        List<SpecialtyRow> BuildSpecialtyRows(UpgradePawnData data)
        {
            var rows = new List<SpecialtyRow>();

            int imLv = data?.impactMitigationLevel ?? 0;
            rows.Add(new SpecialtyRow
            {
                text = "RV2Upgrade_ImpactBlock".Translate(
                    imLv.ToString(), ImpactMitigationUtility.MaxLevel.ToString(),
                    (ImpactMitigationUtility.FactorForLevel(imLv) * 100f).ToString("F0"),
                    ImpactMitigationUtility.TotalPreyBodySize(pawn).ToString("F2"),
                    pawn.BodySize.ToString("F2"),
                    ImpactMitigationUtility.GetIncomingDamageOffset(pawn).ToString("P1")),
                owned = imLv >= ImpactMitigationUtility.MaxLevel,
                cost = ImpactMitigationUtility.CostForNextLevel(imLv),
                buy = () => ImpactMitigationUtility.TryBuyNextLevel(pawn, out string r) ? null : r
            });

            rows.Add(new SpecialtyRow
            {
                text = "RV2Upgrade_GeneExtractionTitle".Translate() + "\n" + "RV2Upgrade_GeneExtractionDesc".Translate(),
                owned = data?.geneExtraction == true,
                cost = SpecialtyUtility.GeneExtractionCost,
                buy = () => SpecialtyUtility.TryBuyGeneExtraction(pawn, out string r) ? null : r
            });

            rows.Add(new SpecialtyRow
            {
                text = "RV2Upgrade_PsyExtractionTitle".Translate() + "\n" + "RV2Upgrade_PsyExtractionDesc".Translate(),
                owned = data?.psyExtraction == true,
                cost = SpecialtyUtility.PsyExtractionCost,
                buy = () => SpecialtyUtility.TryBuyPsyExtraction(pawn, out string r) ? null : r
            });

            rows.Add(new SpecialtyRow
            {
                text = "RV2Upgrade_RepairGlandTitle".Translate() + "\n" + "RV2Upgrade_RepairGlandDesc".Translate(),
                owned = data?.repairGland == true,
                cost = SpecialtyUtility.RepairGlandCost,
                buy = () => SpecialtyUtility.TryBuyRepairGland(pawn, out string r) ? null : r
            });

            if (SpecialtyUtility.TailAddonLoaded)
            {
                rows.Add(new SpecialtyRow
                {
                    text = "RV2Upgrade_RemoteVoreTitle".Translate() + "\n" + "RV2Upgrade_RemoteVoreDesc".Translate(),
                    owned = data?.remoteVore == true,
                    cost = SpecialtyUtility.RemoteVoreCost,
                    buy = () => SpecialtyUtility.TryBuyRemoteVore(pawn, out string r) ? null : r
                });

                rows.Add(new SpecialtyRow
                {
                    text = "RV2Upgrade_RemoteVoreMultiTitle".Translate() + "\n" + "RV2Upgrade_RemoteVoreMultiDesc".Translate(),
                    owned = data?.remoteVoreMulti == true,
                    available = data?.remoteVore == true,
                    cost = SpecialtyUtility.RemoteVoreMultiCost,
                    buy = () => SpecialtyUtility.TryBuyRemoteVoreMulti(pawn, out string r) ? null : r
                });
            }

            int gutLv = data?.expandedGutLevel ?? 0;
            rows.Add(new SpecialtyRow
            {
                text = "RV2Upgrade_ExpandedGutBlock".Translate(gutLv.ToString(), UpgradePawnData.ExpandedGutMax.ToString(), (gutLv * 25).ToString()),
                owned = gutLv >= UpgradePawnData.ExpandedGutMax,
                cost = SpecialtyUtility.ExpandedGutCostPerLevel,
                buy = () => SpecialtyUtility.TryBuyExpandedGut(pawn, out string r) ? null : r
            });

            return rows;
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
