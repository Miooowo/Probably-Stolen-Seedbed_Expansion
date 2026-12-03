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
}
