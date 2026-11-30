using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimVore2Upgrade
{
    /// <summary>
    /// Draw upgrade HUD at the BOTTOM of the Vore tab so it does not fight
    /// RV2 tree controls / prey-clothing strip / third-party overlays (e.g. Tail Addon)
    /// that occupy the top of the tab.
    /// </summary>
    [HarmonyPatch]
    public static class Patch_Tabs_PawnVore_FillTab
    {
        static MethodBase TargetMethod()
        {
            Type tabType = AccessTools.TypeByName("RimVore2.Tabs_PawnVore");
            if (tabType == null)
            {
                Log.Error("[RV2-Upgrade] Could not find type RimVore2.Tabs_PawnVore – is RimVore-2 loaded?");
                return null;
            }
            MethodBase m = AccessTools.Method(tabType, "FillTab");
            if (m == null)
                Log.Error("[RV2-Upgrade] Could not find FillTab on Tabs_PawnVore");
            return m;
        }

        public static void Postfix(object __instance)
        {
            try
            {
                if (__instance == null) return;

                Pawn pawn = null;
                Type t = __instance.GetType();
                while (t != null && pawn == null)
                {
                    PropertyInfo selPawnProp = AccessTools.Property(t, "SelPawn");
                    if (selPawnProp != null)
                        pawn = selPawnProp.GetValue(__instance) as Pawn;
                    t = t.BaseType;
                }
                if (pawn == null) return;

                var data = UpgradeGameComponent.Active?.TryGet(pawn);
                float up = data?.upgradePoints ?? 0f;
                float pot = data?.potential ?? 0f;
                string line = "RV2Upgrade_CardLine".Translate(up.ToString("F1"), pot.ToString("F1"));

                Vector2 size = new Vector2(500f, 450f);
                Type walk = __instance.GetType();
                while (walk != null)
                {
                    FieldInfo sizeField = AccessTools.Field(walk, "size");
                    if (sizeField != null)
                    {
                        size = (Vector2)sizeField.GetValue(__instance);
                        break;
                    }
                    walk = walk.BaseType;
                }

                // Bottom bar — clear of RV2 top buttons / clothing strip / addon UI
                const float barH = 26f;
                float barY = Mathf.Max(4f, size.y - barH - 4f);

                // subtle background so text stays readable over tree
                Rect barBg = new Rect(4f, barY - 2f, size.x - 8f, barH + 2f);
                Widgets.DrawBoxSolid(barBg, new Color(0f, 0f, 0f, 0.45f));

                TextAnchor old = Text.Anchor;
                Color oldColor = GUI.color;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.9f, 0.8f, 0.45f);
                Widgets.Label(new Rect(10f, barY, size.x - 290f, barH), line);
                GUI.color = oldColor;
                Text.Anchor = old;

                float bx = size.x - 275f;
                float by = barY + 1f;
                if (Widgets.ButtonText(new Rect(bx, by, 85f, 22f), "RV2Upgrade_OpenUnlock".Translate()))
                    Find.WindowStack.Add(new Window_UnlockEnablers(pawn));
                bx += 88f;
                if (Widgets.ButtonText(new Rect(bx, by, 85f, 22f), "RV2Upgrade_OpenLevels".Translate()))
                    Find.WindowStack.Add(new Window_LevelPools(pawn));
                bx += 88f;
                if (Widgets.ButtonText(new Rect(bx, by, 85f, 22f), "RV2Upgrade_OpenStats".Translate()))
                    Find.WindowStack.Add(new Window_StatUpgrades(pawn));
            }
            catch (Exception e)
            {
                Log.Error($"[RV2-Upgrade] Error drawing Vore tab overlay: {e}");
            }
        }
    }
}
