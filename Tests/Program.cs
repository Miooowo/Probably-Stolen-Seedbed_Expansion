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

        if (failures != 0)
        {
            Environment.ExitCode = 1;
        }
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
