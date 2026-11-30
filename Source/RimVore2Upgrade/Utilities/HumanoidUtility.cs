using System.Collections.Generic;
using Verse;

namespace RimVore2Upgrade
{
    public static class HumanoidUtility
    {
        /// <summary>
        /// Hardcoded race defNames treated as humanoid.
        /// Add confirmed mod animal / race defNames here.
        /// </summary>
        public static readonly HashSet<string> HardcodedHumanoidRaces = new HashSet<string>
        {
            // ===== 在这里写死已确定的人型种族 defName =====
            // 示例（按需取消注释或替换为真实 defName）：
            // "Human",           // 原版人类已由 RaceProps.Humanlike 覆盖，一般不必写
            // "Alien_Foo",
            // "MyMod_SpecialWolf",
        };

        /// <summary>
        /// Humanoid =
        ///   RaceProps.Humanlike（原版人类 + HAR 等把 Humanlike 设为 true 的种族）
        ///   OR 源码 HardcodedHumanoidRaces
        ///   OR 设置里 extraHumanoidRaceDefNames
        /// </summary>
        public static bool IsHumanoid(Pawn pawn)
        {
            if (pawn?.RaceProps == null) return false;

            if (pawn.RaceProps.Humanlike)
                return true;

            string defName = pawn.def.defName;

            if (HardcodedHumanoidRaces.Contains(defName))
                return true;

            var list = RV2UpgradeMod.Settings?.extraHumanoidRaceDefNames;
            if (list != null && list.Contains(defName))
                return true;

            return false;
        }

        public static bool IsAnimalOrMechanoidOrEntity(Pawn pawn)
        {
            if (pawn?.RaceProps == null) return false;
            return !IsHumanoid(pawn);
        }
    }
}
