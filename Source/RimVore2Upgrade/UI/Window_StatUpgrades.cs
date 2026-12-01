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

        public override Vector2 InitialSize => new Vector2(520f, 560f);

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

            // ===== 特长 (potential) =====
            y = DrawSectionHeader(inRect.x, y, inRect.width, "RV2Upgrade_SectionSpecialty".Translate());

            int imLv = data?.impactMitigationLevel ?? 0;
            float curFactorPct = ImpactMitigationUtility.FactorForLevel(imLv) * 100f;
            float liveOffset = ImpactMitigationUtility.GetIncomingDamageOffset(pawn);
            float preySum = ImpactMitigationUtility.TotalPreyBodySize(pawn);

            Rect imBox = new Rect(inRect.x, y, inRect.width, 72f);
            Widgets.DrawMenuSection(imBox);
            Widgets.Label(new Rect(imBox.x + 6f, imBox.y + 4f, imBox.width - 100f, 64f),
                "RV2Upgrade_ImpactBlock".Translate(
                    imLv.ToString(),
                    ImpactMitigationUtility.MaxLevel.ToString(),
                    curFactorPct.ToString("F0"),
                    preySum.ToString("F2"),
                    pawn.BodySize.ToString("F2"),
                    liveOffset.ToString("P1")));

            if (imLv < ImpactMitigationUtility.MaxLevel)
            {
                float cost = ImpactMitigationUtility.CostForNextLevel(imLv);
                bool canAfford = pot >= cost;
                Rect btn = new Rect(imBox.xMax - 90f, imBox.y + 22f, 80f, 28f);
                if (!canAfford) GUI.color = Color.gray;
                if (Widgets.ButtonText(btn, "RV2Upgrade_StatBuy".Translate() + $" ({cost:0})") && canAfford)
                {
                    if (!ImpactMitigationUtility.TryBuyNextLevel(pawn, out string reason) && !reason.NullOrEmpty())
                        Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
                }
                GUI.color = Color.white;
            }
            else
            {
                Widgets.Label(new Rect(imBox.xMax - 90f, imBox.y + 24f, 80f, 28f),
                    "RV2Upgrade_LevelCurrent".Translate());
            }

            y += 80f;

            // separator line between 特长 and 升级
            y += 4f;
            Widgets.DrawLineHorizontal(inRect.x, y, inRect.width);
            y += 8f;

            // ===== 升级 (upgrade points) =====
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

            data = UpgradeGameComponent.Active?.TryGet(pawn);
            up = data?.upgradePoints ?? 0f;
            pot = data?.potential ?? 0f;

            for (int i = 0; i < defs.Count; i++)
            {
                StatUpgradeDef def = defs[i];
                int lv = data?.GetStatLevel(def) ?? 0;
                Rect row = new Rect(0, i * rowH, view.width, rowH - 2f);

                string line1 = $"{def.label.CapitalizeFirst()}  ({lv}/{def.maxLevel})";
                string line2 = "RV2Upgrade_StatRowInfo".Translate(
                    def.OffsetAtLevel(1).ToString("+0.###;-0.###"),
                    def.upgradePointCostPerLevel.ToString("F0"),
                    def.potentialPointCostPerLevel.ToString("F0"),
                    def.OffsetAtLevel(lv).ToString("+0.###;-0.###;0"));

                Widgets.Label(new Rect(row.x, row.y, row.width - 90f, row.height), line1 + "\n" + line2);
                if (!def.description.NullOrEmpty())
                    TooltipHandler.TipRegion(new Rect(row.x, row.y, row.width - 90f, row.height), def.description);

                Rect buy = new Rect(row.xMax - 85f, row.y + 10f, 80f, 26f);
                bool underMax = lv < def.maxLevel;
                bool canAfford = underMax
                    && up >= def.upgradePointCostPerLevel
                    && pot >= def.potentialPointCostPerLevel;
                bool enabled = underMax && canAfford;

                if (!enabled) GUI.color = Color.gray;
                if (Widgets.ButtonText(buy, "RV2Upgrade_StatBuy".Translate()) && enabled)
                {
                    if (!StatUpgradeUtility.TryBuyLevel(pawn, def, out string reason) && !reason.NullOrEmpty())
                        Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
                    data = UpgradeGameComponent.Active?.TryGet(pawn);
                    up = data?.upgradePoints ?? 0f;
                    pot = data?.potential ?? 0f;
                }
                GUI.color = Color.white;
            }

            Widgets.EndScrollView();
        }

        /// <summary>Subtitle + underline. Returns Y below the header.</summary>
        static float DrawSectionHeader(float x, float y, float width, string title)
        {
            Text.Font = GameFont.Small;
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
