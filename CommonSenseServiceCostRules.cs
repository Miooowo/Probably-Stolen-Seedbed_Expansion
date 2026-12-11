namespace Lewd_Meme_Seedbed_Expansion
{
    // 常识改变对固定服务费 / 鉴定服务费的纯规则：与 Unity / 游戏对象解耦，便于单元测试。
    // ClientIntent.INFORMATION_DEALER = 10（玩家付钱买情报 → 费用降低）。
    // ClientIntent.APPRAISAL_SERVICE = 14（玩家收鉴定服务费 → 费用提高）。
    // 枚举值对应 Assembly-CSharp.StoreClient.ClientIntent。
    public static class CommonSenseServiceCostRules
    {
        public const int IntentInformationDealer = 10;
        public const int IntentAppraisalService = 14;
        public const int Percent = 35;
        public const int DiscountPercent = Percent;

        public enum AdjustmentKind
        {
            None = 0,
            BuyDiscount = 1,
            SellMarkup = 2
        }

        public static bool IsInformationDealer(int clientIntent)
        {
            return clientIntent == IntentInformationDealer;
        }

        public static bool IsAppraisalService(int clientIntent)
        {
            return clientIntent == IntentAppraisalService;
        }

        public static AdjustmentKind GetAdjustmentKind(int clientIntent)
        {
            if (IsInformationDealer(clientIntent))
            {
                return AdjustmentKind.BuyDiscount;
            }

            if (IsAppraisalService(clientIntent))
            {
                return AdjustmentKind.SellMarkup;
            }

            return AdjustmentKind.None;
        }

        public static bool ShouldApplyOnActivate(int clientIntent, bool alreadyAdjusted)
        {
            return GetAdjustmentKind(clientIntent) != AdjustmentKind.None && !alreadyAdjusted;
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

        // 与 TemporarySelling +35% / RNG.CalculatePercentageOff 一致：玩家收益更多；向 0 取整。
        public static int ApplySellMarkup(int baseCost, int percent)
        {
            if (baseCost <= 0)
            {
                return 0;
            }

            if (percent <= 0)
            {
                return baseCost;
            }

            return (baseCost * (100 + percent)) / 100;
        }

        public static int ApplyAdjustment(int baseCost, int clientIntent, int percent)
        {
            int safeBase = baseCost < 0 ? 0 : baseCost;
            switch (GetAdjustmentKind(clientIntent))
            {
                case AdjustmentKind.BuyDiscount:
                    return ApplyBuyDiscount(safeBase, percent);
                case AdjustmentKind.SellMarkup:
                    return ApplySellMarkup(safeBase, percent);
                default:
                    return safeBase;
            }
        }

        public static int EffectiveServiceCost(int baseCost, int clientIntent, bool commonSenseActive, int percent)
        {
            int safeBase = baseCost < 0 ? 0 : baseCost;
            if (!commonSenseActive)
            {
                return safeBase;
            }

            return ApplyAdjustment(safeBase, clientIntent, percent);
        }

        // 鉴定服务费在原版不走 StoreClient.serviceCost，而在 GiveAppraisalFee 结算
        // （AppraisalRankHelper.GetBaseFee + RNG.CalculatePercentage(估价, feePercent)）。
        public static int EffectiveAppraisalFee(int rawFee, bool commonSenseActive, int percent)
        {
            int safe = rawFee < 0 ? 0 : rawFee;
            if (!commonSenseActive)
            {
                return safe;
            }

            return ApplySellMarkup(safe, percent);
        }
    }
}
