using System;
using System.Collections.Generic;
using System.Reflection.Emit;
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
        const string MentorSpriteSrc = "mentor";
        const string MentorMaidenName = "格蕾絲·莫爾";

        static string lastBargainLayoutSig;
        static StoreClient cachedClient;
        static GameItem cachedGuestCard;
        static string cachedName;
        static FamiliarBodyState cachedState;
        static float cachedTime = -10f;
        const float PollCacheSeconds = 0.25f;
        static readonly HashSet<StoreClient> budgetBoostedClients = new HashSet<StoreClient>();

        public static void InvalidateCache()
        {
            cachedClient = null;
            cachedGuestCard = null;
            cachedName = null;
            cachedState = default;
            cachedTime = -10f;
            lastBargainLayoutSig = null;
        }

        public static void Reset()
        {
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
                // 生成下一位顾客预算时，上一位的客人格可能还没有收起。
                GameItem guestCard = ReferenceEquals(client, CurrentClient()) ? CurrentGuestCard() : null;
                float now = Time.unscaledTime;
                if (!forceRefresh && ReferenceEquals(client, cachedClient)
                    && ReferenceEquals(guestCard, cachedGuestCard) && cachedName == client.displayName
                    && (now - cachedTime) < PollCacheSeconds)
                {
                    state = cachedState;
                    return cachedState.IsCaptured;
                }
                if (guestCard != null && guestCard.IsTag("MAIDEN_AUGMENTED"))
                {
                    return false;
                }

                state = ResolveState(client, guestCard, CollectOwnedCandidateItems());
                cachedGuestCard = guestCard;
                cachedName = client.displayName;
                cachedClient = client;
                cachedState = state;
                cachedTime = now;
                TryApplyBudgetBonus(client, state);
                return state.IsCaptured;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 读取熟络肉体状态失败: " + ex.Message);
                return false;
            }
        }

        static FamiliarBodyState ResolveState(StoreClient client, GameItem guestCard, List<GameItem> candidates)
        {
            string specialKey = FamiliarBodyMatchRules.SpecialIdentity(client.identifier, client.spriteName);
            bool visitorIsJackson = JacksonTrade.IsJackson(client) || specialKey == "special:inventor";
            bool visitorIsMentor = MentorSeedbed.Is(client) || specialKey == FamiliarBodyMatchRules.MentorIdentityKey;
            bool visitorIsOfficerLun = OfficerLun.Is(client)
                || (guestCard != null && OfficerLun.IsMaiden(guestCard));
            bool visitorIsSpecial = specialKey != null || SpecialNpc.IsSpecial(client)
                || (guestCard != null && guestCard.IsTag(SpecialNpc.Marker));

            string visitorName = guestCard?.ReadTagString("MAIDEN_NAME");
            if (string.IsNullOrEmpty(visitorName))
            {
                visitorName = client.displayName;
            }

            string visitorKey = specialKey ?? ResolveVisitorKey(
                client,
                guestCard,
                visitorIsJackson,
                visitorIsMentor,
                visitorIsOfficerLun,
                visitorIsSpecial,
                visitorName);
            bool captured = false;
            int bestAffection = int.MinValue;
            int bestTrust = int.MinValue;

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

                    string itemName = item.ReadTagString("MAIDEN_NAME");
                    string itemKey = item.ReadTagString("MAIDEN_IDENTITY_KEY");
                    if (string.IsNullOrEmpty(itemName) && !string.IsNullOrEmpty(itemKey))
                    {
                        itemName = item.name;
                    }
                    string itemSpriteSrc = item.ReadTagString("MAIDEN_SPRITE_SRC");
                    if (visitorIsSpecial)
                    {
                        itemKey = FamiliarBodyMatchRules.SeedbedIdentity(
                            itemKey, itemSpriteSrc, item.IsTag(SpecialNpc.Marker), ListingKey(item));
                    }
                    bool isJacksonMaiden = visitorIsJackson && JacksonTrade.IsMaiden(item);
                    bool isMentorMaiden = item.IsTag(MentorSeedbed.Marker)
                        || itemKey == FamiliarBodyMatchRules.MentorIdentityKey
                        || (itemSpriteSrc == MentorSpriteSrc && itemName == MentorMaidenName);
                    bool isOfficerLunMaiden = visitorIsOfficerLun && OfficerLun.IsMaiden(item);

                    if (!FamiliarBodyMatchRules.IsCapturedSeedbedMatch(
                        false,
                        visitorIsJackson,
                        visitorIsMentor,
                        visitorIsOfficerLun,
                        visitorIsSpecial,
                        visitorName,
                        visitorKey,
                        true, // CollectOwnedCandidateItems 已核实物品或所在专用槽位的归属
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

                    int affection = item.ReadTagInt("MAIDEN_AFFECTION");
                    int trust = item.ReadTagInt("MAIDEN_TRUST");
                    bestAffection = Math.Max(bestAffection, affection);
                    bestTrust = Math.Max(bestTrust, trust);
                    captured = true;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 读取苗床身份失败: " + ex.Message);
                }
            }

            if (!captured)
            {
                return default;
            }

            int budgetBonusBp = FamiliarBodyRules.BudgetBonusBasisPoints(true, bestAffection);
            int successBonusBp = FamiliarBodyRules.SuccessBonusBasisPoints(true, bestTrust);
            return new FamiliarBodyState(true, bestAffection, bestTrust, budgetBonusBp, successBonusBp);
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
                "熟络肉体\n当前苗床好感度：{0}\n议价预算加成：{1}（上限 200%）\n当前苗床信任度：{2}\n议价成功率加成：{3}（上限 60%）\n仅对已被捕获的来访顾客生效：好感提升顾客预算（预算×(1+加成)），信任提升「要求进价折扣」与「增加售价」的成功率（各每 1 点 +0.5%）。",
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
            TryGetActive(client, out _, true);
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

        // 仅由两处原版议价分支调用。此时原版已检查可议价性、刷新顾客并处理改造体。
        public static int RollBargain(int min, int max, BargainUIManager manager, int percent)
        {
            StoreClient client = CurrentClient();
            if (client == null || client.isAug || client.alwaysRejectBadBargain
                || !TryGetActive(client, out FamiliarBodyState state, true) || state.SuccessBonusBp <= 0)
            {
                return RNG.GetRandomInt(min, max);
            }

            var odds = ComputeOddsForClient(manager, client, percent, state.SuccessBonusBp, out int rawLeaveFloor);
            var outcome = odds.AcceptBp == FamiliarBodyRules.BasisPointsFull
                ? FamiliarBodyBargainOutcome.Accept
                : odds.EvaluateRoll(UnityEngine.Random.Range(0, FamiliarBodyRules.BasisPointsFull));
            return FamiliarBodyRules.SyntheticVanillaRoll(outcome, rawLeaveFloor, client.staysAfterFailedBargain);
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
                StoreClient client = CurrentClient();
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
                StoreClient client = CurrentClient();
                if (client != null && client.isAug)
                {
                    // 原版改造体在掷骰前直接拒绝，原版几率接口却仍可能给出 100%。
                    odds = FamiliarBodyRules.ComputeOdds(0, 0, 0, false, false, true);
                    return true;
                }
                if (client == null || !TryGetActive(client, out FamiliarBodyState state, true) || state.SuccessBonusBp <= 0)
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
                StoreClient client = CurrentClient();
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
                StoreClient client = CurrentClient();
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

        public static float AppendNegotiationInfoRow(NegotiationTabletFrame frame, float currentHeight)
        {
            if (frame == null || frame.infoHost == null || !TryGetActive(CurrentClient(), out FamiliarBodyState state))
            {
                return currentHeight;
            }

            try
            {
                float y = currentHeight > 0f ? currentHeight + 8f : 0f;
                return y + DrawNegotiationRow(frame, y, state);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 绘制谈判平板熟络肉体标签失败: " + ex.Message);
                return currentHeight;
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

        static StoreClient CurrentClient()
        {
            PlayerStore store = PlayerStore.HasInstance ? PlayerStore.Instance : null;
            StoreClientInstance visit = store == null ? null : store.currentClientInstance;
            return visit == null ? null : visit.GetClientBlueprint();
        }

        static GameItem CurrentGuestCard()
        {
            try
            {
                if (ItemLife.IsAlive(GuestBox.CurrentItem))
                {
                    return GuestBox.CurrentItem;
                }
            }
            catch
            {
            }

            return ItemLife.IsAlive(SpecialNpc.Current) ? SpecialNpc.Current : null;
        }

        // 特殊 NPC 模组出售的卡片可只有角色专属标记，没有 MAIDEN_IDENTITY_KEY。
        static string ListingKey(GameItem item)
        {
            if (item.IsTag(ListedSeedbedRules.MarkerMentor)) return ListedSeedbedRules.KeyMentor;
            if (item.IsTag(ListedSeedbedRules.MarkerJoe)) return ListedSeedbedRules.KeyJoe;
            if (item.IsTag(ListedSeedbedRules.MarkerLandlord)) return ListedSeedbedRules.KeyLandlord;
            if (item.IsTag(ListedSeedbedRules.MarkerJackson)) return ListedSeedbedRules.KeyJackson;
            if (item.IsTag(ListedSeedbedRules.MarkerGeorgio)) return ListedSeedbedRules.KeyGeorgio;
            if (item.IsTag(ListedSeedbedRules.MarkerArthur)) return ListedSeedbedRules.KeyArthur;
            return null;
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

            string key = guestCard?.ReadTagString("MAIDEN_IDENTITY_KEY");
            string sprite = guestCard?.ReadTagString("MAIDEN_SPRITE_SRC");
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
            var machines = new HashSet<GameItem>();
            foreach (GameItem item in ItemLife.AllOwned())
            {
                if (item == null) continue;
                if (item.IsTag("MAIDEN_FEMALE"))
                {
                    if (ItemLife.IsAlive(item) && GeneralHelper.IsItemEffectivelyOwned(item) && seen.Add(item)) result.Add(item);
                }
                else if (item.identifier == "tentacle_box" || item.identifier == "milking_machine"
                    || item.identifier == "tentacle_body" || item.IsTag("TENTACLE_BODY_TAG"))
                {
                    machines.Add(item);
                }
            }

            // 读档、升级或重新建窗后，注册表与仓库遍历可能只有一边能找到容器。
            machines.UnionWith(TentacleBody.InstancesSnapshot());
            machines.UnionWith(MilkingMachine.Instances);
            foreach (GameItem machine in machines)
            {
                try
                {
                    if (!ItemLife.IsAlive(machine) || !GeneralHelper.IsItemEffectivelyOwned(machine)) continue;
                    if (machine.identifier == "tentacle_box")
                    {
                        AddGridItems(MachineHelper.GetBodyStorage(machine, 0) as GameGridInventory, true, result, seen);
                        continue;
                    }

                    bool milking = machine.identifier == "milking_machine";
                    var grids = milking ? MilkingMachine.GridsOf(machine) : TentacleBody.GridsOf(machine);
                    if (grids == null) continue;
                    var brood = milking ? null : TentacleBody.BroodOf(grids);
                    for (int i = 0; i < grids.Count; i++)
                    {
                        bool maidenSlot = milking ? i == 0 || i == 2 : ReferenceEquals(grids[i], brood);
                        AddGridItems(grids[i], maidenSlot, result, seen);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 读取苗床容器失败: " + ex.Message);
                }
            }
            return result;
        }

        static void AddGridItems(GameGridInventory grid, bool maidenSlot, List<GameItem> output, HashSet<GameItem> seen)
        {
            var children = grid?.childItems;
            if (children == null) return;
            foreach (GameItem item in children)
            {
                if (item == null || seen.Contains(item) || !item.IsTag("MAIDEN_FEMALE") || !ItemLife.IsAlive(item)) continue;
                // 仅玩家容器内真实占用的苗床槽位可补足子物品缺失的归属标签，不改写存档。
                if (FamiliarBodyMatchRules.IsHeld(GeneralHelper.IsItemOwned(item), maidenSlot,
                    ReferenceEquals(item.parentInventory, grid)) && seen.Add(item))
                {
                    output.Add(item);
                }
            }
        }
    }

    // 直接替换两个方法内唯一的 RNG.GetRandomInt(0, 99)，避免全局拦截被内联或被其他随机调用消耗。
    [HarmonyPatch]
    internal static class FamiliarBodyBargainRollPatch
    {
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(BargainUIManager), nameof(BargainUIManager.OfferMarkup))]
        static IEnumerable<CodeInstruction> Markup(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceRoll(instructions);
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(BargainUIManager), nameof(BargainUIManager.DemandBuyingDiscount))]
        static IEnumerable<CodeInstruction> BuyingDiscount(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceRoll(instructions);
        }

        internal static IEnumerable<CodeInstruction> ReplaceRoll(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var random = ((Func<int, int, int>)RNG.GetRandomInt).Method;
            int index = -1;
            for (int i = 2; i < code.Count; i++)
            {
                if (code[i].Calls(random) && code[i - 2].LoadsConstant(0) && code[i - 1].LoadsConstant(99))
                {
                    if (index >= 0)
                    {
                        index = -1;
                        break;
                    }
                    index = i;
                }
            }

            if (index < 0)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 未找到唯一的议价随机判定，保留原版判定。");
                return code;
            }

            // 保留原来的 min、max，再传入当前议价面板及原版已取绝对值的 percent。
            var roll = (Func<int, int, BargainUIManager, int, int>)FamiliarBody.RollBargain;
            code[index].operand = roll.Method;
            code.Insert(index, new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(code[index]));
            code.Insert(index + 1, new CodeInstruction(OpCodes.Ldarg_1));
            return code;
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

    // 部分交易模式不走 BuildInfoBlock。等平板填完原有信息及翻页按钮，再统一追加状态行。
    [HarmonyPatch(typeof(TabletUI), nameof(TabletUI.LayoutSection))]
    internal static class FamiliarBodyNegotiationLayoutPatch
    {
        static void Prefix(TabletFrame frame, ref float infoHeight)
        {
            if (frame is NegotiationTabletFrame negotiation)
            {
                infoHeight = FamiliarBody.AppendNegotiationInfoRow(negotiation, infoHeight);
            }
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
