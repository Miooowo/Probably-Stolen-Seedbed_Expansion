using System;
using System.Collections.Generic;
using System.Reflection;
using MidnightPawn.Api;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    static class GuestCorrupt
    {
        static readonly string[] Tags =
        {
            "MAIDEN_FEMALE", "MAIDEN_LOWER", "MAIDEN_VIRGIN", "MAIDEN_ANAL_VIRGIN",
            "MAIDEN_VIRGIN_LOST", "MAIDEN_ANAL_VIRGIN_LOST", "MAIDEN_BIG_BREAST", "MAIDEN_YOUNG",
            "MAIDEN_DAUGHTER", "MAIDEN_OVULATING", "MAIDEN_PREGNANT", "MAIDEN_PREGNANT_DAYS",
            "MAIDEN_FORCE", "MAIDEN_INTEL", "MAIDEN_CHARM", "MAIDEN_NAME", "MAIDEN_IDENTITY", "MAIDEN_IDENTITY_KEY", "MAIDEN_AUGMENTED", "MAIDEN_SPRITE_SRC",
            "MAIDEN_FACTION", "MAIDEN_JOB", "MAIDEN_BODY", "MAIDEN_BREAST",
            "MAIDEN_AFFECTION", "MAIDEN_TRUST", "MAIDEN_HYPNOSIS", "MAIDEN_BRAND",
            "MAIDEN_INTERACT_CUR", "MAIDEN_INTERACT_MAX", "TRAIN_VALUE",
            "ORAL_COUNT", "SEX_COUNT", "ANAL_COUNT", "LACTATION_LV",
            "FACTION_LOWER_LEVEL", "FACTION_UPPER_LEVEL", "FACTION_SECURITY",
            "FACTION_BLACK_MARKET", "FACTION_REVOLUTION", "FACTION_CARTEL", "FACTION_CHURCH", "FACTION_TOURIST",
            "CONTRABAND_ITEM_TAG", "CONTRABAND_LEVEL", "STOLEN_TAG", "NOT_FOR_RESALE", "IMPORTANT_TAG"
        };

        const string BlockedGuestDragReason = "seedbed_guest_erosion_blocked";

        static bool registered;
        static bool pendingSuccess;
        static string pendingText;
        static string pendingFailText;
        static string pendingFaction;
        static GameItem pendingMaiden;
        static GameItem pendingTentacle;
        static bool pendingListed;
        static int realCharge = -1;
        static int chanceFrame = -1;
        static GameItem chanceItem;
        static RichTextBuilder chanceBuilder;

        static void WriteTooltip(RichTextBuilder builder, GameItem item)
        {
            WriteChance(builder, item);
        }

        public static void Register()
        {
            if (registered)
            {
                return;
            }

            TentacleApi.RegisterCorruptible(ModEntry.ModId, IsCurrentGuest, Convert);
            ModHook.OnWakingUpLate += BroodSync.OnMorningSync;
            ModHook.OnCreateTooltipLate += WriteTooltip;
            registered = true;
        }

        public static void Unregister()
        {
            if (!registered)
            {
                return;
            }

            TentacleApi.UnregisterCorruptible(ModEntry.ModId);
            ModHook.OnWakingUpLate -= BroodSync.OnMorningSync;
            ModHook.OnCreateTooltipLate -= WriteTooltip;
            registered = false;
        }

        public static void WriteChance(RichTextBuilder builder, GameItem item, GameItem tentacle = null, bool once = true)
        {
            if (builder == null || item == null)
            {
                return;
            }

            bool guest = IsCurrentGuest(item);
            if (!guest && !item.IsTag("MAIDEN_FEMALE"))
            {
                return;
            }

            // 防重复：同一帧内同一物品只追加一次。主游戏里 GameItemElement.GetTooltip / GetTooltipAdvanced
            // 都会调用 ModSourceHelper.CreateTooltip，会走两条路径各写一次，导致重复行。
            // 拖拽横幅会先清空再重写，不能沿用这次去重。
            if (once && chanceItem == item && chanceBuilder == builder && chanceFrame == Time.frameCount)
            {
                return;
            }

            chanceItem = item;
            chanceBuilder = builder;
            chanceFrame = Time.frameCount;

            if (guest)
            {
                WriteGuestChance(builder, item, tentacle);
                FamiliarBody.WriteGuestTooltip(builder, item);
                NonProsecution.WriteGuestTooltip(builder, item);
            }
            else
            {
                WriteMaidenNote(builder, item);
            }
        }

        static void WriteGuestChance(RichTextBuilder builder, GameItem item, GameItem tentacle)
        {
            try
            {
                GuestErosionBlockReason blockReason = GetErosionBlockReason();
                if (blockReason != GuestErosionBlockReason.None)
                {
                    builder.AddLine(
                        BlockHint(blockReason),
                        true,
                        RenderHandler.ColorPalette.Red,
                        true,
                        false,
                        false,
                        false,
                        (RenderHandler.ColorPalette)(-1),
                        (RenderHandler.ColorPalette)(-1),
                        (RenderHandler.ColorPalette)(-1));
                    return;
                }

                int charge = tentacle == null ? -1 : CorruptTentacle.GetCharge(tentacle);
                int chance = GuestChance.Of(
                    FactionReputation.Get(TentacleApi.GetFaction(item)),
                    TentacleApi.GetAffection(item),
                    HealthData.GetLuck(),
                    SemenFed(),
                    TentacleApi.GetTrust(item),
                    charge);
                builder.AddLine(
                    Loc.Text("erosion_chance", "侵蚀成功率 {0}", GuestChance.Format(chance)),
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
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 显示成功率失败: " + ex.Message);
            }
        }

        static void WriteMaidenNote(RichTextBuilder builder, GameItem item)
        {
            try
            {
                // 只对「从顾客抓来的苗床」标注（有身份 key 的才算；女儿等没有）。
                string key = ItemFactory.GetStr(item, "MAIDEN_IDENTITY_KEY");
                if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(item.name))
                {
                    builder.AddLine(
                        Loc.Text("maiden_customer", "顾客：{0}", item.name),
                        true,
                        RenderHandler.ColorPalette.LightCyan,
                        true,
                        false,
                        false,
                        false,
                        (RenderHandler.ColorPalette)(-1),
                        (RenderHandler.ColorPalette)(-1),
                        (RenderHandler.ColorPalette)(-1));
                }

                // 电子苗床的喂养进度（保持 5/5 显示，不隐藏）。
                JacksonTrade.WriteNote(builder, item);
                SeedbedRepOverflow.WriteNote(builder, item);
                NonProsecution.WriteNote(builder, item);
                if (item.IsTag(ElectronicMaiden.Marker))
                {
                    builder.AddLine(
                        Loc.Text("electronic_parts", "电子零件 {0}/{1}", ElectronicMaiden.PartsOf(item), MaidenOutput.PartsThreshold),
                        true,
                        RenderHandler.ColorPalette.LightOrange,
                        false,
                        false,
                        false,
                        false,
                        (RenderHandler.ColorPalette)(-1),
                        (RenderHandler.ColorPalette)(-1),
                        (RenderHandler.ColorPalette)(-1));
                    builder.AddLine(
                        Loc.Text("neural_cores", "神经核心 {0}/{1}", ElectronicMaiden.CoresOf(item), MaidenOutput.CoresThreshold),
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
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 显示苗床备注失败: " + ex.Message);
            }
        }

        public static bool TryDragGuest(GameItem source, GameItem target, out GameItem guest)
        {
            guest = null;
            GameItem maiden = null;
            if (IsCorruptTentacle(target) && source != null && TentacleApi.IsMaiden(source))
            {
                maiden = source;
            }
            else if (IsCorruptTentacle(source) && target != null && TentacleApi.IsMaiden(target))
            {
                maiden = target;
            }

            if (maiden == null)
            {
                return false;
            }

            if (IsCurrentGuest(maiden))
            {
                guest = maiden;
                return true;
            }

            GameItem current = CurrentGuest();
            if (current == null || !TentacleApi.IsMaiden(current) || !SameGuest(maiden, current))
            {
                return false;
            }

            guest = current;
            return true;
        }

        static bool IsCorruptTentacle(GameItem item)
        {
            return item != null && item.identifier == "corrupt_tentacle";
        }

        static bool SameGuest(GameItem item, GameItem current)
        {
            if (ReferenceEquals(item, current))
            {
                return true;
            }

            if (item.uniqueId != 0 && item.uniqueId == current.uniqueId)
            {
                return true;
            }

            string name = TentacleApi.GetName(item);
            return !string.IsNullOrEmpty(name) && name == TentacleApi.GetName(current);
        }

        public static bool IsCurrentGuest(GameItem item)
        {
            if (item == null || !TentacleApi.IsMaiden(item))
            {
                return false;
            }

            GameItem guest = CurrentGuest();
            if (guest == null)
            {
                return false;
            }

            if (ReferenceEquals(item, guest))
            {
                return true;
            }

            return item.uniqueId != 0 && item.uniqueId == guest.uniqueId;
        }

        public static GuestErosionBlockReason GetErosionBlockReason()
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                StoreClientInstance visit = store == null ? null : store.currentClientInstance;
                StoreClient client = visit == null ? null : visit.GetClientBlueprint();
                StoreUIManager storeUi = StoreUIManager.Instance;
                DialogUIManager dialogUi = DialogUIManager.Instance;
                bool hasActiveChoiceBubbles = HasActiveChoiceBubbles(dialogUi);
                bool currentDialogHasChoices = dialogUi != null
                    && dialogUi.currentDialog != null
                    && dialogUi.currentDialog.choices != null
                    && dialogUi.currentDialog.choices.Count > 0;
                return GuestErosionRules.Evaluate(
                    client != null,
                    client == null ? 0 : (int)client.clientIntent,
                    client != null && client.dismissable,
                    store != null && store.isClientArrived,
                    store != null && store.isClientBeingArrested,
                    store != null && store.isHandlingShootout,
                    storeUi != null && storeUi.isShot,
                    hasActiveChoiceBubbles,
                    currentDialogHasChoices,
                    dialogUi != null && dialogUi.HasPausedConversation,
                    dialogUi != null && dialogUi.isSecMonologuePlaying,
                    CommonSense.HasPendingEndAction());
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 检查访客侵蚀状态失败: " + ex.Message);
                return GuestErosionBlockReason.None;
            }
        }

        public static bool CanFleeCurrentClient()
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                StoreClientInstance visit = store == null ? null : store.currentClientInstance;
                StoreClient client = visit == null ? null : visit.GetClientBlueprint();
                DialogUIManager dialogUi = DialogUIManager.Instance;
                bool hasActiveChoiceBubbles = HasActiveChoiceBubbles(dialogUi);
                bool currentDialogHasChoices = dialogUi != null
                    && dialogUi.currentDialog != null
                    && dialogUi.currentDialog.choices != null
                    && dialogUi.currentDialog.choices.Count > 0;
                return GuestErosionRules.CanFleeOnFailure(
                    client != null,
                    client == null ? 0 : (int)client.clientIntent,
                    client != null && client.dismissable,
                    hasActiveChoiceBubbles,
                    currentDialogHasChoices,
                    dialogUi != null && dialogUi.HasPausedConversation,
                    dialogUi != null && dialogUi.isSecMonologuePlaying,
                    CommonSense.HasPendingEndAction());
            }
            catch
            {
                return false;
            }
        }

        public static string BlockHint(GuestErosionBlockReason reason)
        {
            switch (reason)
            {
                case GuestErosionBlockReason.InspectionOrEvent:
                    return Loc.Text("erosion_blocked_event_hint", "治安检查或特殊事件进行中，当前无法侵蚀");
                case GuestErosionBlockReason.NotArrived:
                    return Loc.Text("erosion_blocked_not_ready_hint", "访客尚未就位，当前无法侵蚀");
                case GuestErosionBlockReason.DialogueChoiceActive:
                    return Loc.Text("erosion_blocked_choice_hint", "对话选项进行中，请先完成对话再侵蚀");
                default:
                    return "";
            }
        }

        public static string BlockMessage(GuestErosionBlockReason reason)
        {
            switch (reason)
            {
                case GuestErosionBlockReason.InspectionOrEvent:
                    return Loc.Text("erosion_blocked_event", "治安检查或特殊事件进行中，当前无法侵蚀。");
                case GuestErosionBlockReason.NotArrived:
                    return Loc.Text("erosion_blocked_not_ready", "访客尚未就位，当前无法侵蚀。");
                case GuestErosionBlockReason.DialogueChoiceActive:
                    return Loc.Text("erosion_blocked_choice", "对话选项进行中，请先完成对话再侵蚀。");
                default:
                    return "";
            }
        }

        public static bool TryGetBlockedGuestDragTarget(GameItem dragged, GameItem hoveredItem, out string reason)
        {
            reason = "";
            if (!TryDragGuest(dragged, hoveredItem, out GameItem guest) || guest.IsTag("ALREADY_CAPTURED"))
            {
                return false;
            }

            if (GetErosionBlockReason() == GuestErosionBlockReason.None)
            {
                return false;
            }

            reason = BlockedGuestDragReason;
            return true;
        }

        public static bool TryBuildBlockedGuestDragTooltip(RichTextBuilder builder, GameItem dragged, GameItem target, string reason, ref RichText __result)
        {
            if (reason != BlockedGuestDragReason || !TryDragGuest(dragged, target, out GameItem _))
            {
                return true;
            }

            GuestErosionBlockReason blockReason = GetErosionBlockReason();
            if (blockReason == GuestErosionBlockReason.None)
            {
                return true;
            }

            if (builder == null)
            {
                builder = new RichTextBuilder(60);
            }

            builder.Clear();
            string draggedName = dragged.GetDisplayName(true);
            string ontoName = target.GetDisplayName(true);
            builder.Add(
                LocHelper.GetLocalizedMechanic("mech_drag_cant_use_on", draggedName, ontoName),
                RenderHandler.ColorPalette.Red);
            builder.NextLine();
            builder.AddLine(
                BlockHint(blockReason),
                true,
                RenderHandler.ColorPalette.Red,
                true,
                false,
                false,
                false,
                (RenderHandler.ColorPalette)(-1),
                (RenderHandler.ColorPalette)(-1),
                (RenderHandler.ColorPalette)(-1));
            __result = builder.Build();
            return false;
        }

        static bool HasActiveChoiceBubbles(DialogUIManager ui)
        {
            if (ui == null || ui.dialogChoiceBubbles == null)
            {
                return false;
            }

            for (int i = 0; i < ui.dialogChoiceBubbles.Count; i++)
            {
                DialogChoiceBubble bubble = ui.dialogChoiceBubbles[i];
                if (bubble != null && bubble.gameObject != null && bubble.gameObject.activeSelf)
                {
                    return true;
                }
            }

            return false;
        }

        public static void FinishDelivery(GameItem tentacle, bool spent)
        {
            SpecialNpc.ReleaseIfGone();
            bool tookListing = pendingListed;
            if (!pendingSuccess)
            {
                if (!string.IsNullOrEmpty(pendingFailText))
                {
                    ErosionBanner.Show(pendingFailText);
                }

                ClearDelivery();
                return;
            }

            pendingSuccess = false;
            if (GuestRemains())
            {
                ClearDelivery();
                return;
            }

            if (tentacle != null)
            {
                TentacleApi.AddCharge(tentacle, 10);
            }

            if (!string.IsNullOrEmpty(pendingFaction))
            {
                FactionReputation.Add(pendingFaction, 1);
            }

            pendingFaction = null;
            FamiliarBody.InvalidateCache();
            if (!string.IsNullOrEmpty(pendingText))
            {
                ErosionBanner.Show(pendingText);
            }

            ClearDelivery();
            if (tookListing)
            {
                if (spent)
                {
                    ListedSeedbed.PlaySaleDeparture();
                }

                return;
            }

            CommonSense.Grant();
        }

        public static bool HideTentaclePopup(string text)
        {
            if (pendingSuccess && !string.IsNullOrEmpty(pendingText) && text == "触手把那个东西整个吞了下去，重新吐出一件新的东西。")
            {
                return true;
            }

            return !string.IsNullOrEmpty(pendingFailText) && text == "这根触手试了试，没能把那个东西变成什么有用的东西。";
        }

        public static void NoteTentacle(GameItem tentacle)
        {
            pendingTentacle = tentacle;
            realCharge = tentacle == null ? -1 : CorruptTentacle.GetCharge(tentacle);
        }

        public static void ClearTentacleNote()
        {
            realCharge = -1;
            pendingTentacle = null;
        }

        public static void ClearPending()
        {
            pendingSuccess = false;
            realCharge = -1;
            ClearDelivery();
        }

        public static bool TryClaimBrood(GameItem it, out string where)
        {
            where = null;
            if (!pendingSuccess || pendingMaiden == null || !ReferenceEquals(it, pendingMaiden))
            {
                return false;
            }

            foreach (GameGridInventory brood in BroodTargets(pendingTentacle))
            {
                try
                {
                    ModHelper.SetItemOwnerShip(it, true);
                    if (TentacleBody.PlaceInto(brood, it))
                    {
                        where = Loc.Text("seedbed_bay", "苗床区");
                        Debug.Log("[苗床顾客侵蚀] 已放进苗床区");
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 放进苗床区失败: " + ex.Message);
                }
            }

            return false;
        }

        static IEnumerable<GameGridInventory> BroodTargets(GameItem tentacle)
        {
            List<GameItem> bodies = TentacleBody.InstancesSnapshot();
            if (bodies == null)
            {
                yield break;
            }

            GameGridInventory open = null;
            var rest = new List<GameGridInventory>();
            var seen = new HashSet<GameGridInventory>();
            foreach (GameItem body in bodies)
            {
                if (body == null || !Owned(body))
                {
                    continue;
                }

                GameGridInventory brood = BroodOf(body);
                if (brood == null || !seen.Add(brood))
                {
                    continue;
                }

                if (tentacle != null && Holds(body, tentacle))
                {
                    yield return brood;
                    continue;
                }

                if (open == null && IsOpen(body))
                {
                    open = brood;
                }
                else
                {
                    rest.Add(brood);
                }
            }

            if (open != null)
            {
                yield return open;
            }

            foreach (GameGridInventory brood in rest)
            {
                yield return brood;
            }
        }

        static GameGridInventory BroodOf(GameItem body)
        {
            List<GameGridInventory> grids = TentacleBody.GridsOf(body);
            return grids == null ? null : TentacleBody.BroodOf(grids);
        }

        static bool Holds(GameItem body, GameItem item)
        {
            if (item == null || item.parentInventory == null)
            {
                return false;
            }

            List<GameGridInventory> grids = TentacleBody.GridsOf(body);
            if (grids == null)
            {
                return false;
            }

            foreach (GameGridInventory grid in grids)
            {
                if (grid != null && ReferenceEquals(item.parentInventory, grid))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsOpen(GameItem body)
        {
            PixelWindow window = body.contentWindow;
            return window != null && window.IsVisible();
        }

        static bool Owned(GameItem item)
        {
            try
            {
                return GeneralHelper.IsItemOwned(item);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 读取本体归属失败: " + ex.Message);
                return true;
            }
        }

        static void ClearDelivery()
        {
            pendingText = null;
            pendingFailText = null;
            pendingFaction = null;
            pendingMaiden = null;
            pendingTentacle = null;
            pendingListed = false;
        }

        static void Flee()
        {
            try
            {
                if (DialogUIManager.Instance != null)
                {
                    DialogUIManager.Instance.CurrentClientLeave(0f);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 顾客离开失败: " + ex.Message);
            }
        }

        static GameItem Convert(GameItem guest)
        {
            if (!IsCurrentGuest(guest))
            {
                return null;
            }

            GuestErosionBlockReason blockReason = GetErosionBlockReason();
            if (blockReason != GuestErosionBlockReason.None)
            {
                pendingFailText = BlockMessage(blockReason);
                return null;
            }

            string faction = TentacleApi.GetFaction(guest);
            string name = TentacleApi.GetName(guest);
            bool fed = SemenFed();
            bool augmented = guest.IsTag("MAIDEN_AUGMENTED");
            int affection = TentacleApi.GetAffection(guest);
            int luck = HealthData.GetLuck();
            int trust = TentacleApi.GetTrust(guest);
            int charge = realCharge >= 0 ? realCharge : (pendingTentacle == null ? 0 : CorruptTentacle.GetCharge(pendingTentacle));
            if (!GuestChance.CanCorrupt(charge))
            {
                return null;
            }

            int chance = GuestChance.Of(FactionReputation.Get(faction), affection, luck, fed, trust, charge);
            int roll = UnityEngine.Random.Range(0, GuestChance.Full);
            if (!GuestChance.Succeeds(chance, roll))
            {
                if (augmented)
                {
                    pendingFailText = Loc.Text("erosion_fail_augment", "侵蚀失败，改造体被击杀。");
                    KillAugmented();
                    return null;
                }

                bool intimidating = StartingPerk.IsIntimidating();
                FactionReputation.Add(faction, -FailureCost.ReputationLoss(fed, intimidating));
                GuestCrime.OnFailure(FailureCost.Crime(fed));
                if (CanFleeCurrentClient())
                {
                    pendingFailText = Loc.Text("erosion_fail_fled", "侵蚀失败，顾客被你吓跑了。");
                    Flee();
                }
                else
                {
                    pendingFailText = Loc.Text("erosion_fail_stayed", "侵蚀失败，但访客并未离去。");
                }

                return null;
            }

            if (!augmented && ListedSeedbed.VisitingSeller())
            {
                GameItem listed = ListedSeedbed.Find(guest);
                if (listed != null)
                {
                    pendingListed = true;
                    pendingSuccess = true;
                    pendingFaction = faction;
                    pendingMaiden = listed;
                    string visitorKey = ListedSeedbed.CurrentVisitorKey();
                    pendingText = visitorKey == ListedSeedbedRules.KeyMentor
                        ? Loc.Text("erosion_success_mentor", "侵蚀成功，拿到了导师正在出售的苗床。")
                        : Loc.Text("erosion_success_listed", "侵蚀成功，免费拿到了对方正在出售的苗床。");
                    StoreClient seller = ListedSeedbed.Client();
                    string captureKey = ListedSeedbed.CaptureKey();
                    if (seller != null && !string.IsNullOrEmpty(captureKey))
                    {
                        BroodSync.MarkCaptured(seller.displayName, captureKey);
                    }

                    if (visitorKey == ListedSeedbedRules.KeyJackson)
                    {
                        listed.EnableTag(JacksonTrade.Marker);
                    }

                    WriteCaptureLog(listed, true);
                    return listed;
                }
            }

            GameItem maiden = CopyUnlocked(guest, faction);
            if (maiden == null)
            {
                ErosionBanner.Show(Loc.Text("erosion_caught", "{0}被触手缠住了，但没能拖走。", name));
                return null;
            }

            if (guest.IsTag(SpecialNpc.Marker))
            {
                maiden.EnableTag(SpecialNpc.Marker);
                JacksonTrade.Keep(maiden, guest);
                OfficerLun.Keep(maiden, guest);
            }

            if (OfficerLun.IsMaiden(guest) || OfficerLun.IsMaiden(maiden))
            {
                OfficerLun.Normalize(maiden);
            }

            bool keepDescription = false;
            if (!augmented && MentorSeedbed.Visiting())
            {
                MentorSeedbed.Apply(maiden);
                keepDescription = true;
                StoreClient mentor = MentorSeedbed.Client();
                if (mentor != null)
                {
                    BroodSync.MarkCaptured(mentor.displayName, ItemFactory.GetStr(maiden, "MAIDEN_IDENTITY_KEY"));
                }
            }

            if (augmented)
            {
                ElectronicMaiden.Setup(maiden);
                pendingSuccess = true;
                pendingFaction = null;
                pendingMaiden = maiden;
                pendingText = Loc.Text("erosion_success_electronic", "侵蚀成功，沦为电子苗床。");
                WriteCaptureLog(maiden, false);
                return maiden;
            }

            pendingSuccess = true;
            pendingFaction = faction;
            pendingMaiden = maiden;
            pendingText = Loc.Text("erosion_success_maiden", "侵蚀成功，顾客沦为了你的苗床。");
            BroodSync.MarkCaptured(TentacleApi.GetName(maiden), ItemFactory.GetStr(maiden, "MAIDEN_IDENTITY_KEY"));
            WriteCaptureLog(maiden, keepDescription);
            return maiden;
        }

        static void WriteCaptureLog(GameItem maiden, bool keepDescription)
        {
            try
            {
                NpcExtras.WriteCapture(maiden, Loc.Text("capture_place", "商店"), Loc.Text("capture_method", "侵蚀性触手"));
                if (!keepDescription)
                {
                    TentacleApi.RefreshDescription(maiden);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 写捕捉记录失败: " + ex.Message);
            }
        }

        static void KillAugmented()
        {
            try
            {
                AugHelper.OnGoodKill();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 改造体击杀结算失败: " + ex.Message);
            }

            StoreUIManager ui = null;
            bool shot = false;
            try
            {
                ui = StoreUIManager.Instance;
                shot = ui != null && ui.isShot;
                if (ui != null)
                {
                    ui.isShot = true;
                }

                if (PlayerStore.Instance != null)
                {
                    PlayerStore.Instance.DismissCurrentClient(false);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 清掉改造体失败: " + ex.Message);
            }
            finally
            {
                if (ui != null)
                {
                    ui.isShot = shot;
                }
            }

            try
            {
                GuestBox.Hide();
                SpecialNpc.Dismiss();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 收起改造体卡片失败: " + ex.Message);
            }
        }

        static bool SemenFed()
        {
            try
            {
                StoreClientInstance visit = PlayerStore.Instance == null ? null : PlayerStore.Instance.currentClientInstance;
                StoreClient client = visit == null ? null : visit.GetClientBlueprint();
                return client != null && TentacleEffects.IsAffected(client);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 确认精液是否作用于顾客失败: " + ex.Message);
                return false;
            }
        }

        static GameItem CopyUnlocked(GameItem source, string faction)
        {
            GameItem copy = DirectoryMaster.Item("maiden_lower", true);
            if (copy == null)
            {
                return null;
            }

            copy.name = source.name;
            copy.shortDescription = source.shortDescription;
            copy.flavorText = source.flavorText;
            foreach (string tag in Tags)
            {
                if (!source.IsTag(tag))
                {
                    continue;
                }

                TagState current = source.GetTagReadonly(tag);
                int number = current == null ? 0 : current.GetInt();
                string text = current == null ? null : current.GetString();
                copy.ModifyTag(tag, state =>
                {
                    state.Enable();
                    state.SetInt(number);
                    if (!string.IsNullOrEmpty(text))
                    {
                        state.SetString(text);
                    }
                }, false);
            }

            GeneralHelper.UnlockItem(copy);
            try
            {
                TentacleApi.RefreshDescription(copy);
            }
            catch
            {
            }

            copy.name = source.name;
            ApplySellPrice(copy, source, faction);
            ApplyPortrait(copy, source);
            return copy;
        }

        static void ApplySellPrice(GameItem copy, GameItem source, string faction)
        {
            try
            {
                long written = source.unitValue;
                long baseline = written > 0 ? 0 : MainPrice(copy, faction);
                int day = StoreStation.GetDayCounter();
                copy.unitValue = MaidenSellPrice.Adjust(written, baseline, day);
                Debug.Log("[苗床顾客侵蚀] 第 " + day + " 天，苗床售价 " + copy.unitValue);
            }
            catch (Exception ex)
            {
                copy.unitValue = source.unitValue;
                Debug.LogWarning("[苗床顾客侵蚀] 苗床售价失败: " + ex.Message);
            }
        }

        static long MainPrice(GameItem item, string faction)
        {
            return ItemFactory.FactionBase(faction)
                + ItemFactory.AttrValue(TagInt(item, "MAIDEN_FORCE"))
                + ItemFactory.AttrValue(TagInt(item, "MAIDEN_INTEL"))
                + ItemFactory.AttrValue(TagInt(item, "MAIDEN_CHARM"));
        }

        static int TagInt(GameItem item, string tag)
        {
            if (item == null || !item.IsTag(tag))
            {
                return 0;
            }

            TagState state = item.GetTagReadonly(tag);
            return state == null ? 0 : state.GetInt();
        }

        static void ApplyPortrait(GameItem copy, GameItem source)
        {
            string face = ClientSprite();
            if (string.IsNullOrEmpty(face))
            {
                face = KeyFromMaidenPath(source.spritePath);
            }

            if (!string.IsNullOrEmpty(face))
            {
                string injected = InjectFace(face);
                if (!string.IsNullOrEmpty(injected))
                {
                    copy.SetSpriteAndShapeFromMod("lewd_meme", injected);
                }
                else
                {
                    CopySprite(copy, source);
                }

                copy.ModifyTag("MAIDEN_SPRITE_SRC", state =>
                {
                    state.Enable();
                    state.SetString(face);
                }, false);
            }
            else
            {
                CopySprite(copy, source);
                DropRandomSource(copy);
            }

            if (copy.IsTag("IPH_SOURCE"))
            {
                copy.DisableTag("IPH_SOURCE", true);
            }

            if (source.shape != null)
            {
                copy.SetShape(source.shape.Clone());
            }

            RefreshShownSprite(copy);
            Debug.Log("[苗床顾客侵蚀] 立绘沿用 " + (string.IsNullOrEmpty(face) ? source.spritePath : face));
        }

        static void CopySprite(GameItem copy, GameItem source)
        {
            if (string.IsNullOrEmpty(source.spriteAtlasPath) || string.IsNullOrEmpty(source.spritePath))
            {
                return;
            }

            if (source.useSpriteFromMod)
            {
                copy.SetSpriteAndShapeFromMod(source.spriteAtlasPath, source.spritePath);
            }
            else
            {
                copy.SetSprite(source.spriteAtlasPath, source.spritePath);
            }
        }

        static void DropRandomSource(GameItem copy)
        {
            if (!copy.IsTag("MAIDEN_SPRITE_SRC"))
            {
                return;
            }

            string saved = copy.GetTagReadonly("MAIDEN_SPRITE_SRC")?.GetString();
            if (!string.IsNullOrEmpty(saved) && saved.StartsWith("iph|"))
            {
                copy.DisableTag("MAIDEN_SPRITE_SRC", true);
            }
        }

        static string ClientSprite()
        {
            try
            {
                StoreClientInstance client = PlayerStore.Instance == null ? null : PlayerStore.Instance.currentClientInstance;
                StoreClient blueprint = client == null ? null : client.GetClientBlueprint();
                return blueprint == null ? null : blueprint.spriteName;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 读取顾客立绘失败: " + ex.Message);
                return null;
            }
        }

        static string KeyFromMaidenPath(string path)
        {
            const string prefix = "maiden_";
            if (string.IsNullOrEmpty(path) || !path.StartsWith(prefix))
            {
                return null;
            }

            string key = path.Substring(prefix.Length);
            if (key.Length == 0 || key.StartsWith("iph"))
            {
                return null;
            }

            return key;
        }

        static string InjectFace(string face)
        {
            try
            {
                string key = face.IndexOf(':') >= 0
                    ? SpriteInjector.InjectPortraitTrimmed(face, 64, 64)
                    : SpriteInjector.InjectPortraitFromName(face, 64, 64);
                if (string.IsNullOrEmpty(key) && face.IndexOf(':') < 0)
                {
                    key = SpriteInjector.InjectPortraitTrimmed(face, 64, 64);
                }

                return key;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 注入顾客立绘失败: " + ex.Message);
                return null;
            }
        }

        static void RefreshShownSprite(GameItem item)
        {
            try
            {
                if (item is GameItemElement element)
                {
                    element.ValidatePartialSprite();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 立绘刷新失败: " + ex.Message);
            }
        }

        static GameItem CurrentGuest()
        {
            try
            {
                GameItem shown = GuestBox.CurrentItem;
                if (shown != null)
                {
                    return shown;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 读取当前顾客失败: " + ex.Message);
            }

            return SpecialNpc.Current;
        }

        static bool GuestRemains()
        {
            GameItem guest = CurrentGuest();
            if (guest == null)
            {
                return false;
            }

            try
            {
                return ItemLife.IsAlive(guest);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 确认顾客是否还在失败: " + ex.Message);
                return true;
            }
        }

    }

    static class GuestCrime
    {
        public const string Id = "INDECENT_CONSUMER";

        public static void OnFailure(int amount)
        {
            try
            {
                StoreClient client = Blueprint();
                if (client != null && (client.isNoContributeToEvidence || client.identifier == "cartelWoundedSoldier"))
                {
                    Debug.Log("[苗床顾客侵蚀] 该顾客不计入犯罪值");
                    return;
                }

                SecData record = PlayerStore.Instance == null ? null : PlayerStore.Instance.secData;
                if (record == null)
                {
                    return;
                }

                record.CommitCrime(Id, amount);
                Debug.Log("[苗床顾客侵蚀] 犯罪: 猥亵消费者 " + amount);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 记录犯罪失败: " + ex.Message);
            }
        }

        static StoreClient Blueprint()
        {
            StoreClientInstance visit = PlayerStore.Instance == null ? null : PlayerStore.Instance.currentClientInstance;
            return visit == null ? null : visit.GetClientBlueprint();
        }
    }

    static class FactionReputation
    {
        public static int Get(string faction)
        {
            switch (faction)
            {
                case "下层区":
                    return StoreReputation.GetLLReputation();
                case "上层区":
                    return StoreReputation.GetULReputation();
                case "治安部":
                    return StoreReputation.GetSecReputation();
                case "黑市":
                    return StoreReputation.GetBMReputation();
                case "革命军":
                    return StoreReputation.GetRevReputation();
                default:
                    return 0;
            }
        }

        public static void Add(string faction, int delta)
        {
            switch (faction)
            {
                case "下层区":
                    StoreReputation.ModLLReputation(delta);
                    break;
                case "上层区":
                    StoreReputation.ModULReputation(delta);
                    break;
                case "治安部":
                    StoreReputation.ModSecReputation(delta);
                    break;
                case "黑市":
                    StoreReputation.ModBMReputation(delta);
                    break;
                case "革命军":
                    StoreReputation.ModRevReputation(delta);
                    break;
                default:
                    StoreReputation.ModCurrentClientReputation(delta, true);
                    break;
            }

            ReputationNotice.Show(IdOf(faction), delta);
        }

        public static void Add(string faction, double delta)
        {
            try
            {
                string id = IdOf(faction);
                StoreReputation rep = string.IsNullOrEmpty(id) ? null : StoreReputation.GetStoreReputation(id);
                if (rep == null)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 没有找到阵营声望");
                    return;
                }

                rep.ModReputation(delta);
                if (ReputationUIManager.Instance != null)
                {
                    ReputationUIManager.Instance.NotifyReputation(id, delta < 0 ? -1 : 1);
                }

                ReputationNotice.Show(id, delta);
                Debug.Log("[苗床顾客侵蚀] 声望 " + delta);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 调整声望失败: " + ex.Message);
            }
        }

        static string IdOf(string faction)
        {
            switch (faction)
            {
                case "下层区":
                    return "FACTION_LOWER_LEVEL";
                case "上层区":
                    return "FACTION_UPPER_LEVEL";
                case "治安部":
                    return "FACTION_SECURITY";
                case "黑市":
                    return "FACTION_BLACK_MARKET";
                case "革命军":
                    return "FACTION_REVOLUTION";
                default:
                    StoreClientInstance visit = PlayerStore.Instance == null ? null : PlayerStore.Instance.currentClientInstance;
                    StoreClient client = visit == null ? null : visit.GetClientBlueprint();
                    return client == null ? null : client.clientFaction;
            }
        }
    }

    static class ReputationNotice
    {
        static bool looked;
        static MethodInfo record;

        public static void Show(string factionId, double delta)
        {
            if (string.IsNullOrEmpty(factionId))
            {
                return;
            }

            try
            {
                MethodInfo method = Ready();
                if (method == null)
                {
                    return;
                }

                method.Invoke(null, new object[] { factionId, delta });
            }
            catch (Exception)
            {
            }
        }

        static MethodInfo Ready()
        {
            if (looked)
            {
                return record;
            }

            looked = true;
            if (!Loaded())
            {
                return null;
            }

            Type pop = Type.GetType("ReputationPop.Pop, ReputationPop");
            if (pop == null)
            {
                return null;
            }

            record = pop.GetMethod("Record", new Type[] { typeof(string), typeof(double) });
            return record;
        }

        static bool Loaded()
        {
            Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i].GetName().Name == "ReputationPop")
                {
                    return true;
                }
            }

            return false;
        }
    }
}

