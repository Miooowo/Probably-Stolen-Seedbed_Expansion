using System;
using System.Collections.Generic;
using HarmonyLib;
using MidnightPawn.Api;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    [HarmonyPatch(typeof(CorruptTentacle), "IsCorruptible")]
    [HarmonyPriority(Priority.First)]
    static class AllowGuestCorruptPatch
    {
        static bool Prefix(GameItem it, ref bool __result)
        {
            if (!GuestCorrupt.IsCurrentGuest(it))
            {
                return true;
            }

            __result = !it.IsTag("ALREADY_CAPTURED")
                && GuestCorrupt.GetErosionBlockReason() == GuestErosionBlockReason.None;
            return false;
        }
    }

    [HarmonyPatch(typeof(CorruptTentacle), "TryCorrupt")]
    static class FleeAfterSuccessPatch
    {
        static bool Prefix(GameItem tentacle, GameItem target, ref bool __result)
        {
            if (GuestCorrupt.IsCurrentGuest(target))
            {
                GuestErosionBlockReason blockReason = GuestCorrupt.GetErosionBlockReason();
                if (blockReason != GuestErosionBlockReason.None)
                {
                    GuestCorrupt.ClearPending();
                    ErosionBanner.Show(GuestCorrupt.BlockMessage(blockReason));
                    __result = false;
                    return false;
                }

                int charge = tentacle == null ? 0 : CorruptTentacle.GetCharge(tentacle);
                if (!GuestChance.CanCorrupt(charge))
                {
                    GuestCorrupt.ClearPending();
                    ErosionBanner.Show(Loc.Text(
                        "erosion_need_lust",
                        "淫力不足（{0} / 100），需要淫力满 100 才能侵蚀。",
                        charge));
                    __result = false;
                    return false;
                }
            }

            GuestCorrupt.NoteTentacle(tentacle);
            return true;
        }

        static void Postfix(GameItem tentacle, bool __result)
        {
            if (__result && TentacleEvolution.IsTentacle(tentacle))
            {
                TentacleEvolution.OnCorruptSuccess(tentacle);
            }

            GuestCorrupt.FinishDelivery(tentacle, __result);
            if (__result && TentacleEvolution.IsTentacle(tentacle))
            {
                CorruptTentacle.RefreshTooltip(tentacle);
            }

            GuestCorrupt.ClearTentacleNote();
        }
    }

    [HarmonyPatch(typeof(GameItem), nameof(GameItem.TryFindOneValidInventorySlot))]
    static class PreventUnderchargedGuestInsertPatch
    {
        static bool Prefix(GameItem __instance, GameItem item, ref SlotMarker __result)
        {
            if (__instance == null || !TentacleEvolution.IsTentacle(__instance) || !GuestCorrupt.IsCurrentGuest(item))
            {
                return true;
            }

            if (item.IsTag("ALREADY_CAPTURED")
                || GuestCorrupt.GetErosionBlockReason() != GuestErosionBlockReason.None
                || !GuestChance.CanCorrupt(CorruptTentacle.GetCharge(__instance)))
            {
                __result = null;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(SecData), "GetCrimeString")]
    static class CrimeNamePatch
    {
        static void Postfix(string crimeID, ref string __result)
        {
            if (crimeID == GuestCrime.Id)
            {
                __result = "猥亵消费者";
            }
        }
    }

    [HarmonyPatch(typeof(Toast), "Show")]
    static class RewriteNoticePatch
    {
        static bool Prefix(string text)
        {
            return !GuestCorrupt.HideTentaclePopup(text);
        }
    }

    [HarmonyPatch(typeof(ItemDelivery), "TryDeliver")]
    static class BroodDeliveryPatch
    {
        static bool Prefix(GameItem it, ref string __result)
        {
            if (!GuestCorrupt.TryClaimBrood(it, out string where))
            {
                return true;
            }

            __result = where;
            return false;
        }
    }

    [HarmonyPatch(typeof(GameItem), nameof(GameItem.OnAddedToClientArea))]
    static class CommonSenseClientPatch
    {
        static void Postfix(GameItem __instance)
        {
            CommonSense.OnClient(__instance);
            OriginPheromone.OnTradeClient(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItem), nameof(GameItem.OnAddedToWeightedArea))]
    static class CommonSenseWeightedPatch
    {
        static void Postfix(GameItem __instance)
        {
            CommonSense.OnWeighted(__instance);
            OriginPheromone.OnTradeWeighted(__instance);
        }
    }

    [HarmonyPatch(typeof(ModSourceHelper), nameof(ModSourceHelper.CreateTooltip))]
    static class ChanceTooltipPatch
    {
        static void Postfix(RichTextBuilder builder, GameItem item)
        {
            GuestCorrupt.WriteChance(builder, item);
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.DismissCurrentClient))]
    static class CommonSenseDismissPatch
    {
        static void Postfix()
        {
            CommonSense.End();
            OriginPheromone.ClearTrade();
        }
    }

    [HarmonyPatch(typeof(DialogUIManager), nameof(DialogUIManager.CurrentClientLeave))]
    static class CommonSenseLeavePatch
    {
        static void Postfix()
        {
            CommonSense.End();
            OriginPheromone.ClearTrade();
        }
    }

    [HarmonyPatch(typeof(DialoguePhoneUIManager), nameof(DialoguePhoneUIManager.CurrentClientLeave))]
    static class CommonSensePhoneLeavePatch
    {
        static void Postfix()
        {
            CommonSense.End();
            OriginPheromone.ClearTrade();
        }
    }

    [HarmonyPatch(typeof(StoreUIManager), nameof(StoreUIManager.HideClient))]
    static class CommonSenseHideClientPatch
    {
        static void Postfix()
        {
            CommonSense.End();
            OriginPheromone.ClearTrade();
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.GetNextClient))]
    static class CommonSenseNextClientPatch
    {
        static void Prefix()
        {
            CommonSense.End();
            OriginPheromone.ClearTrade();
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.EndNight))]
    static class CommonSenseEndNightPatch
    {
        static void Prefix()
        {
            CommonSense.End();
            OriginPheromone.ClearTrade();
        }
    }

    [HarmonyPatch(typeof(MapUIManager), nameof(MapUIManager.DeactivateClientOutsideStore))]
    static class CommonSenseOutsideStoreClosePatch
    {
        static void Postfix()
        {
            CommonSense.End();
            OriginPheromone.ClearTrade();
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.RemovedItemToClientArea))]
    static class CommonSenseRemoveClientItemPatch
    {
        static void Postfix(GameItem gameItem)
        {
            CommonSense.ClearItem(gameItem);
            OriginPheromone.ClearItem(gameItem);
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.RemovedItemToWeightedArea))]
    static class CommonSenseRemoveWeightedItemPatch
    {
        static void Postfix(GameItem gameItem)
        {
            CommonSense.ClearItem(gameItem);
            OriginPheromone.ClearItem(gameItem);
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.BuyItem))]
    static class CommonSenseBuyItemPatch
    {
        static void Postfix(GameItem item)
        {
            CommonSense.ClearItem(item);
            OriginPheromone.ClearItem(item);
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.SellItem))]
    static class CommonSenseSellItemPatch
    {
        static void Postfix(GameItem item)
        {
            CommonSense.ClearItem(item);
            OriginPheromone.ClearItem(item);
        }
    }

    [HarmonyPatch(typeof(DialogUIManager), nameof(DialogUIManager.EndConversation))]
    static class CommonSenseDialogEndPatch
    {
        static void Postfix()
        {
            CommonSense.OnConversationEnded();
        }
    }

    [HarmonyPatch(typeof(DialogUIManager), "OnCurrentTextDisplayed")]
    static class CommonSenseTrackEndActionPatch
    {
        static void Prefix(DialogUIManager __instance)
        {
            if (__instance != null)
            {
                CommonSense.TrackEndAction(__instance.currentDialog);
            }
        }
    }

    [HarmonyPatch(typeof(Dialogue), nameof(Dialogue.ExecuteEndAction))]
    static class CommonSenseCompleteEndActionPatch
    {
        static void Postfix(Dialogue __instance)
        {
            CommonSense.CompleteEndAction(__instance);
        }
    }

    [HarmonyPatch(typeof(StoreUIManager), "Update")]
    static class CommonSenseSpeechTickPatch
    {
        static void Postfix()
        {
            CommonSense.TickPendingSpeech();
        }
    }

    [HarmonyPatch(typeof(TentacleBody), "BuildWindow")]
    [HarmonyPriority(Priority.Last)]
    static class TentacleBodyBuildWindowPatch
    {
        static void Postfix(List<GameGridInventory> grids)
        {
            ElectronicMaiden.AllowOutputGrids(grids);
        }
    }

    [HarmonyPatch(typeof(TentacleBody), "NightlyTick")]
    [HarmonyPriority(Priority.Last)]
    static class ElectronicMaidenSettlePatch
    {
        static void Postfix(GameGridInventory input, GameGridInventory output)
        {
            if (input == null || output == null || input.childItems == null)
            {
                return;
            }

            var children = input.childItems;
            for (int i = 0; i < children.Count; i++)
            {
                GameItem maiden = children[i];
                if (maiden != null)
                {
                    ElectronicMaiden.Settle(maiden, output);
                }
            }
        }
    }

    [HarmonyPatch(typeof(MachineHelper), nameof(MachineHelper.OnLoad))]
    static class ElectronicMaidenLoadPatch
    {
        static void Postfix(GameItem machine)
        {
            ElectronicMaiden.OnLoad(machine);
        }
    }

    static class DragBanner
    {
        public static bool Prefix(GameItem sourceItem, GameItem targetItem, bool canInsert, RichTextBuilder customBuilder, ref RichText __result, bool insert)
        {
            if (!GuestCorrupt.TryDragGuest(sourceItem, targetItem, out GameItem guest))
            {
                return OriginPheromone.TryBuildPerfumeDragBanner(sourceItem, targetItem, canInsert, customBuilder, ref __result, insert);
            }

            if (customBuilder == null)
            {
                customBuilder = new RichTextBuilder(60);
            }

            customBuilder.Clear();
            string dragged = sourceItem.GetDisplayName(true);
            string onto = targetItem.GetDisplayName(true);
            GameItem tentacle = targetItem != null && TentacleEvolution.IsTentacle(targetItem) ? targetItem : sourceItem;
            int charge = tentacle == null ? 0 : CorruptTentacle.GetCharge(tentacle);
            bool captured = guest.IsTag("ALREADY_CAPTURED");
            GuestErosionBlockReason blockReason = GuestCorrupt.GetErosionBlockReason();
            bool enoughLust = GuestChance.CanCorrupt(charge);
            bool allowed = canInsert && !captured && blockReason == GuestErosionBlockReason.None && enoughLust;

            if (allowed)
            {
                if (!insert && TooltipUseHelper.HasUseTooltip(sourceItem, targetItem))
                {
                    TooltipUseHelper.HandleUseTooltip(sourceItem, targetItem, customBuilder);
                }
                else
                {
                    string key = insert ? "mech_drag_insert_into" : "mech_drag_use_on";
                    customBuilder.Add(
                        LocHelper.GetLocalizedMechanic(key, dragged, "<u>" + onto + "</u>"),
                        RenderHandler.ColorPalette.LightGreen);
                }
            }
            else
            {
                string key = insert ? "mech_drag_cant_insert" : "mech_drag_cant_use_on";
                customBuilder.Add(
                    LocHelper.GetLocalizedMechanic(key, dragged, onto),
                    RenderHandler.ColorPalette.Red);
            }

            if (!captured)
            {
                // 禁止原因、成功率或淫力不足提示另起一行。AddLine 的换行要等下一次写入才进文本，横幅在这里就 Build，所以先断行。
                customBuilder.NextLine();
                if (blockReason != GuestErosionBlockReason.None)
                {
                    customBuilder.AddLine(
                        GuestCorrupt.BlockHint(blockReason),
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
                else if (enoughLust)
                {
                    GuestCorrupt.WriteChance(customBuilder, guest, tentacle, false);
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
            }

            __result = customBuilder.Build();
            return false;
        }
    }

    [HarmonyPatch(typeof(MachineDnaManipulator), nameof(MachineDnaManipulator.GetIncompatibleDragTarget))]
    static class BlockedGuestDragPatch
    {
        static void Postfix(GameItem dragged, GameItem hoveredItem, ref string reason, ref GameItem __result)
        {
            if (__result == null && GuestCorrupt.TryGetBlockedGuestDragTarget(dragged, hoveredItem, out string customReason))
            {
                reason = customReason;
                __result = hoveredItem;
            }
        }
    }

    [HarmonyPatch(typeof(MachineDnaManipulator), nameof(MachineDnaManipulator.CreateIncompatibleDragTooltip))]
    static class BlockedGuestTooltipPatch
    {
        static bool Prefix(RichTextBuilder builder, GameItem dragged, GameItem machine, string reason, ref RichText __result)
        {
            return GuestCorrupt.TryBuildBlockedGuestDragTooltip(builder, dragged, machine, reason, ref __result);
        }
    }

    [HarmonyPatch(typeof(RichTextGenerator), nameof(RichTextGenerator.InsertItemInOtherItem))]
    static class DragInsertChancePatch
    {
        static bool Prefix(GameItem sourceItem, GameItem targetItem, bool canInsert, RichTextBuilder customBuilder, ref RichText __result)
        {
            return DragBanner.Prefix(sourceItem, targetItem, canInsert, customBuilder, ref __result, true);
        }
    }

    [HarmonyPatch(typeof(RichTextGenerator), nameof(RichTextGenerator.UseItemOnOtherItem))]
    static class DragChancePatch
    {
        static bool Prefix(GameItem sourceItem, GameItem targetItem, bool canInsert, RichTextBuilder customBuilder, ref RichText __result)
        {
            return DragBanner.Prefix(sourceItem, targetItem, canInsert, customBuilder, ref __result, false);
        }
    }

    [HarmonyPatch(typeof(ModuleHelper), "CanElectronicPartTarget")]
    static class ElectronicFeedPatch
    {
        static bool Prefix(GameItem electronicPart, GameItem target, ref bool __result)
        {
            if (target == null || !target.IsTag(ElectronicMaiden.Marker))
            {
                return true;
            }

            __result = ElectronicMaiden.CanFeed(electronicPart, target);
            return false;
        }
    }

    [HarmonyPatch(typeof(CorruptTentacle), nameof(CorruptTentacle.GetCharge))]
    static class ChargeReadPatch
    {
        static bool Prefix(GameItem it, ref int __result)
        {
            if (it == null)
            {
                __result = 0;
                return false;
            }

            int raw = ItemFactory.GetInt(it, "TENTACLE_CHARGE");
            __result = TentacleEvolution.ClampCharge(it, raw);
            return false;
        }
    }

    [HarmonyPatch(typeof(CorruptTentacle), nameof(CorruptTentacle.SetCharge))]
    static class ChargeWritePatch
    {
        static bool Prefix(GameItem it, int v)
        {
            if (it != null)
            {
                ItemFactory.SetInt(it, "TENTACLE_CHARGE", TentacleEvolution.ClampCharge(it, v));
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(TentacleApi), nameof(TentacleApi.AddCharge))]
    static class ChargeAddPatch
    {
        static bool Prefix(GameItem tentacle, int v)
        {
            if (tentacle == null)
            {
                return false;
            }

            int next = TentacleEvolution.ClampCharge(tentacle, CorruptTentacle.GetCharge(tentacle) + v);
            CorruptTentacle.SetCharge(tentacle, next);
            return false;
        }
    }

    [HarmonyPatch(typeof(CorruptTentacle), nameof(CorruptTentacle.DailyRecharge))]
    static class ChargeDailyPatch
    {
        static bool Prefix()
        {
            try
            {
                ItemLife.Prune(CorruptTentacle.Instances);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 清理触手失败: " + ex.Message);
            }

            GameItem[] list;
            try
            {
                list = CorruptTentacle.Instances.ToArray();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 读取触手失败: " + ex.Message);
                return false;
            }

            foreach (GameItem tentacle in list)
            {
                if (tentacle == null)
                {
                    continue;
                }

                try
                {
                    int charge = CorruptTentacle.GetCharge(tentacle);
                    int gain = TentacleLustRules.RechargeGain(charge, CorruptTentacle.DAILY_RECHARGE, TentacleEvolution.GetCount(tentacle));
                    if (gain > 0)
                    {
                        CorruptTentacle.SetCharge(tentacle, charge + gain);
                        CorruptTentacle.RefreshTooltip(tentacle);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 每日淫力失败: " + ex.Message);
                }
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(CorruptTentacle), nameof(CorruptTentacle.OnSemenUsed))]
    static class ChargeSemenPatch
    {
        static int frame = -1;
        static readonly HashSet<GameItem> used = new HashSet<GameItem>();

        static bool Prefix(GameItem tentacle, GameItem semen, ref bool __result)
        {
            if (tentacle == null || !TentacleEvolution.IsTentacle(tentacle))
            {
                __result = false;
                return false;
            }

            int now = Time.frameCount;
            if (now != frame)
            {
                frame = now;
                used.Clear();
            }

            if (semen != null && !used.Add(semen))
            {
                __result = false;
                return false;
            }

            try
            {
                int charge = CorruptTentacle.GetCharge(tentacle);
                int max = TentacleEvolution.MaxCharge(tentacle);
                int gain = TentacleLustRules.RechargeGain(charge, CorruptTentacle.SEMEN_CHARGE, TentacleEvolution.GetCount(tentacle));
                if (gain <= 0)
                {
                    Toast.Show(Loc.Text("tentacle_charge_full", "侵蚀性触手已经饱满勃起，快控制去侵蚀物品。"));
                    __result = false;
                    return false;
                }

                CorruptTentacle.SetCharge(tentacle, charge + gain);
                CorruptTentacle.RefreshTooltip(tentacle);
                int after = CorruptTentacle.GetCharge(tentacle);
                Toast.Show(Loc.Text(
                    "tentacle_semen_absorbed",
                    "在苗床的子宫中呆了一晚上，并且混合了淫水的触手精液充满了淫力，被侵蚀性触手重新吸收，淫力 +{0}（{1}/{2}）",
                    gain,
                    after,
                    max));
                __result = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 精液充能失败: " + ex.Message);
                __result = false;
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(CorruptTentacle), nameof(CorruptTentacle.OnMilkUsed))]
    static class ChargeMilkPatch
    {
        static int frame = -1;
        static readonly HashSet<GameItem> used = new HashSet<GameItem>();

        static bool Prefix(GameItem tentacle, GameItem milk, ref bool __result)
        {
            if (tentacle == null || !TentacleEvolution.IsTentacle(tentacle))
            {
                __result = false;
                return false;
            }

            int now = Time.frameCount;
            if (now != frame)
            {
                frame = now;
                used.Clear();
            }

            if (milk != null && !used.Add(milk))
            {
                __result = false;
                return false;
            }

            try
            {
                int charge = CorruptTentacle.GetCharge(tentacle);
                int max = TentacleEvolution.MaxCharge(tentacle);
                int gain = TentacleLustRules.RechargeGain(charge, CorruptTentacle.MilkCharge(milk), TentacleEvolution.GetCount(tentacle));
                if (gain <= 0)
                {
                    Toast.Show(Loc.Text("tentacle_charge_full", "侵蚀性触手已经饱满勃起，快控制去侵蚀物品。"));
                    __result = false;
                    return false;
                }

                CorruptTentacle.SetCharge(tentacle, charge + gain);
                CorruptTentacle.RefreshTooltip(tentacle);
                int after = CorruptTentacle.GetCharge(tentacle);
                Toast.Show(Loc.Text(
                    "tentacle_milk_absorbed",
                    "乳汁顺着触手渗进去，淫力 +{0}（{1}/{2}）",
                    gain,
                    after,
                    max));
                __result = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 乳汁充能失败: " + ex.Message);
                __result = false;
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(CorruptTentacle), "DoRecharge")]
    static class ChargeWindowRechargePatch
    {
        static bool Prefix(GameItem tentacle)
        {
            if (!TentacleEvolution.IsTentacle(tentacle))
            {
                return true;
            }

            string title = Loc.Text("tentacle_recharge_title", "充能");
            List<GameGridInventory> grids = CorruptTentacle.GridsOf(tentacle);
            if (grids == null || grids.Count <= 0)
            {
                Toast.Show(Loc.Text("tentacle_window_not_ready", "窗口还没准备好。"), title);
                return false;
            }

            GameGridInventory pending = grids[0];
            if (pending == null || pending.childItems == null)
            {
                Toast.Show(Loc.Text("tentacle_recharge_empty", "待侵蚀区是空的。"), title);
                return false;
            }

            int max = TentacleEvolution.MaxCharge(tentacle);
            int charge = CorruptTentacle.GetCharge(tentacle);
            if (charge >= max)
            {
                Toast.Show(Loc.Text("tentacle_recharge_full", "淫力已经满了。"), title);
                return false;
            }

            int gained = 0;
            int count = 0;
            GameItem[] items = pending.childItems.ToArray();
            for (int i = 0; i < items.Length; i++)
            {
                GameItem item = items[i];
                if (item == null)
                {
                    continue;
                }

                if (charge + gained >= max)
                {
                    break;
                }

                try
                {
                    int add = 0;
                    if (CorruptTentacle.IsSemenItem(item))
                    {
                        add = CorruptTentacle.SEMEN_CHARGE;
                    }
                    else if (CorruptTentacle.IsMilkItem(item))
                    {
                        add = CorruptTentacle.MilkCharge(item);
                    }
                    else
                    {
                        continue;
                    }

                    item.Destroy();
                    gained += add;
                    count++;
                }
                catch
                {
                }
            }

            if (gained <= 0)
            {
                Toast.Show(Loc.Text("tentacle_recharge_none", "待侵蚀区里没有能充能的东西。"), title);
                return false;
            }

            CorruptTentacle.SetCharge(tentacle, charge + gained);
            CorruptTentacle.RefreshTooltip(tentacle);
            int after = CorruptTentacle.GetCharge(tentacle);
            Toast.Show(Loc.Text(
                "tentacle_recharge_done",
                "吞下 {0} 份材料。\n淫力 {1} → {2} / {3}",
                count,
                charge,
                after,
                max), title);
            return false;
        }
    }

    [HarmonyPatch(typeof(CorruptTentacle), nameof(CorruptTentacle.RefreshTooltip))]
    static class TentacleDescriptionPatch
    {
        static bool Prefix(GameItem it)
        {
            if (!TentacleEvolution.IsTentacle(it))
            {
                return true;
            }

            TentacleEvolution.RefreshDescription(it);
            return false;
        }
    }

    [HarmonyPatch(typeof(MaidenTooltip), "OnTooltip")]
    static class TentacleTooltipPatch
    {
        static bool Prefix(RichTextBuilder builder, GameItem item)
        {
            if (!TentacleEvolution.IsTentacle(item))
            {
                return true;
            }

            TentacleEvolution.WriteTooltip(builder, item);
            return false;
        }
    }
}
