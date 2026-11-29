using System;
using System.Collections.Generic;
using HarmonyLib;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    static class OriginPheromone
    {
        public const string Id = "pheromone_pheromone";

        const string SemenId = "tentacle_semen";
        const int BaseValue = 300;
        const int StartUses = 3;
        const int MaxCap = 9;

        static readonly Func<GameItem, GameItem, bool> SemenMayFunc = SemenMay;
        static readonly Action<GameItem> SemenLoadedFunc = OnSemenLoaded;

        static bool hooked;

        public static void Ensure()
        {
            if (!hooked)
            {
                ModHook.OnModItemDirectoryInit += Register;
                ModHook.OnGoingSleepLate += AgeNight;
                hooked = true;
            }

            Register(UnityEngine.Object.FindObjectOfType<ModItemDirectory>());
        }

        public static void Stop()
        {
            if (!hooked)
            {
                return;
            }

            ModHook.OnModItemDirectoryInit -= Register;
            ModHook.OnGoingSleepLate -= AgeNight;
            hooked = false;
        }

        static void Register(ModItemDirectory dir)
        {
            if (dir == null || dir.Has(Id))
            {
                return;
            }

            dir.Add(Id, Create);
        }

        static GameItem Create()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Id);
            item.name = "本源费洛蒙信息素";
            ContrabandHelper.InitContrabandItem(item, 3);
            item.SetGameItemType("LUXURY_ITEM");
            item.SetValue(BaseValue);
            item.unitBaseValue = BaseValue;
            item.EnableManufacturer("solana");
            item.shortDescription = "比市售费洛蒙更浓的香水。对着当前顾客喷一下，和这位顾客交易的利润 +35%。每过一夜熟成 1 天，满 10 天变成「触及」常识改变信息素。能用 3 次。把触手精液拖到瓶子上可以补满次数，补过之后这瓶不再有价值。两瓶对拖只接受 3 次加 3 次，或 3 次加 6 次；两瓶都是 6 次时不能合并。";
            item.flavorText = "瓶口一开，连自己的名字都会跟着软下来。";
            AudioHelper.InitGlass(item);
            UseCountHelper.InitUseCountItem(item, StartUses, false, false, false, 0, 0);
            Bind(item);
            return item;
        }

        static void OnLoaded(GameItem item)
        {
            Bind(item);
        }

        static void ApplyIcon(GameItem item)
        {
            item.SetSpriteAndShapeFromMod(ModEntry.ModId, Id);
        }

        static void Bind(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            ApplyIcon(item);
            if (IsTouch(item))
            {
                BecomeTouch(item);
            }
            item.mayActivateSlotItemFunc = MaySpray;
            item.canActivateSlotItemFunc = MaySpray;
            item.onActivateSlotItemFunc = Spray;
            item.mayThisTargetItemFunc = MayMerge;
            item.canThisTargetItemFunc = MayMerge;
            item.onThisTargetItemFunc = Merge;
            item.mayItemTargetThisFunc = MayIncoming;
            item.canItemTargetThisFunc = MayIncoming;
            item.onItemTargetThisFunc = Incoming;
            item.onLoaded = OnLoaded;
        }

        static bool MaySpray(GameItem item, GameInventory inventory, SlotMarker slot)
        {
            if (item == null || !GeneralHelper.IsItemOwned(item) || !UseCountHelper.CanUse(item))
            {
                return false;
            }

            if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
            {
                return false;
            }

            if (IsTouch(item))
            {
                return true;
            }

            return !TradeActive();
        }

        static void Spray(GameItem item, GameInventory inventory, SlotMarker slot)
        {
            if (!MaySpray(item, inventory, slot))
            {
                return;
            }

            bool touch = IsTouch(item);
            UseCountHelper.Use(item);
            if (touch)
            {
                ClearTrade();
                CommonSense.GrantTouch();
            }
            else
            {
                // 市售费洛蒙是买入 -25%、卖出 +25%，和市场阶段的百分比相加。
                // 这一喷要的是净交易利润 +35%，所以清掉那一档，只留下面的 ±35%。
                StoreClient client = CurrentClient();
                if (client != null && client.perfumeInfluence != 0)
                {
                    client.perfumeInfluence = 0;
                }

                GrantTrade();
            }

            PlayerStore.Instance.RefreshCounterItem();
            AudioManager.Instance.Play2("perfume_spray");
        }

        static bool MayMerge(GameItem source, GameItem target)
        {
            return MergeAllowed(source, target);
        }

        static bool MayIncoming(GameItem source, GameItem target)
        {
            if (source != null && source.identifier == SemenId)
            {
                return target != null && target.identifier == Id && NeedsRefill(target);
            }

            return MergeAllowed(source, target);
        }

        static void Merge(GameItem source, GameItem target)
        {
            if (!MergeAllowed(source, target))
            {
                return;
            }

            int current = Uses(source, UseCountHelper.CURRENT_USE_COUNT_INT) + Uses(target, UseCountHelper.CURRENT_USE_COUNT_INT);
            bool keepValue = source.unitBaseValue > 0 && target.unitBaseValue > 0;
            UseCountHelper.ModMaxUseCount(target, Uses(source, UseCountHelper.MAX_USE_COUNT_INT));
            UseCountHelper.SetCurrentUseCount(target, current);
            long value = keepValue ? BaseValue : 0;
            target.unitBaseValue = value;
            target.unitValue = value;
            source.Destroy();
        }

        static void Incoming(GameItem source, GameItem target)
        {
            if (source == null || target == null || source.identifier != SemenId || target.identifier != Id || !NeedsRefill(target))
            {
                return;
            }

            UseCountHelper.SetCurrentUseCount(target, Uses(target, UseCountHelper.MAX_USE_COUNT_INT));
            target.unitBaseValue = 0;
            target.unitValue = 0;
            source.Destroy();
        }

        static bool MergeAllowed(GameItem source, GameItem target)
        {
            if (source == null || target == null || ReferenceEquals(source, target))
            {
                return false;
            }

            if (source.identifier != Id || target.identifier != Id)
            {
                return false;
            }

            if (!GeneralHelper.IsItemOwned(source) || !GeneralHelper.IsItemOwned(target))
            {
                return false;
            }

            int left = Uses(source, UseCountHelper.MAX_USE_COUNT_INT);
            int right = Uses(target, UseCountHelper.MAX_USE_COUNT_INT);
            return MaxPairAllowed(left, right);
        }

        public static bool MaxPairAllowed(int left, int right)
        {
            int low = Math.Min(left, right);
            int high = Math.Max(left, right);
            if (low == StartUses && high == StartUses)
            {
                return low + high <= MaxCap;
            }

            return low == StartUses && high == StartUses * 2 && low + high <= MaxCap;
        }

        static bool NeedsRefill(GameItem item)
        {
            int max = Uses(item, UseCountHelper.MAX_USE_COUNT_INT);
            return max > 0 && Uses(item, UseCountHelper.CURRENT_USE_COUNT_INT) < max;
        }

        static int Uses(GameItem item, string tag)
        {
            if (item == null || !item.IsTag(tag))
            {
                return 0;
            }

            return item.GetTagReadonly(tag).GetInt();
        }

        internal static void AttachSemen(GameItem semen)
        {
            if (semen == null)
            {
                return;
            }

            if (!Listed(semen.mayThisTargetItemFunc, SemenMayFunc))
            {
                semen.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(semen.mayThisTargetItemFunc, SemenMayFunc);
            }

            if (!Listed(semen.canThisTargetItemFunc, SemenMayFunc))
            {
                semen.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(semen.canThisTargetItemFunc, SemenMayFunc);
            }

            if (!Listed(semen.onLoaded, SemenLoadedFunc))
            {
                semen.onLoaded = (Action<GameItem>)Delegate.Combine(semen.onLoaded, SemenLoadedFunc);
            }
        }

        static bool SemenMay(GameItem self, GameItem target)
        {
            return target != null && target.identifier == Id && NeedsRefill(target);
        }

        static void OnSemenLoaded(GameItem item)
        {
            AttachSemen(item);
        }

        static bool Listed(Delegate chain, Delegate handler)
        {
            if (chain == null || handler == null)
            {
                return false;
            }

            foreach (Delegate item in chain.GetInvocationList())
            {
                if (item.Method == handler.Method)
                {
                    return true;
                }
            }

            return false;
        }

        const string AgeTag = "ORIGIN_PHEROMONE_AGE";
        const string AgeDayTag = "ORIGIN_PHEROMONE_AGE_DAY";
        const string TouchTag = "ORIGIN_PHEROMONE_TOUCH";
        const string TradeBuyId = "originPheromoneBuying";
        const string TradeSellId = "originPheromoneSelling";
        const int TouchDays = 10;
        public const string TouchName = "「触及」常识改变信息素";

        static StoreClient tradeMarked;

        public static void OnTradeClient(GameItem item)
        {
            try
            {
                if (item == null)
                {
                    return;
                }

                if (!TradeActive() || GeneralHelper.IsItemOwned(item))
                {
                    if (!TradeActive())
                    {
                        StripTrade(item);
                    }

                    return;
                }

                item.RemoveFeatureByCategory(TradeSellId);
                item.AddItemFeature(MakeTrade(TradeBuyId, -35));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 本源费洛蒙收购加成失败: " + ex.Message);
            }
        }

        public static void OnTradeWeighted(GameItem item)
        {
            try
            {
                if (item == null)
                {
                    return;
                }

                if (!TradeActive())
                {
                    StripTrade(item);
                    return;
                }

                if (GeneralHelper.IsItemOwned(item))
                {
                    item.RemoveFeatureByCategory(TradeBuyId);
                    item.AddItemFeature(MakeTrade(TradeSellId, 35));
                    return;
                }

                item.RemoveFeatureByCategory(TradeSellId);
                item.AddItemFeature(MakeTrade(TradeBuyId, -35));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 本源费洛蒙出售加成失败: " + ex.Message);
            }
        }

        public static void ClearTrade()
        {
            if (tradeMarked == null)
            {
                return;
            }

            tradeMarked = null;
            RefreshTrade();
            VisitClient(OnTradeClient);
        }

        static void GrantTrade()
        {
            StoreClient client = CurrentClient();
            if (client == null)
            {
                return;
            }

            tradeMarked = client;
            RefreshTrade();
            VisitClient(OnTradeClient);
        }

        static bool TradeActive()
        {
            StoreClient client = CurrentClient();
            return client != null && ReferenceEquals(client, tradeMarked);
        }

        static void AgeNight()
        {
            try
            {
                int today = ItemLife.Today();
                if (today < 0)
                {
                    return;
                }

                List<GameItem> owned = ItemLife.AllOwned();
                if (owned != null)
                {
                    for (int i = 0; i < owned.Count; i++)
                    {
                        AgeOne(owned[i], today);
                    }
                }

                EmporiumEntry entry = EmporiumEntry.Instance;
                if (entry == null)
                {
                    return;
                }

                List<GameItem> nightly = entry.GetAllItems();
                if (nightly == null)
                {
                    return;
                }

                for (int i = 0; i < nightly.Count; i++)
                {
                    AgeOne(nightly[i], today);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 费洛蒙熟成失败: " + ex.Message);
            }
        }

        static void AgeOne(GameItem item, int today)
        {
            if (item == null || item.identifier != Id || !GeneralHelper.IsItemOwned(item))
            {
                return;
            }

            if (item.IsTag(AgeDayTag) && Tag(item, AgeDayTag) == today)
            {
                return;
            }

            SetTag(item, AgeDayTag, today);
            int age = Tag(item, AgeTag) + 1;
            SetTag(item, AgeTag, age);
            if (age >= TouchDays)
            {
                BecomeTouch(item);
            }
        }

        static bool IsTouch(GameItem item)
        {
            return item != null && (item.IsTag(TouchTag) || Tag(item, AgeTag) >= TouchDays);
        }

        static void BecomeTouch(GameItem item)
        {
            item.ModifyTag(TouchTag, state => state.Enable());
            item.name = TouchName;
            item.shortDescription = "对着当前顾客喷一下，加上常识改变。已经有常识改变的不会再加一次。";
        }

        static int Tag(GameItem item, string tag)
        {
            if (item == null || !item.IsTag(tag))
            {
                return 0;
            }

            return item.GetTagReadonly(tag).GetInt();
        }

        static void SetTag(GameItem item, string tag, int value)
        {
            item.ModifyTag(tag, state => state.Enable().SetInt(value));
        }

        static ItemFeature MakeTrade(string id, int percent)
        {
            ItemFeature feature = new ItemFeature();
            feature.identifier = id;
            feature.category = id;
            feature.valueStage = (ItemFeature.ValueStage)1;
            feature.SetPublicDisplay("本源费洛蒙");
            feature.SetActualDisplay("本源费洛蒙");
            feature.isFeatureMatch = true;
            feature.SetPreExposedValueMod(percent, true);
            return feature;
        }

        static void StripTrade(GameItem item)
        {
            item.RemoveFeatureByCategory(TradeBuyId);
            item.RemoveFeatureByCategory(TradeSellId);
        }

        static void RefreshTrade()
        {
            if (PlayerStore.Instance != null)
            {
                PlayerStore.Instance.RefreshCounterItem();
            }
        }

        static StoreClient CurrentClient()
        {
            PlayerStore store = PlayerStore.Instance;
            StoreClientInstance visit = store == null ? null : store.currentClientInstance;
            return visit == null ? null : visit.GetClientBlueprint();
        }

        static void VisitClient(Action<GameItem> act)
        {
            PlayerStore store = PlayerStore.Instance;
            StoreClientInstance visit = store == null ? null : store.currentClientInstance;
            if (visit == null)
            {
                return;
            }

            object grid = ModReflect.Get(visit, "gridInv");
            if (!(grid is GameInventory inventory) || inventory.childItems == null)
            {
                return;
            }

            var copy = new List<GameItem>();
            foreach (object entry in inventory.childItems)
            {
                if (entry is GameItem item)
                {
                    copy.Add(item);
                }
            }

            for (int i = 0; i < copy.Count; i++)
            {
                act(copy[i]);
            }
        }
    }
    [HarmonyPatch(typeof(ItemFactory), "CreateSemen")]
    static class OriginPheromoneSemenPatch
    {
        static void Postfix(ref GameItem __result)
        {
            OriginPheromone.AttachSemen(__result);
        }
    }

    // 精液原来的拖放处理不检查目标是不是侵蚀性触手。放行瓶子之后它会给瓶子写淫力、弹出喂触手的提示，并毁掉精液。
    // 补满只放在瓶子的 onItemTargetThisFunc，这里让非触手目标直接失败，避免做两次。
    [HarmonyPatch(typeof(CorruptTentacle), nameof(CorruptTentacle.OnSemenUsed))]
    static class OriginPheromoneSemenFeedPatch
    {
        static bool Prefix(GameItem tentacle, ref bool __result)
        {
            if (tentacle != null && tentacle.identifier == "corrupt_tentacle")
            {
                return true;
            }

            __result = false;
            return false;
        }
    }
}
