namespace Lewd_Meme_Seedbed_Expansion
{
    // 常识改变对情报贩子 serviceCost 的纯规则：与 Unity / 游戏对象解耦，便于单元测试。
    // ClientIntent.INFORMATION_DEALER = 10（Assembly-CSharp.StoreClient.ClientIntent）。
    public static class CommonSenseServiceCostRules
    {
        public const int IntentInformationDealer = 10;
        public const int DiscountPercent = 35;

        public static bool IsInformationDealer(int clientIntent)
        {
            return clientIntent == IntentInformationDealer;
        }

        public static bool ShouldApplyOnActivate(int clientIntent, bool alreadyAdjusted)
        {
            return IsInformationDealer(clientIntent) && !alreadyAdjusted;
        }

        public static bool ShouldRestoreOnEnd(bool alreadyAdjusted)
        {
            return alreadyAdjusted;
        }

        // 与 TemporaryBuying -35% 一致：玩家支付更少；向 0 取整。
        public static int ApplyBuyDiscount(int baseCost, int percent)
        {
            if (baseCost <= 0)
            {
                return 0;
            }

            if (percent <= 0)
            {
                return baseCost;
            }

            if (percent >= 100)
            {
                return 0;
            }

            return (baseCost * (100 - percent)) / 100;
        }

        public static int EffectiveServiceCost(int baseCost, int clientIntent, bool commonSenseActive, int percent)
        {
            int safeBase = baseCost < 0 ? 0 : baseCost;
            if (!commonSenseActive || !IsInformationDealer(clientIntent))
            {
                return safeBase;
            }

            return ApplyBuyDiscount(safeBase, percent);
        }
    }
}
