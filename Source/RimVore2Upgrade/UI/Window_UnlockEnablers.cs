using System.Collections.Generic;
using System.Linq;
using RimVore2;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimVore2Upgrade
{
    public class Window_UnlockEnablers : Window
    {
        private readonly Pawn pawn;
        private Vector2 scrollPos;
        private List<QuirkDef> cachedMissing;

        public override Vector2 InitialSize => new Vector2(480f, 520f);

        public Window_UnlockEnablers(Pawn pawn)
        {
            this.pawn = pawn;
            doCloseX = true;
            draggable = true;
            preventCameraMotion = false;
            onlyOneOfTypeAllowed = true;
            closeOnClickedOutside = true;
            Refresh();
        }

        private void Refresh()
        {
            cachedMissing = UnlockUtility.MissingEnablersFor(pawn)
                .OrderBy(q => q.label)
                .ToList();
        }

        public override void DoWindowContents(Rect inRect)
        {
            float cost = UnlockUtility.UnlockCost;
            var data = UpgradeGameComponent.Active?.TryGet(pawn);
            float pot = data?.potential ?? 0f;

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 28f),
                "RV2Upgrade_UnlockWindowTitle".Translate(pawn.LabelShort));
            Text.Font = GameFont.Small;

            Rect infoRect = new Rect(inRect.x, inRect.y + 32f, inRect.width, 40f);
            Widgets.Label(infoRect,
                "RV2Upgrade_UnlockWindowInfo".Translate(pot.ToString("F1"), cost.ToString("F0")));

            Rect listRect = new Rect(inRect.x, inRect.y + 78f, inRect.width, inRect.height - 90f);
            if (cachedMissing == null || cachedMissing.Count == 0)
            {
                Widgets.Label(listRect, "RV2Upgrade_NoMissingEnablers".Translate());
                return;
            }

            float rowH = 36f;
            Rect viewRect = new Rect(0, 0, listRect.width - 20f, cachedMissing.Count * rowH);
            Widgets.BeginScrollView(listRect, ref scrollPos, viewRect);

            for (int i = 0; i < cachedMissing.Count; i++)
            {
                QuirkDef def = cachedMissing[i];
                Rect row = new Rect(0, i * rowH, viewRect.width, rowH - 2f);

                Widgets.Label(new Rect(row.x, row.y, row.width - 100f, row.height), def.label.CapitalizeFirst());
                if (Mouse.IsOver(new Rect(row.x, row.y, row.width - 100f, row.height)) && !def.description.NullOrEmpty())
                {
                    string tip = def.description;
                    try { tip = tip.Formatted(pawn.Named("PAWN")).Resolve(); }
                    catch { /* keep raw if format fails */ }
                    TooltipHandler.TipRegion(row, tip);
                }

                Rect btn = new Rect(row.xMax - 90f, row.y + 4f, 85f, 28f);
                bool canTry = pot >= cost;
                if (!canTry)
                    GUI.color = Color.gray;

                if (Widgets.ButtonText(btn, "RV2Upgrade_UnlockButton".Translate(cost.ToString("F0"))))
                {
                    if (UnlockUtility.TryUnlock(pawn, def, out string reason))
                    {
                        Refresh();
                        pot = UpgradeGameComponent.Active?.TryGet(pawn)?.potential ?? 0f;
                    }
                    else if (!reason.NullOrEmpty())
                    {
                        Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
                    }
                }
                GUI.color = Color.white;
            }

            Widgets.EndScrollView();
        }
    }
}
