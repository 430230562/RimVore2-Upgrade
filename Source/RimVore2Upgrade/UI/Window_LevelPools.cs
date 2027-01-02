using System.Collections.Generic;
using System.Linq;
using RimVore2;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimVore2Upgrade
{
    public class Window_LevelPools : Window
    {
        private readonly Pawn pawn;
        private Vector2 scrollPos;
        private LevelPoolDef selectedPool;

        public override Vector2 InitialSize => new Vector2(560f, 560f);

        public Window_LevelPools(Pawn pawn)
        {
            this.pawn = pawn;
            doCloseX = true;
            draggable = true;
            preventCameraMotion = false;
            onlyOneOfTypeAllowed = true;
            closeOnClickedOutside = true;
            selectedPool = LevelUtility.AllPools.FirstOrDefault();
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 28f),
                "RV2Upgrade_LevelWindowTitle".Translate(pawn.LabelShort));
            Text.Font = GameFont.Small;

            var data = UpgradeGameComponent.Active?.TryGet(pawn);
            float up = data?.upgradePoints ?? 0f;
            float pot = data?.potential ?? 0f;
            Widgets.Label(new Rect(inRect.x, inRect.y + 30f, inRect.width, 22f),
                "RV2Upgrade_CardLine".Translate(up.ToString("F1"), pot.ToString("F1")));

            // Pool selector row
            float y = inRect.y + 58f;
            List<LevelPoolDef> pools = LevelUtility.AllPools.ToList();
            if (pools.Count == 0)
            {
                Widgets.Label(new Rect(inRect.x, y, inRect.width, 40f), "RV2Upgrade_NoLevelPools".Translate());
                return;
            }

            float btnW = Mathf.Min(140f, (inRect.width - 10f) / Mathf.Min(pools.Count, 4));
            for (int i = 0; i < pools.Count; i++)
            {
                var p = pools[i];
                Rect b = new Rect(inRect.x + (i % 4) * (btnW + 4f), y + (i / 4) * 26f, btnW, 24f);
                if (Widgets.ButtonText(b, p.DisplayLabel, active: selectedPool != p || true))
                    selectedPool = p;
                if (!p.description.NullOrEmpty())
                    TooltipHandler.TipRegion(b, p.description);
            }
            y += ((pools.Count - 1) / 4 + 1) * 26f + 8f;

            if (selectedPool == null) return;

            Widgets.Label(new Rect(inRect.x, y, inRect.width, 22f),
                "RV2Upgrade_LevelPoolType".Translate(PoolTypeLabel(selectedPool.poolType)));
            y += 26f;

            Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.yMax - y - 4f);
            DrawPoolLevels(listRect, selectedPool);
        }

        void DrawPoolLevels(Rect listRect, LevelPoolDef pool)
        {
            float rowH = 40f;
            int count = pool.LevelCount;
            Rect view = new Rect(0, 0, listRect.width - 20f, count * rowH + 4f);
            Widgets.BeginScrollView(listRect, ref scrollPos, view);

            QuirkManager qm = pawn.QuirkManager(false);
            int currentExclusive = pool.CurrentIndex(pawn);
            var owned = pool.CurrentIndices(pawn);

            // Display high → low (data order remains low → high for Graded logic)
            for (int rowIndex = 0; rowIndex < count; rowIndex++)
            {
                int i = count - 1 - rowIndex;
                LevelEntry lv = pool.EntryAt(i);
                Rect row = new Rect(0, rowIndex * rowH, view.width, rowH - 2f);
                bool has = qm != null && lv.quirk != null && qm.HasQuirk(lv.quirk);

                string status = has ? "RV2Upgrade_LevelOwned".Translate() : "";
                string costInfo = "RV2Upgrade_LevelCost".Translate(
                    lv.upgradePointCost.ToString("F0"),
                    lv.potentialPointCost.ToString("F0"));

                Widgets.Label(new Rect(row.x, row.y, row.width - 180f, row.height),
                    $"{i + 1}. {lv.Label.CapitalizeFirst()}  {status}\n{costInfo}");

                if (!lv.quirk?.description.NullOrEmpty() ?? false)
                    TooltipHandler.TipRegion(new Rect(row.x, row.y, row.width - 180f, row.height), lv.quirk.description);

                // Action buttons depend on pool type
                float bx = row.xMax - 170f;
                if (pool.poolType == LevelPoolType.Additive)
                {
                    if (!has)
                    {
                        float needUp = lv.upgradePointCost;
                        float needPot = lv.potentialPointCost;
                        var d = UpgradeGameComponent.Active?.TryGet(pawn);
                        bool canAfford = d != null && d.upgradePoints >= needUp && d.potential >= needPot;
                        if (!canAfford) GUI.color = Color.gray;
                        if (Widgets.ButtonText(new Rect(bx, row.y + 6f, 80f, 26f), "RV2Upgrade_LevelAdd".Translate()) && canAfford)
                            Try(pool, i);
                        GUI.color = Color.white;
                    }
                    else
                    {
                        var d = UpgradeGameComponent.Active?.TryGet(pawn);
                        bool canAfford = d != null && d.upgradePoints >= LevelUtility.RemoveOrDowngradeUpgradeCost;
                        if (!canAfford) GUI.color = Color.gray;
                        if (Widgets.ButtonText(new Rect(bx, row.y + 6f, 80f, 26f), "RV2Upgrade_LevelRemove".Translate()) && canAfford)
                        {
                            if (!LevelUtility.TryRemoveAdditive(pawn, pool, i, out string reason) && !reason.NullOrEmpty())
                                Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
                        }
                        GUI.color = Color.white;
                    }
                }
                else
                {
                    // Parallel / Graded: single "Set" / "Switch" if not current
                    bool isCurrent = currentExclusive == i;
                    if (!isCurrent)
                    {
                        string label = pool.poolType == LevelPoolType.Graded
                            ? (currentExclusive < 0 || i > currentExclusive
                                ? "RV2Upgrade_LevelUpgrade".Translate()
                                : "RV2Upgrade_LevelDowngrade".Translate())
                            : "RV2Upgrade_LevelSwitch".Translate();

                        // For graded, only enable adjacent (or first if none)
                        bool allowed = true;
                        if (pool.poolType == LevelPoolType.Graded)
                        {
                            if (currentExclusive < 0) allowed = (i == 0);
                            else allowed = System.Math.Abs(i - currentExclusive) == 1;
                        }

                        float needUp, needPot;
                        bool isUpgrade = currentExclusive < 0 || i > currentExclusive;
                        if (pool.poolType == LevelPoolType.Graded && !isUpgrade)
                        {
                            needUp = LevelUtility.RemoveOrDowngradeUpgradeCost;
                            needPot = 0f;
                        }
                        else
                        {
                            needUp = lv.upgradePointCost;
                            needPot = lv.potentialPointCost;
                        }
                        var d2 = UpgradeGameComponent.Active?.TryGet(pawn);
                        bool canAfford = d2 != null && d2.upgradePoints >= needUp && d2.potential >= needPot;
                        bool enabled = allowed && canAfford;
                        if (!enabled) GUI.color = Color.gray;
                        if (Widgets.ButtonText(new Rect(bx, row.y + 6f, 80f, 26f), label) && enabled)
                            Try(pool, i);
                        GUI.color = Color.white;
                    }
                    else
                    {
                        Widgets.Label(new Rect(bx, row.y + 8f, 80f, 26f), "RV2Upgrade_LevelCurrent".Translate());
                    }
                }
            }

            Widgets.EndScrollView();
        }

        void Try(LevelPoolDef pool, int index)
        {
            if (!LevelUtility.TryApply(pawn, pool, index, out string reason) && !reason.NullOrEmpty())
                Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
        }

        static string PoolTypeLabel(LevelPoolType t)
        {
            switch (t)
            {
                case LevelPoolType.Parallel: return "RV2Upgrade_PoolParallel".Translate();
                case LevelPoolType.Additive: return "RV2Upgrade_PoolAdditive".Translate();
                case LevelPoolType.Graded: return "RV2Upgrade_PoolGraded".Translate();
                default: return t.ToString();
            }
        }
    }
}
