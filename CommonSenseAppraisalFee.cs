using System;
using HarmonyLib;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 常识改变对鉴定服务费（APPRAISAL_SERVICE）的结算补丁。
    // 原版鉴定费不写 StoreClient.serviceCost，而在 AppraisalServiceHelper.GiveAppraisalFee
    // 按 baseFee + 估价抽成 直接加到玩家现金；因此在此按卖出加价 +35%（向 0 取整）提高收益。
    [HarmonyPatch(typeof(AppraisalServiceHelper), nameof(AppraisalServiceHelper.GiveAppraisalFee))]
    static class CommonSenseAppraisalFeePatch
    {
        static bool Prefix(int value, int precision, int correctValue)
        {
            if (!CommonSense.ShouldBoostAppraisalFee())
            {
                return true;
            }

            try
            {
                int baseFee = AppraisalRankHelper.GetBaseFee();
                int feePercent = AppraisalRankHelper.GetFeePercent(precision);
                int variableFee = RNG.CalculatePercentage(value, feePercent);
                int rawTotal = variableFee + baseFee;
                int total = CommonSenseServiceCostRules.EffectiveAppraisalFee(
                    rawTotal,
                    true,
                    CommonSenseServiceCostRules.Percent);

                // 回执分项与合计同一套加价，差额归入基础费，避免二次取整漂移。
                int shownVariable = CommonSenseServiceCostRules.ApplySellMarkup(
                    variableFee,
                    CommonSenseServiceCostRules.Percent);
                int shownBase = total - shownVariable;
                if (shownBase < 0)
                {
                    shownBase = 0;
                    shownVariable = total;
                }

                string text = AppraisalServiceHelper.SetString(
                    shownVariable,
                    shownBase,
                    feePercent,
                    QualityName(precision),
                    "",
                    value,
                    correctValue);

                PlayerStore.Instance.playerCash += total;
                // 不直接引用 AudioSource（避免引入未列出的 UnityEngine.AudioModule）。
                NegociationUIManager ui = NegociationUIManager.Instance;
                if (ui != null)
                {
                    object audio = ModReflect.Get(ui, "audioSourceCashRegister");
                    if (audio != null)
                    {
                        ModReflect.Call(audio, "Play");
                    }
                }

                PlayerStore.Instance.AddDirectSellingItemToTable(
                    PreBuiltItemHelper.CreatePaperWithText(
                        text,
                        LocHelper.GetLocalizedMechanic("appraisal_slip_name")),
                    isOwend: true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 常识改变鉴定服务费加成失败，回退原版: " + ex.Message);
                return true;
            }

            return false;
        }

        static string QualityName(int precision)
        {
            switch (precision)
            {
                case 1:
                    return LocHelper.GetLocalizedMechanic("appraisal_quality_perfect");
                case 2:
                    return LocHelper.GetLocalizedMechanic("appraisal_quality_excellent");
                case 3:
                    return LocHelper.GetLocalizedMechanic("appraisal_quality_good");
                case 4:
                    return LocHelper.GetLocalizedMechanic("appraisal_quality_mediocre");
                default:
                    return LocHelper.GetLocalizedMechanic("appraisal_quality_awful");
            }
        }
    }
}
