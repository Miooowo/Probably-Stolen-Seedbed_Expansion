using System;
using System.Collections.Generic;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 「苗床声望溢出转信用点」纯规则层（无 Unity / Harmony 依赖，供单元测试直接覆盖）：
    //   - 仅对已被捕获为玩家持有苗床的来访顾客生效（与「熟络肉体」同一适用范围）。
    //   - 阵营声望硬上限为 200；交易意图增益使未钳制值超过上限的部分为溢出。
    //   - 溢出按该顾客苗床转化率换成信用点；基础 0.25，每级 +0.25，上限 3.0。
    //   - 经验口径：累计「与该顾客交易时的意图声望增益」（含溢出部分，不含负向），每 100 点升 1 级。
    //   - 多份同角色苗床并存时，转化率取最高累计经验对应等级。
    public static class SeedbedRepOverflowRules
    {
        public const double FactionRepMax = 200.0;
        public const double BaseRate = 0.25;
        public const double RatePerLevel = 0.25;
        public const double MaxRate = 3.0;
        public const int RepPerLevel = 100;
        public const int XpMilliPerRep = 1000;
        public const int XpMilliPerLevel = RepPerLevel * XpMilliPerRep;
        public const int CreditMilliPerUnit = 1000;
        public const int MaxRateLevel = 11;

        public static double OverflowOf(double beforeRep, double intendedGain)
        {
            if (intendedGain <= 0.0)
            {
                return 0.0;
            }

            double unclamped = beforeRep + intendedGain;
            if (unclamped <= FactionRepMax)
            {
                return 0.0;
            }

            return unclamped - FactionRepMax;
        }

        public static int LevelOfXpMilli(int xpMilli)
        {
            if (xpMilli <= 0)
            {
                return 0;
            }

            return xpMilli / XpMilliPerLevel;
        }

        public static double ConversionRate(bool isCaptured, int xpMilli)
        {
            if (!isCaptured)
            {
                return 0.0;
            }

            int level = LevelOfXpMilli(xpMilli);
            if (level >= MaxRateLevel)
            {
                return MaxRate;
            }

            return BaseRate + level * RatePerLevel;
        }

        public static int AddXpMilli(int currentXpMilli, double intendedGain)
        {
            int safeCurrent = currentXpMilli < 0 ? 0 : currentXpMilli;
            if (intendedGain <= 0.0)
            {
                return safeCurrent;
            }

            long add = (long)Math.Round(intendedGain * XpMilliPerRep, MidpointRounding.ToEven);
            if (add <= 0L)
            {
                return safeCurrent;
            }

            long next = (long)safeCurrent + add;
            if (next >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return (int)next;
        }

        public static double CreditsFromOverflow(bool isCaptured, int xpMilli, double overflow)
        {
            if (!isCaptured || overflow <= 0.0)
            {
                return 0.0;
            }

            return overflow * ConversionRate(true, xpMilli);
        }

        public static void SplitCredits(double credits, int remainderMilli, out int pay, out int newRemainderMilli)
        {
            int safeRemainder = remainderMilli < 0 ? 0 : remainderMilli;
            double total = credits + safeRemainder / (double)CreditMilliPerUnit;
            if (total <= 0.0)
            {
                pay = 0;
                newRemainderMilli = safeRemainder;
                return;
            }

            if (total >= int.MaxValue)
            {
                pay = int.MaxValue;
                newRemainderMilli = 0;
                return;
            }

            pay = (int)Math.Floor(total);
            double frac = total - pay;
            int milli = (int)Math.Round(frac * CreditMilliPerUnit, MidpointRounding.ToEven);
            if (milli >= CreditMilliPerUnit)
            {
                if (pay < int.MaxValue)
                {
                    pay += 1;
                }

                milli -= CreditMilliPerUnit;
            }

            if (milli < 0)
            {
                milli = 0;
            }

            newRemainderMilli = milli;
        }

        public static int SelectBestXpMilli(IEnumerable<int> matchedXpMilli, out bool captured)
        {
            captured = false;
            if (matchedXpMilli == null)
            {
                return 0;
            }

            int best = int.MinValue;
            foreach (int value in matchedXpMilli)
            {
                if (!captured || value > best)
                {
                    best = value;
                    captured = true;
                }
            }

            return captured ? best : 0;
        }

        public static double XpFromMilli(int xpMilli)
        {
            if (xpMilli <= 0)
            {
                return 0.0;
            }

            return xpMilli / (double)XpMilliPerRep;
        }

        public static string FormatRate(double rate)
        {
            if (rate < 0.0)
            {
                return "-" + FormatRate(-rate);
            }

            int hundredths = (int)Math.Round(rate * 100.0, MidpointRounding.ToEven);
            int whole = hundredths / 100;
            int frac = hundredths % 100;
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

        public static string FormatXp(double xp)
        {
            if (xp < 0.0)
            {
                return "0";
            }

            int hundredths = (int)Math.Round(xp * 100.0, MidpointRounding.ToEven);
            int whole = hundredths / 100;
            int frac = hundredths % 100;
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

        // 飘字：仅在实际发放整数信用点 ≥ 1 时显示；小数余数累积不打扰玩家。
        // 同一次交易多次发放时用 MergeCreditPopupPay 合并为一次显示金额。
        public static bool ShouldShowCreditPopup(int payCredits)
        {
            return payCredits >= 1;
        }

        public static int MergeCreditPopupPay(int accumulated, int pay)
        {
            int safeAccumulated = accumulated < 0 ? 0 : accumulated;
            int safePay = pay < 0 ? 0 : pay;
            if (!ShouldShowCreditPopup(safePay))
            {
                return safeAccumulated;
            }

            long sum = (long)safeAccumulated + safePay;
            if (sum >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return (int)sum;
        }

        public static int CreditPopupDisplayAmount(int accumulatedPay)
        {
            int safe = accumulatedPay < 0 ? 0 : accumulatedPay;
            return ShouldShowCreditPopup(safe) ? safe : 0;
        }
    }
}
