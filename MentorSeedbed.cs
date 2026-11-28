using System;
using MidnightPawn.Api;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 淫色深空特殊 NPC：用精液或卖掉精液后，导师会来店，柜台上卖一张导师苗床。
    // 这里让侵蚀性触手直接得到同一张苗床。成功率仍走原来的淫力公式。
    static class MentorSeedbed
    {
        public const string Marker = "LEWD_MEME_SPECIALNPC_MENTOR";
        const string ModId = "lewd_meme_SpecialNPC";
        const string MaidenName = "格蕾絲·莫爾";

        static readonly string[] FactionNames =
        {
            "下层区", "上层区", "治安部", "黑市", "革命军", "游客", "教会", "卡特尔"
        };

        static readonly string[] FactionTags =
        {
            "FACTION_LOWER_LEVEL", "FACTION_UPPER_LEVEL", "FACTION_SECURITY", "FACTION_BLACK_MARKET",
            "FACTION_REVOLUTION", "FACTION_TOURIST", "FACTION_CHURCH", "FACTION_CARTEL"
        };

        static readonly string[] JobNames =
        {
            "拾荒者", "矿工", "雇佣兵", "工程师", "护士", "医生", "厨师", "农场主", "小偷", "商人",
            "清洁员", "技师", "文员", "走私者", "货运员", "酒保", "维修工", "研究员", "学徒", "艺人"
        };

        static readonly string[] JobTags =
        {
            "SCAVENGER", "MINER", "MERC", "ENGINEER", "NURSE", "DOCTOR", "CHEF", "FARMER", "THIEF", "MERCHANT",
            "CLEANER", "TECH", "CLERK", "SMUGGLER", "HAULER", "BARTENDER", "REPAIRMAN", "RESEARCHER", "APPRENTICE", "ARTIST"
        };

        public static bool Is(StoreClient client)
        {
            if (client == null)
            {
                return false;
            }

            string id = client.identifier;
            return id == "lewd_meme_SpecialNPC.mentor" || id == "lewd_meme_SpecialNPC.iris";
        }

        public static bool Visiting()
        {
            return Client() != null;
        }

        public static StoreClient Client()
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                StoreClientInstance visit = store == null ? null : store.currentClientInstance;
                StoreClient client = visit == null ? null : visit.GetClientBlueprint();
                return Is(client) ? client : null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 读取导师失败: " + ex.Message);
                return null;
            }
        }

        public static GameItem Listed(GameItem except)
        {
            if (!Visiting())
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

                GameItem front = FindListing(shop.frontInvinvElement, except);
                if (front != null)
                {
                    return front;
                }

                return FindListing(shop.backInvinvElement, except);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 查找导师出售的苗床失败: " + ex.Message);
                return null;
            }
        }

        public static void PlaySaleDeparture()
        {
            try
            {
                StoreClient client = Client();
                if (client == null || PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
                {
                    return;
                }

                if (DialogUIManager.Instance != null)
                {
                    DialogUIManager.Instance.InterruptDialog();
                }

                client.OnDealAccepted();
                Debug.Log("[苗床顾客侵蚀] 导师按卖出苗床后的台词离开");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 导师卖出后离店失败: " + ex.Message);
            }
        }

        static GameItem FindListing(GameInventory inventory, GameItem except)
        {
            if (inventory == null || inventory.childItems == null)
            {
                return null;
            }

            foreach (GameItem item in inventory.childItems)
            {
                if (item == null || ReferenceEquals(item, except) || GeneralHelper.IsItemOwned(item) || !IsSeedbed(item))
                {
                    continue;
                }

                return item;
            }

            return null;
        }

        static bool IsSeedbed(GameItem item)
        {
            if (item == null || item.identifier != "maiden_lower")
            {
                return false;
            }

            if (item.IsTag(Marker))
            {
                return true;
            }

            string source = item.GetTagReadonly("MAIDEN_SPRITE_SRC") == null ? null : item.GetTagReadonly("MAIDEN_SPRITE_SRC").GetString();
            return source == "mentor" && item.name == Text("item_maiden_mentor", "导师");
        }

        public static void Apply(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            try
            {
                SetString(item, "MAIDEN_FACTION", "黑市");
                for (int i = 0; i < FactionNames.Length; i++)
                {
                    SetFlag(item, FactionTags[i], FactionNames[i] == "黑市");
                }

                SetFlag(item, "MAIDEN_LOWER", false);
                SetString(item, "MAIDEN_BREAST", "巨乳");
                SetFlag(item, "MAIDEN_BIG_BREAST", true);
                SetString(item, "MAIDEN_BODY", "熟女");
                SetFlag(item, "MAIDEN_YOUNG", false);
                SetString(item, "MAIDEN_JOB", "商人");
                for (int i = 0; i < JobNames.Length; i++)
                {
                    SetFlag(item, "MP_JOB_" + JobTags[i], JobNames[i] == "商人");
                }

                SetFlag(item, "MAIDEN_VIRGIN", true);
                SetFlag(item, "LEWD_MEME_SPECIALNPC_MENTOR_VIRGIN_TRACKING_INITIALIZED", true);
                SetFlag(item, "LEWD_MEME_SPECIALNPC_MENTOR_VIRGIN_TRACKING_USES_TAG_STATE", true);
                SetFlag(item, "LEWD_MEME_SPECIALNPC_MENTOR_PREVIOUS_VIRGIN", true);
                SetFlag(item, "LEWD_MEME_SPECIALNPC_MENTOR_PREVIOUS_ANAL_VIRGIN", item.IsTag("MAIDEN_ANAL_VIRGIN"));
                SetString(item, "MAIDEN_SPRITE_SRC", "mentor");
                SetString(item, "MAIDEN_NAME", MaidenName);
                SetInt(item, "MAIDEN_NAME_MODE", 2);
                SetInt(item, "MAIDEN_FORCE", 100);
                SetInt(item, "MAIDEN_INTEL", 100);
                SetInt(item, "MAIDEN_CHARM", 100);
                SetString(item, "MAIDEN_SURNAME", "莫爾");
                SetString(item, "MAIDEN_GIVENNAME", "格蕾絲");
                SetString(item, "MAIDEN_IDENTITY", "黑市大師");
                SetString(item, "MAIDEN_IDENTITY_KEY", "special:lewd_meme_SpecialNPC.mentor");
                SetFlag(item, "LEWD_SPECIALNPC_ARCHIVE_COMPAT_V1", true);
                SetFlag(item, Marker, true);
                SetFlag(item, "MAIDEN_SENSITIVE_VAGINA", true);
                SetFlag(item, "MAIDEN_SENSITIVE_ANAL", true);
                SetFlag(item, "MAIDEN_PREFS_ROLLED", true);
                ClearPreference(item, "MAIDEN_PREF_ORAL_LIKE");
                ClearPreference(item, "MAIDEN_PREF_ORAL_DISLIKE");
                ClearPreference(item, "MAIDEN_PREF_VAGINAL_LIKE");
                ClearPreference(item, "MAIDEN_PREF_ANAL_LIKE");
                ClearPreference(item, "MAIDEN_PREF_ANAL_DISLIKE");

                item.unitBaseValue = 5000L;
                item.unitValue = 5000L;
                item.name = Text("item_maiden_mentor", "导师");
                item.flavorText = Text("mentor_maiden_epithet", "导师．黑市大師");
                item.shortDescription = Text("mentor_maiden_description", "导师为了确保你依旧是最优秀的弟子，来到你店里验收技巧，拿出浑身解数满足她吧");
                item.SetSprite("lewd_meme_SpecialNPC.mentor_maiden", "mentor");
                item.useSpriteFromMod = false;
                try
                {
                    if (!item.IsTag("MAIDEN_INTERACT_CUR"))
                    {
                        TentacleApi.RefreshInteract(item);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 导师苗床互动刷新失败: " + ex.Message);
                }

                item.ValidateShapeState();
                Debug.Log("[苗床顾客侵蚀] 侵蚀得到导师苗床");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 生成导师苗床失败: " + ex.Message);
            }
        }

        static string Text(string key, string fallback)
        {
            try
            {
                string text = ModHelper.GetLocalized(ModId, key);
                if (!string.IsNullOrEmpty(text) && text != key)
                {
                    return text;
                }
            }
            catch
            {
            }

            return fallback;
        }

        static void SetString(GameItem item, string tag, string value)
        {
            item.ModifyTag(tag, state =>
            {
                state.Enable().SetString(value);
            }, true);
        }

        static void SetInt(GameItem item, string tag, int value)
        {
            item.ModifyTag(tag, state =>
            {
                state.Enable().SetInt(value);
            }, true);
        }

        static void SetFlag(GameItem item, string tag, bool enabled)
        {
            item.ModifyTag(tag, state =>
            {
                if (enabled)
                {
                    state.Enable().SetBool(true);
                }
                else
                {
                    state.Disable().SetBool(false);
                }
            }, true);
        }

        static void ClearPreference(GameItem item, string tag)
        {
            if (!item.IsTag(tag))
            {
                return;
            }

            SetFlag(item, tag, false);
        }
    }
}
