using System;
using System.Collections.Generic;

namespace Lewd_Meme_Seedbed_Expansion
{
    public static class GuestChance
    {
        public const int MinCharge = 100;
        public const int ReputationRate = 85;
        public const int StatRate = 50;
        public const int FedBonus = 1500;
        public const int ExcessChargeRate = 25;
        public const int Full = 10000;

        public static bool CanCorrupt(int charge)
        {
            return charge >= MinCharge;
        }

        public static int ChargeBonus(int charge)
        {
            if (charge <= MinCharge)
            {
                return 0;
            }

            return (charge - MinCharge) * ExcessChargeRate;
        }

        public static int Of(int reputation, int affection, int luck, bool fed = false, int trust = 0, int charge = -1)
        {
            int basisPoints = reputation * ReputationRate
                + (affection + luck + trust) * StatRate
                + (fed ? FedBonus : 0);
            if (charge >= 0)
            {
                basisPoints += ChargeBonus(charge);
            }

            if (basisPoints < 0)
            {
                return 0;
            }

            if (basisPoints > Full)
            {
                return Full;
            }

            return basisPoints;
        }

        public static bool Succeeds(int basisPoints, int roll)
        {
            return roll >= 0 && roll < basisPoints;
        }

        public static string Format(int basisPoints)
        {
            if (basisPoints < 0)
            {
                return "-" + Format(-basisPoints);
            }

            int whole = basisPoints / 100;
            int frac = basisPoints % 100;
            if (frac == 0)
            {
                return whole + "%";
            }

            if (frac % 10 == 0)
            {
                return whole + "." + (frac / 10) + "%";
            }

            return whole + "." + frac.ToString("00") + "%";
        }
    }

    public static class TentacleLustRules
    {
        public const int BaseMaxCharge = 100;
        public const int UpgradedMaxCharge = 200;
        public const int UpgradeThreshold = 100;
        public const int CorruptCost = 100;
        public const int GuestRefund = 10;
        public const int TouchRefillCost = 50;

        public static bool IsUpgraded(int erodedCount)
        {
            return erodedCount >= UpgradeThreshold;
        }

        public static int MaxChargeForCount(int erodedCount)
        {
            return IsUpgraded(erodedCount) ? UpgradedMaxCharge : BaseMaxCharge;
        }

        public static int ClampCharge(int charge, int erodedCount)
        {
            int max = MaxChargeForCount(erodedCount);
            if (charge < 0)
            {
                return 0;
            }

            return charge > max ? max : charge;
        }

        public static int NextCount(int currentCount)
        {
            if (currentCount < 0)
            {
                return 1;
            }

            return currentCount == int.MaxValue ? int.MaxValue : currentCount + 1;
        }

        public static int RechargeGain(int currentCharge, int amount, int erodedCount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            int max = MaxChargeForCount(erodedCount);
            int clamped = ClampCharge(currentCharge, erodedCount);
            int room = max - clamped;
            if (room <= 0)
            {
                return 0;
            }

            return amount < room ? amount : room;
        }

        public static int ChargeAfterCorrupt(int chargeBefore, int erodedCountBefore, bool isGuest)
        {
            int nextCount = NextCount(erodedCountBefore);
            int afterSpend = ClampCharge(chargeBefore - CorruptCost, nextCount);
            if (isGuest)
            {
                return ClampCharge(afterSpend + GuestRefund, nextCount);
            }

            return afterSpend;
        }

        public static int ChargeAfterTouchRefill(int chargeBefore, int erodedCount)
        {
            int clamped = ClampCharge(chargeBefore, erodedCount);
            if (clamped < TouchRefillCost)
            {
                return clamped;
            }

            return ClampCharge(clamped - TouchRefillCost, erodedCount);
        }
    }

    public static class PerfumeCorruptRules
    {
        public const string VanillaPerfumeId = "pheromone_perfume";
        public const int CorruptCost = TentacleLustRules.CorruptCost;
        public const int OutputUses = 3;

        public static bool IsVanillaPerfumeId(string itemId)
        {
            return itemId == VanillaPerfumeId;
        }

        // 不限制原版费洛蒙香水的剩余耐久，任意剩余次数均可侵蚀；产出固定为满耐久（3 次）的本源费洛蒙信息素。
        public static bool CanErode(string itemId, int tentacleCharge)
        {
            return IsVanillaPerfumeId(itemId) && tentacleCharge >= CorruptCost;
        }

        public static int ChargeAfterErode(int chargeBefore, int erodedCountBefore)
        {
            return TentacleLustRules.ChargeAfterCorrupt(chargeBefore, erodedCountBefore, false);
        }
    }

