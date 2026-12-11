using System;
using System.Collections.Generic;

namespace Lewd_Meme_Seedbed_Expansion
{
    public enum FamiliarBodyBargainOutcome
    {
        Accept = 0,
        Reject = 1,
        WalkOut = 2
    }

    public readonly struct FamiliarBodyBargainOdds
    {
        public readonly int AcceptBp;
        public readonly int RefuseBp;
        public readonly int WalkOutBp;
        public readonly int AppliedBonusBp;

        public FamiliarBodyBargainOdds(int acceptBp, int refuseBp, int walkOutBp, int appliedBonusBp)
        {
            AcceptBp = acceptBp;
            RefuseBp = refuseBp;
            WalkOutBp = walkOutBp;
            AppliedBonusBp = appliedBonusBp;
        }

        public int AcceptPercentRounded => (AcceptBp + 50) / 100;

        public int WalkOutPercentRounded => (WalkOutBp + 50) / 100;

        public FamiliarBodyBargainOutcome EvaluateRoll(int rollBasisPoints)
        {
            if (rollBasisPoints >= 0 && rollBasisPoints < AcceptBp)
            {
                return FamiliarBodyBargainOutcome.Accept;
            }

            if (rollBasisPoints < AcceptBp + RefuseBp)
            {
                return FamiliarBodyBargainOutcome.Reject;
            }

            return FamiliarBodyBargainOutcome.WalkOut;
        }
    }

    // 「熟络肉体」Buff 纯规则层（无 Unity / Harmony 依赖，供单元测试直接覆盖）：
    //   - 仅对当前已被捕获为苗床的来访顾客生效。
    //   - 每 1 点苗床好感度提升 0.5%（50 万分比）议价预算，下限 0%，上限 100%（10000 万分比，好感 >= 200 封顶）；
    //     预算加成按 预算 × (1 + 加成) 乘在顾客 clientBudget 上。
    //   - 每 1 点苗床信任度提升 0.5%（50 万分比）议价成功率，下限 0%，上限 60%（6000 万分比，信任 >= 120 封顶）。
    //   - 成功率仅作用于「增加售价」(Markup = 1) 与「要求进价折扣」(BuyingDiscount = 3)。
    //   - 实际判定与 UI 显示统一基于万分比 [0, 10000]，确保小数精度完全一致。
    public static class FamiliarBodyRules
    {
        public const int BasisPointsFull = 10000;

        public const int BudgetBonusPerAffectionBp = 50;
        public const int MaxBudgetBonusBp = 10000;

        public const int SuccessBonusPerTrustBp = 50;
        public const int MaxSuccessBonusBp = 6000;

        // 对应 Assembly-CSharp.BargainType 枚举值
        public const int BargainTypeDiscount = 0;
        public const int BargainTypeMarkup = 1;
        public const int BargainTypeBuyingMarkup = 2;
        public const int BargainTypeBuyingDiscount = 3;
        public const int BargainTypeBlackmail = 4;
        public const int BargainTypeThreaten = 5;

        public static bool AppliesToBargainType(int bargainType)
        {
            return bargainType == BargainTypeMarkup || bargainType == BargainTypeBuyingDiscount;
        }

        public static int BudgetBonusBasisPoints(bool isCaptured, int affection)
        {
            if (!isCaptured || affection <= 0)
            {
                return 0;
            }

            long raw = (long)affection * BudgetBonusPerAffectionBp;
            if (raw >= MaxBudgetBonusBp)
            {
                return MaxBudgetBonusBp;
            }

            return (int)raw;
        }

        public static int SuccessBonusBasisPoints(bool isCaptured, int trust)
        {
            if (!isCaptured || trust <= 0)
            {
                return 0;
            }

            long raw = (long)trust * SuccessBonusPerTrustBp;
            if (raw >= MaxSuccessBonusBp)
            {
                return MaxSuccessBonusBp;
            }

            return (int)raw;
        }

