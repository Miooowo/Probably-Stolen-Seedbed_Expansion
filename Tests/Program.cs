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

        // “本源”费洛蒙信息素陈化值显示（阈值 10 天，取 Agable / 遗留标签较大值）
        Check(PheromoneAgeRules.TouchDays == 10, "本源费洛蒙转化阈值为 10 天");
        Check(PheromoneAgeRules.ShouldShow("pheromone_pheromone"), "本源费洛蒙信息素显示陈化值");
        Check(!PheromoneAgeRules.ShouldShow("mind_altering_pheromone"), "触及信息素不再显示陈化值");
        Check(!PheromoneAgeRules.ShouldShow("pheromone_perfume"), "原版费洛蒙香水不显示本源陈化值");
        Check(!PheromoneAgeRules.ShouldShow(null), "null 物品 ID 不显示陈化值");
        Check(PheromoneAgeRules.ResolveAge(0, 0) == 0, "未陈化时陈化值为 0");
        Check(PheromoneAgeRules.ResolveAge(3, 0) == 3, "仅有 Agable 年龄时取 3");
        Check(PheromoneAgeRules.ResolveAge(0, 4) == 4, "仅有遗留陈化标签时取 4");
        Check(PheromoneAgeRules.ResolveAge(2, 5) == 5, "Agable 与遗留标签取较大值");
        Check(PheromoneAgeRules.ResolveAge(7, 3) == 7, "Agable 更大时取 Agable");
        Check(PheromoneAgeRules.ResolveAge(-1, -4) == 0, "负陈化天数钳制为 0");
        Check(!PheromoneAgeRules.ReadyToConvert(9), "9 天尚未达到转化阈值");
        Check(PheromoneAgeRules.ReadyToConvert(10), "10 天达到转化阈值");
        Check(PheromoneAgeRules.ReadyToConvert(11), "超过 10 天仍视为可转化");
        Check(PheromoneAgeRules.FormatFallback(0) == "陈化值 0/10", "0 天显示 陈化值 0/10");
        Check(PheromoneAgeRules.FormatFallback(6) == "陈化值 6/10", "6 天显示 陈化值 6/10");
        Check(PheromoneAgeRules.FormatFallback(10) == "陈化值 10/10", "10 天显示 陈化值 10/10");
        Check(PheromoneAgeRules.FormatFallback(-2) == "陈化值 0/10", "负天数格式化为 陈化值 0/10");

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

        // 电子苗床产出白名单、委托幂等合并/卸载、满格重试周期与喂养上限判定
        Check(MaidenOutput.IsOutputItemId(MaidenOutput.CappedId), "白名单放行受限神经核心");
        Check(MaidenOutput.IsOutputItemId(MaidenOutput.UncappedId), "白名单放行无限制神经核心");
        Check(!MaidenOutput.IsOutputItemId(null), "白名单拒绝 null 物品 ID");
        Check(!MaidenOutput.IsOutputItemId(""), "白名单拒绝空物品 ID");
        Check(!MaidenOutput.IsOutputItemId("wondrous_milk"), "电子苗床白名单不直接代判牛奶（由主模组委托负责）");
        Check(!MaidenOutput.IsOutputItemId("tentacle_semen"), "电子苗床白名单不直接代判精液（由主模组委托负责）");
        Check(!MaidenOutput.IsOutputItemId(MaidenOutput.ElectronicId), "白名单拒绝普通电子零件");
        Check(!MaidenOutput.IsOutputItemId("SYSTEM_CAPPED_NEURAL_CORE"), "白名单严格区分大小写");

        Func<string, bool> baseGrid = id => id == "wondrous_milk" || id == "tentacle_semen";
        Func<string, bool> broodGrid = id => id == "brood_egg";
        Func<string, bool> neuralGrid = MaidenOutput.IsOutputItemId;
        Func<string, bool> chain = MaidenOutput.CombineUnique(baseGrid, broodGrid);
        chain = MaidenOutput.CombineUnique(chain, neuralGrid);
        chain = MaidenOutput.CombineUnique(chain, neuralGrid);
        chain = MaidenOutput.CombineUnique(chain, neuralGrid);
        Check(chain.GetInvocationList().Length == 3, "CombineUnique 多次挂载同一委托不产生重复项");
        Check(EvalBoolReduceOr(chain, "wondrous_milk"), "合并后 BoolReduceOR 仍放行主模组牛奶");
        Check(EvalBoolReduceOr(chain, "tentacle_semen"), "合并后 BoolReduceOR 仍放行主模组精液");
        Check(EvalBoolReduceOr(chain, "brood_egg"), "合并后 BoolReduceOR 兼容其他扩展模组产物");
        Check(EvalBoolReduceOr(chain, MaidenOutput.CappedId), "合并后 BoolReduceOR 放行受限神经核心");
        Check(EvalBoolReduceOr(chain, MaidenOutput.UncappedId), "合并后 BoolReduceOR 放行无限制神经核心");
        Check(!EvalBoolReduceOr(chain, "common_electronic"), "合并后 BoolReduceOR 仍拒绝无关物品");

        Func<string, bool> afterRemove = MaidenOutput.RemoveHandler(chain, neuralGrid);
        Check(afterRemove != null && afterRemove.GetInvocationList().Length == 2, "RemoveHandler 精确移除己方委托并保留其他模组委托");
        Check(EvalBoolReduceOr(afterRemove, "wondrous_milk") && EvalBoolReduceOr(afterRemove, "brood_egg"), "移除后主模组与其他模组白名单不受影响");
        Check(!EvalBoolReduceOr(afterRemove, MaidenOutput.CappedId) && !EvalBoolReduceOr(afterRemove, MaidenOutput.UncappedId), "移除后不再放行神经核心");
        Check(MaidenOutput.CombineUnique(baseGrid, null) == baseGrid, "CombineUnique 传入 null 委托时保持原链");
        Check(MaidenOutput.RemoveHandler((Func<string, bool>)null, neuralGrid) == null, "RemoveHandler 传入 null 原链时安全返回 null");

        Check(MaidenOutput.NextTick(0, 0, 0) == 1, "奇数夜无产出时 tick 正常推进到 1");
        Check(MaidenOutput.NextTick(1, 1, 1) == 2, "偶数夜成功放置产出时 tick 正常推进到 2");
        Check(MaidenOutput.NextTick(1, 1, 0) == 1, "偶数夜所有产出无处安放时保留 tick 以便下夜重试");
        Check(MaidenOutput.NextTick(1, 2, 0) == 1, "偶数夜双产出均无处安放时保留 tick 以便下夜重试");
        Check(MaidenOutput.NextTick(1, 2, 1) == 2, "偶数夜部分产出已放置时推进 tick 避免重复刷物");

        Check(MaidenOutput.CanAcceptFeed(MaidenOutput.ElectronicId, 0, 5), "电子零件 0/5 且核心已满时仍可喂电子零件");
        Check(MaidenOutput.CanAcceptFeed(MaidenOutput.ElectronicId, 4, 0), "电子零件 4/5 时可喂电子零件");
        Check(!MaidenOutput.CanAcceptFeed(MaidenOutput.ElectronicId, 5, 0), "电子零件 5/5 满额后拒绝继续高亮可喂");
        Check(!MaidenOutput.CanAcceptFeed(MaidenOutput.ElectronicId, 6, 0), "电子零件超额时同样拒绝继续高亮可喂");
        Check(MaidenOutput.CanAcceptFeed(MaidenOutput.CappedId, 5, 0), "电子零件已满且神经核心 0/5 时可喂受限神经核心");
        Check(MaidenOutput.CanAcceptFeed(MaidenOutput.CappedId, 0, 4), "神经核心 4/5 时可喂受限神经核心");
        Check(!MaidenOutput.CanAcceptFeed(MaidenOutput.CappedId, 0, 5), "神经核心 5/5 满额后拒绝继续高亮可喂");
        Check(!MaidenOutput.CanAcceptFeed(MaidenOutput.UncappedId, 0, 0), "不可喂养无限制神经核心");
        Check(!MaidenOutput.CanAcceptFeed("rare_electronic", 0, 0), "不可喂养稀有电子零件");
        Check(!MaidenOutput.CanAcceptFeed(null, 0, 0), "不可喂养 null 物品 ID");

        // 电子苗床「电子」角标资格、3830844233 角落解析与防重叠布局
        Check(ElectronicBadgeRules.ShouldShow(true, false), "带 ELECTRONIC_MAIDEN 标记的非调试物品显示电子角标");
        Check(!ElectronicBadgeRules.ShouldShow(false, false), "普通苗床/普通物品不显示电子角标");
        Check(!ElectronicBadgeRules.ShouldShow(true, true), "调试菜单预览不显示电子角标");

        Check(ElectronicBadgeRules.ParseMachineStatusCorner("左上角 / Top left", BadgeCorner.TopRight) == BadgeCorner.TopLeft, "解析 3830844233 左上角配置");
        Check(ElectronicBadgeRules.ParseMachineStatusCorner("右上角 / Top right", BadgeCorner.TopLeft) == BadgeCorner.TopRight, "解析 3830844233 右上角配置");
        Check(ElectronicBadgeRules.ParseMachineStatusCorner("左下角 / Bottom left", BadgeCorner.TopRight) == BadgeCorner.BottomLeft, "解析 3830844233 左下角配置");
        Check(ElectronicBadgeRules.ParseMachineStatusCorner("右下角 / Bottom right", BadgeCorner.TopRight) == BadgeCorner.BottomRight, "解析 3830844233 右下角配置");
        Check(ElectronicBadgeRules.ParseMachineStatusCorner(null, BadgeCorner.TopRight) == BadgeCorner.TopRight, "空配置回退到默认角落");
        Check(ElectronicBadgeRules.ParseMachineStatusCorner("unknown", BadgeCorner.BottomLeft) == BadgeCorner.BottomLeft, "未知配置回退到默认角落");

        Check(ElectronicBadgeRules.OccupiedByMachineStatusBadges(false, true, "左上角 / Top left", true, "右上角 / Top right") == CornerOccupancy.None, "未安装 3830844233 时不占用任何角落");
        var msbDefault = ElectronicBadgeRules.OccupiedByMachineStatusBadges(true, true, "右上角 / Top right", true, "左下角 / Bottom left");
        Check(msbDefault == (CornerOccupancy.TopRight | CornerOccupancy.BottomLeft), "3830844233 默认占用右上角与左下角");
        var msbOnlyStatusTopLeft = ElectronicBadgeRules.OccupiedByMachineStatusBadges(true, true, "左上角 / Top left", false, "左下角 / Bottom left");
        Check(msbOnlyStatusTopLeft == CornerOccupancy.TopLeft, "3830844233 关闭数值角标且状态在左上角时仅占用左上角");
        var msbBothOff = ElectronicBadgeRules.OccupiedByMachineStatusBadges(true, false, "左上角 / Top left", false, "右上角 / Top right");
        Check(msbBothOff == CornerOccupancy.None, "3830844233 两类角标均关闭时不占用角落");

        var pNoMsb = ElectronicBadgeRules.ComputePlacement(64f, 64f, "电子", CornerOccupancy.None);
        Check(pNoMsb.Corner == BadgeCorner.TopLeft && !pNoMsb.InsetDodged, "无 3830844233 时默认放在左上角");
        Check(pNoMsb.X == 1f && pNoMsb.YFromTop == 1f && pNoMsb.Width == 22f && pNoMsb.Height == 13f, "4x4 卡片中文「电子」角标尺寸与边距精准");

        var pWithDefaultMsb = ElectronicBadgeRules.ComputePlacement(64f, 64f, "电子", msbDefault);
        Check(pWithDefaultMsb.Corner == BadgeCorner.TopLeft && !pWithDefaultMsb.InsetDodged, "3830844233 默认配置下仍无重叠置于左上角");

        var msbTopLeftAndBottomLeft = ElectronicBadgeRules.OccupiedByMachineStatusBadges(true, true, "左上角 / Top left", true, "左下角 / Bottom left");
        var pDodgeToTopRight = ElectronicBadgeRules.ComputePlacement(64f, 64f, "电子", msbTopLeftAndBottomLeft);
        Check(pDodgeToTopRight.Corner == BadgeCorner.TopRight && !pDodgeToTopRight.InsetDodged, "3830844233 移到左上角时自动避让到右上角");
        Check(pDodgeToTopRight.X == 64f - 1f - pDodgeToTopRight.Width && pDodgeToTopRight.YFromTop == 1f, "右上角定位紧贴右缘 1px 边距");

        var pDodgeToBottomRight = ElectronicBadgeRules.ComputePlacement(64f, 64f, "电子", CornerOccupancy.TopLeft | CornerOccupancy.TopRight | CornerOccupancy.BottomLeft);
        Check(pDodgeToBottomRight.Corner == BadgeCorner.BottomRight && !pDodgeToBottomRight.InsetDodged, "左上/右上/左下均被占用时避让到右下角");
        Check(pDodgeToBottomRight.X == 64f - 1f - pDodgeToBottomRight.Width && pDodgeToBottomRight.YFromTop == 64f - 1f - pDodgeToBottomRight.Height, "右下角定位紧贴右下 1px 边距");

        var pDodgeToBottomLeft = ElectronicBadgeRules.ComputePlacement(64f, 64f, "电子", CornerOccupancy.TopLeft | CornerOccupancy.TopRight | CornerOccupancy.BottomRight);
        Check(pDodgeToBottomLeft.Corner == BadgeCorner.BottomLeft && !pDodgeToBottomLeft.InsetDodged, "仅左下角空闲时避让到左下角");
        Check(pDodgeToBottomLeft.X == 1f && pDodgeToBottomLeft.YFromTop == 64f - 1f - pDodgeToBottomLeft.Height, "左下角定位紧贴左下 1px 边距");

        var allOccupied = CornerOccupancy.TopLeft | CornerOccupancy.TopRight | CornerOccupancy.BottomLeft | CornerOccupancy.BottomRight;
        var pInsetDodge = ElectronicBadgeRules.ComputePlacement(64f, 64f, "电子", allOccupied);
        Check(pInsetDodge.Corner == BadgeCorner.TopLeft && pInsetDodge.InsetDodged, "四角全占时触发纵向错位避让");
        Check(pInsetDodge.YFromTop == 13f && pInsetDodge.YFromTop + pInsetDodge.Height <= 63f, "纵向错位避开顶角 12px 区域且不越界");

        var pEnglish = ElectronicBadgeRules.ComputePlacement(64f, 64f, "ELEC", msbDefault);
        Check(pEnglish.Corner == BadgeCorner.TopLeft && pEnglish.Width == 24f && pEnglish.Height == 13f, "英文 ELEC 角标在 4x4 卡片上紧凑清晰");

        var pSmallCard = ElectronicBadgeRules.ComputePlacement(32f, 48f, "电子", CornerOccupancy.None);
        Check(pSmallCard.Width <= 30f && pSmallCard.Height <= 13f && pSmallCard.X + pSmallCard.Width <= 31f, "2x3 小卡片上角标不越界");

        var pNarrowCard = ElectronicBadgeRules.ComputePlacement(18f, 32f, "ELEC", CornerOccupancy.None);
        Check(pNarrowCard.Width <= 16f && pNarrowCard.Height < 13f && pNarrowCard.X + pNarrowCard.Width <= 17f, "超窄卡片上角标等比缩放且不越界");

        // 单 Sprite 像素光栅化（3845689275 动效零错位 + 像素级居中与边框留白）
        CheckRasterizedBadge("电子", 44, 26, 26, 12, "中文「电子」");
        CheckRasterizedBadge("ELEC", 48, 26, 30, 10, "英文「ELEC」");
        CheckRasterizedBadge("電子", 44, 26, 26, 12, "繁体「電子」回退");

        BadgeBitmap zhBmp = ElectronicBadgeRasterizer.Render("电子");
        Check(IsSameColor(zhBmp.GetPixelTopDown(0, 0), ElectronicBadgeRasterizer.ClearColor), "光栅化角标四角斜切透明");
        Check(IsSameColor(zhBmp.GetPixelTopDown(2, 0), ElectronicBadgeRasterizer.RimColor), "光栅化角标外框为深暗描边");
        Check(IsSameColor(zhBmp.GetPixelTopDown(2, 2), ElectronicBadgeRasterizer.BorderColor), "光栅化角标内框为赛博青边框");
        Check(IsSameColor(zhBmp.GetPixelTopDown(zhBmp.TextLeft + 4, zhBmp.TextTop), ElectronicBadgeRasterizer.TextColor), "「电」顶部竖笔位于上缘（未上下颠倒）");
        Check(IsSameColor(zhBmp.GetPixelTopDown(zhBmp.TextLeft + 5, zhBmp.TextTop + 11), ElectronicBadgeRasterizer.TextColor), "「电」底部弯钩位于下缘（未上下颠倒）");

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

        // 治安官检查、特殊事件与带选项对话访客的侵蚀/离场/常识发言门控
        const int IntentBuy = 1;
        const int IntentSell = 2;
        const int IntentSellNBuy = 3;
        const int IntentInspection = GuestErosionRules.IntentInspection;
        const int IntentDialogue = GuestErosionRules.IntentDialogue;
        const int IntentRent = GuestErosionRules.IntentRent;

        // 1) 治安检查官（常规/橱窗/可疑/懒散、卢伪装、冒牌巡检员）一律禁止侵蚀
        Check(
            GuestErosionRules.Evaluate(true, IntentInspection, false, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.InspectionOrEvent,
            "治安检查官（INSPECTION + dismissable=false）禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentInspection, true, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.InspectionOrEvent,
            "伪装/冒牌治安巡检员（INSPECTION + dismissable=true）同样禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentRent, false, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.InspectionOrEvent,
            "房东收租（RENT + dismissable=false）禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentDialogue, false, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.InspectionOrEvent,
            "裁决治安官/吊销执照/剧情事件访客（DIALOGUE + dismissable=false）禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentDialogue, true, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.InspectionOrEvent,
            "卢恩警官突击检查/纯对话事件（DIALOGUE + dismissable=true）禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, false, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.InspectionOrEvent,
            "普通巡逻警官查出违禁品后 dismissable 置为 false 时立即禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentSell, false, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.InspectionOrEvent,
            "杰克逊初次介绍开场白期间（SELL + dismissable=false）禁止侵蚀");

        // 2) 正常买卖访客（含平时逛店的治安官、介绍完后的杰克逊、导师、改造体）允许侵蚀
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.None,
            "普通买客 / 平时买卖治安官（BUY + dismissable=true）允许侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentSell, true, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.None,
            "普通卖客 / 导师 / 介绍完的杰克逊（SELL + dismissable=true）允许侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentSellNBuy, true, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.None,
            "买卖双意图顾客（SELLNBUY + dismissable=true）允许侵蚀");

        // 3) 进店未就位 / 逮捕 / 枪战 / 击倒拦截
        Check(
            GuestErosionRules.Evaluate(false, IntentBuy, true, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.NotArrived,
            "无当前访客时禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, false, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.NotArrived,
            "访客尚未走到柜台前（isClientArrived=false）禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, true, true, false, false, false, false, false, false, false) == GuestErosionBlockReason.NotArrived,
            "正在逮捕访客时禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, true, false, true, false, false, false, false, false, false) == GuestErosionBlockReason.NotArrived,
            "枪战进行中禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, true, false, false, true, false, false, false, false, false) == GuestErosionBlockReason.NotArrived,
            "访客被击倒时禁止侵蚀");

        // 4) 带选项普通意图顾客（如 Eleanor4 / Serpico7）选项与延迟 endAction 期间拦截，结束后恢复
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, true, false, false, false, true, false, false, false, false) == GuestErosionBlockReason.DialogueChoiceActive,
            "选项气泡激活时禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, true, false, false, false, false, true, false, false, false) == GuestErosionBlockReason.DialogueChoiceActive,
            "当前对话含选项（含 DisplayChoice 0.85s 延迟窗口）时禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, true, false, false, false, false, false, true, false, false) == GuestErosionBlockReason.DialogueChoiceActive,
            "存在暂停对话时禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, true, false, false, false, false, false, false, true, false) == GuestErosionBlockReason.DialogueChoiceActive,
            "治安官独白播放中禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentBuy, true, true, false, false, false, false, false, false, false, true) == GuestErosionBlockReason.DialogueChoiceActive,
            "存在待执行延迟 endAction（如 StartInspection 1.1s 窗口）时禁止侵蚀");

        // 5) 侵蚀失败吓跑（Flee）安全阀
        Check(
            !GuestErosionRules.CanFleeOnFailure(true, IntentInspection, false, false, false, false, false, false),
            "治安检查官侵蚀失败绝不强行吓跑");
        Check(
            !GuestErosionRules.CanFleeOnFailure(true, IntentRent, false, false, false, false, false, false),
            "房东收租侵蚀失败绝不强行吓跑");
        Check(
            !GuestErosionRules.CanFleeOnFailure(true, IntentDialogue, true, false, false, false, false, false),
            "纯剧情对话访客侵蚀失败绝不强行吓跑");
        Check(
            !GuestErosionRules.CanFleeOnFailure(true, IntentBuy, true, false, false, false, false, true),
            "存在待执行延迟 endAction 时侵蚀失败绝不强行吓跑（防 StartInspection 空指针）");
        Check(
            !GuestErosionRules.CanFleeOnFailure(true, IntentBuy, true, true, false, false, false, false),
            "存在激活选项气泡时侵蚀失败绝不强行吓跑");
        Check(
            GuestErosionRules.CanFleeOnFailure(true, IntentBuy, true, false, false, false, false, false),
            "普通可遣散顾客无选项/延迟回调时允许失败吓跑");

        // 6) 常识改变发言门控与 endActionDelay 截止时间计算
        Check(CommonSenseSpeechRules.ShouldSuppress(IntentInspection, false), "常识改变对治安检查官禁言");
        Check(CommonSenseSpeechRules.ShouldSuppress(IntentInspection, true), "常识改变对伪装治安检查官禁言");
        Check(CommonSenseSpeechRules.ShouldSuppress(IntentRent, false), "常识改变对房东收租禁言");
        Check(CommonSenseSpeechRules.ShouldSuppress(IntentDialogue, true), "常识改变对纯对话事件禁言");
        Check(CommonSenseSpeechRules.ShouldSuppress(IntentBuy, false), "常识改变对不可遣散访客禁言");
        Check(!CommonSenseSpeechRules.ShouldSuppress(IntentBuy, true), "常识改变允许普通买客发言");

        Check(
            !CommonSenseSpeechRules.CanSpeakNow(true, true, false, false, false, false, true, true, false, false, false, false, true),
            "延迟 endAction 未执行完时常识改变不得抢先发言");
        Check(
            CommonSenseSpeechRules.CanSpeakNow(true, true, false, false, false, false, true, true, false, false, false, false, false),
            "普通顾客对话空闲且无待执行 endAction 时允许常识改变发言");
        Check(
            Math.Abs(CommonSenseSpeechRules.ComputeEndActionDeadline(10f, 1.1f) - 11.25f) < 0.0001f,
            "1.1s 默认 endActionDelay 计算截止时间包含 0.15s 安全余量");
        Check(
            Math.Abs(CommonSenseSpeechRules.ComputeEndActionDeadline(10f, -2f) - 10.15f) < 0.0001f,
            "负 endActionDelay 钳制为 0 后加安全余量");
        Check(
            Math.Abs(CommonSenseSpeechRules.ComputeEndActionDeadline(10f, 99f) - 15.15f) < 0.0001f,
            "异常超大 endActionDelay 钳制到 5s 上限避免永久锁定");

        // 7) 情报贩子（INFORMATION_DEALER）：可侵蚀、可发言；常识改变把 serviceCost 按买入折扣下调
        //    鉴定服务（APPRAISAL_SERVICE）：可侵蚀、可发言；常识改变把鉴定服务费按卖出加价上调
        const int IntentInformationDealer = CommonSenseServiceCostRules.IntentInformationDealer;
        const int IntentAppraisalService = CommonSenseServiceCostRules.IntentAppraisalService;
        Check(IntentInformationDealer == 10, "INFORMATION_DEALER 枚举值为 10");
        Check(IntentAppraisalService == 14, "APPRAISAL_SERVICE 枚举值为 14");
        Check(CommonSenseServiceCostRules.IsInformationDealer(IntentInformationDealer), "识别情报贩子意图");
        Check(!CommonSenseServiceCostRules.IsInformationDealer(IntentBuy), "普通买客不是情报贩子");
        Check(CommonSenseServiceCostRules.IsAppraisalService(IntentAppraisalService), "识别鉴定服务意图");
        Check(!CommonSenseServiceCostRules.IsAppraisalService(IntentInformationDealer), "情报贩子不是鉴定服务");
        Check(
            CommonSenseServiceCostRules.GetAdjustmentKind(IntentInformationDealer)
                == CommonSenseServiceCostRules.AdjustmentKind.BuyDiscount,
            "情报贩子调整方向为买入折扣");
        Check(
            CommonSenseServiceCostRules.GetAdjustmentKind(IntentAppraisalService)
                == CommonSenseServiceCostRules.AdjustmentKind.SellMarkup,
            "鉴定服务调整方向为卖出加价");
        Check(
            CommonSenseServiceCostRules.GetAdjustmentKind(IntentBuy)
                == CommonSenseServiceCostRules.AdjustmentKind.None,
            "普通买客无服务费调整");
        Check(
            GuestErosionRules.Evaluate(true, IntentInformationDealer, true, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.None,
            "可遣散情报贩子允许侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentInformationDealer, false, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.InspectionOrEvent,
            "不可遣散情报贩子仍按事件门控禁止侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentAppraisalService, true, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.None,
            "可遣散鉴定服务顾客允许侵蚀");
        Check(
            GuestErosionRules.Evaluate(true, IntentAppraisalService, false, true, false, false, false, false, false, false, false, false) == GuestErosionBlockReason.InspectionOrEvent,
            "不可遣散鉴定服务顾客仍按事件门控禁止侵蚀");
        Check(!CommonSenseSpeechRules.ShouldSuppress(IntentInformationDealer, true), "常识改变允许情报贩子发言");
        Check(CommonSenseSpeechRules.ShouldSuppress(IntentInformationDealer, false), "常识改变对不可遣散情报贩子禁言");
        Check(!CommonSenseSpeechRules.ShouldSuppress(IntentAppraisalService, true), "常识改变允许鉴定服务顾客发言");
        Check(CommonSenseSpeechRules.ShouldSuppress(IntentAppraisalService, false), "常识改变对不可遣散鉴定服务顾客禁言");
        Check(CommonSenseServiceCostRules.Percent == 35, "服务费调整比例与常识改变买卖折扣一致为 35%");
        Check(CommonSenseServiceCostRules.DiscountPercent == 35, "DiscountPercent 别名仍为 35");
        Check(CommonSenseServiceCostRules.ApplyBuyDiscount(50, 35) == 32, "原版情报费 50 打折后为 32（向 0 取整）");
        Check(CommonSenseServiceCostRules.ApplyBuyDiscount(0, 35) == 0, "0 情报费保持 0");
        Check(CommonSenseServiceCostRules.ApplyBuyDiscount(1, 35) == 0, "1 情报费打折后向 0 取整为 0");
        Check(CommonSenseServiceCostRules.ApplyBuyDiscount(50, 0) == 50, "0% 折扣不改价");
        Check(CommonSenseServiceCostRules.ApplyBuyDiscount(50, 100) == 0, "100% 折扣归零");
        Check(CommonSenseServiceCostRules.ApplyBuyDiscount(-10, 35) == 0, "负情报费钳为 0");
        Check(CommonSenseServiceCostRules.ApplySellMarkup(50, 35) == 67, "鉴定服务费 50 加价后为 67（向 0 取整）");
        Check(CommonSenseServiceCostRules.ApplySellMarkup(0, 35) == 0, "0 鉴定服务费保持 0");
        Check(CommonSenseServiceCostRules.ApplySellMarkup(1, 35) == 1, "1 鉴定服务费加价后向 0 取整仍为 1");
        Check(CommonSenseServiceCostRules.ApplySellMarkup(50, 0) == 50, "0% 加价不改价");
        Check(CommonSenseServiceCostRules.ApplySellMarkup(-10, 35) == 0, "负鉴定服务费钳为 0");
        Check(CommonSenseServiceCostRules.ApplySellMarkup(100, 35) == 135, "鉴定服务费 100 加价后为 135");
        Check(
            CommonSenseServiceCostRules.EffectiveServiceCost(50, IntentInformationDealer, true, 35) == 32,
            "常识改变生效时情报贩子显示折扣价");
        Check(
            CommonSenseServiceCostRules.EffectiveServiceCost(50, IntentInformationDealer, false, 35) == 50,
            "常识改变未生效时情报贩子保持原价");
        Check(
            CommonSenseServiceCostRules.EffectiveServiceCost(50, IntentBuy, true, 35) == 50,
            "常识改变不改普通买客的 serviceCost");
        Check(
            CommonSenseServiceCostRules.EffectiveServiceCost(50, IntentAppraisalService, true, 35) == 67,
            "常识改变生效时鉴定意图按卖出加价（若存在 serviceCost）");
        Check(
            CommonSenseServiceCostRules.EffectiveServiceCost(50, IntentAppraisalService, false, 35) == 50,
            "常识改变未生效时鉴定意图保持原价");
        Check(
            CommonSenseServiceCostRules.EffectiveAppraisalFee(50, true, 35) == 67,
            "常识改变生效时鉴定服务费 +35%（向 0 取整）");
        Check(
            CommonSenseServiceCostRules.EffectiveAppraisalFee(50, false, 35) == 50,
            "常识改变未生效时鉴定服务费保持原价");
        Check(
            CommonSenseServiceCostRules.EffectiveAppraisalFee(0, true, 35) == 0,
            "0 鉴定服务费加价后仍为 0");
        Check(
            CommonSenseServiceCostRules.ApplyAdjustment(50, IntentInformationDealer, 35) == 32,
            "ApplyAdjustment 对情报贩子走买入折扣");
        Check(
            CommonSenseServiceCostRules.ApplyAdjustment(50, IntentAppraisalService, 35) == 67,
            "ApplyAdjustment 对鉴定服务走卖出加价");
        Check(
            CommonSenseServiceCostRules.ApplyAdjustment(50, IntentBuy, 35) == 50,
            "ApplyAdjustment 对普通买客不改价");
        Check(CommonSenseServiceCostRules.ShouldApplyOnActivate(IntentInformationDealer, false), "激活时可对情报贩子改价");
        Check(!CommonSenseServiceCostRules.ShouldApplyOnActivate(IntentInformationDealer, true), "已改价后不再重复打折");
        Check(CommonSenseServiceCostRules.ShouldApplyOnActivate(IntentAppraisalService, false), "激活时可对鉴定服务加价");
        Check(!CommonSenseServiceCostRules.ShouldApplyOnActivate(IntentAppraisalService, true), "已加价后不再重复提高鉴定服务费");
        Check(!CommonSenseServiceCostRules.ShouldApplyOnActivate(IntentBuy, false), "普通买客激活时不改服务费");
        Check(CommonSenseServiceCostRules.ShouldRestoreOnEnd(true), "结束时应恢复已改过的服务费状态");
        Check(!CommonSenseServiceCostRules.ShouldRestoreOnEnd(false), "未改价则结束时无需恢复");
        // 重复触发不叠加：第二次 ShouldApplyOnActivate(alreadyAdjusted=true) 为 false；
        // 对同一基数再 Apply* 一次会改变数值，因此运行时必须靠 alreadyAdjusted 门控。
        Check(
            CommonSenseServiceCostRules.ApplyBuyDiscount(
                CommonSenseServiceCostRules.ApplyBuyDiscount(50, 35),
                35) == 20,
            "若重复打折会从 32 再降到 20（证明需要 alreadyAdjusted 防叠加）");
        Check(
            CommonSenseServiceCostRules.ApplySellMarkup(
                CommonSenseServiceCostRules.ApplySellMarkup(50, 35),
                35) == 90,
            "若重复加价会从 67 再升到 90（证明需要 alreadyAdjusted 防叠加）");

        // 下层区食物银行：好感≥200 全价；199 仍半价；非苗床保持半价；多苗床取最高
        Check(FoodBankFullPriceRules.IsFoodBankBuyer("foodBankBuyer"), "识别食物银行顾客 identifier");
        Check(!FoodBankFullPriceRules.IsFoodBankBuyer("foodBuyer"), "普通食物买客不是食物银行");
        Check(!FoodBankFullPriceRules.IsFoodBankBuyer(null), "空 identifier 不是食物银行");
        Check(!FoodBankFullPriceRules.ShouldPayFullPrice(false, 200), "未捕获即使好感 200 仍不全价");
        Check(!FoodBankFullPriceRules.ShouldPayFullPrice(false, 999), "未捕获即使好感 999 仍不全价");
        Check(!FoodBankFullPriceRules.ShouldPayFullPrice(true, 199), "已捕获好感 199 仍不全价（边界下）");
        Check(FoodBankFullPriceRules.ShouldPayFullPrice(true, 200), "已捕获好感 200 触发全价（边界）");
        Check(FoodBankFullPriceRules.ShouldPayFullPrice(true, 201), "已捕获好感 201 仍全价");
        Check(FoodBankFullPriceRules.ShouldPayFullPrice(true, int.MaxValue), "已捕获极大好感仍全价");
        Check(!FoodBankFullPriceRules.ShouldPayFullPrice(true, 0), "已捕获好感 0 不全价");
        Check(!FoodBankFullPriceRules.ShouldPayFullPrice(true, -1), "已捕获负好感不全价");
        Check(FoodBankFullPriceRules.EffectiveSellValueMod(false) == -50, "半价对应 discountSell50 的 -50 价值修正");
        Check(FoodBankFullPriceRules.EffectiveSellValueMod(true) == 0, "全价对应 0 价值修正");
        Check(Math.Abs(FoodBankFullPriceRules.BuyPriceMultiplier(false) - 0.5) < 0.0001, "半价倍率为 0.5");
        Check(Math.Abs(FoodBankFullPriceRules.BuyPriceMultiplier(true) - 1.0) < 0.0001, "全价倍率为 1.0");
        Check(FoodBankFullPriceRules.ApplyValueMod(100, -50) == 50, "市价 100 半价后为 50");
        Check(FoodBankFullPriceRules.ApplyValueMod(100, 0) == 100, "市价 100 全价保持 100");
        Check(FoodBankFullPriceRules.ApplyValueMod(1, -50) == 0, "市价 1 半价向 0 取整为 0");
        Check(FoodBankFullPriceRules.ShouldApplyHalfPriceFeature(true, false, 200), "非苗床食物银行仍挂半价 feature");
        Check(FoodBankFullPriceRules.ShouldApplyHalfPriceFeature(true, true, 199), "好感 199 仍挂半价 feature");
        Check(!FoodBankFullPriceRules.ShouldApplyHalfPriceFeature(true, true, 200), "好感 200 不挂半价 feature");
        Check(!FoodBankFullPriceRules.ShouldApplyHalfPriceFeature(false, true, 200), "非食物银行不挂食物银行半价 feature");
        Check(!FoodBankFullPriceRules.ShouldRewriteDialogue(true, true, 199), "好感 199 不替换食物银行对话");
        Check(FoodBankFullPriceRules.ShouldRewriteDialogue(true, true, 200), "好感 200 替换食物银行对话");
        Check(!FoodBankFullPriceRules.ShouldRewriteDialogue(false, true, 200), "非食物银行不替换对话");
        Check(!FoodBankFullPriceRules.TryResolveBestAffection(null, out int affNull) && affNull == 0, "无匹配苗床时解析失败");
        Check(!FoodBankFullPriceRules.TryResolveBestAffection(Array.Empty<int>(), out int affEmpty) && affEmpty == 0, "空匹配列表解析失败");
        Check(FoodBankFullPriceRules.TryResolveBestAffection(new[] { 12, 85, 40 }, out int affMulti) && affMulti == 85, "多份同角色苗床取最高好感 85");
        Check(FoodBankFullPriceRules.TryResolveBestAffection(new[] { 199, 50 }, out int aff199) && aff199 == 199 && !FoodBankFullPriceRules.ShouldPayFullPrice(true, aff199), "多苗床最高 199 仍半价");
        Check(FoodBankFullPriceRules.TryResolveBestAffection(new[] { 150, 200, 180 }, out int aff200) && aff200 == 200 && FoodBankFullPriceRules.ShouldPayFullPrice(true, aff200), "多苗床最高 200 全价");
        Check(FoodBankFullPriceRules.HalfPriceFeatureId == "discountSell50", "半价 feature id 与原版 DiscountSell50 一致");
        Check(FoodBankFullPriceRules.ClientIdentifier == "foodBankBuyer", "顾客 identifier 与 CreateFoodBankBuyer 一致");
        Check(FoodBankFullPriceRules.AffectionThreshold == 200, "全价好感阈值为 200");

        // 熟络肉体：好感→预算加成边界（未捕获 / 0 / 负值 / 1 / 100 / 199 / 200 / 201 / 399 / 400 / 超过 400）
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(false, 0) == 0, "未捕获且 0 好感时预算加成为 0%");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(false, 100) == 0, "未捕获即使 100 好感也不获得预算加成");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(false, 300) == 0, "未捕获即使 300 好感也不获得预算加成");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, -100) == 0, "已捕获负好感 -100 预算加成钳制为 0%");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, -1) == 0, "已捕获负好感 -1 预算加成钳制为 0%");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, int.MinValue) == 0, "已捕获 int.MinValue 好感预算加成安全钳制为 0%");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, 0) == 0, "已捕获 0 好感预算加成为 0%");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, 1) == 50, "已捕获 1 点好感提升 0.5% 预算");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, 100) == 5000, "已捕获 100 点好感提升 50% 预算");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, 199) == 9950, "已捕获 199 点好感提升 99.5% 预算");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, 200) == 10000, "已捕获 200 点好感提升 100% 预算");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, 201) == 10050, "201 点好感预算 +100.5%");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, 399) == 19950, "399 点好感预算 +199.5%");
        Check(FamiliarBodyRules.FormatSignedPercent(FamiliarBodyRules.BudgetBonusBasisPoints(true, 400)) == "+200%", "400 点好感显示 +200%");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, 999) == 20000, "已捕获 999 点好感预算封顶 200%");
        Check(FamiliarBodyRules.BudgetBonusBasisPoints(true, int.MaxValue) == 20000, "已捕获 int.MaxValue 好感预算不溢出并封顶 200%");

        // 熟络肉体：信任→成功率加成边界（未捕获 / 0 / 1 / 119 / 120 / 超过 120）
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(false, 0) == 0, "未捕获且 0 信任时成功率加成为 0%");
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(false, 120) == 0, "未捕获即使 120 信任也不获得成功率加成");
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(true, -10) == 0, "已捕获负信任下限钳制为 0%");
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(true, 0) == 0, "已捕获 0 信任成功率加成为 0%");
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(true, 1) == 50, "已捕获 1 点信任提升 0.5% 成功率");
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(true, 119) == 5950, "已捕获 119 点信任提升 59.5% 成功率");
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(true, 120) == 6000, "已捕获 120 点信任达到 60% 成功率上限");
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(true, 121) == 6000, "已捕获 121 点信任成功率封顶 60%");
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(true, 999) == 6000, "已捕获 999 点信任成功率封顶 60%");
        Check(FamiliarBodyRules.SuccessBonusBasisPoints(true, int.MaxValue) == 6000, "已捕获 int.MaxValue 信任成功率不溢出并封顶 60%");

        // 预算乘法与钳制：预算 × (1 + 加成)
        Check(FamiliarBodyRules.ScaleBudget(0, 5000) == 0, "原预算 0 时缩放后仍为 0");
        Check(FamiliarBodyRules.ScaleBudget(-10, 5000) == 0, "负原预算缩放钳制为 0");
        Check(FamiliarBodyRules.ScaleBudget(1000, 0) == 1000, "0% 预算加成保持原预算");
        Check(FamiliarBodyRules.ScaleBudget(1000, 50) == 1005, "1000 × (1 + 0.5%) = 1005");
        Check(FamiliarBodyRules.ScaleBudget(1000, 5000) == 1500, "1000 × (1 + 50%) = 1500");
        Check(FamiliarBodyRules.ScaleBudget(1000, 10000) == 2000, "1000 × (1 + 100%) = 2000");
        Check(FamiliarBodyRules.ScaleBudget(1000, 20000) == 3000, "预算 +200% 时 1000 变为 3000");
        Check(FamiliarBodyRules.ScaleBudget(1000, 25000) == 3000, "超过 200% 的预算加成按 200% 钳制");
        Check(FamiliarBodyRules.BudgetBonusAmount(1000, 5000) == 500, "预算加成量 = 缩放后 - 原预算");
        Check(FamiliarBodyRules.ScaleBudget(int.MaxValue, 10000) == int.MaxValue, "极大预算 ×2 不溢出并钳制到 int.MaxValue");

        // 熟络肉体格式化精度
        Check(FamiliarBodyRules.FormatPercent(0) == "0%", "0 万分比格式化为 0%");
        Check(FamiliarBodyRules.FormatPercent(25) == "0.25%", "25 万分比保留两位小数 0.25%");
        Check(FamiliarBodyRules.FormatPercent(50) == "0.5%", "50 万分比保留一位小数 0.5%");
        Check(FamiliarBodyRules.FormatPercent(75) == "0.75%", "75 万分比保留两位小数 0.75%");
        Check(FamiliarBodyRules.FormatPercent(100) == "1%", "100 万分比无冗余小数 1%");
        Check(FamiliarBodyRules.FormatPercent(1250) == "12.5%", "1250 万分比格式化为 12.5%");
        Check(FamiliarBodyRules.FormatPercent(5000) == "50%", "5000 万分比格式化为 50%");
        Check(FamiliarBodyRules.FormatPercent(6000) == "60%", "6000 万分比格式化为 60%");
        Check(FamiliarBodyRules.FormatPercent(10000) == "100%", "10000 万分比格式化为 100%");
        Check(FamiliarBodyRules.FormatSignedPercent(0) == "+0%", "0 符号格式为 +0%");
        Check(FamiliarBodyRules.FormatSignedPercent(50) == "+0.5%", "50 符号格式为 +0.5%");
        Check(FamiliarBodyRules.FormatSignedPercent(6000) == "+60%", "6000 符号格式为 +60%");

        // 仅作用于「增加售价」(Markup) 与「要求进价折扣」(BuyingDiscount)
        Check(FamiliarBodyRules.AppliesToBargainType(FamiliarBodyRules.BargainTypeMarkup), "熟络肉体作用于增加售价(Markup)");
        Check(FamiliarBodyRules.AppliesToBargainType(FamiliarBodyRules.BargainTypeBuyingDiscount), "熟络肉体作用于要求进价折扣(BuyingDiscount)");
        Check(!FamiliarBodyRules.AppliesToBargainType(FamiliarBodyRules.BargainTypeDiscount), "熟络肉体不作用于主动给折扣(Discount)");
        Check(!FamiliarBodyRules.AppliesToBargainType(FamiliarBodyRules.BargainTypeBuyingMarkup), "熟络肉体不作用于提高收购价(BuyingMarkup)");
        Check(!FamiliarBodyRules.AppliesToBargainType(FamiliarBodyRules.BargainTypeBlackmail), "熟络肉体不作用于勒索(Blackmail)");
        Check(!FamiliarBodyRules.AppliesToBargainType(FamiliarBodyRules.BargainTypeThreaten), "熟络肉体不作用于威胁改造体(Threaten)");

        // 多份同角色苗床：好感度与信任度各取最高
        int bestNone = FamiliarBodyRules.SelectBestAffection(Array.Empty<int>(), out bool capturedNone);
        Check(!capturedNone && bestNone == 0, "空匹配列表判定为未捕获");
        int bestNull = FamiliarBodyRules.SelectBestAffection(null, out bool capturedNull);
        Check(!capturedNull && bestNull == 0, "null 匹配列表判定为未捕获");
        int bestMulti = FamiliarBodyRules.SelectBestAffection(new[] { 12, 85, 40 }, out bool capturedMulti);
        Check(capturedMulti && bestMulti == 85 && FamiliarBodyRules.BudgetBonusBasisPoints(capturedMulti, bestMulti) == 4250, "多份同角色苗床取最高好感度 85（预算 +42.5%）");
        int bestTrustMulti = FamiliarBodyRules.SelectBestTrust(new[] { 10, 90, 40 }, out bool capturedTrustMulti);
        Check(capturedTrustMulti && bestTrustMulti == 90 && FamiliarBodyRules.SuccessBonusBasisPoints(capturedTrustMulti, bestTrustMulti) == 4500, "多份同角色苗床取最高信任度 90（成功率 +45%）");
        int bestAllNeg = FamiliarBodyRules.SelectBestAffection(new[] { -30, -5, -10 }, out bool capturedAllNeg);
        Check(capturedAllNeg && bestAllNeg == -5 && FamiliarBodyRules.BudgetBonusBasisPoints(capturedAllNeg, bestAllNeg) == 0, "多份负好感苗床仍视为已捕获、取最大 -5 且预算加成钳制 0%");
        int bestTrustNeg = FamiliarBodyRules.SelectBestTrust(new[] { -20, -3 }, out bool capturedTrustNeg);
        Check(capturedTrustNeg && bestTrustNeg == -3 && FamiliarBodyRules.SuccessBonusBasisPoints(capturedTrustNeg, bestTrustNeg) == 0, "多份负信任苗床仍视为已捕获、取最大 -3 且成功率加成钳制 0%");

        // 进价折扣/增加售价概率合并、小数精度、三项和恒为 100% 与钳制
        // 场景1：percent=25, rep=0, 非事件, 无DealMaker -> rawAccept=50, rawLeaveFloor=70；信任 1 (+0.5%) -> 接受 50.5%, 拒绝 19.5%, 离开 30%
        int rawAccept25 = FamiliarBodyRules.RawBaseAcceptPercent(25, 0, false, 0);
        int rawLeave25 = FamiliarBodyRules.RawLeaveFloorPercent(25, 0, false);
        var odds1 = FamiliarBodyRules.ComputeOdds(rawAccept25, rawLeave25, 50, false, false, false);
        Check(odds1.AcceptBp == 5050 && odds1.RefuseBp == 1950 && odds1.WalkOutBp == 3000, "信任 1 (+0.5%) 精确概率：接受 50.5% / 拒绝 19.5% / 离开 30%");
        Check(odds1.AcceptBp + odds1.RefuseBp + odds1.WalkOutBp == 10000, "三项概率之和严格等于 100%");
        Check(odds1.EvaluateRoll(5049) == FamiliarBodyBargainOutcome.Accept, "roll=5049 落在接受区间");
        Check(odds1.EvaluateRoll(5050) == FamiliarBodyBargainOutcome.Reject, "roll=5050 落在拒绝区间");
        Check(odds1.EvaluateRoll(6999) == FamiliarBodyBargainOutcome.Reject, "roll=6999 仍在拒绝区间");
        Check(odds1.EvaluateRoll(7000) == FamiliarBodyBargainOutcome.WalkOut, "roll=7000 进入离开区间");

        // 场景2：加成使接受率超过原版 leaveFloor（percent=50 -> rawAccept=0, rawLeaveFloor=40；信任 120 (+60%) -> 接受 60%, 拒绝 0%, 离开 40%）
        int rawAccept50 = FamiliarBodyRules.RawBaseAcceptPercent(50, 0, false, 0);
        int rawLeave50 = FamiliarBodyRules.RawLeaveFloorPercent(50, 0, false);
        var odds2 = FamiliarBodyRules.ComputeOdds(rawAccept50, rawLeave50, 6000, false, false, false);
        Check(odds2.AcceptBp == 6000 && odds2.RefuseBp == 0 && odds2.WalkOutBp == 4000, "接受率高于 leaveFloor 时拒绝率为 0%、离开率同步降至 40%");

        // 场景3：高基础成功率超 100% 钳制为 100%（percent=10 -> rawAccept=80；+60% -> 100% / 0% / 0%）
        var oddsCap = FamiliarBodyRules.ComputeOdds(80, 88, 6000, false, false, false);
        Check(oddsCap.AcceptBp == 10000 && oddsCap.RefuseBp == 0 && oddsCap.WalkOutBp == 0, "最终成功率超 100% 时安全钳制到 100%");
        var nearCap = FamiliarBodyRules.ComputeOdds(80, 88, 1950, false, false, false);
        Check(nearCap.AcceptPercentRounded == 99 && FamiliarBodyRules.FormatPercent(nearCap.AcceptBp) == "99.5%"
            && nearCap.EvaluateRoll(9949) == FamiliarBodyBargainOutcome.Accept
            && nearCap.EvaluateRoll(9950) != FamiliarBodyBargainOutcome.Accept, "99.5% 不会显示为必成，保留真实失败区间");
        var exactCap = FamiliarBodyRules.ComputeOdds(80, 88, 2000, false, false, false);
        Check(exactCap.AcceptPercentRounded == 100 && exactCap.AcceptBp == 10000
            && exactCap.EvaluateRoll(9999) == FamiliarBodyBargainOutcome.Accept, "刚好 100% 时最大随机数也成功");

        // 场景4：低基础负值先加加成再钳制（percent=75 -> rawAccept=-50, repBonus=+16 -> raw=-34; +60% -> +26%）
        var oddsLow = FamiliarBodyRules.ComputeOdds(-34, 26, 6000, false, false, false);
        Check(oddsLow.AcceptBp == 2600 && oddsLow.RefuseBp == 0 && oddsLow.WalkOutBp == 7400, "低基础负值按原版公式先加加成再钳制（-34% + 60% = 26%）");
        var oddsStillZero = FamiliarBodyRules.ComputeOdds(-70, 10, 6000, false, false, false);
        Check(oddsStillZero.AcceptBp == 0 && oddsStillZero.RefuseBp == 1000 && oddsStillZero.WalkOutBp == 9000, "加成后仍低于 0% 时安全钳制到 0%");

        // 场景5：alwaysRejectBadBargain / staysAfterFailedBargain / 改造体 isAug
        var oddsAlwaysReject = FamiliarBodyRules.ComputeOdds(80, 88, 6000, true, false, false);
        Check(oddsAlwaysReject.AcceptBp == 0 && oddsAlwaysReject.AppliedBonusBp == 0 && oddsAlwaysReject.RefuseBp == 8800 && oddsAlwaysReject.WalkOutBp == 1200, "alwaysRejectBadBargain 顾客强制接受率 0% 且不套用加成");
        var oddsStays = FamiliarBodyRules.ComputeOdds(50, 70, 50, false, true, false);
        Check(oddsStays.AcceptBp == 5050 && oddsStays.RefuseBp == 4950 && oddsStays.WalkOutBp == 0, "staysAfterFailedBargain 顾客离开概率为 0% 且拒绝率补齐剩余概率");
        var oddsAug = FamiliarBodyRules.ComputeOdds(80, 88, 6000, false, false, true);
        Check(oddsAug.AcceptBp == 0 && oddsAug.RefuseBp == 10000 && oddsAug.WalkOutBp == 0 && oddsAug.AppliedBonusBp == 0, "改造体议价保持原版直接拒绝且不套用加成");

        // 场景6：合成原版 roll 全矩阵验证（确保 OfferMarkup / DemandBuyingDiscount 原版分支与万分比结果 100% 一致）
        VerifySyntheticRollMatrix();
        VerifyFamiliarBodyIdentities();

        // 苗床身份匹配边界：普通/特殊/杰克逊/导师/改造体/电子苗床/女儿/客人格/未持有/随机拾荒同名
        Check(
            FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, false, false, false, false, "艾米莉", "拾荒客（普通）", true, true, false, false, false, false, false, false, false, false, "艾米莉", "拾荒客（普通）"),
            "普通已捕获顾客匹配持有同名同身份苗床");
        Check(
            !FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, false, false, false, false, "艾米莉", "拾荒客（普通）", true, true, false, false, false, false, false, false, false, false, "艾米莉", ""),
            "无身份键的随机拾荒同名苗床不误判为已捕获顾客");
        Check(
            !FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, false, false, false, false, "艾米莉", "拾荒客（普通）", true, true, false, false, false, false, false, false, false, false, "艾米莉", "矿工"),
            "不同身份的同名苗床不跨身份误匹配");
        Check(
            !FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, false, false, false, false, "艾米莉", "拾荒客（普通）", false, true, false, false, false, false, false, false, false, false, "艾米莉", "拾荒客（普通）"),
            "未持有物品不计为已捕获苗床");
        Check(
            !FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, false, false, false, false, "艾米莉", "拾荒客（普通）", true, true, true, false, false, false, false, false, false, false, "艾米莉", "拾荒客（普通）"),
            "客人格自身(MAIDEN_FROM_CLIENT)不计为已捕获苗床");
        Check(
            !FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, false, false, false, false, "艾米莉", "拾荒客（普通）", true, true, false, true, false, false, false, false, false, false, "艾米莉", "拾荒客（普通）"),
            "女儿苗床不误判为已捕获顾客");
        Check(
            !FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, false, false, false, false, "艾米莉", "拾荒客（普通）", true, true, false, false, true, false, false, false, false, false, "艾米莉", "拾荒客（普通）"),
            "电子苗床不误判为普通已捕获顾客");
        Check(
            !FamiliarBodyMatchRules.IsCapturedSeedbedMatch(true, false, false, false, false, "改造体甲", "改造体", true, true, false, false, true, true, false, false, false, false, "改造体甲", "改造体"),
            "改造体访客不触发熟络肉体 Buff");
        Check(
            FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, true, false, false, true, "杰克逊博士", "special:inventor", true, true, false, false, false, false, true, false, false, true, "杰克逊博士", "special:inventor"),
            "杰克逊博士匹配其已捕获苗床");
        Check(
            FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, false, true, false, true, "导师", "special:lewd_meme_SpecialNPC.mentor", true, true, false, false, false, false, false, true, false, true, "格蕾絲·莫爾", "special:lewd_meme_SpecialNPC.mentor"),
            "导师按专属标记/身份键匹配导师苗床（即使展示名不同）");

        // 伦警官（officer_lun）：稳定身份键，避免不同来访类型 special:security* 对不上
        Check(OfficerLunRules.IsSprite("officer_lun") && OfficerLunRules.IsSprite("OFFICER_LUN"), "officer_lun 立绘识别大小写不敏感");
        Check(!OfficerLunRules.IsSprite("femaleSec1"), "普通治安部立绘不是伦警官");
        Check(OfficerLunRules.IsDisplayName("伦警官") && OfficerLunRules.IsDisplayName("访客·伦警官"), "显示名含伦警官可识别");
        Check(OfficerLunRules.IsClient("secRequisitionOfficer", "officer_lun", "治安检查官"), "立绘 officer_lun 即视为伦警官访客");
        Check(OfficerLunRules.IsClient("secRequisitionOfficer", "femaleSec1", "伦警官"), "显示名伦警官即视为伦警官访客");
        Check(!OfficerLunRules.IsClient("secRequisitionOfficer", "femaleSec1", "征用官"), "普通征用官不误判为伦警官");
        Check(OfficerLunRules.PreferStableKey("special:securityInspector", "officer_lun", "治安检查官") == OfficerLunRules.IdentityKey, "检查来访旧键+officer_lun 立绘归一为稳定键");
        Check(OfficerLunRules.PreferStableKey("special:secRequisitionOfficer", "officer_lun", "伦警官") == OfficerLunRules.IdentityKey, "征用来访旧键归一为稳定键");
        Check(OfficerLunRules.PreferStableKey("守卫", "femaleSec1", "孔智敏") == "守卫", "普通治安顾客身份键保持不变");
        Check(OfficerLunRules.IsMaiden(OfficerLunRules.IdentityKey, null, null), "稳定键苗床视为伦警官苗床");
        Check(OfficerLunRules.IsMaiden("special:securityInspector", "officer_lun", "任意"), "旧检查键+officer_lun 立绘视为伦警官苗床");
        Check(OfficerLunRules.IsMaiden("special:secRequisitionOfficer", null, "伦警官"), "旧征用键+伦警官名视为伦警官苗床");
        Check(!OfficerLunRules.IsMaiden("special:securityInspector", null, "普通检查官"), "旧检查键无立绘且非伦警官名时不误判");
        Check(!OfficerLunRules.IsMaiden("守卫", "femaleSec1", "孔智敏"), "普通守卫苗床不是伦警官");
        Check(
            FamiliarBodyMatchRules.IsCapturedSeedbedMatch(
                false, false, false, true, true, "伦警官", OfficerLunRules.IdentityKey,
                true, true, false, false, false, false, false, false, false, true,
                "伦警官", "special:securityInspector"),
            "伦警官来访可匹配旧检查来访键+伦警官名的苗床");
        Check(
            FamiliarBodyMatchRules.IsCapturedSeedbedMatch(
                false, false, false, true, true, "伦警官", OfficerLunRules.IdentityKey,
                true, true, false, false, false, false, false, false, false, true,
                "伦警官", OfficerLunRules.IdentityKey),
            "伦警官来访匹配稳定键苗床");
        Check(
            !FamiliarBodyMatchRules.IsCapturedSeedbedMatch(
                false, false, false, true, true, "伦警官", OfficerLunRules.IdentityKey,
                true, true, false, false, false, false, false, false, false, true,
                "孔智敏", "守卫"),
            "伦警官来访不误匹配普通守卫苗床");
        Check(
            !FamiliarBodyMatchRules.IsCapturedSeedbedMatch(
                false, false, false, false, true, "征用官", "special:secRequisitionOfficer",
                true, true, false, false, false, false, false, false, true, true,
                "伦警官", OfficerLunRules.IdentityKey),
            "非伦警官的特殊治安访客不会按伦警官苗床键匹配");

        // 在售苗床免费领取：特殊 NPC 访客键解析与柜台匹配
        Check(ListedSeedbedRules.ResolveVisitorKey("lewd_meme_SpecialNPC.mentor", true, false) == ListedSeedbedRules.KeyMentor, "导师访客解析为 mentor");
        Check(ListedSeedbedRules.ResolveVisitorKey("lewd_meme_SpecialNPC.iris", false, false) == ListedSeedbedRules.KeyMentor, "旧导师编号 iris 仍解析为 mentor");
        Check(ListedSeedbedRules.ResolveVisitorKey("lewd_meme_SpecialNPC.jackson", false, true) == ListedSeedbedRules.KeyJackson, "特殊 NPC 杰克逊解析为 jackson");
        Check(ListedSeedbedRules.ResolveVisitorKey("inventor", false, true) == null, "原版杰克逊商店不按 jackson 键领取在售苗床");
        Check(ListedSeedbedRules.ResolveVisitorKey("lewd_meme_SpecialNPC.joe", false, false) == ListedSeedbedRules.KeyJoe, "乔解析为 joe");
        Check(ListedSeedbedRules.ResolveVisitorKey("lewd_meme_SpecialNPC.landlord", false, false) == ListedSeedbedRules.KeyLandlord, "房东解析为 landlord");
        Check(ListedSeedbedRules.ResolveVisitorKey("lewd_meme_SpecialNPC.georgio", false, false) == ListedSeedbedRules.KeyGeorgio, "乔治奥解析为 georgio");
        Check(ListedSeedbedRules.ResolveVisitorKey("lewd_meme_SpecialNPC.arthur", false, false) == ListedSeedbedRules.KeyArthur, "亚瑟解析为 arthur");
        Check(ListedSeedbedRules.ResolveVisitorKey("random_guest", false, false) == null, "普通顾客无在售领取访客键");
        Check(ListedSeedbedRules.CaptureIdentityKey(ListedSeedbedRules.KeyMentor) == FamiliarBodyMatchRules.MentorIdentityKey, "导师捕获身份键");
        Check(ListedSeedbedRules.CaptureIdentityKey(ListedSeedbedRules.KeyJackson) == "special:inventor", "杰克逊捕获身份键与熟络肉体一致");
        Check(ListedSeedbedRules.CaptureIdentityKey(ListedSeedbedRules.KeyJoe) == "special:lewd_meme_SpecialNPC.joe", "乔捕获身份键");
        Check(
            ListedSeedbedRules.IsMatchingListing(ListedSeedbedRules.KeyMentor, true, false, true, false, false, false, false, false, "mentor", "导师", "导师"),
            "导师标记苗床可匹配在售领取");
        Check(
            ListedSeedbedRules.IsMatchingListing(ListedSeedbedRules.KeyMentor, true, false, false, false, false, false, false, false, "mentor", "导师", "导师"),
            "导师立绘+名称兜底也可匹配在售领取");
        Check(
            !ListedSeedbedRules.IsMatchingListing(ListedSeedbedRules.KeyMentor, true, true, true, false, false, false, false, false, "mentor", "导师", "导师"),
            "已持有导师苗床不可再作为在售领取");
        Check(
            ListedSeedbedRules.IsMatchingListing(ListedSeedbedRules.KeyJackson, true, false, false, false, false, true, false, false, "inventor", "杰克逊博士", "导师"),
            "杰克逊特殊标记苗床可匹配在售领取");
        Check(
            !ListedSeedbedRules.IsMatchingListing(ListedSeedbedRules.KeyJackson, true, false, true, false, false, false, false, false, "mentor", "导师", "导师"),
            "杰克逊访客不会误领导师在售苗床");
        Check(
            !ListedSeedbedRules.IsMatchingListing(ListedSeedbedRules.KeyJoe, true, false, false, false, false, true, false, false, "inventor", "杰克逊博士", "导师"),
            "乔访客不会误领杰克逊在售苗床");
        Check(
            !ListedSeedbedRules.IsMatchingListing(null, true, false, true, false, false, false, false, false, "mentor", "导师", "导师"),
            "无访客键时不匹配任何在售苗床");
        Check(
            !ListedSeedbedRules.IsMatchingListing(ListedSeedbedRules.KeyMentor, false, false, true, false, false, false, false, false, "mentor", "导师", "导师"),
            "非 maiden_lower 不匹配在售领取");

        // 苗床声望溢出转信用点：未满不转化 / 溢出转化 / 升级边界 / 上限 3.0 / 其他顾客不受影响
        Check(Math.Abs(SeedbedRepOverflowRules.OverflowOf(150.0, 1.0)) < 0.0000001, "声望未满时溢出为 0");
        Check(Math.Abs(SeedbedRepOverflowRules.OverflowOf(199.5, 0.4)) < 0.0000001, "未越过 200 上限时溢出为 0");
        Check(Math.Abs(SeedbedRepOverflowRules.OverflowOf(200.0, 1.0) - 1.0) < 0.0000001, "已满时整笔意图增益均为溢出");
        Check(Math.Abs(SeedbedRepOverflowRules.OverflowOf(199.0, 2.5) - 1.5) < 0.0000001, "部分越过上限时只计溢出段");
        Check(Math.Abs(SeedbedRepOverflowRules.OverflowOf(200.0, 0.0)) < 0.0000001, "零增益不产生溢出");
        Check(Math.Abs(SeedbedRepOverflowRules.OverflowOf(200.0, -1.0)) < 0.0000001, "负向声望变化不产生溢出");

        Check(Math.Abs(SeedbedRepOverflowRules.ConversionRate(false, 0) ) < 0.0000001, "未捕获顾客转化率为 0");
        Check(Math.Abs(SeedbedRepOverflowRules.ConversionRate(false, SeedbedRepOverflowRules.XpMilliPerLevel * 11)) < 0.0000001, "未捕获即使高等级转化率仍为 0");
        Check(Math.Abs(SeedbedRepOverflowRules.ConversionRate(true, 0) - 0.25) < 0.0000001, "已捕获 0 级基础转化率 0.25");
        Check(Math.Abs(SeedbedRepOverflowRules.CreditsFromOverflow(false, 0, 4.0)) < 0.0000001, "未捕获顾客即使有溢出也不转化信用点");
        Check(Math.Abs(SeedbedRepOverflowRules.CreditsFromOverflow(true, 0, 4.0) - 1.0) < 0.0000001, "已捕获 0 级：4 点溢出 × 0.25 = 1 信用点");
        Check(Math.Abs(SeedbedRepOverflowRules.CreditsFromOverflow(true, 0, 0.0)) < 0.0000001, "无溢出时信用点为 0");

        int xp99 = SeedbedRepOverflowRules.AddXpMilli(0, 99.0);
        Check(SeedbedRepOverflowRules.LevelOfXpMilli(xp99) == 0, "累计 99 声望仍为 0 级");
        Check(Math.Abs(SeedbedRepOverflowRules.ConversionRate(true, xp99) - 0.25) < 0.0000001, "累计 99 声望转化率仍为 0.25");
        int xp100 = SeedbedRepOverflowRules.AddXpMilli(0, 100.0);
        Check(SeedbedRepOverflowRules.LevelOfXpMilli(xp100) == 1, "累计 100 声望升至 1 级");
        Check(Math.Abs(SeedbedRepOverflowRules.ConversionRate(true, xp100) - 0.5) < 0.0000001, "1 级转化率 0.5");
        int xp101 = SeedbedRepOverflowRules.AddXpMilli(xp100, 1.0);
        Check(SeedbedRepOverflowRules.LevelOfXpMilli(xp101) == 1, "累计 101 声望仍为 1 级");
        int xp199 = SeedbedRepOverflowRules.AddXpMilli(0, 199.0);
        Check(SeedbedRepOverflowRules.LevelOfXpMilli(xp199) == 1, "累计 199 声望仍为 1 级");
        int xp200 = SeedbedRepOverflowRules.AddXpMilli(0, 200.0);
        Check(SeedbedRepOverflowRules.LevelOfXpMilli(xp200) == 2, "累计 200 声望升至 2 级");
        Check(Math.Abs(SeedbedRepOverflowRules.ConversionRate(true, xp200) - 0.75) < 0.0000001, "2 级转化率 0.75");

        int xp1100 = SeedbedRepOverflowRules.AddXpMilli(0, 1100.0);
        Check(SeedbedRepOverflowRules.LevelOfXpMilli(xp1100) == 11, "累计 1100 声望升至 11 级");
        Check(Math.Abs(SeedbedRepOverflowRules.ConversionRate(true, xp1100) - 3.0) < 0.0000001, "11 级转化率达到上限 3.0");
        int xp1200 = SeedbedRepOverflowRules.AddXpMilli(0, 1200.0);
        Check(SeedbedRepOverflowRules.LevelOfXpMilli(xp1200) == 12, "累计 1200 声望显示 12 级");
        Check(Math.Abs(SeedbedRepOverflowRules.ConversionRate(true, xp1200) - 3.0) < 0.0000001, "超过 11 级后转化率仍封顶 3.0");
        Check(Math.Abs(SeedbedRepOverflowRules.CreditsFromOverflow(true, xp1100, 2.0) - 6.0) < 0.0000001, "上限转化率：2 点溢出 × 3.0 = 6 信用点");

        int bestXpNone = SeedbedRepOverflowRules.SelectBestXpMilli(Array.Empty<int>(), out bool capNone);
        Check(!capNone && bestXpNone == 0, "无匹配苗床时不视为已捕获");
        int bestXpMulti = SeedbedRepOverflowRules.SelectBestXpMilli(new[] { 1000, 250000, 50000 }, out bool capMulti);
        Check(capMulti && bestXpMulti == 250000 && Math.Abs(SeedbedRepOverflowRules.ConversionRate(true, bestXpMulti) - 0.75) < 0.0000001, "多份同角色苗床取最高累计经验计算转化率");

        int xpAfterOverflowTrade = SeedbedRepOverflowRules.AddXpMilli(xp100, 1.5);
        Check(xpAfterOverflowTrade > xp100, "溢出部分的意图声望仍计入苗床升级经验");
        Check(SeedbedRepOverflowRules.AddXpMilli(1000, -2.0) == 1000, "负向声望变化不扣减累计经验");

        SeedbedRepOverflowRules.SplitCredits(1.0, 0, out int pay1, out int rem1);
        Check(pay1 == 1 && rem1 == 0, "整数信用点整额发放");
        SeedbedRepOverflowRules.SplitCredits(0.25, 0, out int pay025, out int rem025);
        Check(pay025 == 0 && rem025 == 250, "0.25 信用点进入余数暂存");
        SeedbedRepOverflowRules.SplitCredits(0.25, rem025, out int pay05, out int rem05);
        Check(pay05 == 0 && rem05 == 500, "累计 0.5 信用点仍暂存");
        SeedbedRepOverflowRules.SplitCredits(0.5, rem05, out int pay1b, out int rem1b);
        Check(pay1b == 1 && rem1b == 0, "余数凑满 1 信用点后发放");

        Check(!SeedbedRepOverflowRules.ShouldShowCreditPopup(0), "发放 0 信用点不显示飘字");
        Check(!SeedbedRepOverflowRules.ShouldShowCreditPopup(-3), "负发放不显示飘字");
        Check(SeedbedRepOverflowRules.ShouldShowCreditPopup(1), "发放 1 信用点显示飘字");
        Check(SeedbedRepOverflowRules.ShouldShowCreditPopup(12), "发放多枚信用点显示飘字");
        Check(SeedbedRepOverflowRules.CreditPopupDisplayAmount(0) == 0, "显示金额：0 不展示");
        Check(SeedbedRepOverflowRules.CreditPopupDisplayAmount(7) == 7, "显示金额：取实际发放整数");
        Check(SeedbedRepOverflowRules.MergeCreditPopupPay(0, 0) == 0, "合并：0+0 仍为 0");
        Check(SeedbedRepOverflowRules.MergeCreditPopupPay(0, 3) == 3, "合并：首次发放记入累计");
        Check(SeedbedRepOverflowRules.MergeCreditPopupPay(3, 0) == 3, "合并：0 发放不改变累计（小数余数路径）");
        Check(SeedbedRepOverflowRules.MergeCreditPopupPay(3, 5) == 8, "合并：同一次交易多次发放相加");
        Check(SeedbedRepOverflowRules.MergeCreditPopupPay(int.MaxValue - 1, 5) == int.MaxValue, "合并：溢出钳制到 int.MaxValue");
        Check(SeedbedRepOverflowRules.CreditPopupDisplayAmount(SeedbedRepOverflowRules.MergeCreditPopupPay(2, 3)) == 5, "合并后显示合并总额");

        // 特殊访客交易回写苗床好感/信任（对齐主模组 TradeSocial：×15 / ×10 + 小数累计）
        Check(!TradeSocialSeedbedRules.ShouldBridge(true, true), "有 GuestBox 客人格时不桥接持有苗床");
        Check(!TradeSocialSeedbedRules.ShouldBridge(true, false), "有客人格且无匹配苗床时不桥接");
        Check(!TradeSocialSeedbedRules.ShouldBridge(false, false), "无客人格且无匹配苗床时不桥接");
        Check(TradeSocialSeedbedRules.ShouldBridge(false, true), "无客人格（杰克逊等）且有匹配苗床时桥接");
        Check(TradeSocialSeedbedRules.AffectionFactor == 15, "好感换算因子与主模组 TradeSocial 一致为 15");
        Check(TradeSocialSeedbedRules.TrustFactor == 10, "信任换算因子与主模组 TradeSocial 一致为 10");

        TradeSocialSeedbedRules.Accumulate(0.0, 0.0, 0.1, out double aff01, out double trs01, out int dAff01, out int dTrs01);
        Check(dAff01 == 1 && Math.Abs(aff01 - 0.5) < 0.0000001, "声望 +0.1 → 好感累计 1.5 → 整数 +1 余 0.5");
        Check(dTrs01 == 1 && Math.Abs(trs01) < 0.0000001, "声望 +0.1 → 信任累计 1.0 → 整数 +1 余 0");
        Check(TradeSocialSeedbedRules.HasIntegerGain(dAff01, dTrs01), "产生整数增减时标记有增益");

        TradeSocialSeedbedRules.Accumulate(0.5, 0.0, 0.02, out double affTiny, out double trsTiny, out int dAffTiny, out int dTrsTiny);
        Check(dAffTiny == 0 && Math.Abs(affTiny - 0.8) < 0.0000001, "小数累计未满 1 时好感整数增量为 0（0.5+0.3=0.8）");
        Check(dTrsTiny == 0 && Math.Abs(trsTiny - 0.2) < 0.0000001, "小数累计未满 1 时信任整数增量为 0（0+0.2=0.2）");
        Check(!TradeSocialSeedbedRules.HasIntegerGain(dAffTiny, dTrsTiny), "仅小数累计时不标记整数增益");

        TradeSocialSeedbedRules.Accumulate(0.8, 0.2, 0.02, out double affCross, out double trsCross, out int dAffCross, out int dTrsCross);
        Check(dAffCross == 1 && Math.Abs(affCross - 0.1) < 0.0000001, "好感跨过整数：0.8+0.3 → +1 余 0.1");
        Check(dTrsCross == 0 && Math.Abs(trsCross - 0.4) < 0.0000001, "信任仍未满：0.2+0.2 → +0 余 0.4");

        TradeSocialSeedbedRules.Accumulate(0.0, 0.0, -0.1, out double affNeg, out double trsNeg, out int dAffNeg, out int dTrsNeg);
        Check(dAffNeg == -1 && Math.Abs(affNeg - (-0.5)) < 0.0000001, "负向声望：好感 -1.5 → 整数 -1 余 -0.5（向零取整方向用 Ceiling）");
        Check(dTrsNeg == -1 && Math.Abs(trsNeg) < 0.0000001, "负向声望：信任 -1.0 → 整数 -1 余 0");

        TradeSocialSeedbedRules.Accumulate(0.0, 0.0, 0.0, out double aff0, out double trs0, out int dAff0, out int dTrs0);
        Check(dAff0 == 0 && dTrs0 == 0 && Math.Abs(aff0) < 0.0000001 && Math.Abs(trs0) < 0.0000001, "零声望变化不产生累计");

        // 不追究率：信任换算 / 上限 100 / 几率缩减 / 100% 不投诉 / 49%/50% 边界 / 四分之一取整 / 非苗床不受影响
        Check(NonProsecutionRules.RateBasisPoints(false, 0) == 0, "未捕获且 0 信任时不追究率为 0%");
        Check(NonProsecutionRules.RateBasisPoints(false, 200) == 0, "未捕获即使高信任也不获得不追究率");
        Check(NonProsecutionRules.RateBasisPoints(true, -10) == 0, "已捕获负信任不追究率钳制为 0%");
        Check(NonProsecutionRules.RateBasisPoints(true, 0) == 0, "已捕获 0 信任不追究率为 0%");
        Check(NonProsecutionRules.RateBasisPoints(true, 1) == 75, "已捕获 1 点信任提升 0.75% 不追究率");
        Check(NonProsecutionRules.RateBasisPoints(true, 66) == 4950, "已捕获 66 点信任不追究率 49.5%");
        Check(NonProsecutionRules.RateBasisPoints(true, 67) == 5025, "已捕获 67 点信任不追究率 50.25%（≥50% 四分之一阈值）");
        Check(NonProsecutionRules.RateBasisPoints(true, 133) == 9975, "已捕获 133 点信任不追究率 99.75%");
        Check(NonProsecutionRules.RateBasisPoints(true, 134) == 10000, "已捕获 134 点信任不追究率封顶 100%");
        Check(NonProsecutionRules.RateBasisPoints(true, 999) == 10000, "已捕获超高信任不追究率仍封顶 100%");
        Check(NonProsecutionRules.RateBasisPoints(true, int.MaxValue) == 10000, "已捕获 int.MaxValue 信任不溢出并封顶 100%");

        Check(NonProsecutionRules.ScaledChanceBasisPoints(8000, 0) == 8000, "0% 不追究率保持原投诉几率");
        Check(NonProsecutionRules.ScaledChanceBasisPoints(8000, 2500) == 6000, "25% 不追究率使 80% 相对缩减为 60%");
        Check(NonProsecutionRules.ScaledChanceBasisPoints(10000, 5000) == 5000, "50% 不追究率使原 100% 缩减为 50%");
        Check(NonProsecutionRules.ScaledChanceBasisPoints(10000, 10000) == 0, "100% 不追究率使投诉几率为 0");
        Check(NonProsecutionRules.ScaledChanceBasisPoints(1234, 10000) == 0, "100% 不追究率对任意原几率均为 0");
        Check(NonProsecutionRules.ScaledChanceBasisPoints(0, 5000) == 0, "原几率为 0 时缩减后仍为 0");
        Check(NonProsecutionRules.BlocksAllComplaints(10000), "100% 不追究率阻断全部投诉顾客生成");
        Check(!NonProsecutionRules.BlocksAllComplaints(9999), "99.99% 不追究率尚未完全阻断");

        Check(NonProsecutionRules.StillBecomesComplaint(0, 0), "0% 不追究时 roll=0 仍生成投诉顾客");
        Check(NonProsecutionRules.StillBecomesComplaint(0, 9999), "0% 不追究时任意合法 roll 仍生成");
        Check(NonProsecutionRules.StillBecomesComplaint(2500, 7499), "25% 不追究时 roll=7499 仍生成");
        Check(!NonProsecutionRules.StillBecomesComplaint(2500, 7500), "25% 不追究时 roll=7500 不再生成");
        Check(NonProsecutionRules.StillBecomesComplaint(5000, 4999), "50% 不追究时 roll=4999 仍可生成（随后四分之一惩罚）");
        Check(!NonProsecutionRules.StillBecomesComplaint(5000, 5000), "50% 不追究时 roll=5000 不再生成");
        Check(!NonProsecutionRules.StillBecomesComplaint(10000, 0), "100% 不追究时绝不会生成投诉顾客");
        Check(!NonProsecutionRules.StillBecomesComplaint(10000, 9999), "100% 不追究时任意 roll 都不生成");

        Check(!NonProsecutionRules.ShouldQuarterPenalties(false, 10000), "未捕获顾客即使名义 100% 也不触发四分之一惩罚");
        Check(!NonProsecutionRules.ShouldQuarterPenalties(true, 4999), "已捕获 49.99% 不追究率不触发四分之一");
        Check(!NonProsecutionRules.ShouldQuarterPenalties(true, 4950), "已捕获 49.5%（信任 66）不触发四分之一");
        Check(NonProsecutionRules.ShouldQuarterPenalties(true, 5000), "已捕获恰好 50% 触发四分之一惩罚");
        Check(NonProsecutionRules.ShouldQuarterPenalties(true, 5025), "已捕获 50.25%（信任 67）触发四分之一惩罚");
        Check(NonProsecutionRules.ShouldQuarterPenalties(true, 10000), "已捕获 100% 也标记可四分之一（实际不会生成投诉）");

        Check(NonProsecutionRules.QuarterAmount(0) == 0, "赔偿 0 的四分之一为 0");
        Check(NonProsecutionRules.QuarterAmount(100) == 25, "赔偿 100 的四分之一为 25");
        Check(NonProsecutionRules.QuarterAmount(101) == 25, "赔偿 101 向 0 取整为 25");
        Check(NonProsecutionRules.QuarterAmount(3) == 0, "赔偿 3 向 0 取整为 0");
        Check(NonProsecutionRules.QuarterAmount(-8) == -2, "负金额向 0 取整：-8/4=-2");
        Check(NonProsecutionRules.QuarterReputationLoss(-20) == -5, "声望扣除 -20 四分之一为 -5");
        Check(NonProsecutionRules.QuarterReputationLoss(-7) == -1, "声望扣除 -7 向 0 取整为 -1");
        Check(NonProsecutionRules.QuarterReputationLoss(-1) == 0, "声望扣除 -1 向 0 取整为 0");
        Check(NonProsecutionRules.QuarterReputationLoss(0) == 0, "声望扣除 0 四分为 0");

        NonProsecutionRules.ComputeComplaintTotals(
            40,
            false,
            10,
            -2,
            null,
            out int refundOnly,
            out int repOnly);
        Check(refundOnly == 40 && repOnly == -2, "仅退款：max(40, 25+10)=40，声望 -2");

        NonProsecutionRules.ComputeComplaintTotals(
            40,
            true,
            10,
            -5,
            null,
            out int refundComp,
            out int repComp);
        Check(refundComp == 80 && repComp == -5, "要求赔偿：max(80, 50+10)=80，声望 -5");

        NonProsecutionRules.ComputeComplaintTotals(
            10,
            true,
            100,
            -30,
            new[]
            {
                new NonProsecutionRelatedItem(100, 5),
                new NonProsecutionRelatedItem(40, 2)
            },
            out int refundWithOthers,
            out int repWithOthers);
        Check(refundWithOthers == 215, "要求赔偿含其他商品 trunc 后总赔偿 215");
        Check(repWithOthers == -20, "声望先加总再钳制到下限 -20");

        int qRefund = refundWithOthers;
        int qRep = repWithOthers;
        NonProsecutionRules.ApplyQuarterIfNeeded(true, 5000, ref qRefund, ref qRep);
        Check(qRefund == 53 && qRep == -5, "≥50% 时先原版最终值再四分之一：215/4=53，-20/4=-5");

        int noCapRefund = 215;
        int noCapRep = -20;
        NonProsecutionRules.ApplyQuarterIfNeeded(false, 8000, ref noCapRefund, ref noCapRep);
        Check(noCapRefund == 215 && noCapRep == -20, "非苗床顾客不追究率不生效，赔偿与声望不变");

        int belowRefund = 100;
        int belowRep = -12;
        NonProsecutionRules.ApplyQuarterIfNeeded(true, 4999, ref belowRefund, ref belowRep);
        Check(belowRefund == 100 && belowRep == -12, "49.99% 边界不触发四分之一");

        int bestTrust = NonProsecutionRules.SelectBestTrust(new[] { 10, 90, 40 }, out bool trustCaptured);
        Check(trustCaptured && bestTrust == 90 && NonProsecutionRules.RateBasisPoints(true, bestTrust) == 6750, "多份同角色苗床取最高信任度 90（不追究率 67.5%）");

        if (failures != 0)
        {
            Environment.ExitCode = 1;
        }
    }

    static void VerifyFamiliarBodyIdentities()
    {
        var listed = new (string id, string face, string listing)[]
        {
            ("mentor", "mentor", "mentor"), ("wild2", "joe", "joe"),
            ("landlord_wholesale", "landlord", "landlord"), ("inventor", "inventor", "jackson"),
            ("georgio_luck_sale", "george", "georgio"), ("wanted3", "wanted3", "arthur"),
        };
        foreach (var (id, face, listing) in listed)
        {
            string visitor = FamiliarBodyMatchRules.SpecialIdentity(id, face);
            string item = FamiliarBodyMatchRules.SeedbedIdentity("", face, false, listing);
            Check(visitor == ListedSeedbedRules.CaptureIdentityKey(listing)
                && visitor == FamiliarBodyMatchRules.SpecialIdentity("lewd_meme_SpecialNPC." + listing, null)
                && FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, listing == "jackson", listing == "mentor",
                    false, true, "访客", visitor, true, true, false, false, false, false, false, false,
                    false, false, "旧苗床", item), listing + " 的专属在售苗床买入后可匹配原版访客和拓展访客");
            Check(!FamiliarBodyMatchRules.IsCapturedSeedbedMatch(false, false, false, false, true,
                "访客", visitor, false, true, false, false, false, false, false, false, false, false,
                "未购买", item), listing + " 的在售未购买卡片不提供加成");
        }
        Check(FamiliarBodyMatchRules.SeedbedIdentity("special:georgio2", "", true, null)
            == FamiliarBodyMatchRules.SpecialIdentity("georgioLoan", "george"), "旧档乔治奥缺立绘且来访编号不同仍匹配");
        Check(FamiliarBodyMatchRules.SeedbedIdentity("special:eleanorIntro", "eleanor1", true, null)
            == FamiliarBodyMatchRules.SpecialIdentity("eleanor8", "eleanor_scav"), "埃莉诺换装、换来访编号仍匹配");
        Check(FamiliarBodyMatchRules.SeedbedIdentity("special:eleanorIntro", "", true, null)
            == FamiliarBodyMatchRules.SpecialIdentity("eleanor8", "eleanor_scav"), "保留旧档没有立绘标记的埃莉诺苗床");
        Check(FamiliarBodyMatchRules.SpecialIdentity("courrierMiningFree", "courrier") == "special:courrierMining"
            && FamiliarBodyMatchRules.SpecialIdentity("courrierRedImpFree", "courrier") == "special:courrierRedImp",
            "共用立绘的两家送货员各自匹配，互不串用加成");
        Check(FamiliarBodyMatchRules.SpecialIdentity("eleanorUncle", "maleBM5") == null
            && FamiliarBodyMatchRules.SpecialIdentity("serpico5", "femaleSec1") == null, "不按剧情编号前缀混淆其他角色");
        Check(FamiliarBodyMatchRules.SeedbedIdentity("", "joe", false, null) == ""
            && FamiliarBodyMatchRules.SeedbedIdentity("改造体", "mentor", true, "mentor") == "改造体",
            "仅立绘相同的无身份苗床和改造体不冒充特殊 NPC");
        Check(FamiliarBodyMatchRules.IsHeld(true, false, false)
            && FamiliarBodyMatchRules.IsHeld(false, true, true)
            && !FamiliarBodyMatchRules.IsHeld(false, false, true)
            && !FamiliarBodyMatchRules.IsHeld(false, true, false), "仅玩家专用槽位内的真实子物品可补足缺失的持有标签");
    }

    static void VerifySyntheticRollMatrix()
    {
        int[] rawAccepts = { -60, -20, 0, 20, 50, 80, 110 };
        int[] rawLeaves = { -10, 10, 40, 70, 88, 105 };
        int[] bonuses = { 50, 75, 1250, 1950, 2000, 6000 };
        bool[] stayFlags = { false, true };

        for (int a = 0; a < rawAccepts.Length; a++)
        {
            for (int l = 0; l < rawLeaves.Length; l++)
            {
                for (int b = 0; b < bonuses.Length; b++)
                {
                    for (int s = 0; s < stayFlags.Length; s++)
                    {
                        int num2 = rawAccepts[a];
                        int num3 = rawLeaves[l];
                        int bonus = bonuses[b];
                        bool stays = stayFlags[s];

                        var odds = FamiliarBodyRules.ComputeOdds(num2, num3, bonus, false, stays, false);
                        if (odds.AcceptBp + odds.RefuseBp + odds.WalkOutBp != 10000)
                        {
                            Check(false, $"矩阵三项之和不为 100%: num2={num2} num3={num3} bonus={bonus} stays={stays}");
                            return;
                        }

                        for (int r = 0; r < FamiliarBodyRules.BasisPointsFull; r++)
                        {
                            var expected = odds.EvaluateRoll(r);
                            if (odds.AcceptPercentRounded == 100 && expected != FamiliarBodyBargainOutcome.Accept)
                            {
                                Check(false, $"显示 100% 却未接受: roll={r} bonus={bonus}");
                                return;
                            }
                            int synthetic = FamiliarBodyRules.SyntheticVanillaRoll(expected, num3, stays);
                            FamiliarBodyBargainOutcome actual;
                            if (synthetic < num2)
                            {
                                actual = FamiliarBodyBargainOutcome.Accept;
                            }
                            else if (synthetic < num3 || stays)
                            {
                                actual = FamiliarBodyBargainOutcome.Reject;
                            }
                            else
                            {
                                actual = FamiliarBodyBargainOutcome.WalkOut;
                            }

                            if (actual != expected)
                            {
                                Check(false, $"合成原版 roll 不一致: num2={num2} num3={num3} bonus={bonus} stays={stays} expected={expected} actual={actual}");
                                return;
                            }
                        }
                    }
                }
            }
        }

        Check(true, "504 组议价场景各遍历全部 10000 个随机值，界面必成时均接受，三种原版分支都符合预期");
    }

    static bool EvalBoolReduceOr(Func<string, bool> chain, string itemId)
    {
        if (chain == null)
        {
            return true;
        }

        Delegate[] list = chain.GetInvocationList();
        for (int i = 0; i < list.Length; i++)
        {
            if (((Func<string, bool>)list[i])(itemId))
            {
                return true;
            }
        }

        return false;
    }

    static void CheckRasterizedBadge(string label, int expectedW, int expectedH, int expectedTextW, int expectedTextH, string title)
    {
        BadgeBitmap bmp = ElectronicBadgeRasterizer.Render(label);
        Check(bmp.Width == expectedW && bmp.Height == expectedH, title + " 位图尺寸精确");
        Check(bmp.TextWidth == expectedTextW && bmp.TextHeight == expectedTextH, title + " 字形包围盒尺寸精确");

        int minX = int.MaxValue;
        int maxX = int.MinValue;
        int minY = int.MaxValue;
        int maxY = int.MinValue;
        int inkCount = 0;
        for (int y = 0; y < bmp.Height; y++)
        {
            for (int x = 0; x < bmp.Width; x++)
            {
                if (IsSameColor(bmp.GetPixelTopDown(x, y), ElectronicBadgeRasterizer.TextColor))
                {
                    inkCount++;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }

        Check(inkCount > 0, title + " 包含可见文字像素");
        int leftMargin = minX;
        int rightMargin = bmp.Width - 1 - maxX;
        int topMargin = minY;
        int bottomMargin = bmp.Height - 1 - maxY;

        Check(leftMargin == rightMargin, title + " 文字水平绝对居中（左右留白相等）");
        Check(topMargin == bottomMargin, title + " 文字垂直绝对居中（上下留白相等）");

        int frame = ElectronicBadgeRasterizer.FrameTexels;
        Check(leftMargin - frame >= ElectronicBadgeRasterizer.MinPadXTexels && rightMargin - frame >= ElectronicBadgeRasterizer.MinPadXTexels, title + " 水平内边距不触碰赛博青边框");
        Check(topMargin - frame >= ElectronicBadgeRasterizer.MinPadYTexels && bottomMargin - frame >= ElectronicBadgeRasterizer.MinPadYTexels, title + " 垂直内边距不触碰赛博青边框");
    }

    static bool IsSameColor(BadgeRgba32 a, BadgeRgba32 b)
    {
        return a.R == b.R && a.G == b.G && a.B == b.B && a.A == b.A;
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
