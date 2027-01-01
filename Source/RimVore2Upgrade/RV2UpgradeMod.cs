using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimVore2Upgrade
{
    public class RV2UpgradeMod : Mod
    {
        public static RV2UpgradeSettings Settings;
        public static RV2UpgradeMod Mod;

        public RV2UpgradeMod(ModContentPack content) : base(content)
        {
            Mod = this;
            Settings = GetSettings<RV2UpgradeSettings>();
            var harmony = new Harmony("Grok.RimVore2.Upgrade");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            Log.Message("[RV2-Upgrade] Loaded. Fatal-goal upgrade point core active.");
        }

        public override string SettingsCategory() => "RV2Upgrade_SettingsCategory".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings.DoWindowContents(inRect);
        }
    }
}
