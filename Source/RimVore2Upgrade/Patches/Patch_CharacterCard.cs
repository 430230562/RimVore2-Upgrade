using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimVore2Upgrade
{
    /// <summary>
    /// Show upgrade / potential on the character bio card without overlapping the close button.
    /// Drawn at the bottom-left of the card content area.
    /// </summary>
    [HarmonyPatch]
    public static class Patch_CharacterCardUtility_DrawCharacterCard
    {
        static MethodBase TargetMethod()
        {
            foreach (MethodInfo m in AccessTools.GetDeclaredMethods(typeof(RimWorld.CharacterCardUtility)))
            {
                if (m.Name != "DrawCharacterCard") continue;
                var ps = m.GetParameters();
                if (ps.Length >= 2
                    && ps[0].ParameterType == typeof(Rect)
                    && ps[1].ParameterType == typeof(Pawn))
                    return m;
            }
            return AccessTools.Method(typeof(RimWorld.CharacterCardUtility), "DrawCharacterCard");
        }

        public static void Postfix(Rect rect, Pawn pawn)
        {
            if (pawn == null) return;

            try
            {
                var data = UpgradeGameComponent.Active?.TryGet(pawn);
                float up = data?.upgradePoints ?? 0f;
                float pot = data?.potential ?? 0f;
                string line = "RV2Upgrade_CardLine".Translate(up.ToString("F1"), pot.ToString("F1"));

                TextAnchor old = Text.Anchor;
                Color oldColor = GUI.color;
                GameFont oldFont = Text.Font;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.LowerLeft;
                GUI.color = new Color(0.9f, 0.8f, 0.45f);

                // Bottom-left of the card — clear of skills column and the top-right close (X)
                Rect labelRect = new Rect(rect.x + 16f, rect.yMax - 12f, 280f, 22f);
                Widgets.Label(labelRect, line);

                Text.Font = oldFont;
                Text.Anchor = old;
                GUI.color = oldColor;
            }
            catch (Exception e)
            {
                Log.Error($"[RV2-Upgrade] Character card overlay error: {e}");
            }
        }
    }
}