        // 预算 × (1 + 加成)；结果钳制到 [0, int.MaxValue]，避免负价或溢出。
        public static int ScaleBudget(int baseBudget, int budgetBonusBp)
        {
            if (baseBudget <= 0)
            {
                return 0;
            }

            int applied = ClampInt(budgetBonusBp, 0, MaxBudgetBonusBp);
            if (applied <= 0)
            {
                return baseBudget;
            }

            double scaled = baseBudget * (1.0 + applied / (double)BasisPointsFull);
            if (scaled <= 0.0)
            {
                return 0;
            }

            if (scaled >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return (int)Math.Round(scaled, MidpointRounding.ToEven);
        }

        public static int BudgetBonusAmount(int baseBudget, int budgetBonusBp)
        {
            int scaled = ScaleBudget(baseBudget, budgetBonusBp);
            if (baseBudget <= 0)
            {
                return 0;
            }

            return scaled - baseBudget;
        }

        // 多份同角色苗床并存时，取最高好感度/信任度；无匹配时 captured=false。
        public static int SelectBestStat(IEnumerable<int> matchedValues, out bool captured)
        {
            captured = false;
            if (matchedValues == null)
            {
                return 0;
            }

            int best = int.MinValue;
            foreach (int value in matchedValues)
            {
                if (!captured || value > best)
                {
                    best = value;
                    captured = true;
                }
            }

            return captured ? best : 0;
        }

        public static int SelectBestAffection(IEnumerable<int> matchedAffections, out bool captured)
        {
            return SelectBestStat(matchedAffections, out captured);
        }

        public static int SelectBestTrust(IEnumerable<int> matchedTrusts, out bool captured)
        {
            return SelectBestStat(matchedTrusts, out captured);
        }

        public static int RawBaseAcceptPercent(int percent, int factionRepBonus, bool isEventCustomer, int dealMakerBonus)
        {
            int absPercent = Math.Abs(percent);
            int eventBonus = isEventCustomer ? 15 : 0;
            return 100 - absPercent * 2 + factionRepBonus + eventBonus + dealMakerBonus;
        }

        public static int RawLeaveFloorPercent(int percent, int factionRepBonus, bool isEventCustomer)
        {
            int absPercent = Math.Abs(percent);
            int eventBonus = isEventCustomer ? 15 : 0;
            // 与 Unity Mathf.RoundToInt(100f - absPercent * 1.2f + factionRepBonus + eventBonus) 保持银行家舍入一致
            float raw = 100f - absPercent * 1.2f + factionRepBonus + eventBonus;
            return (int)Math.Round(raw, MidpointRounding.ToEven);
        }

        public static FamiliarBodyBargainOdds ComputeOdds(
            int rawBaseAcceptPercent,
            int rawLeaveFloorPercent,
            int successBonusBp,
            bool alwaysRejectBadBargain,
            bool staysAfterFailedBargain,
            bool isAug)
        {
            if (isAug)
            {
                return new FamiliarBodyBargainOdds(0, BasisPointsFull, 0, 0);
            }

            int appliedBonus = 0;
            int acceptBp;
            if (alwaysRejectBadBargain)
            {
                acceptBp = 0;
            }
            else
            {
                appliedBonus = ClampInt(successBonusBp, 0, MaxSuccessBonusBp);
                long rawAcceptBp = (long)rawBaseAcceptPercent * 100L + appliedBonus;
                acceptBp = ClampLong(rawAcceptBp, 0, BasisPointsFull);
            }

            int leaveFloorBp = ClampLong((long)rawLeaveFloorPercent * 100L, 0, BasisPointsFull);
            int walkOutBp;
            int refuseBp;
            if (staysAfterFailedBargain)
            {
                walkOutBp = 0;
                refuseBp = BasisPointsFull - acceptBp;
            }
            else
            {
                int stayUpperBp = Math.Max(acceptBp, leaveFloorBp);
                walkOutBp = BasisPointsFull - stayUpperBp;
                refuseBp = stayUpperBp - acceptBp;
            }

            return new FamiliarBodyBargainOdds(acceptBp, refuseBp, walkOutBp, appliedBonus);
        }

        // 将万分比精确判定结果映射回原版 BargainUIManager 的整数 randomInt 分支，
        // 使原版 OfferMarkup / DemandBuyingDiscount 的所有状态更新、预算扣除与对话逻辑完全保留且零漂移。
        public static int SyntheticVanillaRoll(
            FamiliarBodyBargainOutcome outcome,
            int rawLeaveFloorPercent,
            bool staysAfterFailedBargain)
        {
            switch (outcome)
            {
                case FamiliarBodyBargainOutcome.Accept:
                    return int.MinValue;
                case FamiliarBodyBargainOutcome.Reject:
                    return staysAfterFailedBargain ? int.MaxValue : rawLeaveFloorPercent - 1;
                default:
                    return int.MaxValue;
            }
        }

        public static string FormatNumber(int basisPoints)
        {
            if (basisPoints < 0)
            {
                return "-" + FormatNumber(-basisPoints);
            }

            int whole = basisPoints / 100;
            int frac = basisPoints % 100;
            if (frac == 0)
            {
                return whole.ToString();
            }

            if (frac % 10 == 0)
            {
                return whole + "." + (frac / 10);
            }

            return whole + "." + frac.ToString("00");
        }

        public static string FormatPercent(int basisPoints)
        {
            return FormatNumber(basisPoints) + "%";
        }

        public static string FormatSignedPercent(int basisPoints)
        {
            if (basisPoints < 0)
            {
                return FormatPercent(basisPoints);
            }

            return "+" + FormatPercent(basisPoints);
        }

        static int ClampInt(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        static int ClampLong(long value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : (int)value;
        }
    }

    // 访客与玩家持有苗床的匹配纯规则（隔离改造体/电子苗床/女儿/无身份键拾荒随机苗床/非持有物）。
    public static class FamiliarBodyMatchRules
    {
        public const string AugIdentityKey = "改造体";
        public const string MentorIdentityKey = "special:lewd_meme_SpecialNPC.mentor";
        public const string OfficerLunIdentityKey = OfficerLunRules.IdentityKey;

        public static bool IsCapturedSeedbedMatch(
            bool visitorIsAug,
            bool visitorIsJackson,
            bool visitorIsMentor,
            bool visitorIsOfficerLun,
            bool visitorIsSpecial,
            string visitorName,
            string visitorKey,
            bool itemIsOwned,
            bool itemIsFemaleMaiden,
            bool itemIsFromClient,
            bool itemIsDaughter,
            bool itemIsElectronic,
            bool itemIsAugmented,
            bool itemIsJacksonMaiden,
            bool itemIsMentorMaiden,
            bool itemIsOfficerLunMaiden,
            bool itemIsSpecialMaiden,
            string itemName,
            string itemKey)
        {
            if (visitorIsAug)
            {
                return false;
            }

            if (!itemIsOwned || !itemIsFemaleMaiden || itemIsFromClient || itemIsDaughter || itemIsElectronic || itemIsAugmented)
            {
                return false;
            }

            if (itemKey == AugIdentityKey)
            {
                return false;
            }

            if (visitorIsJackson)
            {
                return itemIsJacksonMaiden;
            }

            if (visitorIsMentor)
            {
                return itemIsMentorMaiden || itemKey == MentorIdentityKey;
            }

            if (visitorIsOfficerLun)
            {
                return itemIsOfficerLunMaiden
                    || itemKey == OfficerLunIdentityKey
                    || OfficerLunRules.IsMaiden(itemKey, null, itemName);
            }

            if (visitorIsSpecial)
            {
                if (!string.IsNullOrEmpty(visitorKey) && !string.IsNullOrEmpty(itemKey))
                {
                    return itemKey == visitorKey;
                }

                return itemIsSpecialMaiden
                    && string.IsNullOrEmpty(itemKey)
                    && !string.IsNullOrEmpty(visitorName)
                    && itemName == visitorName;
            }

            // 普通顾客：必须匹配姓名且苗床具备来自顾客的身份 key（排除随机拾荒生成的同名陌生苗床）。
            if (string.IsNullOrEmpty(visitorName) || itemName != visitorName)
            {
                return false;
            }

            if (string.IsNullOrEmpty(itemKey))
            {
                return false;
            }

            if (string.IsNullOrEmpty(visitorKey))
            {
                return true;
            }

            return itemKey == visitorKey;
        }
    }
}
