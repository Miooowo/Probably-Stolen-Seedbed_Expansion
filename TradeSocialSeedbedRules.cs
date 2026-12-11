using System;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 主模组 TradeSocial 的好感/信任换算纯规则（无 Unity / Harmony 依赖）：
    //   派系声望变化 × 15 → 好感累计；× 10 → 信任累计；整数部分写入苗床，小数留存。
    // 用于：GuestBox.CurrentItem 为空时（杰克逊博士等特殊访客）把同一公式桥接到已捕获苗床。
    public static class TradeSocialSeedbedRules
    {
        public const int AffectionFactor = 15;
        public const int TrustFactor = 10;

        public static bool ShouldBridge(bool guestBoxHasCurrentItem, bool hasMatchedHeldSeedbed)
        {
            return !guestBoxHasCurrentItem && hasMatchedHeldSeedbed;
        }

        public static void Accumulate(
            double affAcc,
            double trsAcc,
            double factionDelta,
            out double nextAffAcc,
            out double nextTrsAcc,
            out int affectionDelta,
            out int trustDelta)
        {
            affAcc += factionDelta * AffectionFactor;
            trsAcc += factionDelta * TrustFactor;
            affectionDelta = affAcc >= 0.0 ? (int)Math.Floor(affAcc) : (int)Math.Ceiling(affAcc);
            trustDelta = trsAcc >= 0.0 ? (int)Math.Floor(trsAcc) : (int)Math.Ceiling(trsAcc);
            nextAffAcc = affAcc - affectionDelta;
            nextTrsAcc = trsAcc - trustDelta;
        }

        public static bool HasIntegerGain(int affectionDelta, int trustDelta)
        {
            return affectionDelta != 0 || trustDelta != 0;
        }
    }
}
