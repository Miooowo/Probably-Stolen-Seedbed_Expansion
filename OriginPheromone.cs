using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MidnightPawn.Api;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    static class OriginPheromone
    {
        public const string Id = "pheromone_pheromone";
        public const string TouchId = "mind_altering_pheromone";
        public const string VanillaPerfumeId = PerfumeCorruptRules.VanillaPerfumeId;

        const string CorruptRuleOwner = ModEntry.ModId + ".pheromone";
        const string UnderchargedPerfumeReason = "seedbed_perfume_undercharged";
        const string SemenId = "tentacle_semen";
        const string TentacleId = "corrupt_tentacle";
        const int OriginValue = 300;
        const int TouchValue = 450;
        const int CorruptChargeCost = PerfumeCorruptRules.CorruptCost;
        const int TentacleChargeCost = 50;
        const int StartUses = PerfumeCorruptRules.OutputUses;
        const int MaxCap = 9;
        const int OriginContrabandLevel = 3;
        const int TouchContrabandLevel = 4;

        static readonly Func<GameItem, GameItem, bool> SemenMayFunc = SemenMay;
        static readonly Action<GameItem> SemenLoadedFunc = OnSemenLoaded;
        static readonly Func<GameItem, GameItem, bool> TentacleMayFunc = TentacleMay;
        static readonly Func<GameItem, GameItem, bool> TentacleDropMayFunc = TentacleDropMay;
        static readonly Action<GameItem, GameItem> TentacleDropGuardFunc = TentacleDropGuard;
        static readonly Action<GameItem, GameItem> TentacleUseOnPerfumeFunc = TentacleUseOnPerfume;
        static readonly Action<GameItem> TentacleLoadedFunc = OnTentacleLoaded;
        static readonly ConditionalWeakTable<GameItem, Action<GameItem, GameItem>> TentacleDropPrevious = new ConditionalWeakTable<GameItem, Action<GameItem, GameItem>>();
        static int refillFrame = -1;
        static GameItem refillBottle;
        static int erodeFrame = -1;
        static GameItem erodePerfume;
        static int ageTooltipFrame = -1;
        static GameItem ageTooltipItem;
        static RichTextBuilder ageTooltipBuilder;

        static bool hooked;

        public static void Ensure()
        {
            if (!hooked)
            {
                ModHook.OnModItemDirectoryInit += Register;
                ModHook.OnGoingSleepLate += AgeNight;
                ModHook.OnCreateTooltipLate += WriteAgeTooltip;
                TentacleApi.UnregisterCorruptible(CorruptRuleOwner);
                TentacleApi.RegisterCorruptible(CorruptRuleOwner, CanCorruptVanillaPerfume, ConvertFromVanilla);
                hooked = true;
            }

            Register(UnityEngine.Object.FindObjectOfType<ModItemDirectory>());
            AttachLiveTentacles();
        }

        public static void Stop()
        {
            if (!hooked)
            {
                return;
            }

            TentacleApi.UnregisterCorruptible(CorruptRuleOwner);
            ModHook.OnModItemDirectoryInit -= Register;
            ModHook.OnGoingSleepLate -= AgeNight;
            ModHook.OnCreateTooltipLate -= WriteAgeTooltip;
            hooked = false;
        }

        // 与原版酒的 AgableHelper.AddAgeTooltipLine 同路径：挂在物品提示框晚期回调，
        // 紧邻「高级违禁品加价 / 黑市溢价」等附加信息行，样式用 LightCyan。
        // 陈化天数写在物品自身 AGE_INT（及遗留 ORIGIN_PHEROMONE_AGE）标签上，
        // 只要拿到 GameItem 实例就能读——背包外、催陈器、柜台、仓库均适用；读不到则跳过本行。
        static void WriteAgeTooltip(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null || !PheromoneAgeRules.ShouldShow(item.identifier))
            {
                return;
            }

            if (ageTooltipItem == item && ageTooltipBuilder == builder && ageTooltipFrame == Time.frameCount)
            {
                return;
            }

            ageTooltipItem = item;
            ageTooltipBuilder = builder;
            ageTooltipFrame = Time.frameCount;

            try
            {
                int age = ReadAge(item);
                builder.AddLine(
                    Loc.Text("pheromone_age", "陈化值 {0}/{1}", age, PheromoneAgeRules.TouchDays),
                    true,
                    RenderHandler.ColorPalette.LightCyan,
                    false,
                    false,
                    false,
                    false,
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 显示费洛蒙陈化值失败: " + ex.Message);
            }
        }

        static int ReadAge(GameItem item)
        {
            int agable = 0;
            try
            {
                if (AgableHelper.HasAged(item))
                {
                    agable = AgableHelper.GetAge(item);
                }
            }
            catch (Exception)
            {
                agable = 0;
            }

            return PheromoneAgeRules.ResolveAge(agable, Tag(item, AgeTag));
        }

        static void Register(ModItemDirectory dir)
        {
            if (dir == null)
            {
                return;
            }

            if (!dir.Has(Id))
            {
                dir.Add(Id, Create);
            }

            if (!dir.Has(TouchId))
            {
                dir.Add(TouchId, CreateTouch);
            }
        }

        static GameItem Create()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Id);
            item.name = Loc.Text("pheromone_name", OriginName);
            ContrabandHelper.InitContrabandItem(item, OriginContrabandLevel);
            item.SetGameItemType("LUXURY_ITEM");
            item.SetValue(OriginValue);
            item.unitBaseValue = OriginValue;
            item.EnableManufacturer("solana");
            item.shortDescription = Loc.Text("pheromone_description", UnagedDescription);
            item.flavorText = Loc.Text("pheromone_flavor", OriginFlavor);
            AudioHelper.InitGlass(item);
            UseCountHelper.InitUseCountItem(item, StartUses, false, false, false, 0, 0);
            Bind(item);
            return item;
        }

        static GameItem CreateTouch()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(TouchId);
            item.name = Loc.Text("touch_name", TouchName);
            ContrabandHelper.InitContrabandItem(item, TouchContrabandLevel);
            item.SetGameItemType("LUXURY_ITEM");
            item.SetValue(TouchValue);
            item.unitBaseValue = TouchValue;
            item.EnableManufacturer("solana");
            item.shortDescription = Loc.Text("touch_description", TouchDescription);
            item.flavorText = Loc.Text("touch_flavor", TouchFlavor);
            AudioHelper.InitGlass(item);
            UseCountHelper.InitUseCountItem(item, StartUses, false, false, false, 0, 0);
            Bind(item);
            return item;
        }

        static void OnLoaded(GameItem item)
        {
            Bind(item);
        }

        const string TouchIcon = "pheromone_pheromone_touch";
        const string OriginIconResource = "Lewd_Meme_Seedbed_Expansion.pheromone_pheromone.png";
        const string TouchIconResource = "Lewd_Meme_Seedbed_Expansion.pheromone_pheromone_touch.png";
        static bool iconsReady;

        static void ApplyIcon(GameItem item)
        {
            InstallIcons();
            item.SetSpriteAndShapeFromMod(ModEntry.ModId, Id);
        }

        static void ApplyTouchIcon(GameItem item)
        {
            InstallIcons();
            item.SetSpriteAndShapeFromMod(ModEntry.ModId, TouchIcon);
        }

        static void InstallIcons()
        {
            if (iconsReady)
            {
                return;
            }

            LoadedMod mod = ModLoader.Mods.Find(entry => entry.Manifest != null && entry.Manifest.ID == ModEntry.ModId);
            if (mod == null)
            {
                return;
            }

            bool origin = PutIcon(mod, Id, OriginIconResource);
            bool touch = PutIcon(mod, TouchIcon, TouchIconResource);
            iconsReady = origin && touch;
        }

        static bool PutIcon(LoadedMod mod, string key, string resourceName)
        {
            try
            {
                byte[] bytes = ReadResource(resourceName);
                if (bytes == null)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 程序集里没有图标 " + resourceName);
                    return false;
                }

                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, bytes, false))
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 图标解码失败 " + key);
                    return false;
                }

                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.Apply();
                Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                sprite.name = key;
                mod.Sprites[key] = sprite;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 嵌入图标失败 " + key + ": " + ex.Message);
                return false;
            }
        }

        static byte[] ReadResource(string resourceName)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    return null;
                }

                byte[] bytes = new byte[stream.Length];
                int read = 0;
                while (read < bytes.Length)
                {
                    int count = stream.Read(bytes, read, bytes.Length - read);
                    if (count <= 0)
                    {
                        break;
                    }

                    read += count;
                }

                return bytes;
            }
        }

        static void Bind(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            if (item.identifier == TouchId)
            {
                ApplyTouchIcon(item);
            }
            else
            {
                ApplyIcon(item);
            }

            AdoptBrewAge(item);
            if (item.identifier == Id)
            {
                item.name = Loc.Text("pheromone_name", OriginName);
                item.flavorText = Loc.Text("pheromone_flavor", OriginFlavor);
                item.shortDescription = Loc.Text("pheromone_description", UnagedDescription);
                if (item.unitBaseValue == TouchValue)
                {
                    item.unitBaseValue = OriginValue;
                    item.unitValue = OriginValue;
                }
            }

            // 成品酒在 WINE_CONTAINER_STATE == 2 时，用同一个过夜回调调用 WineHelper.OnAgeWine。
            KeepWhenEmpty(item);
            item.onCycleEndSlotItemFunc = BrewCycle;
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
            SpendUse(item);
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

        static void KeepWhenEmpty(GameItem item)
        {
            if (item == null || (item.identifier != Id && item.identifier != TouchId))
            {
                return;
            }

            item.ModifyTag(UseCountHelper.USE_COUNT_DESTROY_ON_EMPTY_BOOL, state => state.Enable().SetBool(false));
        }

        static void SpendUse(GameItem item)
        {
            KeepWhenEmpty(item);
            int current = Uses(item, UseCountHelper.CURRENT_USE_COUNT_INT);
            int next = current - 1;
            if (next < 0)
            {
                next = 0;
            }

            UseCountHelper.SetCurrentUseCount(item, next);
        }

        static bool MayMerge(GameItem source, GameItem target)
        {
            if (CanTentacleRefill(target, source))
            {
                return true;
            }

            return MergeAllowed(source, target);
        }

        static bool MayIncoming(GameItem source, GameItem target)
        {
            if (source != null && source.identifier == SemenId)
            {
                return CanSemenRefill(target);
            }

            if (CanTentacleRefill(source, target))
            {
                return true;
            }

            return MergeAllowed(source, target);
        }

        static void Merge(GameItem source, GameItem target)
        {
            if (CanTentacleRefill(target, source))
            {
                RefillFromTentacle(target, source);
                return;
            }

            if (!MergeAllowed(source, target))
            {
                return;
            }

            int current = Uses(source, UseCountHelper.CURRENT_USE_COUNT_INT) + Uses(target, UseCountHelper.CURRENT_USE_COUNT_INT);
            bool keepValue = source.unitBaseValue > 0 && target.unitBaseValue > 0;
            UseCountHelper.ModMaxUseCount(target, Uses(source, UseCountHelper.MAX_USE_COUNT_INT));
            UseCountHelper.SetCurrentUseCount(target, current);
            long value = keepValue ? (IsTouch(target) ? TouchValue : OriginValue) : 0;
            target.unitBaseValue = value;
            target.unitValue = value;
            source.Destroy();
        }

        static void Incoming(GameItem source, GameItem target)
        {
            if (CanTentacleRefill(source, target))
            {
                RefillFromTentacle(source, target);
                return;
            }

            if (source == null || target == null || source.identifier != SemenId || !CanSemenRefill(target))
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

            if (source.identifier != target.identifier || (source.identifier != Id && source.identifier != TouchId))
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

        static bool CanSemenRefill(GameItem bottle)
        {
            return bottle != null && bottle.identifier == Id && !IsTouch(bottle) && NeedsRefill(bottle);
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
            return CanSemenRefill(target);
        }

        static void OnSemenLoaded(GameItem item)
        {
            AttachSemen(item);
        }

        // 触手拖到瓶子上时，结算只放在瓶子的 onItemTargetThis。瓶子拖到触手上时，只放在瓶子的 onThisTargetItem。
        // 这两边不会在同一次拖放里一起调用。触手自己的 onThisTargetItem 不挂充能，避免同一次再加一次。
        internal static void AttachTentacle(GameItem tentacle)
        {
            if (tentacle == null || tentacle.identifier != TentacleId)
            {
                return;
            }

            if (!Listed(tentacle.mayThisTargetItemFunc, TentacleMayFunc))
            {
                tentacle.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(tentacle.mayThisTargetItemFunc, TentacleMayFunc);
            }

            if (!Listed(tentacle.canThisTargetItemFunc, TentacleMayFunc))
            {
                tentacle.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(tentacle.canThisTargetItemFunc, TentacleMayFunc);
            }

            if (!Listed(tentacle.mayItemTargetThisFunc, TentacleDropMayFunc))
            {
                tentacle.mayItemTargetThisFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(tentacle.mayItemTargetThisFunc, TentacleDropMayFunc);
            }

            if (!Listed(tentacle.canItemTargetThisFunc, TentacleDropMayFunc))
            {
                tentacle.canItemTargetThisFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(tentacle.canItemTargetThisFunc, TentacleDropMayFunc);
            }

            if (!Listed(tentacle.onItemTargetThisFunc, TentacleDropGuardFunc))
            {
                Action<GameItem, GameItem> previous = tentacle.onItemTargetThisFunc;
                if (previous == null)
                {
                    previous = (GameItem _, GameItem _) => { };
                }

                TentacleDropPrevious.Remove(tentacle);
                TentacleDropPrevious.Add(tentacle, previous);
                tentacle.onItemTargetThisFunc = TentacleDropGuardFunc;
            }

            if (!Listed(tentacle.onThisTargetItemFunc, TentacleUseOnPerfumeFunc))
            {
                tentacle.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(tentacle.onThisTargetItemFunc, TentacleUseOnPerfumeFunc);
            }

            if (!Listed(tentacle.onLoaded, TentacleLoadedFunc))
            {
                tentacle.onLoaded = (Action<GameItem>)Delegate.Combine(tentacle.onLoaded, TentacleLoadedFunc);
            }
        }

        static void OnTentacleLoaded(GameItem item)
        {
            AttachTentacle(item);
        }

        static void AttachLiveTentacles()
        {
            try
            {
                List<GameItem> list = CorruptTentacle.Instances;
                if (list == null)
                {
                    return;
                }

                for (int i = 0; i < list.Count; i++)
                {
                    AttachTentacle(list[i]);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 触手充能挂钩失败: " + ex.Message);
            }
        }

        static bool TentacleMay(GameItem self, GameItem target)
        {
            return CanTentacleRefill(self, target) || CanTentacleErodePerfume(self, target);
        }

        static bool TentacleDropMay(GameItem source, GameItem tentacle)
        {
            return CanTentacleRefill(tentacle, source);
        }

        static void TentacleUseOnPerfume(GameItem source, GameItem target)
        {
            if (!CanTentacleErodePerfume(source, target))
            {
                return;
            }

            ErodePerfumeInPlace(source, target);
        }

        public static bool IsVanillaPerfume(GameItem item)
        {
            return item != null && PerfumeCorruptRules.IsVanillaPerfumeId(item.identifier);
        }

        static bool Owned(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            try
            {
                return GeneralHelper.IsItemOwned(item);
            }
            catch
            {
                return false;
            }
        }

        static bool CanCorruptVanillaPerfume(GameItem item)
        {
            return IsVanillaPerfume(item) && Owned(item);
        }

        static GameItem CreateFreshOrigin()
        {
            GameItem created = DirectoryMaster.Item(Id, true);
            if (created == null)
            {
                return null;
            }

            try
            {
                ModHelper.SetItemOwnerShip(created, true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 设置本源费洛蒙归属失败: " + ex.Message);
            }

            return created;
        }

        static GameItem ConvertFromVanilla(GameItem source)
        {
            if (!CanCorruptVanillaPerfume(source))
            {
                return null;
            }

            return CreateFreshOrigin();
        }

        public static bool IsTentaclePerfumePair(GameItem tentacle, GameItem perfume)
        {
            return TentacleEvolution.IsTentacle(tentacle)
                && IsVanillaPerfume(perfume)
                && Owned(tentacle)
                && Owned(perfume);
        }

        public static bool CanTentacleErodePerfume(GameItem tentacle, GameItem perfume)
        {
            if (!IsTentaclePerfumePair(tentacle, perfume))
            {
                return false;
            }

            try
            {
                return PerfumeCorruptRules.CanErode(perfume.identifier, CorruptTentacle.GetCharge(tentacle));
            }
            catch
            {
                return false;
            }
        }

        public static bool CanVanillaPerfumeTargetTentacle(GameItem source, GameItem target, bool checkUseFlags)
        {
            if (!IsVanillaPerfume(source) || !TentacleEvolution.IsTentacle(target))
            {
                return false;
            }

            if (checkUseFlags)
            {
                if (source.forceDisableUse)
                {
                    return false;
                }

                if (GameMaster.current != null && !GameMaster.current.InCombat() && !source.canUseOutsideCombat)
                {
                    return false;
                }
            }

            try
            {
                return GeneralHelper.IsItemEffectivelyOwned(source) && GeneralHelper.IsItemEffectivelyOwned(target);
            }
            catch
            {
                return false;
            }
        }

        static void ErodePerfumeInPlace(GameItem tentacle, GameItem perfume)
        {
            if (!CanTentacleErodePerfume(tentacle, perfume))
            {
                return;
            }

            int now = Time.frameCount;
            if (now == erodeFrame && ReferenceEquals(perfume, erodePerfume))
            {
                return;
            }

            int charge = CorruptTentacle.GetCharge(tentacle);
            if (!PerfumeCorruptRules.CanErode(perfume.identifier, charge))
            {
                return;
            }

            GameItem created = CreateFreshOrigin();
            if (created == null)
            {
                return;
            }

            erodeFrame = now;
            erodePerfume = perfume;

            GameInventory originalInv = perfume.parentInventory;
            GridShape originalShape = perfume.modifiedShape != null
                ? perfume.modifiedShape.Clone()
                : (perfume.shape != null ? perfume.shape.Clone() : null);

            bool placed = TryReplaceInPlace(perfume, created, originalInv, originalShape);
            if (!placed)
            {
                if (ItemDelivery.TryDeliver(created) != null)
                {
                    placed = true;
                    try
                    {
                        perfume.Destroy();
                    }
                    catch
                    {
                    }
                }
                else
                {
                    try
                    {
                        created.Destroy();
                    }
                    catch
                    {
                    }

                    Toast.Show(Loc.Text("pheromone_erode_no_space", "放不下了，侵蚀没能开始（淫力未消耗）。"));
                    return;
                }
            }

            CorruptTentacle.SetCharge(tentacle, charge - CorruptChargeCost);
            TentacleEvolution.OnCorruptSuccess(tentacle);
            CorruptTentacle.RefreshTooltip(tentacle);
            try
            {
                ModHelper.PlaySound("lewd_meme", "semen_apply");
            }
            catch
            {
            }

            Toast.Show(
                Loc.Text("pheromone_erode_done", "触手把那个东西整个吞了下去，重新吐出一件新的东西。"),
                Loc.Text("pheromone_erode_title", "侵蚀"));
            Debug.Log("[苗床顾客侵蚀] 原地侵蚀费洛蒙香水 → " + created.name + "（剩余淫力 " + CorruptTentacle.GetCharge(tentacle) + "）");
        }

        static bool TryReplaceInPlace(GameItem perfume, GameItem created, GameInventory originalInv, GridShape originalShape)
        {
            if (originalInv == null)
            {
                return false;
            }

            try
            {
                if (originalInv is GameGridInventory gridInv && originalShape != null)
                {
                    if (!gridInv.MayHaveValidInventorySlot(created))
                    {
                        return false;
                    }

                    GridShape baseShape = created.modifiedShape ?? created.shape;
                    if (baseShape == null)
                    {
                        return false;
                    }

                    GridShape targetShape = new GridShapeBuilder(baseShape).SetTransform(originalShape);
                    if (!gridInv.CheckShapePlacement(created, targetShape, new List<GameItem> { perfume }))
                    {
                        return false;
                    }

                    perfume.Destroy();
                    created.modifiedShape = targetShape;
                    if (gridInv.UncheckedAccept(created))
                    {
                        return true;
                    }

                    return ItemDelivery.TryDeliver(created) != null;
                }

                if (!originalInv.MayHaveValidInventorySlot(created))
                {
                    return false;
                }

                if (!originalInv.Expel(perfume))
                {
                    return false;
                }

                SlotMarker slot = originalInv.TryFindOneValidInventorySlot(created);
                if (slot != null && slot.IsValid() && slot.TryAcceptOnce() > 0)
                {
                    perfume.Destroy();
                    return true;
                }

                originalInv.UncheckedAccept(perfume);
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 原地替换费洛蒙失败: " + ex.Message);
                return false;
            }
        }

        public static bool TryBuildPerfumeDragBanner(GameItem sourceItem, GameItem targetItem, bool canInsert, RichTextBuilder customBuilder, ref RichText __result, bool insert)
        {
            GameItem tentacle = null;
            GameItem perfume = null;
            if (IsTentaclePerfumePair(sourceItem, targetItem))
            {
                tentacle = sourceItem;
                perfume = targetItem;
            }
            else if (IsTentaclePerfumePair(targetItem, sourceItem))
            {
                tentacle = targetItem;
                perfume = sourceItem;
            }

            if (tentacle == null || perfume == null)
            {
                return true;
            }

            if (customBuilder == null)
            {
                customBuilder = new RichTextBuilder(60);
            }

            customBuilder.Clear();
            string dragged = sourceItem.GetDisplayName(true);
            string onto = targetItem.GetDisplayName(true);
            int charge = CorruptTentacle.GetCharge(tentacle);
            bool enoughLust = PerfumeCorruptRules.CanErode(perfume.identifier, charge);
            bool allowed = insert ? canInsert : (canInsert && enoughLust);

            if (allowed)
            {
                string key = insert ? "mech_drag_insert_into" : "mech_drag_use_on";
                customBuilder.Add(
                    LocHelper.GetLocalizedMechanic(key, dragged, "<u>" + onto + "</u>"),
                    RenderHandler.ColorPalette.LightGreen);
            }
            else
            {
                string key = insert ? "mech_drag_cant_insert" : "mech_drag_cant_use_on";
                customBuilder.Add(
                    LocHelper.GetLocalizedMechanic(key, dragged, onto),
                    RenderHandler.ColorPalette.Red);
            }

            customBuilder.NextLine();
            if (enoughLust)
            {
                customBuilder.AddLine(
                    Loc.Text("pheromone_erode_hint", "消耗 100 淫力，侵蚀为{0}", Loc.Text("pheromone_name", OriginName)),
                    true,
                    RenderHandler.ColorPalette.DarkCyan,
                    true,
                    false,
                    false,
                    false,
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1));
            }
            else
            {
                customBuilder.AddLine(
                    Loc.Text("erosion_need_lust_hint", "淫力不足（{0} / 100），需要淫力满 100 才能侵蚀", charge),
                    true,
                    RenderHandler.ColorPalette.Red,
                    true,
                    false,
                    false,
                    false,
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1),
                    (RenderHandler.ColorPalette)(-1));
            }

            __result = customBuilder.Build();
            return false;
        }

        public static bool TryGetUnderchargedPerfumeTarget(GameItem dragged, GameItem hoveredItem, out string reason)
        {
            reason = "";
            if (!IsTentaclePerfumePair(dragged, hoveredItem))
            {
                return false;
            }

            int charge = CorruptTentacle.GetCharge(dragged);
            if (PerfumeCorruptRules.CanErode(hoveredItem.identifier, charge))
            {
                return false;
            }

            reason = UnderchargedPerfumeReason;
            return true;
        }

        public static bool TryBuildUnderchargedPerfumeTooltip(RichTextBuilder builder, GameItem dragged, GameItem machine, string reason, ref RichText __result)
        {
            if (reason != UnderchargedPerfumeReason || !IsTentaclePerfumePair(dragged, machine))
            {
                return true;
            }

            return TryBuildPerfumeDragBanner(dragged, machine, false, builder, ref __result, false);
        }

        static void TentacleDropGuard(GameItem source, GameItem target)
        {
            if (IsPheromone(source) || IsPheromone(target))
            {
                return;
            }

            if (InvokeTentacleDrop(target, source, target))
            {
                return;
            }

            InvokeTentacleDrop(source, source, target);
        }

        static bool InvokeTentacleDrop(GameItem key, GameItem source, GameItem target)
        {
            if (key == null || !TentacleDropPrevious.TryGetValue(key, out Action<GameItem, GameItem> previous))
            {
                return false;
            }

            previous?.Invoke(source, target);
            return true;
        }

        static bool IsPheromone(GameItem item)
        {
            return item != null && item.identifier == Id;
        }

        static bool CanTentacleRefill(GameItem tentacle, GameItem bottle)
        {
            if (tentacle == null || bottle == null || tentacle.identifier != TentacleId || bottle.identifier != TouchId)
            {
                return false;
            }

            if (!NeedsRefill(bottle))
            {
                return false;
            }

            try
            {
                return CorruptTentacle.GetCharge(tentacle) >= TentacleChargeCost;
            }
            catch
            {
                return false;
            }
        }

        static void RefillFromTentacle(GameItem tentacle, GameItem bottle)
        {
            if (!CanTentacleRefill(tentacle, bottle))
            {
                return;
            }

            int now = Time.frameCount;
            if (now == refillFrame && ReferenceEquals(bottle, refillBottle))
            {
                return;
            }

            int max = Uses(bottle, UseCountHelper.MAX_USE_COUNT_INT);
            int current = Uses(bottle, UseCountHelper.CURRENT_USE_COUNT_INT);
            if (current >= max)
            {
                return;
            }

            int charge = CorruptTentacle.GetCharge(tentacle);
            if (charge < TentacleChargeCost)
            {
                return;
            }

            refillFrame = now;
            refillBottle = bottle;
            int next = current + 1;
            if (next > max)
            {
                next = max;
            }

            UseCountHelper.SetCurrentUseCount(bottle, next);
            CorruptTentacle.SetCharge(tentacle, charge - TentacleChargeCost);
            CorruptTentacle.RefreshTooltip(tentacle);
            // 不改 unitValue / unitBaseValue。这不是精液补满。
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
        const string BrewNightTag = "ORIGIN_PHEROMONE_BREW_NIGHT";
        const string TouchTag = "ORIGIN_PHEROMONE_TOUCH";
        const string TradeBuyId = "originPheromoneBuying";
        const string TradeSellId = "originPheromoneSelling";
        static int TouchDays => PheromoneAgeRules.TouchDays;
        public const string OriginName = "“本源”费洛蒙信息素";
        const string OriginFlavor = "瓶口一开，连自己的名字都会跟着软下来。";
        public const string TouchName = "「触及」常识改变信息素";
        const string TouchFlavor = "这一瓶已经不是原来的味道了。";
        const string UnagedDescription = "比市售费洛蒙更浓的香水。对着当前顾客喷一下，和这位顾客交易的利润 +35%。\n和酿好的酒一样，每过一夜熟成 1 天。放进催陈器时这一天照算，催陈器再额外催陈。\n满 10 天变成另一件物品「触及」常识改变信息素。能用 3 次。基础价值 300。\n把触手精液拖到瓶子上可以补满次数，补过之后这瓶不再有价值。\n两瓶对拖只接受 3 次加 3 次，或 3 次加 6 次；两瓶都是 6 次时不能合并。";
        const string TouchDescription = "对着当前顾客喷一下，加上常识改变。已经有常识改变的不会再加一次。\n把侵蚀性触手拖到瓶子上，或把瓶子拖到触手上，消耗 50 点淫力，当前次数 +1。\n次数已满或淫力不足则不能，价值不变。";

        static StoreClientInstance tradeMarkedVisit;
        static StoreClient tradeMarked;
        static bool tradeBusy;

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
                Debug.LogWarning("[苗床顾客侵蚀] “本源”费洛蒙收购加成失败: " + ex.Message);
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
                Debug.LogWarning("[苗床顾客侵蚀] “本源”费洛蒙出售加成失败: " + ex.Message);
            }
        }

        public static void ClearTrade()
        {
            if ((tradeMarked == null && tradeMarkedVisit == null) || tradeBusy)
            {
                return;
            }

            tradeMarkedVisit = null;
            tradeMarked = null;
            tradeBusy = true;
            try
            {
                StripTradeCounters();
                VisitClient(StripTrade);
                RefreshTrade();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] “本源”费洛蒙清除失败: " + ex.Message);
            }
            finally
            {
                tradeBusy = false;
            }
        }

        public static void ClearItem(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            try
            {
                StripTrade(item);
            }
            catch
            {
            }
        }

        static void GrantTrade()
        {
            StoreClientInstance visit = CurrentVisit();
            StoreClient client = visit == null ? null : visit.GetClientBlueprint();
            if (visit == null || client == null)
            {
                return;
            }

            tradeMarkedVisit = visit;
            tradeMarked = client;
            RefreshTrade();
            VisitClient(OnTradeClient);
        }

        static bool TradeActive()
        {
            StoreClientInstance visit = CurrentVisit();
            StoreClient client = visit == null ? null : visit.GetClientBlueprint();
            return visit != null
                && client != null
                && ReferenceEquals(visit, tradeMarkedVisit)
                && ReferenceEquals(client, tradeMarked);
        }

        static void AdoptBrewAge(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            // 价值修正为 0。催陈器走 AgableHelper.OnAge，否则每天会改 unitValue。
            AgableHelper.InitAgable(item, 0);
            int previous = Tag(item, AgeTag);
            if (previous > AgableHelper.GetAge(item))
            {
                item.ModifyTag(AgableHelper.AGE_INT, state => state.Enable().SetInt(previous));
            }

            if (item.identifier == TouchId || ReadyToConvert(item))
            {
                BecomeTouch(item);
            }
        }

        public static void PrepareBrewAge(GameItem item)
        {
            if (item == null || item.identifier != Id)
            {
                return;
            }

            AgableHelper.InitAgable(item, 0);
        }

        static bool ReadyToConvert(GameItem item)
        {
            return item != null && item.identifier == Id && (item.IsTag(TouchTag) || AgableHelper.GetAge(item) >= TouchDays || Tag(item, AgeTag) >= TouchDays);
        }

        // 催陈器在 onCycleEnd 里按 GetAgingDays 额外调用 OnAgeWine，那几次不记成“每晚已加过”。
        // OnGoingSleepLate 仍给每瓶加 1 天。店里遍历已经加过这 1 天的，用 BREW_NIGHT 跳过，避免每晚加两次。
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
                        AgeOneNight(owned[i], today);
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
                    AgeOneNight(nightly[i], today);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 费洛蒙熟成失败: " + ex.Message);
            }
        }

        static void AgeOneNight(GameItem item, int today)
        {
            if (item == null || item.identifier != Id || !GeneralHelper.IsItemOwned(item))
            {
                return;
            }

            if (item.IsTag(BrewNightTag) && Tag(item, BrewNightTag) == today)
            {
                if (ReadyToConvert(item))
                {
                    BecomeTouch(item);
                }

                return;
            }

            PrepareBrewAge(item);
            AgableHelper.OnAge(item);
            MarkBrewNight(item);
            if (ReadyToConvert(item))
            {
                BecomeTouch(item);
            }
        }

        static void MarkBrewNight(GameItem item)
        {
            int today = ItemLife.Today();
            if (item == null || today < 0)
            {
                return;
            }

            item.ModifyTag(BrewNightTag, state => state.Enable().SetInt(today));
        }

        static void BrewCycle(GameItem item, GameInventory inventory, SlotMarker slot)
        {
            if (item == null || item.identifier != Id)
            {
                return;
            }

            WineHelper.OnAgeWine(item);
            MarkBrewNight(item);
        }

        static bool IsTouch(GameItem item)
        {
            return item != null && item.identifier == TouchId;
        }

        static void BecomeTouch(GameItem item)
        {
            if (item == null || (item.identifier != Id && item.identifier != TouchId))
            {
                return;
            }

            int current = Uses(item, UseCountHelper.CURRENT_USE_COUNT_INT);
            int max = Uses(item, UseCountHelper.MAX_USE_COUNT_INT);
            item.identifier = TouchId;
            item.ModifyTag(TouchTag, state => state.Enable());
            item.name = Loc.Text("touch_name", TouchName);
            item.flavorText = Loc.Text("touch_flavor", TouchFlavor);
            item.shortDescription = Loc.Text("touch_description", TouchDescription);
            ApplyTouchIcon(item);
            ContrabandHelper.InitContrabandItem(item, TouchContrabandLevel);
            if (item.unitBaseValue > 0)
            {
                item.unitBaseValue = TouchValue;
                item.unitValue = TouchValue;
            }

            int maxNow = Uses(item, UseCountHelper.MAX_USE_COUNT_INT);
            if (max > 0 && maxNow <= 0)
            {
                UseCountHelper.ModMaxUseCount(item, max);
            }

            if (current > 0 && Uses(item, UseCountHelper.CURRENT_USE_COUNT_INT) != current)
            {
                UseCountHelper.SetCurrentUseCount(item, current);
            }
        }

        static int Tag(GameItem item, string tag)
        {
            if (item == null || !item.IsTag(tag))
            {
                return 0;
            }

            return item.GetTagReadonly(tag).GetInt();
        }

        static ItemFeature MakeTrade(string id, int percent)
        {
            ItemFeature.FeatureType type = percent < 0
                ? ItemFeature.FeatureType.TemporaryBuying
                : ItemFeature.FeatureType.TemporarySelling;
            ItemFeature feature = new ItemFeature(type);
            feature.identifier = id;
            feature.category = id;
            feature.valueStage = (ItemFeature.ValueStage)1;
            string label = Loc.Text("pheromone_name", OriginName);
            feature.SetPublicDisplay(label);
            feature.SetActualDisplay(label);
            feature.isFeatureMatch = true;
            feature.SetPreExposedValueMod(percent, true);
            return feature;
        }

        static void StripTrade(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            item.RemoveFeatureByCategory(TradeBuyId);
            item.RemoveFeatureByCategory(TradeSellId);
        }

        static void StripTradeCounters()
        {
            EmporiumEntry entry = EmporiumEntry.Instance;
            if (entry == null)
            {
                return;
            }

            StripTradeInventory(entry.frontInvinvElement);
            StripTradeInventory(entry.backInvinvElement);
        }

        static void StripTradeInventory(GameInventory inventory)
        {
            if (inventory == null || inventory.childItems == null)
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
                StripTrade(copy[i]);
            }
        }

        static void RefreshTrade()
        {
            if (PlayerStore.Instance != null)
            {
                PlayerStore.Instance.RefreshCounterItem();
            }
        }

        static StoreClientInstance CurrentVisit()
        {
            PlayerStore store = PlayerStore.Instance;
            return store == null ? null : store.currentClientInstance;
        }

        static StoreClient CurrentClient()
        {
            StoreClientInstance visit = CurrentVisit();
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

    [HarmonyPatch(typeof(CorruptTentacle), nameof(CorruptTentacle.Create))]
    [HarmonyPriority(Priority.Last)]
    static class OriginPheromoneTentaclePatch
    {
        static void Postfix(GameItem __result)
        {
            OriginPheromone.AttachTentacle(__result);
        }
    }

    // 催陈器的格子和周期都问 MachineWineRack.CanAgeWine。原方法只认发酵完成的酒瓶。
    [HarmonyPatch(typeof(MachineWineRack), nameof(MachineWineRack.CanAgeWine))]
    static class OriginPheromoneAgeWellPatch
    {
        static void Postfix(GameItem wine, ref bool __result)
        {
            if (wine != null && wine.identifier == OriginPheromone.Id)
            {
                __result = true;
            }
        }
    }

    // 催陈器每个催陈日调用 WineHelper.OnAgeWine，里面再调用 AgableHelper.OnAge，天数写在 AGE_INT。
    [HarmonyPatch(typeof(WineHelper), nameof(WineHelper.OnAgeWine))]
    static class OriginPheromoneBrewAgePatch
    {
        static bool Prefix(GameItem item)
        {
            if (item != null && item.identifier == OriginPheromone.TouchId)
            {
                return false;
            }

            OriginPheromone.PrepareBrewAge(item);
            return true;
        }
    }

    // 原版费洛蒙香水因 UseCountHelper(transferable: true) 挂了同类限定 mayThisTargetItemFunc，
    // 直接拖到侵蚀性触手上时需放行目标判定，才能正常触发 CorruptTentacle.onItemTargetThisFunc -> TryCorrupt。
    [HarmonyPatch(typeof(GameItem), nameof(GameItem.MayTarget), new[] { typeof(GameItem) })]
    static class OriginPheromoneMayTargetPatch
    {
        static void Postfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (!__result && OriginPheromone.CanVanillaPerfumeTargetTentacle(__instance, targetItem, true))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(GameItem), nameof(GameItem.CanTarget), new[] { typeof(GameItem) })]
    static class OriginPheromoneCanTargetPatch
    {
        static void Postfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (!__result && OriginPheromone.CanVanillaPerfumeTargetTentacle(__instance, targetItem, false))
            {
                __result = true;
            }
        }
    }

    // 淫力不足时把侵蚀性触手拖到原版费洛蒙香水上，借助不兼容拖拽提示路径显示红字淫力不足说明。
    [HarmonyPatch(typeof(MachineDnaManipulator), nameof(MachineDnaManipulator.GetIncompatibleDragTarget))]
    static class OriginPheromoneUnderchargedDragPatch
    {
        static void Postfix(GameItem dragged, GameItem hoveredItem, ref string reason, ref GameItem __result)
        {
            if (__result == null && OriginPheromone.TryGetUnderchargedPerfumeTarget(dragged, hoveredItem, out string customReason))
            {
                reason = customReason;
                __result = hoveredItem;
            }
        }
    }

    [HarmonyPatch(typeof(MachineDnaManipulator), nameof(MachineDnaManipulator.CreateIncompatibleDragTooltip))]
    static class OriginPheromoneUnderchargedTooltipPatch
    {
        static bool Prefix(RichTextBuilder builder, GameItem dragged, GameItem machine, string reason, ref RichText __result)
        {
            return OriginPheromone.TryBuildUnderchargedPerfumeTooltip(builder, dragged, machine, reason, ref __result);
        }
    }
}
