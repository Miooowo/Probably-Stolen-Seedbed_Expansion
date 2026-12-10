using System;
using MidnightPawn.Api;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 特殊 NPC 拓展访客首次到店会在柜台上架一张未持有苗床。
    // 侵蚀成功时免费领取这张在售苗床（与导师机制一致），并按成交台词离店。
    static class ListedSeedbed
    {
        public static string CurrentVisitorKey()
        {
            try
            {
                StoreClient client = CurrentClient();
                if (client == null)
                {
                    return null;
                }

                return ListedSeedbedRules.ResolveVisitorKey(
                    client.identifier,
                    MentorSeedbed.Is(client),
                    JacksonTrade.IsJackson(client));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 解析在售苗床访客失败: " + ex.Message);
                return null;
            }
        }

        public static bool VisitingSeller()
        {
            return !string.IsNullOrEmpty(CurrentVisitorKey());
        }

        public static GameItem Find(GameItem except)
        {
            string visitorKey = CurrentVisitorKey();
            if (string.IsNullOrEmpty(visitorKey))
            {
                return null;
            }

            try
            {
                EmporiumEntry shop = EmporiumEntry.Instance;
                if (shop == null)
                {
                    return null;
                }

                GameItem front = FindListing(shop.frontInvinvElement, except, visitorKey);
                if (front != null)
                {
                    return front;
                }

                return FindListing(shop.backInvinvElement, except, visitorKey);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 查找在售苗床失败: " + ex.Message);
                return null;
            }
        }

        public static void PlaySaleDeparture()
        {
            try
            {
                StoreClient client = CurrentClient();
                if (client == null || PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
                {
                    return;
                }

                if (DialogUIManager.Instance != null)
                {
                    DialogUIManager.Instance.InterruptDialog();
                }

                client.OnDealAccepted();
                Debug.Log("[苗床顾客侵蚀] 按卖出在售苗床后的台词离开（" + (client.identifier ?? "") + "）");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 在售苗床成交离店失败: " + ex.Message);
            }
        }

        public static string CaptureKey()
        {
            return ListedSeedbedRules.CaptureIdentityKey(CurrentVisitorKey());
        }

        public static StoreClient Client()
        {
            return CurrentClient();
        }

        static StoreClient CurrentClient()
        {
            PlayerStore store = PlayerStore.Instance;
            StoreClientInstance visit = store == null ? null : store.currentClientInstance;
            return visit == null ? null : visit.GetClientBlueprint();
        }

        static GameItem FindListing(GameInventory inventory, GameItem except, string visitorKey)
        {
            if (inventory == null || inventory.childItems == null)
            {
                return null;
            }

            string mentorName = MentorLocalizedName();
            foreach (GameItem item in inventory.childItems)
            {
                if (item == null || ReferenceEquals(item, except))
                {
                    continue;
                }

                bool owned;
                try
                {
                    owned = GeneralHelper.IsItemOwned(item);
                }
                catch
                {
                    continue;
                }

                string spriteSrc = item.GetTagReadonly("MAIDEN_SPRITE_SRC") == null
                    ? null
                    : item.GetTagReadonly("MAIDEN_SPRITE_SRC").GetString();

                if (!ListedSeedbedRules.IsMatchingListing(
                    visitorKey,
                    item.identifier == "maiden_lower",
                    owned,
                    item.IsTag(ListedSeedbedRules.MarkerMentor),
                    item.IsTag(ListedSeedbedRules.MarkerJoe),
                    item.IsTag(ListedSeedbedRules.MarkerLandlord),
                    item.IsTag(ListedSeedbedRules.MarkerJackson),
                    item.IsTag(ListedSeedbedRules.MarkerGeorgio),
                    item.IsTag(ListedSeedbedRules.MarkerArthur),
                    spriteSrc,
                    item.name,
                    mentorName))
                {
                    continue;
                }

                return item;
            }

            return null;
        }

        static string MentorLocalizedName()
        {
            try
            {
                string text = ModHelper.GetLocalized("lewd_meme_SpecialNPC", "item_maiden_mentor");
                if (!string.IsNullOrEmpty(text) && text != "item_maiden_mentor")
                {
                    return text;
                }
            }
            catch
            {
            }

            return ListedSeedbedRules.MentorItemNameFallback;
        }
    }
}
