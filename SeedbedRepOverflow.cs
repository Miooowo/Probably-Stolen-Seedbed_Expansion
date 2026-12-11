using System;
using System.Collections.Generic;
using HarmonyLib;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 「苗床声望溢出转信用点」运行时：
    //   1) 在交易发放阵营声望（OnItemTraded → ModReputation → CheckReputation）时，
    //      读取钳制前的意图增益与溢出段。
    //   2) 仅当来访顾客匹配已捕获苗床（同「熟络肉体」过滤）时：把意图增益（含溢出）写入苗床累计经验，
    //      并把溢出按转化率换成信用点（余数存档在提供转化率的那张苗床上）。
    //   3) 苗床详情备注显示等级 / 累计声望 / 转化率。
    internal static class SeedbedRepOverflow
    {
        public const string XpTag = "SEEDBED_REP_OVERFLOW_XP_MILLI";
        public const string CreditRemainderTag = "SEEDBED_REP_OVERFLOW_CREDIT_MILLI";

        const string MentorSpriteSrc = "mentor";
        const string MentorMaidenName = "格蕾絲·莫爾";

        static bool tradeActive;
        static StoreClient tradeClient;
        static double beforeRep;
        static bool beforeRepReady;
        static int pendingPopupCredits;

        public static void Reset()
        {
            tradeActive = false;
            tradeClient = null;
            beforeRep = 0.0;
            beforeRepReady = false;
            pendingPopupCredits = 0;
        }

        public static void BeginTrade(StoreClient client)
        {
            tradeActive = client != null && !client.isAug;
            tradeClient = tradeActive ? client : null;
            beforeRep = 0.0;
            beforeRepReady = false;
            pendingPopupCredits = 0;
        }

        public static void EndTrade()
        {
            FlushCreditPopup();
            Reset();
        }

        public static void CaptureBeforeMod(StoreReputation reputation)
        {
            if (!tradeActive || reputation == null)
            {
                return;
            }

            try
            {
                beforeRep = reputation.GetReputationExact();
                beforeRepReady = true;
            }
            catch (Exception ex)
            {
                beforeRepReady = false;
                Debug.LogWarning("[苗床顾客侵蚀] 读取交易前声望失败: " + ex.Message);
            }
        }

        public static void SettleBeforeClamp(StoreReputation reputation)
        {
            if (!tradeActive || !beforeRepReady || tradeClient == null || reputation == null)
            {
                return;
            }

            try
            {
                double unclamped = reputation.GetReputationExact();
                double intendedGain = unclamped - beforeRep;
                if (intendedGain <= 0.0)
                {
                    return;
                }

                List<GameItem> matched = FindMatchedMaidens(tradeClient);
                if (matched == null || matched.Count == 0)
                {
                    return;
                }

                var xpBefore = new List<int>(matched.Count);
                for (int i = 0; i < matched.Count; i++)
                {
                    xpBefore.Add(GetXpMilli(matched[i]));
                }

                int bestXpBefore = SeedbedRepOverflowRules.SelectBestXpMilli(xpBefore, out bool captured);
                if (!captured)
                {
                    return;
                }

                GameItem rateMaiden = null;
                for (int i = 0; i < matched.Count; i++)
                {
                    if (xpBefore[i] == bestXpBefore)
                    {
                        rateMaiden = matched[i];
                        break;
                    }
                }

                for (int i = 0; i < matched.Count; i++)
                {
                    int next = SeedbedRepOverflowRules.AddXpMilli(xpBefore[i], intendedGain);
                    SetXpMilli(matched[i], next);
                }

                double overflow = SeedbedRepOverflowRules.OverflowOf(beforeRep, intendedGain);
                if (overflow <= 0.0 || rateMaiden == null)
                {
                    return;
                }

                double credits = SeedbedRepOverflowRules.CreditsFromOverflow(true, bestXpBefore, overflow);
                int remainder = GetCreditRemainderMilli(rateMaiden);
                SeedbedRepOverflowRules.SplitCredits(credits, remainder, out int pay, out int newRemainder);
                SetCreditRemainderMilli(rateMaiden, newRemainder);

                if (pay > 0 && PlayerStore.Instance != null)
                {
                    PlayerStore.Instance.ModCash(pay, true);
                    pendingPopupCredits = SeedbedRepOverflowRules.MergeCreditPopupPay(pendingPopupCredits, pay);
                    Debug.Log(
                        "[苗床顾客侵蚀] 声望溢出 "
                        + SeedbedRepOverflowRules.FormatXp(overflow)
                        + " → 信用点 +"
                        + pay
                        + "（转化率 "
                        + SeedbedRepOverflowRules.FormatRate(SeedbedRepOverflowRules.ConversionRate(true, bestXpBefore))
                        + "）");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 声望溢出转信用点结算失败: " + ex.Message);
            }
            finally
            {
                // 同一次交易只结算一次（OnItemTraded 仅调用一次 ModReputation）。
                beforeRepReady = false;
            }
        }

        // 原版 ModCash 本身不弹字；自定义提示走 StoreUIManager.Notify → ReputationUIManager.Notify
        // （与声望增减 / 侵蚀横幅同一套顶部气泡）。同一次交易合并后在 EndTrade 只弹一次。
        static void FlushCreditPopup()
        {
            int show = SeedbedRepOverflowRules.CreditPopupDisplayAmount(pendingPopupCredits);
            pendingPopupCredits = 0;
            if (show <= 0)
            {
                return;
            }

            try
            {
                string message = Loc.Text(
                    "rep_overflow_credit_popup",
                    "声望溢转 +{0}{1}",
                    show,
                    GeneralHelper.CreditIcon(true));
                if (string.IsNullOrEmpty(message))
                {
                    return;
                }

                StoreUIManager ui = StoreUIManager.Instance;
                if (ui != null)
                {
                    ui.Notify(message, "default");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 声望溢转飘字失败: " + ex.Message);
            }
        }

        public static void WriteNote(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null || !IsTrackedMaiden(item))
            {
                return;
            }

            int xpMilli = GetXpMilli(item);
            int level = SeedbedRepOverflowRules.LevelOfXpMilli(xpMilli);
            double rate = SeedbedRepOverflowRules.ConversionRate(true, xpMilli);
            string line = Loc.Text(
                "rep_overflow_note",
                "声望溢转 Lv.{0} 累计 {1} 转化率 {2}",
                level,
                SeedbedRepOverflowRules.FormatXp(SeedbedRepOverflowRules.XpFromMilli(xpMilli)),
                SeedbedRepOverflowRules.FormatRate(rate));

            builder.AddLine(
                line,
                true,
                RenderHandler.ColorPalette.LightOrange,
                false,
                false,
                false,
                false,
                (RenderHandler.ColorPalette)(-1),
                (RenderHandler.ColorPalette)(-1),
                (RenderHandler.ColorPalette)(-1));
        }

        static bool IsTrackedMaiden(GameItem item)
        {
            if (item == null || !item.IsTag("MAIDEN_FEMALE"))
            {
                return false;
            }

            if (item.IsTag("MAIDEN_FROM_CLIENT")
                || item.IsTag("MAIDEN_DAUGHTER")
                || item.IsTag(ElectronicMaiden.Marker)
                || item.IsTag("MAIDEN_AUGMENTED"))
            {
                return false;
            }

            string key = ItemFactory.GetStr(item, "MAIDEN_IDENTITY_KEY");
            if (string.IsNullOrEmpty(key) || key == FamiliarBodyMatchRules.AugIdentityKey)
            {
                return false;
            }

            return true;
        }

        static int GetXpMilli(GameItem item)
        {
            return item == null ? 0 : Math.Max(0, ItemFactory.GetInt(item, XpTag));
        }

        static void SetXpMilli(GameItem item, int value)
        {
            if (item == null)
            {
                return;
            }

            ItemFactory.SetInt(item, XpTag, value < 0 ? 0 : value);
        }

        static int GetCreditRemainderMilli(GameItem item)
        {
            return item == null ? 0 : Math.Max(0, ItemFactory.GetInt(item, CreditRemainderTag));
        }

        static void SetCreditRemainderMilli(GameItem item, int value)
        {
            if (item == null)
            {
                return;
            }

            ItemFactory.SetInt(item, CreditRemainderTag, value < 0 ? 0 : value);
        }

        static List<GameItem> FindMatchedMaidens(StoreClient client)
        {
            var matched = new List<GameItem>();
            if (client == null || client.isAug)
            {
                return matched;
            }

            GameItem guestCard = CurrentGuestCard();
            if (guestCard != null && guestCard.IsTag("MAIDEN_AUGMENTED"))
            {
                return matched;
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

                    matched.Add(item);
                }
                catch
                {
                }
            }

            return matched;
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

    [HarmonyPatch(typeof(StoreReputation), nameof(StoreReputation.OnItemTraded))]
    static class SeedbedRepOverflowOnItemTradedPatch
    {
        static void Prefix(StoreClient storeClient)
        {
            SeedbedRepOverflow.BeginTrade(storeClient);
        }

        static void Postfix()
        {
            SeedbedRepOverflow.EndTrade();
        }
    }

    [HarmonyPatch(typeof(StoreReputation), nameof(StoreReputation.ModReputation), new[] { typeof(double) })]
    static class SeedbedRepOverflowModReputationPatch
    {
        static void Prefix(StoreReputation __instance)
        {
            SeedbedRepOverflow.CaptureBeforeMod(__instance);
        }
    }

    [HarmonyPatch(typeof(StoreReputation), "CheckReputation")]
    static class SeedbedRepOverflowCheckReputationPatch
    {
        static void Prefix(StoreReputation __instance)
        {
            SeedbedRepOverflow.SettleBeforeClamp(__instance);
        }
    }
}
