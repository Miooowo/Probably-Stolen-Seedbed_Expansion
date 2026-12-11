using System;
using System.Collections.Generic;
using HarmonyLib;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 「不追究率」运行时：
    //   1) 在 ChemicalFeedbackHelper.QueueFeedbackClient（原版生成当面投诉顾客入口）按相对缩减判定是否仍生成。
    //   2) 在 StoreClientListSpec.CreateChemicalFeedbackClient 计算赔偿/声望后，≥50% 时改为原最终值的四分之一。
    //   3) 苗床备注与来访顾客提示显示「不追究率 x%」。
    internal static class NonProsecution
    {
        const string MentorSpriteSrc = "mentor";
        const string MentorMaidenName = "格蕾絲·莫爾";

        public static void WriteNote(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null || !IsTrackedMaiden(item))
            {
                return;
            }

            int trust = ItemFactory.GetInt(item, "MAIDEN_TRUST");
            int rateBp = NonProsecutionRules.RateBasisPoints(true, trust);
            string line = Loc.Text(
                "non_prosecution_note",
                "不追究率 {0}",
                NonProsecutionRules.FormatPercent(rateBp));

            builder.AddLine(
                line,
                true,
                RenderHandler.ColorPalette.LightPurple,
                false,
                false,
                false,
                false,
                (RenderHandler.ColorPalette)(-1),
                (RenderHandler.ColorPalette)(-1),
                (RenderHandler.ColorPalette)(-1));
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
                if (client == null || !TryGetActiveRate(client, out int trust, out int rateBp))
                {
                    return;
                }

                builder.AddLine(
                    Loc.Text(
                        "non_prosecution_guest_line",
                        "不追究率 {0}（信任 {1}）",
                        NonProsecutionRules.FormatPercent(rateBp),
                        trust),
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
                Debug.LogWarning("[苗床顾客侵蚀] 写入不追究率访客提示失败: " + ex.Message);
            }
        }

        public static bool TryResolveRateForSoldItem(SoldItem soldItem, out int rateBp)
        {
            rateBp = 0;
            if (soldItem == null)
            {
                return false;
            }

            try
            {
                List<int> trusts = FindMatchedTrusts(soldItem);
                int best = NonProsecutionRules.SelectBestTrust(trusts, out bool captured);
                if (!captured)
                {
                    return false;
                }

                rateBp = NonProsecutionRules.RateBasisPoints(true, best);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 读取不追究率失败: " + ex.Message);
                return false;
            }
        }

        public static bool ShouldQueueComplaintCustomer(SoldItem soldItem)
        {
            if (!TryResolveRateForSoldItem(soldItem, out int rateBp) || rateBp <= 0)
            {
                return true;
            }

            if (NonProsecutionRules.BlocksAllComplaints(rateBp))
            {
                Debug.Log("[苗床顾客侵蚀] 不追究率 100%，跳过当面投诉顾客: " + soldItem.clientName);
                return false;
            }

            int rollBp = RNG.GetRandomIntExculsive(0, NonProsecutionRules.BasisPointsFull);
            bool keep = NonProsecutionRules.StillBecomesComplaint(rateBp, rollBp);
            if (!keep)
            {
                Debug.Log(
                    "[苗床顾客侵蚀] 不追究率 "
                    + NonProsecutionRules.FormatPercent(rateBp)
                    + " 使投诉顾客未生成: "
                    + soldItem.clientName
                    + " (roll="
                    + rollBp
                    + ")");
            }

            return keep;
        }

        public static StoreClient BuildQuarteredFeedbackClient(
            SoldItem soldItem,
            List<SoldItem> relatedItems,
            List<string> lines,
            bool isAskingCompensation,
            int reputationLoss,
            int rateBp)
        {
            var others = new List<NonProsecutionRelatedItem>();
            if (relatedItems != null)
            {
                for (int i = 0; i < relatedItems.Count; i++)
                {
                    SoldItem related = relatedItems[i];
                    if (related != null && related != soldItem)
                    {
                        others.Add(new NonProsecutionRelatedItem(related.soldPrice, related.feedbackLevel));
                    }
                }
            }

            int dayCounter = 0;
            try
            {
                if (StoreStation.Instance != null)
                {
                    dayCounter = StoreStation.Instance.dayCounter;
                }
            }
            catch
            {
            }

            NonProsecutionRules.ComputeComplaintTotals(
                soldItem.soldPrice,
                isAskingCompensation,
                dayCounter,
                reputationLoss,
                others,
                out int refundAmount,
                out int repLost);

            NonProsecutionRules.ApplyQuarterIfNeeded(true, rateBp, ref refundAmount, ref repLost);

            StoreClient storeClient = new StoreClient();
            storeClient.identifier = "chemical_feedback_client";
            storeClient.displayName = soldItem.clientName;
            storeClient.spriteName = soldItem.clientSprite;
            storeClient.clientFaction = soldItem.factionId;
            storeClient.cooldown = 0;
            storeClient.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            storeClient.dismissable = false;

            Dialogue option1 = new Dialogue();
            Dialogue refuseDialogue = new Dialogue();
            Dialogue lastDialogue = new Dialogue();
            int capturedRefund = refundAmount;
            int capturedRep = repLost;
            string factionId = soldItem.factionId;

            if (isAskingCompensation)
            {
                lastDialogue.SetText(storeClient.displayName, LocHelper.GetLocalizedDialogue("dialog_chem_feedback_refund_compensation"));
            }
            else
            {
                lastDialogue.SetText(storeClient.displayName, LocHelper.GetLocalizedDialogue("dialog_chem_feedback_refund_only"));
            }

            option1.SetText("PLAYER", LocHelper.GetLocalizedDialogue("dialog_chem_feedback_choice_accept", capturedRefund)).NextDialogue().SetText("CLIENT", LocHelper.GetLocalizedDialogue("dialog_chem_feedback_good"))
                .NextDialogue()
                .SetText("CLIENT", LocHelper.GetLocalizedDialogue("dialog_chem_feedback_goodbye"))
                .SetEndAction(delegate
                {
                    PlayerStore.Instance.ModCash(-capturedRefund);
                    DialogUIManager.Instance.CurrentClientLeave();
                });
            refuseDialogue.SetText("PLAYER", LocHelper.GetLocalizedDialogue("dialog_chem_feedback_choice_refuse", capturedRep)).NextDialogue().SetText("CLIENT", LocHelper.GetLocalizedDialogue("dialog_chem_feedback_refuse_client"))
                .SetEndAction(delegate
                {
                    StoreReputation.ModReputation(factionId, capturedRep);
                    DialogUIManager.Instance.CurrentClientLeave();
                });

            storeClient.mainDialogue.SetText(storeClient.displayName, LocHelper.GetLocalizedDialogue("dialog_chem_feedback_returning"));
            Dialogue cursor = storeClient.mainDialogue;
            if (lines != null)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    cursor.NextDialogue().SetText(storeClient.displayName, lines[i]);
                    cursor = cursor.nextDialogue;
                }
            }

            bool isRefundChoiceAdded = false;
            cursor.SetEndAction(delegate
            {
                if (!isRefundChoiceAdded)
                {
                    isRefundChoiceAdded = true;
                    lastDialogue.AddChoice(DirectoryMaster.Item("$"), "", "", option1, delegate
                    {
                    }, () => PlayerStore.Instance.playerCash >= capturedRefund);
                }
            }).nextDialogue = lastDialogue;
            lastDialogue.AddChoice(DirectoryMaster.Item("$"), "", "", refuseDialogue, delegate
            {
            });

            Debug.Log(
                "[苗床顾客侵蚀] 不追究率 "
                + NonProsecutionRules.FormatPercent(rateBp)
                + " ≥50%，投诉赔偿/声望改为四分之一: refund="
                + capturedRefund
                + " rep="
                + capturedRep);

            return storeClient;
        }

        static bool TryGetActiveRate(StoreClient client, out int trust, out int rateBp)
        {
            trust = 0;
            rateBp = 0;
            if (client == null || client.isAug)
            {
                return false;
            }

            List<int> trusts = FindMatchedTrustsForClient(client);
            trust = NonProsecutionRules.SelectBestTrust(trusts, out bool captured);
            if (!captured)
            {
                return false;
            }

            rateBp = NonProsecutionRules.RateBasisPoints(true, trust);
            return true;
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

        static List<int> FindMatchedTrusts(SoldItem soldItem)
        {
            var trusts = new List<int>();
            if (soldItem == null)
            {
                return trusts;
            }

            bool visitorIsJackson = IsJacksonSold(soldItem);
            bool visitorIsMentor = IsMentorSold(soldItem);
            bool visitorIsOfficerLun = IsOfficerLunSold(soldItem);
            bool visitorIsSpecial = visitorIsJackson || visitorIsMentor || visitorIsOfficerLun || IsSpecialSold(soldItem);
            string visitorName = soldItem.clientName;
            string visitorKey = ResolveSoldVisitorKey(
                soldItem,
                visitorIsJackson,
                visitorIsMentor,
                visitorIsOfficerLun,
                visitorIsSpecial);

            CollectMatchedTrusts(
                false,
                visitorIsJackson,
                visitorIsMentor,
                visitorIsOfficerLun,
                visitorIsSpecial,
                visitorName,
                visitorKey,
                trusts);
            return trusts;
        }

        static List<int> FindMatchedTrustsForClient(StoreClient client)
        {
            var trusts = new List<int>();
            if (client == null || client.isAug)
            {
                return trusts;
            }

            GameItem guestCard = CurrentGuestCard();
            if (guestCard != null && guestCard.IsTag("MAIDEN_AUGMENTED"))
            {
                return trusts;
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
            CollectMatchedTrusts(
                false,
                visitorIsJackson,
                visitorIsMentor,
                visitorIsOfficerLun,
                visitorIsSpecial,
                visitorName,
                visitorKey,
                trusts);
            return trusts;
        }

        static void CollectMatchedTrusts(
            bool visitorIsAug,
            bool visitorIsJackson,
            bool visitorIsMentor,
            bool visitorIsOfficerLun,
            bool visitorIsSpecial,
            string visitorName,
            string visitorKey,
            List<int> trusts)
        {
            List<GameItem> candidates = CollectOwnedCandidateItems();
            for (int i = 0; i < candidates.Count; i++)
            {
                GameItem item = candidates[i];
                if (item == null)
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
                        visitorIsAug,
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

                    trusts.Add(ItemFactory.GetInt(item, "MAIDEN_TRUST"));
                }
                catch
                {
                }
            }
        }

        static bool IsJacksonSold(SoldItem soldItem)
        {
            string id = soldItem.clientId ?? "";
            if (id == "inventor" || id == "inventorStorage" || id == "inventorIntro" || id == "inventorModuleIntro")
            {
                return true;
            }

            string sprite = soldItem.clientSprite ?? "";
            return sprite.Equals("inventor", StringComparison.OrdinalIgnoreCase)
                || sprite.IndexOf("jackson", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static bool IsMentorSold(SoldItem soldItem)
        {
            string id = soldItem.clientId ?? "";
            return id == "lewd_meme_SpecialNPC.mentor" || id == "lewd_meme_SpecialNPC.iris";
        }

        static bool IsSpecialSold(SoldItem soldItem)
        {
            string id = soldItem.clientId ?? "";
            return id.StartsWith("special:", StringComparison.Ordinal)
                || id.StartsWith("lewd_meme_SpecialNPC.", StringComparison.Ordinal);
        }

        static bool IsOfficerLunSold(SoldItem soldItem)
        {
            if (soldItem == null)
            {
                return false;
            }

            string id = soldItem.clientId ?? "";
            string name = soldItem.clientName ?? "";
            if (OfficerLunRules.IsDisplayName(name)
                || id.Equals(OfficerLunRules.IdentityKey, StringComparison.Ordinal)
                || OfficerLunRules.IsLegacyIdentityKey(id)
                || (id.StartsWith("special:", StringComparison.Ordinal)
                    && OfficerLunRules.IsLegacyIdentityKey(id)))
            {
                return true;
            }

            return id.Equals("lun", StringComparison.OrdinalIgnoreCase);
        }

        static string ResolveSoldVisitorKey(
            SoldItem soldItem,
            bool isJackson,
            bool isMentor,
            bool isOfficerLun,
            bool isSpecial)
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

            string id = soldItem.clientId;
            if (isSpecial && !string.IsNullOrEmpty(id))
            {
                return id.StartsWith("special:", StringComparison.Ordinal) ? id : "special:" + id;
            }

            return id;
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

        static StoreClient CurrentClient()
        {
            PlayerStore store = PlayerStore.Instance;
            StoreClientInstance visit = store == null ? null : store.currentClientInstance;
            return visit == null ? null : visit.GetClientBlueprint();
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

    // 当面投诉顾客入队前：按不追究率相对缩减是否仍生成。
    [HarmonyPatch(typeof(ChemicalFeedbackHelper), nameof(ChemicalFeedbackHelper.QueueFeedbackClient))]
    internal static class NonProsecutionQueueFeedbackClientPatch
    {
        static bool Prefix(SoldItem soldItem)
        {
            return NonProsecution.ShouldQueueComplaintCustomer(soldItem);
        }
    }

    // 赔偿金额 / 扣除声望：不追究率 ≥ 50% 时改为原版最终值的四分之一。
    [HarmonyPatch(typeof(StoreClientListSpec), nameof(StoreClientListSpec.CreateChemicalFeedbackClient))]
    internal static class NonProsecutionCreateChemicalFeedbackClientPatch
    {
        static bool Prefix(
            SoldItem soldItem,
            List<SoldItem> relatedItems,
            List<string> lines,
            bool isAskingCompensation,
            int reputationLoss,
            ref StoreClient __result)
        {
            if (!NonProsecution.TryResolveRateForSoldItem(soldItem, out int rateBp)
                || !NonProsecutionRules.ShouldQuarterPenalties(true, rateBp))
            {
                return true;
            }

            __result = NonProsecution.BuildQuarteredFeedbackClient(
                soldItem,
                relatedItems,
                lines,
                isAskingCompensation,
                reputationLoss,
                rateBp);
            return false;
        }
    }
}
