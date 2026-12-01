using System;
using System.Collections.Generic;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    static class TentacleEvolution
    {
        public const string ErodedCountTag = "TENTACLE_ERODED_COUNT";
        const string TentacleId = "corrupt_tentacle";
        const string DefaultDescription =
            "具有侵蚀能力的触手，能够将物品侵蚀成为你身体的一部分。\n\n{0}\n{1}\n· 每天自动恢复 10 点\n· 把【触手精液】拖到它身上，恢复 10 点\n· 淫力满 100 时，把下面这些【拖到它身上】，\n\u3000可以将其侵蚀为一个【触手苗床箱】：\n\u3000工程铸造厂物资箱 / 后勤服务部物资箱 / 医疗舱物资箱 /\n\u3000治安部物证柜 / 治安部物资箱 / 储藏区 / 储藏区（扩建）\n· 带【重要物品】标签的东西（剧情道具之类）一律侵蚀不了";

        public static bool IsTentacle(GameItem item)
        {
            return item != null && item.identifier == TentacleId;
        }

        public static int GetCount(GameItem tentacle)
        {
            if (!IsTentacle(tentacle))
            {
                return 0;
            }

            int raw = ItemFactory.GetInt(tentacle, ErodedCountTag);
            return raw < 0 ? 0 : raw;
        }

        public static int MaxCharge(GameItem tentacle)
        {
            if (!IsTentacle(tentacle))
            {
                return TentacleLustRules.BaseMaxCharge;
            }

            return TentacleLustRules.MaxChargeForCount(GetCount(tentacle));
        }

        public static int ClampCharge(GameItem tentacle, int value)
        {
            return TentacleLustRules.ClampCharge(value, GetCount(tentacle));
        }

        public static void OnCorruptSuccess(GameItem tentacle)
        {
            if (!IsTentacle(tentacle))
            {
                return;
            }

            try
            {
                int before = GetCount(tentacle);
                int after = TentacleLustRules.NextCount(before);
                ItemFactory.SetInt(tentacle, ErodedCountTag, after);
                int max = TentacleLustRules.MaxChargeForCount(after);
                Debug.Log("[苗床顾客侵蚀] 触手累计侵蚀 " + after + " 次（最大淫力 " + max + "）");
                if (!TentacleLustRules.IsUpgraded(before) && TentacleLustRules.IsUpgraded(after))
                {
                    Toast.Show(Loc.Text(
                        "tentacle_max_lust_unlocked",
                        "侵蚀性触手已累计侵蚀 {0} 次，自身最大淫力提升至 {1}！",
                        TentacleLustRules.UpgradeThreshold,
                        TentacleLustRules.UpgradedMaxCharge));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 记录触手侵蚀次数失败: " + ex.Message);
            }
        }

        public static string FormatLustLine(GameItem tentacle, out bool isFull)
        {
            int charge = CorruptTentacle.GetCharge(tentacle);
            int max = MaxCharge(tentacle);
            isFull = charge >= max;
            string line = Loc.Text("tentacle_lust_line", "淫力 {0} / {1}", charge, max);
            if (isFull)
            {
                line += Loc.Text("tentacle_lust_full", "\u3000（已充满）");
            }

            return line;
        }

        public static string FormatTraitLine(GameItem tentacle, out bool upgraded)
        {
            int count = GetCount(tentacle);
            upgraded = TentacleLustRules.IsUpgraded(count);
            if (upgraded)
            {
                return Loc.Text(
                    "tentacle_eroded_unlocked",
                    "特性：累计侵蚀 {0} 次，自身最大淫力提升至 {1}",
                    count,
                    TentacleLustRules.UpgradedMaxCharge);
            }

            return Loc.Text(
                "tentacle_eroded_progress",
                "累计侵蚀 {0} / {1}（满 {1} 次后自身最大淫力提升至 {2}）",
                count,
                TentacleLustRules.UpgradeThreshold,
                TentacleLustRules.UpgradedMaxCharge);
        }

        public static void RefreshDescription(GameItem tentacle)
        {
            if (!IsTentacle(tentacle))
            {
                return;
            }

            try
            {
                string lustLine = FormatLustLine(tentacle, out _);
                string traitLine = FormatTraitLine(tentacle, out _);
                tentacle.shortDescription = Loc.Text("tentacle_desc", DefaultDescription, lustLine, traitLine);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 刷新触手描述失败: " + ex.Message);
            }
        }

        public static void WriteTooltip(RichTextBuilder builder, GameItem tentacle)
        {
            if (builder == null || !IsTentacle(tentacle))
            {
                return;
            }

            try
            {
                string lustLine = FormatLustLine(tentacle, out bool isFull);
                string traitLine = FormatTraitLine(tentacle, out bool upgraded);
                builder.AddEmptyLine(2);
                builder.AddLine(
                    lustLine,
                    false,
                    (RenderHandler.ColorPalette)(isFull ? 8035658 : 4367018),
                    false,
                    false,
                    false,
                    false,
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1));
                builder.AddLine(
                    traitLine,
                    false,
                    upgraded ? RenderHandler.ColorPalette.LightOrange : RenderHandler.ColorPalette.LightCyan,
                    upgraded,
                    false,
                    false,
                    false,
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1));
                builder.AddLine(
                    Loc.Text("tentacle_tag_line", "【触手】"),
                    false,
                    (RenderHandler.ColorPalette)11567781,
                    false,
                    false,
                    false,
                    false,
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 渲染触手提示失败: " + ex.Message);
            }
        }

        public static void RefreshAllLive()
        {
            try
            {
                List<GameItem> list = CorruptTentacle.Instances;
                if (list == null)
                {
                    return;
                }

                GameItem[] copy = list.ToArray();
                for (int i = 0; i < copy.Length; i++)
                {
                    if (IsTentacle(copy[i]))
                    {
                        CorruptTentacle.RefreshTooltip(copy[i]);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 刷新存量触手描述失败: " + ex.Message);
            }
        }
    }
}
