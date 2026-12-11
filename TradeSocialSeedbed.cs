using System;
using System.Collections.Generic;
using HarmonyLib;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 主模组 TradeSocial 只把交易产生的派系声望变化写到 GuestBox.CurrentItem。
    // 杰克逊博士等特殊访客没有 GuestBox 客人格（本模组 SpecialNpc 另开可侵蚀卡），
    // 导致已捕获苗床的好感/信任永不增长。此处在 ApplyToGuest 失败且无客人格时，
    // 用同一公式把变化写回所有匹配的已捕获持有苗床，并同步 ClientPool 小数累计。
    static class TradeSocialSeedbed
    {
        const string MentorSpriteSrc = "mentor";
        const string MentorMaidenName = "格蕾絲·莫爾";

        public static bool ApplyToHeldSeedbeds(double factionDelta)
        {
            if (Math.Abs(factionDelta) < 0.0001)
            {
                return false;
            }

            try
            {
                if (GuestBox.CurrentItem != null)
                {
                    return false;
                }

                StoreClient client = CurrentClient();
                List<GameItem> matched = FindMatchedMaidens(client);
                if (!TradeSocialSeedbedRules.ShouldBridge(false, matched.Count > 0))
                {
                    return false;
                }

                GameItem primary = matched[0];
                string name = ItemFactory.GetStr(primary, "MAIDEN_NAME");
                string key = ItemFactory.GetStr(primary, "MAIDEN_IDENTITY_KEY");
                if (string.IsNullOrEmpty(key))
                {
                    key = "unknown";
                }

                ClientPool.LoadSocialAcc(key, name, out double affAcc, out double trsAcc);
                TradeSocialSeedbedRules.Accumulate(
                    affAcc,
                    trsAcc,
                    factionDelta,
                    out affAcc,
                    out trsAcc,
                    out int affectionDelta,
                    out int trustDelta);

                if (TradeSocialSeedbedRules.HasIntegerGain(affectionDelta, trustDelta))
                {
                    for (int i = 0; i < matched.Count; i++)
                    {
                        GameItem item = matched[i];
                        if (item == null)
                        {
                            continue;
                        }

                        int nextAff = ItemFactory.GetInt(item, "MAIDEN_AFFECTION") + affectionDelta;
                        int nextTrs = ItemFactory.GetInt(item, "MAIDEN_TRUST") + trustDelta;
                        ItemFactory.SetInt(item, "MAIDEN_AFFECTION", nextAff);
                        ItemFactory.SetInt(item, "MAIDEN_TRUST", nextTrs);
                    }
                }

                int shownAff = ItemFactory.GetInt(primary, "MAIDEN_AFFECTION");
                int shownTrs = ItemFactory.GetInt(primary, "MAIDEN_TRUST");
                ClientPool.SaveSocial(key, name, shownAff, shownTrs, ItemFactory.GetInt(primary, "MAIDEN_HYPNOSIS"), affAcc, trsAcc);

                if (TradeSocialSeedbedRules.HasIntegerGain(affectionDelta, trustDelta))
                {
                    try
                    {
                        FloatingText.ShowSocial(affectionDelta, trustDelta);
                    }
                    catch
                    {
                    }

                    Debug.Log(string.Format(
                        "[苗床顾客侵蚀] 特殊访客交易回写苗床「{0}」：派系声望 {1:+0.###;-0.###;0} → 好感 {2}（现 {3}）、信任 {4}（现 {5}）",
                        name ?? "?",
                        factionDelta,
                        affectionDelta,
                        shownAff,
                        trustDelta,
                        shownTrs));
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 特殊访客交易回写苗床好感失败: " + ex.Message);
                return false;
            }
        }

        static StoreClient CurrentClient()
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                StoreClientInstance visit = store == null ? null : store.currentClientInstance;
                return visit == null ? null : visit.GetClientBlueprint();
            }
            catch
            {
                return null;
            }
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

    [HarmonyPatch(typeof(TradeSocial), nameof(TradeSocial.ApplyToGuest))]
    static class TradeSocialSeedbedBridgePatch
    {
        static void Postfix(string guestName, double factionDelta, bool __result)
        {
            if (__result)
            {
                return;
            }

            TradeSocialSeedbed.ApplyToHeldSeedbeds(factionDelta);
        }
    }
}
