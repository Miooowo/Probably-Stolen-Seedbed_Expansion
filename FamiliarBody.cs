using System;
using System.Collections.Generic;
using HarmonyLib;
using MidnightPawn.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lewd_Meme_Seedbed_Expansion
{
    internal readonly struct FamiliarBodyState
    {
        public readonly bool IsCaptured;
        public readonly int Affection;
        public readonly int Trust;
        public readonly int BudgetBonusBp;
        public readonly int SuccessBonusBp;

        public FamiliarBodyState(bool isCaptured, int affection, int trust, int budgetBonusBp, int successBonusBp)
        {
            IsCaptured = isCaptured;
            Affection = affection;
            Trust = trust;
            BudgetBonusBp = budgetBonusBp;
            SuccessBonusBp = successBonusBp;
        }
    }

    // 「熟络肉体」Buff 运行时：
    //   1) 判定当前来访顾客是否已被捕获为玩家持有苗床，并分别读取对应苗床最高好感度与最高信任度（兼容箱内/触手内/榨乳机与特殊 NPC，排除改造体/电子苗床/女儿/随机拾荒苗床）。
    //   2) 好感度 → 顾客议价预算 clientBudget × (1 + 加成)；信任度 → 「增加售价」/「要求进价折扣」成功率加成。判定与 UI 均以万分比保持一致。
    //   3) 在议价面板顶部、谈判平板客户信息区与来访顾客卡片悬浮提示中展示原生风格的「熟络肉体」Buff 状态。
    internal static class FamiliarBody
    {
        const float BargainBannerHeight = 34f;
        const float BargainBannerStep = 42f;
        const int NegotiationModeSelling = 2;
        const string MentorSpriteSrc = "mentor";
        const string MentorMaidenName = "格蕾絲·莫爾";

        static bool pendingRollActive;
        static int pendingRollValue;
        static string lastBargainLayoutSig;
        static StoreClient cachedClient;
        static FamiliarBodyState cachedState;
        static float cachedTime = -10f;
        const float PollCacheSeconds = 0.25f;
        static readonly HashSet<StoreClient> budgetBoostedClients = new HashSet<StoreClient>();

        public static void InvalidateCache()
        {
            cachedClient = null;
            cachedState = default;
            cachedTime = -10f;
            lastBargainLayoutSig = null;
        }

        public static void Reset()
        {
            pendingRollActive = false;
            pendingRollValue = 0;
            budgetBoostedClients.Clear();
            InvalidateCache();
        }

        public static bool TryGetActive(StoreClient client, out FamiliarBodyState state, bool forceRefresh = false)
        {
            state = default;
            if (client == null || client.isAug)
            {
                return false;
            }

            try
            {
                float now = Time.unscaledTime;
                if (!forceRefresh && ReferenceEquals(client, cachedClient) && (now - cachedTime) < PollCacheSeconds)
                {
                    state = cachedState;
                    return cachedState.IsCaptured;
                }
                GameItem guestCard = CurrentGuestCard();
                if (guestCard != null && guestCard.IsTag("MAIDEN_AUGMENTED"))
                {
                    return false;
                }

                bool visitorIsJackson = JacksonTrade.IsJackson(client);
                bool visitorIsMentor = MentorSeedbed.Is(client);
                bool visitorIsOfficerLun = OfficerLun.Is(client)
                    || (guestCard != null && OfficerLun.IsMaiden(guestCard));
                bool visitorIsSpecial = SpecialNpc.IsSpecial(client)
                    || (guestCard != null && guestCard.IsTag(SpecialNpc.Marker));

                string visitorName = guestCard == null ? null : ItemFactory.GetStr(guestCard, "MAIDEN_NAME");
                if (string.IsNullOrEmpty(visitorName))
                {
                    visitorName = client.displayName;
                }

                string visitorKey = ResolveVisitorKey(
                    client,
                    guestCard,
                    visitorIsJackson,
                    visitorIsMentor,
                    visitorIsOfficerLun,
                    visitorIsSpecial,
                    visitorName);
                List<GameItem> candidates = CollectOwnedCandidateItems();
                List<int> matchedAffections = null;
                List<int> matchedTrusts = null;

                for (int i = 0; i < candidates.Count; i++)
                {
                    GameItem item = candidates[i];
                    if (item == null || ReferenceEquals(item, guestCard))
                    {
                        continue;
                    }

                    try
                    {
                        if (!ItemLife.IsAlive(item) || !item.IsTag("MAIDEN_FEMALE"))
                        {
                            continue;
                        }

                        bool owned = GeneralHelper.IsItemOwned(item);
                        if (!owned)
                        {
                            continue;
                        }

                        string itemName = ItemFactory.GetStr(item, "MAIDEN_NAME");
                        string itemKey = ItemFactory.GetStr(item, "MAIDEN_IDENTITY_KEY");
                        string itemSpriteSrc = ItemFactory.GetStr(item, "MAIDEN_SPRITE_SRC");
                        bool isJacksonMaiden = JacksonTrade.IsMaiden(item);
                        bool isMentorMaiden = item.IsTag(MentorSeedbed.Marker)
                            || itemKey == FamiliarBodyMatchRules.MentorIdentityKey
                            || (itemSpriteSrc == MentorSpriteSrc && itemName == MentorMaidenName);
                        bool isOfficerLunMaiden = OfficerLun.IsMaiden(item);

                        if (!FamiliarBodyMatchRules.IsCapturedSeedbedMatch(
                            false,
                            visitorIsJackson,
                            visitorIsMentor,
                            visitorIsOfficerLun,
                            visitorIsSpecial,
                            visitorName,
                            visitorKey,
                            owned,
                            true,
                            item.IsTag("MAIDEN_FROM_CLIENT"),
                            item.IsTag("MAIDEN_DAUGHTER"),
                            item.IsTag(ElectronicMaiden.Marker),
                            item.IsTag("MAIDEN_AUGMENTED"),
                            isJacksonMaiden,
                            isMentorMaiden,
                            isOfficerLunMaiden,
                            item.IsTag(SpecialNpc.Marker),
                            itemName,
                            itemKey))
                        {
                            continue;
                        }

                        if (matchedAffections == null)
                        {
                            matchedAffections = new List<int>();
                        }

                        if (matchedTrusts == null)
                        {
                            matchedTrusts = new List<int>();
                        }

                        matchedAffections.Add(ItemFactory.GetInt(item, "MAIDEN_AFFECTION"));
                        matchedTrusts.Add(ItemFactory.GetInt(item, "MAIDEN_TRUST"));
                    }
                    catch
                    {
                    }
                }

                int bestAffection = FamiliarBodyRules.SelectBestAffection(matchedAffections, out bool captured);
                if (!captured)
                {
                    cachedClient = client;
                    cachedState = default;
                    cachedTime = now;
                    return false;
                }

                int bestTrust = FamiliarBodyRules.SelectBestTrust(matchedTrusts, out bool _);
                int budgetBonusBp = FamiliarBodyRules.BudgetBonusBasisPoints(true, bestAffection);
                int successBonusBp = FamiliarBodyRules.SuccessBonusBasisPoints(true, bestTrust);
                state = new FamiliarBodyState(true, bestAffection, bestTrust, budgetBonusBp, successBonusBp);
                cachedClient = client;
                cachedState = state;
                cachedTime = now;
                TryApplyBudgetBonus(client, state);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 读取熟络肉体状态失败: " + ex.Message);
                return false;
            }
        }

        public static string StateSignature(StoreClient client)
        {
            if (!TryGetActive(client, out FamiliarBodyState state))
            {
                return "0";
            }

            return "1:" + state.Affection + ":" + state.Trust + ":" + state.BudgetBonusBp + ":" + state.SuccessBonusBp;
        }

        public static string FormatBuffTooltip(FamiliarBodyState state)
        {
            return Loc.Text(
                "familiar_body_tooltip",
                "熟络肉体\n当前苗床好感度：{0}\n议价预算加成：{1}（上限 100%）\n当前苗床信任度：{2}\n议价成功率加成：{3}（上限 60%）\n仅对已被捕获的来访顾客生效：好感提升顾客预算（预算×(1+加成)），信任提升「要求进价折扣」与「增加售价」的成功率（各每 1 点 +0.5%）。",
                state.Affection,
                FamiliarBodyRules.FormatSignedPercent(state.BudgetBonusBp),
                state.Trust,
                FamiliarBodyRules.FormatSignedPercent(state.SuccessBonusBp));
        }

        public static string FormatTagText(FamiliarBodyState state)
        {
            return Loc.Text(
                "familiar_body_tag",
                "熟络肉体 预算{0} 成功率{1}",
                FamiliarBodyRules.FormatSignedPercent(state.BudgetBonusBp),
                FamiliarBodyRules.FormatSignedPercent(state.SuccessBonusBp));
        }

        public static void NotifyBudgetRecomputed(StoreClient client)
        {
            if (client == null)
            {
                return;
            }

            budgetBoostedClients.Remove(client);
            if (TryGetActive(client, out FamiliarBodyState state, true))
            {
                TryApplyBudgetBonus(client, state);
            }
        }

        static void TryApplyBudgetBonus(StoreClient client, FamiliarBodyState state)
        {
            if (client == null || !client.useClientBudget || !state.IsCaptured || state.BudgetBonusBp <= 0)
            {
                return;
            }

            if (budgetBoostedClients.Contains(client))
            {
                return;
            }

            try
            {
                int current = client.GetBudget();
                int delta = FamiliarBodyRules.BudgetBonusAmount(current, state.BudgetBonusBp);
                if (delta > 0)
                {
                    client.ModBudget(delta);
                }

                budgetBoostedClients.Add(client);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 应用熟络肉体预算加成失败: " + ex.Message);
            }
        }

        public static void WriteGuestTooltip(RichTextBuilder builder, GameItem guestItem)
        {
            if (builder == null || guestItem == null)
            {
                return;
            }

            try
            {
                StoreClient client = CurrentClient();
                if (client == null || !TryGetActive(client, out FamiliarBodyState state, true))
                {
                    return;
                }

                builder.AddLine(
                    Loc.Text(
                        "familiar_body_guest_line",
                        "熟络肉体：预算 {0}（好感 {1}）/ 成功率 {2}（信任 {3}）",
                        FamiliarBodyRules.FormatSignedPercent(state.BudgetBonusBp),
                        state.Affection,
                        FamiliarBodyRules.FormatSignedPercent(state.SuccessBonusBp),
                        state.Trust),
                    true,
                    RenderHandler.ColorPalette.LightPurple,
                    true,
                    false,
                    false,
                    false,
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 写入熟络肉体访客提示失败: " + ex.Message);
            }
        }

        public static void ArmBargainRoll(BargainUIManager manager, BargainType type, int percent)
        {
            ClearPendingRoll();
            if (manager == null || !FamiliarBodyRules.AppliesToBargainType((int)type))
            {
                return;
            }

            try
            {
                bool canOffer = type == BargainType.Markup
                    ? manager.CanOfferMarkup()
                    : manager.CanDemandBuyingDiscount();
                if (!canOffer)
                {
                    return;
                }

                StoreClient client = GetTrackedClient(manager);
                if (client == null || client.isAug || client.alwaysRejectBadBargain)
                {
                    return;
                }

                if (!TryGetActive(client, out FamiliarBodyState state, true) || state.SuccessBonusBp <= 0)
                {
                    return;
                }

                FamiliarBodyBargainOdds odds = ComputeOddsForClient(manager, client, percent, state.SuccessBonusBp, out int rawLeaveFloor);
                int rollBp = UnityEngine.Random.Range(0, FamiliarBodyRules.BasisPointsFull);
                FamiliarBodyBargainOutcome outcome = odds.EvaluateRoll(rollBp);
                pendingRollValue = FamiliarBodyRules.SyntheticVanillaRoll(outcome, rawLeaveFloor, client.staysAfterFailedBargain);
                pendingRollActive = true;
            }
            catch (Exception ex)
            {
                ClearPendingRoll();
                Debug.LogWarning("[苗床顾客侵蚀] 计算熟络肉体议价判定失败: " + ex.Message);
            }
        }

        public static void ClearPendingRoll()
        {
            pendingRollActive = false;
            pendingRollValue = 0;
        }

        public static bool TryConsumePendingRoll(int minInclusive, int maxInclusive, out int syntheticRoll)
        {
            syntheticRoll = 0;
            if (!pendingRollActive || minInclusive != 0 || maxInclusive != 99)
            {
                return false;
            }

            syntheticRoll = pendingRollValue;
            ClearPendingRoll();
            return true;
        }

        public static bool TryBuildBargainTooltip(BargainUIManager manager, BargainType type, int percent, out string tooltip)
        {
            tooltip = null;
            if (manager == null || !FamiliarBodyRules.AppliesToBargainType((int)type))
            {
                return false;
            }

            try
            {
                RefreshBargainManager(manager);
                StoreClient client = GetTrackedClient(manager);
                if (client == null || client.isAug || !TryGetActive(client, out FamiliarBodyState state, true))
                {
                    return false;
                }

                FamiliarBodyBargainOdds odds = ComputeOddsForClient(manager, client, percent, state.SuccessBonusBp, out int _);
                string text = LocHelper.GetLocalizedMechanic("mech_bargain_accepts", FormatTooltipArg(odds.AcceptBp))
                    + "\n" + LocHelper.GetLocalizedMechanic("mech_bargain_refuses", FormatTooltipArg(odds.RefuseBp))
                    + "\n" + LocHelper.GetLocalizedMechanic("mech_bargain_walks_out", FormatTooltipArg(odds.WalkOutBp));

                bool hasBonusSection = false;
                int dealMakerBonus = GetDealMakerBonus();
                if (dealMakerBonus > 0 && !client.alwaysRejectBadBargain)
                {
                    text += "\n\n" + LocHelper.GetLocalizedMechanic("mech_bargain_deal_maker_bonus", dealMakerBonus);
                    hasBonusSection = true;
                }

                if (!client.alwaysRejectBadBargain)
                {
                    text += (hasBonusSection ? "\n" : "\n\n") + Loc.Text(
                        "familiar_body_bargain_bonus",
                        "{0} 接受概率来自熟络肉体（苗床信任度 {1}）",
                        FamiliarBodyRules.FormatSignedPercent(odds.AppliedBonusBp),
                        state.Trust);
                }

                tooltip = text;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 生成熟络肉体议价提示失败: " + ex.Message);
                return false;
            }
        }

        public static bool TryComputeBargainOdds(BargainUIManager manager, BargainType type, int percent, out FamiliarBodyBargainOdds odds)
        {
            odds = default;
            if (manager == null || !FamiliarBodyRules.AppliesToBargainType((int)type))
            {
                return false;
            }

            try
            {
                StoreClient client = GetTrackedClient(manager);
                if (client == null || client.isAug || !TryGetActive(client, out FamiliarBodyState state, true) || state.SuccessBonusBp <= 0)
                {
                    return false;
                }

                odds = ComputeOddsForClient(manager, client, percent, state.SuccessBonusBp, out int _);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void SyncBargainPanelLayoutKey(BargainUIManager manager)
        {
            if (manager == null)
            {
                return;
            }

            try
            {
                RefreshBargainManager(manager);
                StoreClient client = GetTrackedClient(manager);
                string sig = StateSignature(client);
                if (sig != lastBargainLayoutSig)
                {
                    lastBargainLayoutSig = sig;
                    ModReflect.Set(manager, "builtLayoutKey", "");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 同步议价面板熟络肉体状态失败: " + ex.Message);
            }
        }

        public static void AttachBargainPanelBanner(BargainUIManager manager, List<BargainType> shown)
        {
            if (manager == null || shown == null || shown.Count == 0)
            {
                return;
            }

            try
            {
                StoreClient client = GetTrackedClient(manager);
                lastBargainLayoutSig = StateSignature(client);
                if (client == null || !TryGetActive(client, out FamiliarBodyState state))
                {
                    return;
                }

                BargainPanelFrame frame = ModReflect.Get<BargainPanelFrame>(manager, "frame");
                if (frame == null || frame.groupsHost == null)
                {
                    return;
                }

                int childCount = frame.groupsHost.childCount;
                for (int i = 0; i < childCount; i++)
                {
                    RectTransform child = frame.groupsHost.GetChild(i) as RectTransform;
                    if (child != null)
                    {
                        child.anchoredPosition = new Vector2(child.anchoredPosition.x, child.anchoredPosition.y - BargainBannerStep);
                    }
                }

                BuildBargainBanner(frame, state);
                float totalHeight = Mathf.Max(399f, BargainBannerStep + shown.Count * 82f - 8f);
                frame.groupsHost.sizeDelta = new Vector2(frame.groupsHost.sizeDelta.x, totalHeight);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 绘制议价面板熟络肉体栏失败: " + ex.Message);
            }
        }

        public static float AppendNegotiationInfoRow(NegociationUIManager manager, StoreClient client, float currentHeight)
        {
            if (manager == null || client == null || !TryGetActive(client, out FamiliarBodyState state))
            {
                return currentHeight;
            }

            try
            {
                NegotiationTabletFrame frame = ModReflect.Get<NegotiationTabletFrame>(manager, "frame");
                if (frame == null || frame.infoHost == null)
                {
                    return currentHeight;
                }

                float y = currentHeight > 0f ? currentHeight + 8f : 0f;
                float added = DrawNegotiationRow(frame, y, state);
                return y + added;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 绘制谈判平板熟络肉体标签失败: " + ex.Message);
                return currentHeight;
            }
        }

        public static void AttachNegotiationSellingRow(NegociationUIManager manager, StoreClient client)
        {
            if (manager == null || client == null)
            {
                return;
            }

            try
            {
                object modeObj = ModReflect.Get(manager, "mode");
                if (modeObj == null || Convert.ToInt32(modeObj) != NegotiationModeSelling)
                {
                    return;
                }

                if (!TryGetActive(client, out FamiliarBodyState state))
                {
                    return;
                }

                NegotiationTabletFrame frame = ModReflect.Get<NegotiationTabletFrame>(manager, "frame");
                if (frame == null || frame.infoHost == null)
                {
                    return;
                }

                frame.infoHost.gameObject.SetActive(true);
                float infoHeight = DrawNegotiationRow(frame, 0f, state);
                TabletUI.LayoutSection(frame, infoHeight, true, 432f);
                LayoutRebuilder.ForceRebuildLayoutImmediate(frame.infoHost);
                if (frame.body != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(frame.body);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 收购模式绘制熟络肉体标签失败: " + ex.Message);
            }
        }

        static float DrawNegotiationRow(NegotiationTabletFrame frame, float y, FamiliarBodyState state)
        {
            FamiliarBodyState capturedState = state;
            var tags = new List<TabletUI.TagSpec>(1)
            {
                new TabletUI.TagSpec(
                    FormatTagText(capturedState),
                    TabletStyle.TAG_VARIETY_BG,
                    TabletStyle.TAG_VARIETY_TEXT,
                    frame.infoLight,
                    () => FormatBuffTooltip(capturedState))
            };
            return TabletUI.InfoRow(
                frame,
                frame.infoHost,
                y,
                Loc.Text("familiar_body_row_label", "状态"),
                tags);
        }

        static void BuildBargainBanner(BargainPanelFrame frame, FamiliarBodyState state)
        {
            FamiliarBodyState capturedState = state;
            Func<string> tooltipProvider = () => FormatBuffTooltip(capturedState);

            RectTransform root = TabletUI.NewRect(frame.groupsHost, "FamiliarBodyBuff", 12f, 0f, 290f, BargainBannerHeight);
            TabletUI.NewStretched(root, "Frame", frame.frame2, TabletStyle.INK);
            Image fill = TabletUI.NewFlat(root, "Fill", 2f, 2f, 286f, BargainBannerHeight - 4f, TabletStyle.TAG_VARIETY_BG, true);
            TabletUI.AddTooltip(fill.gameObject, tooltipProvider);

            TextMeshProUGUI title = TabletUI.NewText(
                frame,
                root,
                "Title",
                8f,
                2f,
                178f,
                BargainBannerHeight - 4f,
                FontLoader.FontRole.Noto_Sans,
                16f,
                TabletStyle.TAG_VARIETY_TEXT,
                TextAlignmentOptions.MidlineLeft);
            title.text = FormatTagText(capturedState);
            TabletUI.AutoSize(title, 11f);

            TextMeshProUGUI statsText = TabletUI.NewText(
                frame,
                root,
                "Stats",
                188f,
                2f,
                74f,
                BargainBannerHeight - 4f,
                FontLoader.FontRole.Noto_Sans,
                12f,
                TabletStyle.TAG_VARIETY_TEXT,
                TextAlignmentOptions.MidlineRight);
            statsText.text = Loc.Text(
                "familiar_body_banner_stats",
                "好感 {0}\n信任 {1}",
                capturedState.Affection,
                capturedState.Trust);
            TabletUI.AutoSize(statsText, 9f);

            TabletUI.InfoIcon(root, 268f, (BargainBannerHeight - 14f) * 0.5f, frame.infoLight, tooltipProvider);
        }

        static FamiliarBodyBargainOdds ComputeOddsForClient(
            BargainUIManager manager,
            StoreClient client,
            int percent,
            int successBonusBp,
            out int rawLeaveFloor)
        {
            int absPercent = Mathf.Abs(percent);
            int factionRepBonus = GetFactionRepBonus(client.clientFaction);
            bool isEvent = manager.IsEventCustomer();
            int dealMakerBonus = GetDealMakerBonus();

            int rawAccept = FamiliarBodyRules.RawBaseAcceptPercent(absPercent, factionRepBonus, isEvent, dealMakerBonus);
            rawLeaveFloor = FamiliarBodyRules.RawLeaveFloorPercent(absPercent, factionRepBonus, isEvent);
            return FamiliarBodyRules.ComputeOdds(
                rawAccept,
                rawLeaveFloor,
                successBonusBp,
                client.alwaysRejectBadBargain,
                client.staysAfterFailedBargain,
                client.isAug);
        }

        static object FormatTooltipArg(int basisPoints)
        {
            if (basisPoints % 100 == 0)
            {
                return basisPoints / 100;
            }

            return FamiliarBodyRules.FormatNumber(basisPoints);
        }

        static int GetFactionRepBonus(string factionId)
        {
            StoreReputation rep = StoreReputation.GetStoreReputation(factionId);
            if (rep == null)
            {
                return 0;
            }

            int bonus = rep.GetReputation() / 6;
            if (bonus < 0)
            {
                bonus *= 2;
            }

            return bonus;
        }

        static int GetDealMakerBonus()
        {
            return PlayerStore.Instance == null ? 0 : PlayerStore.Instance.dealMakerBargainBonus;
        }

        static void RefreshBargainManager(BargainUIManager manager)
        {
            ModReflect.Call(manager, "Refresh");
        }

        static StoreClient GetTrackedClient(BargainUIManager manager)
        {
            return ModReflect.Get<StoreClient>(manager, "trackedClient");
        }

        static StoreClient CurrentClient()
        {
            PlayerStore store = PlayerStore.Instance;
            StoreClientInstance visit = store == null ? null : store.currentClientInstance;
            return visit == null ? null : visit.GetClientBlueprint();
        }

        static GameItem CurrentGuestCard()
        {
            try
            {
                if (GuestBox.CurrentItem != null)
                {
                    return GuestBox.CurrentItem;
                }
            }
            catch
            {
            }

            return SpecialNpc.Current;
        }

        static string ResolveVisitorKey(
            StoreClient client,
            GameItem guestCard,
            bool isJackson,
            bool isMentor,
            bool isOfficerLun,
            bool isSpecial,
            string visitorName)
        {
            if (isJackson)
            {
                return "special:inventor";
            }

            if (isMentor)
            {
                return FamiliarBodyMatchRules.MentorIdentityKey;
            }

            if (isOfficerLun)
            {
                return FamiliarBodyMatchRules.OfficerLunIdentityKey;
            }

            string key = guestCard == null ? null : ItemFactory.GetStr(guestCard, "MAIDEN_IDENTITY_KEY");
            string sprite = guestCard == null ? null : ItemFactory.GetStr(guestCard, "MAIDEN_SPRITE_SRC");
            if (string.IsNullOrEmpty(sprite) && client != null)
            {
                sprite = client.spriteName;
            }

            key = OfficerLunRules.PreferStableKey(key, sprite, visitorName);
            if (!string.IsNullOrEmpty(key) && key == FamiliarBodyMatchRules.OfficerLunIdentityKey)
            {
                return key;
            }

            if (!string.IsNullOrEmpty(key))
            {
                return key;
            }

            if (isSpecial)
            {
                string id = string.IsNullOrEmpty(client.identifier) ? visitorName : client.identifier;
                return string.IsNullOrEmpty(id) ? null : "special:" + id;
            }

            try
            {
                return ClientPool.CategoryOf(client);
            }
            catch
            {
                return null;
            }
        }

        static List<GameItem> CollectOwnedCandidateItems()
        {
            var result = new List<GameItem>();
            var seen = new HashSet<GameItem>();

            List<GameItem> owned = ItemLife.AllOwned();
            if (owned != null)
            {
                for (int i = 0; i < owned.Count; i++)
                {
                    GameItem item = owned[i];
                    if (item != null && seen.Add(item))
                    {
                        result.Add(item);
                    }
                }
            }

            // 兜底覆盖触手本体与触手榨乳改造机内部网格，避免容器窗口状态异常时遗漏苗床。
            try
            {
                List<GameItem> bodies = TentacleBody.InstancesSnapshot();
                if (bodies != null)
                {
                    for (int i = 0; i < bodies.Count; i++)
                    {
                        AddGridItems(TentacleBody.GridsOf(bodies[i]), result, seen);
                    }
                }
            }
            catch
            {
            }

            try
            {
                List<GameItem> machines = MilkingMachine.Instances;
                if (machines != null)
                {
                    for (int i = 0; i < machines.Count; i++)
                    {
                        AddGridItems(MilkingMachine.GridsOf(machines[i]), result, seen);
                    }
                }
            }
            catch
            {
            }

            return result;
        }

        static void AddGridItems(List<GameGridInventory> grids, List<GameItem> output, HashSet<GameItem> seen)
        {
            if (grids == null)
            {
                return;
            }

            for (int i = 0; i < grids.Count; i++)
            {
                GameGridInventory grid = grids[i];
                if (grid == null || grid.childItems == null)
                {
                    continue;
                }

                for (int j = 0; j < grid.childItems.Count; j++)
                {
                    GameItem item = grid.childItems[j];
                    if (item != null && seen.Add(item))
                    {
                        output.Add(item);
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), nameof(BargainUIManager.OfferMarkup))]
    internal static class FamiliarBodyOfferMarkupPatch
    {
        static void Prefix(BargainUIManager __instance, int percent)
        {
            FamiliarBody.ArmBargainRoll(__instance, BargainType.Markup, percent);
        }

        static void Finalizer()
        {
            FamiliarBody.ClearPendingRoll();
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), nameof(BargainUIManager.DemandBuyingDiscount))]
    internal static class FamiliarBodyDemandBuyingDiscountPatch
    {
        static void Prefix(BargainUIManager __instance, int percent)
        {
            FamiliarBody.ArmBargainRoll(__instance, BargainType.BuyingDiscount, percent);
        }

        static void Finalizer()
        {
            FamiliarBody.ClearPendingRoll();
        }
    }

    [HarmonyPatch(typeof(RNG), nameof(RNG.GetRandomInt), new[] { typeof(int), typeof(int) })]
    internal static class FamiliarBodyBargainRngPatch
    {
        static bool Prefix(int minInclusive, int maxInclusive, ref int __result)
        {
            if (FamiliarBody.TryConsumePendingRoll(minInclusive, maxInclusive, out int synthetic))
            {
                __result = synthetic;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), nameof(BargainUIManager.GetBargainSuccessChance))]
    internal static class FamiliarBodySuccessChancePatch
    {
        static void Postfix(BargainUIManager __instance, BargainType type, int percent, ref int __result)
        {
            if (FamiliarBody.TryComputeBargainOdds(__instance, type, percent, out FamiliarBodyBargainOdds odds))
            {
                __result = odds.AcceptPercentRounded;
            }
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), nameof(BargainUIManager.GetBargainLeaveChance))]
    internal static class FamiliarBodyLeaveChancePatch
    {
        static void Postfix(BargainUIManager __instance, BargainType type, int percent, ref int __result)
        {
            if (FamiliarBody.TryComputeBargainOdds(__instance, type, percent, out FamiliarBodyBargainOdds odds))
            {
                __result = odds.WalkOutPercentRounded;
            }
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), nameof(BargainUIManager.GetBargainTooltip))]
    internal static class FamiliarBodyBargainTooltipPatch
    {
        static bool Prefix(BargainUIManager __instance, BargainType type, int percent, ref string __result)
        {
            if (FamiliarBody.TryBuildBargainTooltip(__instance, type, percent, out string tooltip))
            {
                __result = tooltip;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), "UpdateGroupVisibility")]
    internal static class FamiliarBodyBargainVisibilityPatch
    {
        static void Prefix(BargainUIManager __instance)
        {
            FamiliarBody.SyncBargainPanelLayoutKey(__instance);
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), "BuildGroups")]
    internal static class FamiliarBodyBargainBannerPatch
    {
        static void Postfix(BargainUIManager __instance, List<BargainType> shown)
        {
            FamiliarBody.AttachBargainPanelBanner(__instance, shown);
        }
    }

    [HarmonyPatch(typeof(NegociationUIManager), "BuildSignature")]
    internal static class FamiliarBodyNegotiationSignaturePatch
    {
        static void Postfix(StoreClient storeClient, ref string __result)
        {
            __result = (__result ?? "") + "|fb:" + FamiliarBody.StateSignature(storeClient);
        }
    }

    [HarmonyPatch(typeof(NegociationUIManager), "BuildInfoBlock")]
    internal static class FamiliarBodyNegotiationInfoBlockPatch
    {
        static void Postfix(NegociationUIManager __instance, StoreClient storeClient, ref float __result)
        {
            __result = FamiliarBody.AppendNegotiationInfoRow(__instance, storeClient, __result);
        }
    }

    [HarmonyPatch(typeof(NegociationUIManager), "Rebuild")]
    internal static class FamiliarBodyNegotiationRebuildPatch
    {
        static void Postfix(NegociationUIManager __instance, StoreClient storeClient)
        {
            FamiliarBody.AttachNegotiationSellingRow(__instance, storeClient);
        }
    }

    // SetBudget → ApplyBudgetModifier 之后，按熟络肉体好感预算加成一次性乘在最终 clientBudget 上。
    [HarmonyPatch(typeof(StoreClient), nameof(StoreClient.ApplyBudgetModifier))]
    internal static class FamiliarBodyApplyBudgetModifierPatch
    {
        static void Postfix(StoreClient __instance)
        {
            FamiliarBody.NotifyBudgetRecomputed(__instance);
        }
    }

    [HarmonyPatch(typeof(StoreClient), nameof(StoreClient.SetClientBudget), new[] { typeof(int) })]
    internal static class FamiliarBodySetClientBudgetPatch
    {
        static void Postfix(StoreClient __instance)
        {
            FamiliarBody.NotifyBudgetRecomputed(__instance);
        }
    }

    [HarmonyPatch(typeof(StoreClient), nameof(StoreClient.SetClientBudget), new[] { typeof(int), typeof(int) })]
    internal static class FamiliarBodySetClientBudgetRangePatch
    {
        static void Postfix(StoreClient __instance)
        {
            FamiliarBody.NotifyBudgetRecomputed(__instance);
        }
    }
}
