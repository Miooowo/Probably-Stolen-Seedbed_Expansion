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

        // 整数接口只有真正必成时才能显示 100%；悬浮提示仍显示精确的小数。
        public int AcceptPercentRounded => AcceptBp == FamiliarBodyRules.BasisPointsFull
            ? 100 : Math.Min(99, (AcceptBp + 50) / 100);

        public int WalkOutPercentRounded => Math.Min(100 - AcceptPercentRounded, (WalkOutBp + 50) / 100);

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
    //   - 每 1 点苗床好感度提升 0.5%（50 万分比）议价预算，下限 0%，上限 200%（20000 万分比，好感 >= 400 封顶）；
    //     预算加成按 预算 × (1 + 加成) 乘在顾客 clientBudget 上。
    //   - 每 1 点苗床信任度提升 0.5%（50 万分比）议价成功率，下限 0%，上限 60%（6000 万分比，信任 >= 120 封顶）。
    //   - 成功率仅作用于「增加售价」(Markup = 1) 与「要求进价折扣」(BuyingDiscount = 3)。
    //   - 成功率判定与 UI 显示统一基于万分比 [0, 10000]，确保小数精度完全一致。
    public static class FamiliarBodyRules
    {
        public const int BasisPointsFull = 10000;

        public const int BudgetBonusPerAffectionBp = 50;
        public const int MaxBudgetBonusBp = 20000;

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

        // 具名角色会因任务、来访目的、更换立绘而使用不同的 identifier。
        // 仅归并已知的专属立绘，普通顾客仍按姓名 + 顾客池分类匹配。
        public static string SpecialIdentity(string clientId, string sprite)
        {
            string listed = ListedSeedbedRules.ResolveVisitorKey(clientId, false, false);
            if (listed != null)
            {
                return ListedSeedbedRules.CaptureIdentityKey(listed);
            }

            // 早期特殊客人格未写 MAIDEN_SPRITE_SRC；同一剧情的其他角色不可只按前缀归并。
            switch (clientId)
            {
                case "georgio1": case "georgio1_1": case "georgio2": case "georgio3": case "georgio4":
                case "georgio_backpack": case "georgio_assistance": case "georgio_luck_intro":
                case "georgio_luck_sale": case "georgio_nuclear_waste": case "georgioLoan": case "georgioLoanPayback":
                    sprite = "george"; break;
                case "mentor": case "mentorAfterhours": case "mentor_event_tip": case "mentor_visual_inspection":
                case "mentor_outro": case "mentor_display_case": case "mentor_display_case_reminder":
                case "mentor_sec_record": case "mentor_permit": case "mentor_shotgun": case "mentor_bargain":
                    sprite = "mentor"; break;
                case "landlord": case "landlordVending": case "landlord_wholesale": sprite = "landlord"; break;
                case "insuranceIntroduction": case "wild2": case "wildMarketplaceIntro": case "wild_bailout":
                case "wild_upgrade_reminder": case "wild_network_reminder": case "wild_deed_visit": case "wild_grandpa_cheng":
                    sprite = "joe"; break;
                case "eleanorIntro": case "eleanor2": case "eleanor3": case "eleanor4": case "eleanor5":
                case "eleanor6": case "eleanor7": case "eleanor8": case "eleanor9":
                case "eleanorScav": case "eleanorWarned": case "eleanorFreed": return "special:eleanor";
                case "serpico1": case "serpico3": case "serpico4": case "serpico6": case "serpico7": return "special:serpico";
                case "nellis1": case "nellis2": case "nellis3": case "nellis4": return "special:nellis";
                case "janitorIntroduction": case "janitorUEIntroduction": case "janitorUEIntroductionFence":
                case "sawyerButcherOffer": case "sawyer_grandpa_cheng": return "special:sawyer";
                case "grandpa_cheng_intro": case "grandpa_cheng_2": case "grandpa_cheng_3":
                case "grandpa_cheng_ill": return "special:grandpa_cheng";
                case "caseEnjoyer": case "caseEnjoyerReturning": return "special:case_enjoyer";
                case "wanted1_return": return "special:wanted1";
                case "wanted2_return": return "special:wanted2";
                case "wanted3": sprite = "wanted3"; break;
                case "wanted4Normal": return "special:wanted4";
                case "wanted5morning": case "louBombVisit": return "special:wanted5";
                case "wanted8_weekly": case "wanted8_return": case "wanted8_vandal": return "special:wanted8";
                // 两家送货员共用同一立绘，仅合并各自的免费与付费来访。
                case "courrierRedImpFree": return "special:courrierRedImp";
                case "courrierMiningFree": return "special:courrierMining";
            }

            switch (sprite)
            {
                case "mentor": return MentorIdentityKey;
                case "joe": return ListedSeedbedRules.CaptureIdentityKey(ListedSeedbedRules.KeyJoe);
                case "landlord": return ListedSeedbedRules.CaptureIdentityKey(ListedSeedbedRules.KeyLandlord);
                case "inventor": return "special:inventor";
                case "george": return ListedSeedbedRules.CaptureIdentityKey(ListedSeedbedRules.KeyGeorgio);
                case "wanted3": return ListedSeedbedRules.CaptureIdentityKey(ListedSeedbedRules.KeyArthur);
                case "eleanor1": case "eleanor2": case "eleanor3":
                case "eleanor_scav": case "eleanor_rev": return "special:eleanor";
                case "serpico": case "serpico_scav": case "serpico_rev": return "special:serpico";
                case "nellis": case "sawyer": case "grandpa_cheng": case "case_enjoyer":
                case "wanted1": case "wanted2": case "wanted4": case "wanted5": case "wanted8":
                    return "special:" + sprite;
                default: return null;
            }
        }

        public static string SeedbedIdentity(string key, string sprite, bool special, string listingKey)
        {
            if (key == AugIdentityKey)
            {
                return key;
            }

            if (!string.IsNullOrEmpty(listingKey))
            {
                return ListedSeedbedRules.CaptureIdentityKey(listingKey);
            }

            bool specialKey = key != null && key.StartsWith("special:", StringComparison.Ordinal);
            if (!special && !specialKey)
            {
                return key;
            }

            return SpecialIdentity(specialKey ? key.Substring("special:".Length) : null, sprite) ?? key;
        }

        public static bool IsHeld(bool owned, bool inOwnedSeedbedSlot, bool inCurrentGrid)
        {
            return owned || (inOwnedSeedbedSlot && inCurrentGrid);
        }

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
                return itemIsJacksonMaiden || itemKey == "special:inventor";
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