    // “本源”费洛蒙信息素陈化显示规则（无 Unity / Harmony 依赖，供单元测试覆盖）：
    //   - 每晚自然 +1 天，催陈器可额外催陈；达到 TouchDays（10）天变成「触及」。
    //   - 提示框显示「陈化值 current/max」，current 取 AgableHelper.AGE_INT 与遗留 ORIGIN_PHEROMONE_AGE 的较大值。
    public static class PheromoneAgeRules
    {
        public const string OriginId = "pheromone_pheromone";
        public const string TouchId = "mind_altering_pheromone";
        public const int TouchDays = 10;

        public static bool ShouldShow(string itemId)
        {
            return itemId == OriginId;
        }

        public static int ResolveAge(int agableAge, int legacyAge)
        {
            int age = agableAge > legacyAge ? agableAge : legacyAge;
            return age < 0 ? 0 : age;
        }

        public static bool ReadyToConvert(int age)
        {
            return age >= TouchDays;
        }

        public static string FormatFallback(int age, int maxDays = TouchDays)
        {
            return string.Format("陈化值 {0}/{1}", age < 0 ? 0 : age, maxDays);
        }
    }

    public static class FailureCost
    {
        public const double RepFactor = 0.67;

        public static int Crime(bool semenFed)
        {
            if (!semenFed)
            {
                return 20;
            }

            return (int)Math.Round(20 * 0.85, MidpointRounding.AwayFromZero);
        }

        public static double ReputationLoss(bool semenFed, bool intimidating)
        {
            double loss = 1;
            if (semenFed)
            {
                loss *= RepFactor;
            }

            if (intimidating)
            {
                loss *= RepFactor;
            }

            return loss;
        }
    }

    public static class MaidenSellPrice
    {
        public static long Adjust(long written, long mainModPrice, int day)
        {
            long price = written > 0 ? written : mainModPrice;
            if (price <= 0 || day >= 14)
            {
                return price < 0 ? 0 : price;
            }

            price = (long)Math.Round(price * 0.9, MidpointRounding.AwayFromZero);
            return price < 1 ? 1 : price;
        }
    }

    // 电子苗床产出模型（梯度式，无概率）。
    //   核心目的：喂电子零件(common_electronic) → 解锁「限制AI芯片」(capped)；
    //             喂「限制AI芯片」(capped) → 额外产出「不限制AI芯片」(uncapped，更高级)。
    //   硬门槛：喂满对应物品才启动；每苗床各自记一个 tick，每 2 天结算一次。
    public static class MaidenOutput
    {
        public const string ElectronicId = "common_electronic";         // 普通电子零件
        public const string CappedId = "system_capped_neural_core";     // 限制AI芯片
        public const string UncappedId = "system_uncapped_neural_core"; // 不限制AI芯片

        public const int PartsThreshold = 5;   // 电子零件硬门槛（喂满 5 个）
        public const int CoresThreshold = 5;   // 限制AI芯片硬门槛（喂满 5 个）
        public const int Interval = 2;          // 每 2 天（每苗床自记 tick）

        public static bool IsOutputItemId(string itemId)
        {
            return itemId == CappedId || itemId == UncappedId;
        }

        public static bool CanAcceptFeed(string itemId, int currentParts, int currentCores)
        {
            if (itemId == ElectronicId)
            {
                return currentParts < PartsThreshold;
            }

            if (itemId == CappedId)
            {
                return currentCores < CoresThreshold;
            }

            return false;
        }

        public static int NextTick(int currentTick, int dueCount, int placedCount)
        {
            int candidate = currentTick + 1;
            if (dueCount > 0 && placedCount <= 0)
            {
                return currentTick;
            }

            return candidate;
        }

        public static TDelegate CombineUnique<TDelegate>(TDelegate existing, TDelegate handler)
            where TDelegate : Delegate
        {
            if (handler == null)
            {
                return existing;
            }

            if (existing != null)
            {
                Delegate[] list = existing.GetInvocationList();
                for (int i = 0; i < list.Length; i++)
                {
                    if (Equals(list[i], handler))
                    {
                        return existing;
                    }
                }
            }

            return (TDelegate)Delegate.Combine(existing, handler);
        }

        public static TDelegate RemoveHandler<TDelegate>(TDelegate existing, TDelegate handler)
            where TDelegate : Delegate
        {
            if (existing == null || handler == null)
            {
                return existing;
            }

            return (TDelegate)Delegate.RemoveAll(existing, handler);
        }

        // 第 tick 夜应产出的物品 id（硬门槛 + 周期，无随机）。
        public static List<string> Due(int parts, int cores, int tick)
        {
            var due = new List<string>();
            if (tick <= 0 || tick % Interval != 0)
            {
                return due;
            }

            if (parts >= PartsThreshold)
            {
                due.Add(CappedId);
            }

            if (cores >= CoresThreshold)
            {
                due.Add(UncappedId);
            }

            return due;
        }
    }

