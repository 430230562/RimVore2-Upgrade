namespace RimVore2Upgrade
{
    public enum LevelPoolType : byte
    {
        /// <summary>从任意一级可切换到池内任意一级；花费 = 目标等级花费。</summary>
        Parallel = 0,
        /// <summary>可叠加多个等级；增添 = 目标花费，删除 = 1 升级点。</summary>
        Additive = 1,
        /// <summary>仅可切换到相邻等级；升级 = 目标花费，降级 = 1 升级点。levels 须由低到高排列。</summary>
        Graded = 2,
    }
}
