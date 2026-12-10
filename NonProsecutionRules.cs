using System;
using System.Collections.Generic;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 「不追究率」纯规则层（无 Unity / Harmony 依赖，供单元测试直接覆盖）：
    //   - 仅对已被捕获为玩家持有苗床的顾客生效（与「熟络肉体」同一适用范围）。
    //   - 不追究率 = 苗床信任度 × 0.75%，下限 0%，上限 100%（信任约 133.34 封顶）。
    //   - 当面投诉顾客生成：最终几率 = 原几率 × (1 − 不追究率)；100% 时绝不会变成投诉顾客。
    //   - 不追究率 ≥ 50% 且仍来当面投诉时：赔偿金额与扣除声望均变为原版最终值的 1/4（向 0 取整；
    //     声望先按原版 min(..., -20) 钳制后再四分之一，不再二次钳到 -20）。
    public static class NonProsecutionRules
    {
        public const int BasisPointsFull = 10000;
        public const int RatePerTrustBp = 75;
        public const int MaxRateBp = 10000;
        public const int QuarterThresholdBp = 5000;

        public static int RateBasisPoints(bool isCaptured, int trust)
        {
            if (!isCaptured || trust <= 0)
            {
                return 0;
            }

            long raw = (long)trust * RatePerTrustBp;
            if (raw >= MaxRateBp)
            {
                return MaxRateBp;
            }

            return (int)raw;
        }

        public static int ScaledChanceBasisPoints(int originalChanceBp, int rateBp)
        {
            int original = ClampInt(originalChanceBp, 0, BasisPointsFull);
            int rate = ClampInt(rateBp, 0, MaxRateBp);
            if (original <= 0 || rate >= MaxRateBp)
            {
                return 0;
            }

            if (rate <= 0)
            {
                return original;
            }

            return (int)((long)original * (BasisPointsFull - rate) / BasisPointsFull);
        }

        public static bool BlocksAllComplaints(int rateBp)
        {
            return rateBp >= MaxRateBp;
        }

        // 原版已经决定「要生成投诉顾客」时，以相对缩减后的几率再判定是否仍生成。
        // rollBp ∈ [0, 10000)：小于 proceedThreshold 则仍生成。
        public static bool StillBecomesComplaint(int rateBp, int rollBp)
        {
            int rate = ClampInt(rateBp, 0, MaxRateBp);
            if (rate >= MaxRateBp)
            {
                return false;
            }

            if (rate <= 0)
            {
                return true;
            }

            int proceedThreshold = BasisPointsFull - rate;
            return rollBp >= 0 && rollBp < proceedThreshold;
        }

        public static bool ShouldQuarterPenalties(bool isCaptured, int rateBp)
        {
            return isCaptured && rateBp >= QuarterThresholdBp;
        }

        // 向 0 取整（与 C# 整数除法、原版 (int)float 截断一致）。
        public static int QuarterAmount(int amount)
        {
            return amount / 4;
        }

        public static int QuarterReputationLoss(int repLostAfterVanillaClamp)
        {
            return repLostAfterVanillaClamp / 4;
        }

        public static float RelatedItemMultiplier(int feedbackLevel)
        {
            if (feedbackLevel >= 5)
            {
                return 1f;
            }

            if (feedbackLevel >= 4)
            {
                return 0.75f;
            }

            if (feedbackLevel >= 3)
            {
                return 0.5f;
            }

            if (feedbackLevel >= 2)
            {
                return 0.25f;
            }

            if (feedbackLevel >= 1)
            {
                return 0.1f;
            }

            return 0f;
        }

        public static void ComputeComplaintTotals(
            int soldPrice,
            bool isAskingCompensation,
            int dayCounter,
            int baseReputationLoss,
            IEnumerable<NonProsecutionRelatedItem> otherItems,
            out int refundAmount,
            out int repLost)
        {
            float extraRefund = 0f;
            float extraRep = 0f;
            if (otherItems != null)
            {
                foreach (NonProsecutionRelatedItem item in otherItems)
                {
                    float mult = RelatedItemMultiplier(item.FeedbackLevel);
                    extraRefund += item.SoldPrice * mult;
                    extraRep += baseReputationLoss * mult;
                }
            }

            int dayPart = Math.Min(Math.Max(dayCounter, 0), 55);
            if (isAskingCompensation)
            {
                refundAmount = Math.Max(soldPrice * 2, 50 + dayPart);
            }
            else
            {
                refundAmount = Math.Max(soldPrice, 25 + dayPart);
            }

            refundAmount += (int)extraRefund;
            repLost = baseReputationLoss + (int)extraRep;
            repLost = Math.Max(repLost, -20);
        }

        public static void ApplyQuarterIfNeeded(
            bool isCaptured,
            int rateBp,
            ref int refundAmount,
            ref int repLost)
        {
            if (!ShouldQuarterPenalties(isCaptured, rateBp))
            {
                return;
            }

            refundAmount = QuarterAmount(refundAmount);
            repLost = QuarterReputationLoss(repLost);
        }

        public static int SelectBestTrust(IEnumerable<int> matchedTrusts, out bool captured)
        {
            return FamiliarBodyRules.SelectBestTrust(matchedTrusts, out captured);
        }

        public static string FormatPercent(int rateBp)
        {
            return FamiliarBodyRules.FormatPercent(ClampInt(rateBp, 0, MaxRateBp));
        }

        static int ClampInt(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }

    public readonly struct NonProsecutionRelatedItem
    {
        public readonly int SoldPrice;
        public readonly int FeedbackLevel;

        public NonProsecutionRelatedItem(int soldPrice, int feedbackLevel)
        {
            SoldPrice = soldPrice;
            FeedbackLevel = feedbackLevel;
        }
    }
}
