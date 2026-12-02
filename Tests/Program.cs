using System;
using Lewd_Meme_Seedbed_Expansion;

static class Program
{
    static int failures;

    static void Main()
    {
        // 基础与声望比例（0.85%）
        Check(GuestChance.Of(0, 0, 0, false) == 0, "零加成是 0%");
        Check(GuestChance.Of(1, 0, 0, false) == 85, "1 点正声望是 0.85%");
        Check(GuestChance.Of(20, 0, 0, false) == 1700, "20 点正声望是 17%");
        Check(GuestChance.Of(37, 0, 0, false) == 3145, "37 点正声望是 31.45%");
        Check(GuestChance.Of(100, 0, 0, false) == 8500, "100 点声望是 85%");
        Check(GuestChance.Of(118, 0, 0, false) == 10000, "118 点声望超过 100% 时钳到 100%");
        Check(GuestChance.Of(-4, 0, 0, false) == 0, "负声望低于 0 时钳到 0%");
        Check(GuestChance.Of(-4, 0, 0, true) == 1160, "负声望先和使用过的精液相加再钳制（-3.4% + 15% = 11.6%）");

        // 精液、好感、幸运、信任
        Check(GuestChance.Of(0, 0, 0, false) == 0, "没有对顾客使用精液时不加成功率");
        Check(GuestChance.Of(0, 0, 0, true) == 1500, "对顾客用过精液额外 15%");
        Check(GuestChance.Of(100, 0, 0, true) == 10000, "100 声望 + 精液恰好 100%");
        Check(GuestChance.Of(0, 1, 0, false) == 50, "1 点好感是 0.5%");
        Check(GuestChance.Of(0, 0, 1, false) == 50, "1 点幸运是 0.5%");
        Check(GuestChance.Of(0, -4, 0, false) == 0, "负好感低于 0 时钳到 0%");
        Check(GuestChance.Of(1, -4, 10, false) == 385, "声望 1、好感 -4、幸运 10 是 3.85%");
        Check(GuestChance.Of(0, 0, 0, false, 1) == 50, "1 点信任是 0.5%");
        Check(GuestChance.Of(0, 0, 0, false, -4) == 0, "负信任低于 0 时钳到 0%");
        Check(GuestChance.Of(1, -4, 10, false, 2) == 485, "声望 1、好感 -4、幸运 10、信任 2 是 4.85%");
        Check(GuestChance.Of(0, -3, 0, true, 4) == 1550, "好感 -3、信任 4、精液是 15.5%");
        Check(GuestChance.Of(0, -10, 0, true) == 1000, "负好感先和使用过的精液相加再钳制（-5% + 15% = 10%）");

        // 淫力门槛（< 100 禁止侵蚀）与溢出加成（== 100 为 0%，> 100 每点 +0.25%）
        Check(!GuestChance.CanCorrupt(-1), "负淫力不可侵蚀顾客");
        Check(!GuestChance.CanCorrupt(0), "0 淫力不可侵蚀顾客");
        Check(!GuestChance.CanCorrupt(99), "99 淫力不可侵蚀顾客");
        Check(GuestChance.CanCorrupt(100), "100 淫力可以侵蚀顾客");
        Check(GuestChance.CanCorrupt(200), "200 淫力可以侵蚀顾客");
        Check(GuestChance.ChargeBonus(0) == 0, "0 淫力无额外加成");
        Check(GuestChance.ChargeBonus(99) == 0, "99 淫力无额外加成");
        Check(GuestChance.ChargeBonus(100) == 0, "100 淫力无额外加成");
        Check(GuestChance.ChargeBonus(101) == 25, "101 淫力额外 +0.25%");
        Check(GuestChance.ChargeBonus(102) == 50, "102 淫力额外 +0.5%");
        Check(GuestChance.ChargeBonus(104) == 100, "104 淫力额外 +1%");
        Check(GuestChance.ChargeBonus(150) == 1250, "150 淫力额外 +12.5%");
        Check(GuestChance.ChargeBonus(200) == 2500, "200 淫力额外 +25%");
        Check(GuestChance.Of(0, 0, 0, false, 0, 100) == 0, "只有 100 淫力时成功率是 0%");
        Check(GuestChance.Of(0, 0, 0, false, 0, 101) == 25, "只有 101 淫力时成功率是 0.25%");
        Check(GuestChance.Of(0, 0, 0, false, 0, 110) == 250, "只有 110 淫力时成功率是 2.5%");
        Check(GuestChance.Of(0, 0, 0, false, 0, 200) == 2500, "只有 200 淫力时成功率是 25%");
        Check(GuestChance.Of(100, 0, 0, false, 0, 100) == 8500, "100 声望 + 100 淫力是 85%");
        Check(GuestChance.Of(100, 0, 0, false, 0, 200) == 10000, "100 声望 + 200 淫力钳到 100%");
        Check(GuestChance.Of(1, -4, 10, false, 2, 101) == 510, "4.85% + 101 淫力（+0.25%）是 5.1%");

        // 触手累计侵蚀 100 次 → 自身最大淫力提升至 200
        Check(!TentacleLustRules.IsUpgraded(0), "0 次侵蚀未解锁 200 上限");
        Check(!TentacleLustRules.IsUpgraded(99), "99 次侵蚀未解锁 200 上限");
        Check(TentacleLustRules.IsUpgraded(100), "100 次侵蚀解锁 200 上限");
        Check(TentacleLustRules.IsUpgraded(150), "150 次侵蚀保持 200 上限");
        Check(TentacleLustRules.MaxChargeForCount(0) == 100, "初始最大淫力为 100");
        Check(TentacleLustRules.MaxChargeForCount(99) == 100, "第 99 次时最大淫力仍为 100");
        Check(TentacleLustRules.MaxChargeForCount(100) == 200, "第 100 次时最大淫力提升至 200");
        Check(TentacleLustRules.ClampCharge(150, 99) == 100, "未解锁前淫力钳在 100");
        Check(TentacleLustRules.ClampCharge(150, 100) == 150, "解锁后淫力允许保持 150");
        Check(TentacleLustRules.ClampCharge(250, 100) == 200, "解锁后淫力钳在 200");
        Check(TentacleLustRules.ClampCharge(-5, 100) == 0, "负淫力钳在 0");
        Check(TentacleLustRules.NextCount(99) == 100, "99 次成功侵蚀后递增到 100");
        Check(TentacleLustRules.RechargeGain(95, 10, 99) == 5, "未解锁时 95 淫力充能 10 只加 5（满 100）");
        Check(TentacleLustRules.RechargeGain(100, 10, 99) == 0, "未解锁时 100 淫力无法继续充能");
        Check(TentacleLustRules.RechargeGain(100, 10, 100) == 10, "解锁后 100 淫力可继续充能至 110");
        Check(TentacleLustRules.RechargeGain(195, 15, 100) == 5, "解锁后 195 淫力充能 15 只加 5（满 200）");
        Check(TentacleLustRules.RechargeGain(200, 10, 100) == 0, "解锁后 200 淫力已满无法继续充能");
        Check(TentacleLustRules.ChargeAfterCorrupt(100, 0, false) == 0, "100 淫力侵蚀普通物品后剩 0");
        Check(TentacleLustRules.ChargeAfterCorrupt(100, 0, true) == 10, "100 淫力侵蚀顾客后消耗 100 并回复 10 剩 10");
        Check(TentacleLustRules.ChargeAfterCorrupt(100, 99, true) == 10, "第 100 次侵蚀顾客后剩 10 且上限升至 200");
        Check(TentacleLustRules.ChargeAfterCorrupt(200, 100, false) == 100, "200 淫力侵蚀普通物品后剩 100");
        Check(TentacleLustRules.ChargeAfterCorrupt(200, 100, true) == 110, "200 淫力侵蚀顾客后消耗 100 并回复 10 剩 110");
        Check(TentacleLustRules.ChargeAfterCorrupt(150, 100, true) == 60, "150 淫力侵蚀顾客后剩 60");
        Check(TentacleLustRules.ChargeAfterTouchRefill(200, 100) == 150, "200 淫力给「触及」信息素充能扣 50 剩 150");
        Check(TentacleLustRules.ChargeAfterTouchRefill(150, 100) == 100, "150 淫力给「触及」信息素充能扣 50 剩 100");
        Check(TentacleLustRules.ChargeAfterTouchRefill(49, 100) == 49, "不足 50 淫力时「触及」信息素充能不扣淫力");

        // 原版费洛蒙香水侵蚀规则（100 淫力、不限原版残余耐久、产出满耐久 3 次、保留 200 上限余量）
        Check(PerfumeCorruptRules.IsVanillaPerfumeId("pheromone_perfume"), "识别原版费洛蒙香水 ID");
        Check(!PerfumeCorruptRules.IsVanillaPerfumeId("pheromone_pheromone"), "不把本源费洛蒙信息素当作原版香水");
        Check(!PerfumeCorruptRules.IsVanillaPerfumeId("mind_altering_pheromone"), "不把触及信息素当作原版香水");
        Check(!PerfumeCorruptRules.CanErode("pheromone_perfume", 0), "0 淫力不可侵蚀费洛蒙香水");
        Check(!PerfumeCorruptRules.CanErode("pheromone_perfume", 99), "99 淫力不可侵蚀费洛蒙香水");
        Check(PerfumeCorruptRules.CanErode("pheromone_perfume", 100), "100 淫力可侵蚀费洛蒙香水");
        Check(PerfumeCorruptRules.CanErode("pheromone_perfume", 200), "200 淫力可侵蚀费洛蒙香水");
        Check(!PerfumeCorruptRules.CanErode("pheromone_pheromone", 200), "200 淫力也不可再次侵蚀本源信息素");
        Check(PerfumeCorruptRules.OutputUses == 3, "侵蚀产出默认满耐久 3 次");
        Check(PerfumeCorruptRules.ChargeAfterErode(100, 0) == 0, "100 淫力侵蚀费洛蒙香水后剩 0");
        Check(PerfumeCorruptRules.ChargeAfterErode(200, 100) == 100, "200 上限触手满淫力侵蚀费洛蒙香水后剩 100");
        Check(PerfumeCorruptRules.ChargeAfterErode(150, 100) == 50, "200 上限触手 150 淫力侵蚀费洛蒙香水后剩 50");
        Check(PerfumeCorruptRules.ChargeAfterErode(100, 99) == 0 && TentacleLustRules.MaxChargeForCount(TentacleLustRules.NextCount(99)) == 200, "第 100 次侵蚀费洛蒙香水后触手解锁 200 淫力上限");

        // 失败代价、苗床售价与电子苗床产出
        Check(FailureCost.Crime(false) == 20, "失败犯罪基础 20");
        Check(FailureCost.Crime(true) == 17, "已使用精液时犯罪减少 15%");
        Check(Math.Abs(FailureCost.ReputationLoss(false, false) - 1) < 0.0000001, "失败声望基础扣 1");
        Check(Math.Abs(FailureCost.ReputationLoss(true, false) - 0.67) < 0.0000001, "已使用精液时声望扣 0.67");
        Check(Math.Abs(FailureCost.ReputationLoss(false, true) - 0.67) < 0.0000001, "凶神恶煞时声望扣 0.67");
        Check(Math.Abs(FailureCost.ReputationLoss(true, true) - 0.4489) < 0.0000001, "精液和凶神恶煞的声望减免相乘");
        Check(MaidenSellPrice.Adjust(0, 100, 1) == 90, "第 1 天没有售价时按主模组价格打九折");
        Check(MaidenSellPrice.Adjust(200, 100, 13) == 180, "第 13 天已有售价时打九折");
        Check(MaidenSellPrice.Adjust(0, 100, 14) == 100, "第 14 天不再降价");
        Check(MaidenSellPrice.Adjust(80, 100, 20) == 80, "第 14 天之后保留已写售价");
        Check(MaidenOutput.Due(0, 0, 2).Count == 0, "未喂满时第 2 夜不产出");
        Check(MaidenOutput.Due(5, 0, 1).Count == 0, "未到间隔夜不产出");
        var capped = MaidenOutput.Due(5, 0, 2);
        Check(capped.Count == 1 && capped[0] == MaidenOutput.CappedId, "喂满 5 个电子零件后每 2 夜产出受限神经核心");
        var both = MaidenOutput.Due(5, 5, 4);
        Check(both.Count == 2 && both[0] == MaidenOutput.CappedId && both[1] == MaidenOutput.UncappedId, "再喂满 5 个受限神经核心后额外产出无限制神经核心");
        var coresOnly = MaidenOutput.Due(4, 5, 2);
        Check(coresOnly.Count == 1 && coresOnly[0] == MaidenOutput.UncappedId, "零件未满时只按已喂满的神经核心产出");

        // 判定与格式化
        Check(GuestChance.Succeeds(2000, 0), "20% 时 0 成功");
        Check(GuestChance.Succeeds(2000, 1999), "20% 时最后一档成功");
        Check(!GuestChance.Succeeds(2000, 2000), "20% 时下一档失败");
        Check(GuestChance.Succeeds(25, 0), "0.25% 时 0 成功");
        Check(GuestChance.Succeeds(25, 24), "0.25% 时 24 成功");
        Check(!GuestChance.Succeeds(25, 25), "0.25% 时 25 失败");
        Check(!GuestChance.Succeeds(0, 0), "0% 必定失败");
        Check(GuestChance.Succeeds(10000, 9999), "100% 时最后一档成功");
        Check(GuestChance.Format(0) == "0%", "0 显示 0%");
        Check(GuestChance.Format(25) == "0.25%", "25 档显示 0.25%");
        Check(GuestChance.Format(50) == "0.5%", "50 档显示 0.5%");
        Check(GuestChance.Format(85) == "0.85%", "85 档显示 0.85%");
        Check(GuestChance.Format(250) == "2.5%", "250 档显示 2.5%");
        Check(GuestChance.Format(400) == "4%", "400 档显示 4%");
        Check(GuestChance.Format(485) == "4.85%", "485 档显示 4.85%");
        Check(GuestChance.Format(510) == "5.1%", "510 档显示 5.1%");
        Check(GuestChance.Format(1160) == "11.6%", "1160 档显示 11.6%");
        Check(GuestChance.Format(2500) == "25%", "2500 档显示 25%");
        Check(GuestChance.Format(8500) == "85%", "8500 档显示 85%");
        Check(GuestChance.Format(10000) == "100%", "满值显示 100%");

        if (failures != 0)
        {
            Environment.ExitCode = 1;
        }
    }

    static void Check(bool ok, string name)
    {
        if (ok)
        {
            Console.WriteLine("通过 " + name);
            return;
        }

        failures += 1;
        Console.WriteLine("失败 " + name);
    }
}
