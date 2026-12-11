using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    static class CommonSense
    {
        public const string Name = "常识改变";
        public const string SpokenLine = "嗯……啊……，请问主人……，有什么需要呢？";
        public const string TouchLine = "嗯♥……感觉……脑袋变奇怪了……";
        const string BuyId = "commonSenseBuying";
        const string SellId = "commonSenseSelling";
        const int Percent = CommonSenseServiceCostRules.Percent;

        static StoreClientInstance markedVisit;
        static StoreClient marked;
        static bool busy;
        static bool serviceCostAdjusted;
        static int serviceCostBase;

        static StoreClientInstance pendingSpeechVisit;
        static StoreClient pendingSpeechClient;
        static string pendingSpeechLine;
        static float pendingSpeechNotBefore;

        struct PendingEndActionEntry
        {
            public Dialogue Dialogue;
            public float Deadline;
        }

        static readonly List<PendingEndActionEntry> pendingEndActions = new List<PendingEndActionEntry>();

        public static void Grant()
        {
            try
            {
                StoreClientInstance visit = CurrentVisit();
                StoreClient client = visit == null ? null : visit.GetClientBlueprint();
                if (visit == null || client == null)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 没有当前顾客，常识改变没有加上");
                    return;
                }

                bool fresh = !Active();
                markedVisit = visit;
                marked = client;
                ApplyServiceCostDiscount(client);
                Refresh();
                VisitGrid(OnClient);
                if (fresh)
                {
                    Say(visit, client, Loc.Text("common_sense_line", SpokenLine));
                }

                Debug.Log("[苗床顾客侵蚀] 常识改变：买入价 -" + Percent + "%，卖出价 +" + Percent + "%，可与香水叠加");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 常识改变失败: " + ex.Message);
            }
        }

        public static void End()
        {
            ClearPendingSpeech();
            pendingEndActions.Clear();
            if (marked == null && markedVisit == null)
            {
                return;
            }

            if (busy)
            {
                return;
            }

            StoreClient ending = marked;
            markedVisit = null;
            marked = null;
            busy = true;
            try
            {
                RestoreServiceCost(ending);
                StripCounters();
                VisitGrid(Strip);
                Refresh();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 常识改变结束失败: " + ex.Message);
            }
            finally
            {
                busy = false;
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
                Strip(item);
            }
            catch
            {
            }
        }

        public static void OnClient(GameItem item)
        {
            try
            {
                if (item == null)
                {
                    return;
                }

                if (!Active() || GeneralHelper.IsItemOwned(item))
                {
                    if (!Active())
                    {
                        Strip(item);
                    }

                    return;
                }

                item.RemoveFeatureByCategory(SellId);
                item.AddItemFeature(Make(BuyId, -Percent));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 常识改变（收购）失败: " + ex.Message);
            }
        }

        public static void OnWeighted(GameItem item)
        {
            try
            {
                if (item == null)
                {
                    return;
                }

                if (!Active())
                {
                    Strip(item);
                    return;
                }

                if (GeneralHelper.IsItemOwned(item))
                {
                    item.RemoveFeatureByCategory(BuyId);
                    item.AddItemFeature(Make(SellId, Percent));
                    return;
                }

                item.RemoveFeatureByCategory(SellId);
                item.AddItemFeature(Make(BuyId, -Percent));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 常识改变（出售）失败: " + ex.Message);
            }
        }

        public static bool Active()
        {
            StoreClientInstance visit = CurrentVisit();
            StoreClient client = visit == null ? null : visit.GetClientBlueprint();
            return visit != null
                && client != null
                && ReferenceEquals(visit, markedVisit)
                && ReferenceEquals(client, marked);
        }

        public static void GrantTouch()
        {
            try
            {
                StoreClientInstance visit = CurrentVisit();
                StoreClient client = visit == null ? null : visit.GetClientBlueprint();
                if (visit == null || client == null)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 没有当前顾客，常识改变没有加上");
                    return;
                }

                if (!Active())
                {
                    markedVisit = visit;
                    marked = client;
                    ApplyServiceCostDiscount(client);
                    Refresh();
                    VisitGrid(OnClient);
                    Debug.Log("[苗床顾客侵蚀] 常识改变：买入价 -" + Percent + "%，卖出价 +" + Percent + "%，可与香水叠加");
                }

                Say(visit, client, Loc.Text("touch_spoken_line", TouchLine));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 常识改变失败: " + ex.Message);
            }
        }

        public static void OnConversationEnded()
        {
            if (pendingSpeechLine == null)
            {
                return;
            }

            // 等待可能挂在上一句的延迟 endAction 执行完毕，避免打断或抢占后续对话。
            pendingSpeechNotBefore = Math.Max(pendingSpeechNotBefore, Time.unscaledTime + 0.25f);
        }

        public static void TickPendingSpeech()
        {
            if (pendingSpeechLine == null)
            {
                return;
            }

            StoreClientInstance current = CurrentVisit();
            if (current == null || !ReferenceEquals(current, pendingSpeechVisit))
            {
                ClearPendingSpeech();
                return;
            }

            if (Time.unscaledTime < pendingSpeechNotBefore)
            {
                return;
            }

            StoreClient client = current.GetClientBlueprint();
            if (client == null || !ReferenceEquals(client, pendingSpeechClient))
            {
                ClearPendingSpeech();
                return;
            }

            if (ShouldSuppressSpeech(client))
            {
                ClearPendingSpeech();
                return;
            }

            if (!CanSpeakNow(current, client))
            {
                return;
            }

            string line = pendingSpeechLine;
            ClearPendingSpeech();
            SpeakLowPriority(client, line);
        }

        public static void TrackEndAction(Dialogue dialogue)
        {
            if (dialogue == null || dialogue.endAction == null || dialogue.isEndActionExecuted)
            {
                return;
            }

            float deadline = CommonSenseSpeechRules.ComputeEndActionDeadline(Time.unscaledTime, dialogue.endActionDelay);
            for (int i = 0; i < pendingEndActions.Count; i++)
            {
                if (ReferenceEquals(pendingEndActions[i].Dialogue, dialogue))
                {
                    PendingEndActionEntry entry = pendingEndActions[i];
                    if (deadline > entry.Deadline)
                    {
                        entry.Deadline = deadline;
                        pendingEndActions[i] = entry;
                    }

                    return;
                }
            }

            pendingEndActions.Add(new PendingEndActionEntry
            {
                Dialogue = dialogue,
                Deadline = deadline
            });
        }

        public static void CompleteEndAction(Dialogue dialogue)
        {
            if (dialogue == null || pendingEndActions.Count == 0)
            {
                return;
            }

            for (int i = pendingEndActions.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(pendingEndActions[i].Dialogue, dialogue))
                {
                    pendingEndActions.RemoveAt(i);
                }
            }
        }

        public static bool HasPendingEndAction()
        {
            if (pendingEndActions.Count == 0)
            {
                return false;
            }

            float now = Time.unscaledTime;
            for (int i = pendingEndActions.Count - 1; i >= 0; i--)
            {
                Dialogue dialogue = pendingEndActions[i].Dialogue;
                if (dialogue == null
                    || dialogue.endAction == null
                    || dialogue.isEndActionExecuted
                    || now >= pendingEndActions[i].Deadline)
                {
                    pendingEndActions.RemoveAt(i);
                }
            }

            return pendingEndActions.Count > 0;
        }

        static void ClearPendingSpeech()
        {
            pendingSpeechVisit = null;
            pendingSpeechClient = null;
            pendingSpeechLine = null;
            pendingSpeechNotBefore = 0f;
        }

        static bool ShouldSuppressSpeech(StoreClient client)
        {
            if (client == null)
            {
                return true;
            }

            return CommonSenseSpeechRules.ShouldSuppress((int)client.clientIntent, client.dismissable);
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

        static bool CanSpeakNow(StoreClientInstance visit, StoreClient client)
        {
            PlayerStore store = PlayerStore.Instance;
            DialogUIManager ui = DialogUIManager.Instance;
            StoreUIManager storeUi = StoreUIManager.Instance;
            if (store == null || ui == null || visit == null || client == null)
            {
                return false;
            }

            return CommonSenseSpeechRules.CanSpeakNow(
                ReferenceEquals(store.currentClientInstance, visit),
                store.isClientArrived,
                store.isClientBeingArrested,
                store.isHandlingShootout,
                storeUi != null && storeUi.isAboutToStartMainDialog,
                storeUi != null && storeUi.isShot,
                client.mainDialogue != null,
                client.isMainDialogueStarted,
                ui.currentDialog != null,
                ui.HasPausedConversation,
                ui.isSecMonologuePlaying,
                HasActiveChoiceBubbles(ui),
                HasPendingEndAction());
        }

        static void Say(StoreClientInstance visit, StoreClient client, string line)
        {
            if (visit == null || client == null || string.IsNullOrEmpty(line))
            {
                return;
            }

            if (ShouldSuppressSpeech(client))
            {
                ClearPendingSpeech();
                return;
            }

            if (CanSpeakNow(visit, client))
            {
                ClearPendingSpeech();
                SpeakLowPriority(client, line);
                return;
            }

            pendingSpeechVisit = visit;
            pendingSpeechClient = client;
            pendingSpeechLine = line;
            pendingSpeechNotBefore = Time.unscaledTime + 0.25f;
        }

        static void SpeakLowPriority(StoreClient client, string line)
        {
            try
            {
                DialogUIManager ui = DialogUIManager.Instance;
                if (ui == null)
                {
                    return;
                }

                string speaker = string.IsNullOrEmpty(client.displayName) ? "CLIENT" : client.displayName;
                Dialogue dialogue = new Dialogue();
                dialogue.SetText(speaker, line);
                dialogue.priority = Dialogue.REACTION_PRIORITY;
                ui.StartDialogue(dialogue, false);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 常识改变台词失败: " + ex.Message);
            }
        }

        static StoreClientInstance CurrentVisit()
        {
            PlayerStore store = PlayerStore.Instance;
            return store == null ? null : store.currentClientInstance;
        }

        static ItemFeature Make(string id, int percent)
        {
            ItemFeature.FeatureType type = percent < 0
                ? ItemFeature.FeatureType.TemporaryBuying
                : ItemFeature.FeatureType.TemporarySelling;
            ItemFeature feature = new ItemFeature(type);
            feature.identifier = id;
            feature.category = id;
            feature.valueStage = (ItemFeature.ValueStage)1;
            string label = Loc.Text("common_sense_name", Name);
            feature.SetPublicDisplay(label);
            feature.SetActualDisplay(label);
            feature.isFeatureMatch = true;
            feature.SetPreExposedValueMod(percent, true);
            return feature;
        }

        static void Strip(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            item.RemoveFeatureByCategory(BuyId);
            item.RemoveFeatureByCategory(SellId);
        }

        static void StripCounters()
        {
            EmporiumEntry entry = EmporiumEntry.Instance;
            if (entry == null)
            {
                return;
            }

            StripInventory(entry.frontInvinvElement);
            StripInventory(entry.backInvinvElement);
        }

        static void StripInventory(GameInventory inventory)
        {
            if (inventory == null || inventory.childItems == null)
            {
                return;
            }

            var copy = new List<GameItem>();
            foreach (object entry in (IEnumerable)inventory.childItems)
            {
                if (entry is GameItem item)
                {
                    copy.Add(item);
                }
            }

            for (int i = 0; i < copy.Count; i++)
            {
                Strip(copy[i]);
            }
        }

        static void Refresh()
        {
            PlayerStore store = PlayerStore.Instance;
            if (store != null)
            {
                store.RefreshCounterItem();
            }

            RefreshNegotiation();
        }

        public static bool ShouldBoostAppraisalFee()
        {
            try
            {
                if (!Active() || !serviceCostAdjusted || marked == null)
                {
                    return false;
                }

                return CommonSenseServiceCostRules.IsAppraisalService((int)marked.clientIntent);
            }
            catch
            {
                return false;
            }
        }

        static void ApplyServiceCostDiscount(StoreClient client)
        {
            if (client == null
                || !CommonSenseServiceCostRules.ShouldApplyOnActivate((int)client.clientIntent, serviceCostAdjusted))
            {
                return;
            }

            int intent = (int)client.clientIntent;
            CommonSenseServiceCostRules.AdjustmentKind kind =
                CommonSenseServiceCostRules.GetAdjustmentKind(intent);
            if (kind == CommonSenseServiceCostRules.AdjustmentKind.BuyDiscount)
            {
                serviceCostBase = client.serviceCost;
                client.serviceCost = CommonSenseServiceCostRules.ApplyBuyDiscount(serviceCostBase, Percent);
                serviceCostAdjusted = true;
                return;
            }

            if (kind == CommonSenseServiceCostRules.AdjustmentKind.SellMarkup)
            {
                // 鉴定服务费不写 serviceCost，结算见 CommonSenseAppraisalFeePatch。
                serviceCostBase = 0;
                serviceCostAdjusted = true;
            }
        }

        static void RestoreServiceCost(StoreClient client)
        {
            if (!CommonSenseServiceCostRules.ShouldRestoreOnEnd(serviceCostAdjusted))
            {
                serviceCostAdjusted = false;
                serviceCostBase = 0;
                return;
            }

            if (client != null
                && CommonSenseServiceCostRules.GetAdjustmentKind((int)client.clientIntent)
                    == CommonSenseServiceCostRules.AdjustmentKind.BuyDiscount)
            {
                client.serviceCost = serviceCostBase;
            }

            serviceCostAdjusted = false;
            serviceCostBase = 0;
        }

        static void RefreshNegotiation()
        {
            try
            {
                NegociationUIManager ui = NegociationUIManager.Instance;
                if (ui != null)
                {
                    ui.RefreshUI();
                }
            }
            catch
            {
            }
        }

        static void VisitGrid(Action<GameItem> act)
        {
            PlayerStore store = PlayerStore.Instance;
            StoreClientInstance visit = store == null ? null : store.currentClientInstance;
            if (visit == null)
            {
                return;
            }

            object grid = ModReflect.Get(visit, "gridInv");
            if (!(grid is GameInventory inventory))
            {
                return;
            }

            IEnumerable items = inventory.childItems;

            if (items == null)
            {
                return;
            }

            var copy = new List<GameItem>();
            foreach (object entry in items)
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
}
