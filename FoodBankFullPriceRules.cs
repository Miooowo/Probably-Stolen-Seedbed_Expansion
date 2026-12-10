using System;
using System.Collections.Generic;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 下层区食物银行全价规则（无 Unity / Harmony 依赖，供单元测试直接覆盖）：
    //   - 原版 CreateFoodBankBuyer：BUY 意图 + 预算；柜台放入自有食物时挂 discountSell50（-50%）。
    //   - 当来访顾客已是被捕获苗床且最高好感度 ≥ 200 时，改为全价（不再挂半价）。
    //   - 适用范围与「熟络肉体」一致：已捕获过滤、同角色多苗床取最高好感；排除强化顾客等由匹配层处理。
    public static class FoodBankFullPriceRules
    {
        public const string ClientIdentifier = "foodBankBuyer";
        public const string HalfPriceFeatureId = "discountSell50";
        public const int AffectionThreshold = 200;
        public const int HalfPriceValueMod = -50;
        public const int FullPriceValueMod = 0;
        public const double HalfPriceMultiplier = 0.5;
        public const double FullPriceMultiplier = 1.0;

        public static bool IsFoodBankBuyer(string identifier)
        {
            return string.Equals(identifier, ClientIdentifier, StringComparison.Ordinal);
        }

        public static bool ShouldPayFullPrice(bool isCapturedSeedbed, int affection)
        {
            return isCapturedSeedbed && affection >= AffectionThreshold;
        }

        public static int EffectiveSellValueMod(bool payFullPrice)
        {
            return payFullPrice ? FullPriceValueMod : HalfPriceValueMod;
        }

        public static double BuyPriceMultiplier(bool payFullPrice)
        {
            return payFullPrice ? FullPriceMultiplier : HalfPriceMultiplier;
        }

        public static bool ShouldApplyHalfPriceFeature(bool isFoodBankBuyer, bool isCapturedSeedbed, int affection)
        {
            if (!isFoodBankBuyer)
            {
                return false;
            }

            return !ShouldPayFullPrice(isCapturedSeedbed, affection);
        }

        public static bool ShouldRewriteDialogue(bool isFoodBankBuyer, bool isCapturedSeedbed, int affection)
        {
            return isFoodBankBuyer && ShouldPayFullPrice(isCapturedSeedbed, affection);
        }

        // 多份同角色苗床取最高好感；未捕获时 out affection=0 且返回 false。
        public static bool TryResolveBestAffection(IEnumerable<int> matchedAffections, out int affection)
        {
            affection = FamiliarBodyRules.SelectBestAffection(matchedAffections, out bool captured);
            return captured;
        }

        public static long ApplyValueMod(long baseValue, int valueModPercent)
        {
            if (baseValue <= 0)
            {
                return 0;
            }

            if (valueModPercent == 0)
            {
                return baseValue;
            }

            // 与原版 ItemFeature 市价阶段一致：value * (100 + mod) / 100，向 0 取整。
            return baseValue * (100 + valueModPercent) / 100;
        }
    }
}