    public enum GuestErosionBlockReason
    {
        None = 0,
        InspectionOrEvent = 1,
        NotArrived = 2,
        DialogueChoiceActive = 3
    }

    // 顾客侵蚀与对话安全门控纯规则：与 Unity / 游戏对象解耦，便于单元测试全覆盖。
    // ClientIntent 枚举值对应 Assembly-CSharp.StoreClient.ClientIntent：
    // INSPECTION = 4, DIALOGUE = 5, RENT = 7。
    public static class GuestErosionRules
    {
        public const int IntentInspection = 4;
        public const int IntentDialogue = 5;
        public const int IntentRent = 7;

        public static bool IsInspectionOrEvent(int clientIntent, bool dismissable)
        {
            if (!dismissable)
            {
                return true;
            }

            return clientIntent == IntentInspection
                || clientIntent == IntentDialogue
                || clientIntent == IntentRent;
        }

        public static GuestErosionBlockReason Evaluate(
            bool hasClient,
            int clientIntent,
            bool dismissable,
            bool isClientArrived,
            bool isClientBeingArrested,
            bool isHandlingShootout,
            bool isShot,
            bool hasActiveChoiceBubbles,
            bool currentDialogHasChoices,
            bool hasPausedConversation,
            bool isSecMonologuePlaying,
            bool hasPendingEndAction)
        {
            if (!hasClient)
            {
                return GuestErosionBlockReason.NotArrived;
            }

            if (IsInspectionOrEvent(clientIntent, dismissable))
            {
                return GuestErosionBlockReason.InspectionOrEvent;
            }

            if (!isClientArrived || isClientBeingArrested || isHandlingShootout || isShot)
            {
                return GuestErosionBlockReason.NotArrived;
            }

            if (hasActiveChoiceBubbles
                || currentDialogHasChoices
                || hasPausedConversation
                || isSecMonologuePlaying
                || hasPendingEndAction)
            {
                return GuestErosionBlockReason.DialogueChoiceActive;
            }

            return GuestErosionBlockReason.None;
        }

        public static bool CanFleeOnFailure(
            bool hasClient,
            int clientIntent,
            bool dismissable,
            bool hasActiveChoiceBubbles,
            bool currentDialogHasChoices,
            bool hasPausedConversation,
            bool isSecMonologuePlaying,
            bool hasPendingEndAction)
        {
            if (!hasClient || IsInspectionOrEvent(clientIntent, dismissable))
            {
                return false;
            }

            return !hasActiveChoiceBubbles
                && !currentDialogHasChoices
                && !hasPausedConversation
                && !isSecMonologuePlaying
                && !hasPendingEndAction;
        }
    }

    public static class CommonSenseSpeechRules
    {
        public const float EndActionSafetyMargin = 0.15f;
        public const float MaxTrackedEndActionDelay = 5.0f;

        public static bool ShouldSuppress(int clientIntent, bool dismissable)
        {
            return GuestErosionRules.IsInspectionOrEvent(clientIntent, dismissable);
        }

        public static float ComputeEndActionDeadline(float nowUnscaled, float endActionDelay)
        {
            float clampedDelay = endActionDelay;
            if (clampedDelay < 0f || float.IsNaN(clampedDelay))
            {
                clampedDelay = 0f;
            }
            else if (clampedDelay > MaxTrackedEndActionDelay)
            {
                clampedDelay = MaxTrackedEndActionDelay;
            }

            return nowUnscaled + clampedDelay + EndActionSafetyMargin;
        }

        public static bool CanSpeakNow(
            bool isCurrentVisit,
            bool isClientArrived,
            bool isClientBeingArrested,
            bool isHandlingShootout,
            bool isAboutToStartMainDialog,
            bool isShot,
            bool hasMainDialogue,
            bool isMainDialogueStarted,
            bool hasCurrentDialog,
            bool hasPausedConversation,
            bool isSecMonologuePlaying,
            bool hasActiveChoiceBubbles,
            bool hasPendingEndAction)
        {
            if (!isCurrentVisit)
            {
                return false;
            }

            if (!isClientArrived || isClientBeingArrested || isHandlingShootout)
            {
                return false;
            }

            if (isAboutToStartMainDialog || isShot)
            {
                return false;
            }

            if (hasMainDialogue && !isMainDialogueStarted)
            {
                return false;
            }

            if (hasCurrentDialog || hasPausedConversation || isSecMonologuePlaying)
            {
                return false;
            }

            if (hasActiveChoiceBubbles || hasPendingEndAction)
            {
                return false;
            }

            return true;
        }
    }
}
