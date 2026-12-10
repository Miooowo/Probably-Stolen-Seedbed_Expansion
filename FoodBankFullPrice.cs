using System;
using System.Collections.Generic;
using HarmonyLib;
using MidnightPawn.Api;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 下层区食物银行：已捕获苗床好感 ≥ 200 时全价收购 + 替换问候对话。
    // 半价接入点：CreateFoodBankBuyer.onItemAddedToCounters → ItemFeatureList.DiscountSell50（-50%）。
    // 对话接入：原版 dialog_food_bank_* 链；就地 SetText 保留 nextDialogue / endAction / choices，避免软锁。
    static class FoodBankFullPrice
    {
        static readonly HashSet<StoreClient> rewrittenClients = new HashSet<StoreClient>();
        static readonly HashSet<StoreClient> pricingWrappedClients = new HashSet<StoreClient>();

        public static void Reset()
        {
            rewrittenClients.Clear();
            pricingWrappedClients.Clear();
        }

        public static bool IsFoodBank(StoreClient client)
        {
            return client != null && FoodBankFullPriceRules.IsFoodBankBuyer(client.identifier);
        }

        public static bool TryResolveFullPrice(StoreClient client, out int affection)
        {
            affection = 0;
            if (!IsFoodBank(client))
            {
                return false;
            }

            if (!FamiliarBody.TryGetActive(client, out FamiliarBodyState state, forceRefresh: true))
            {
                return false;
            }

            affection = state.Affection;
            return FoodBankFullPriceRules.ShouldPayFullPrice(state.IsCaptured, affection);
        }

        public static void OnFoodBankCreated(StoreClient client)
        {
            if (!IsFoodBank(client) || pricingWrappedClients.Contains(client))
            {
                return;
            }

            try
            {
                WrapHalfPriceHandler(client);
                pricingWrappedClients.Add(client);
                TryRewriteDialogue(client);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 食物银行全价规则接入失败: " + ex.Message);
            }
        }

        public static void OnDialogueStarting(Dialogue dialogue)
        {
            if (dialogue == null)
            {
                return;
            }

            try
            {
                StoreClient client = CurrentClient();
                if (!IsFoodBank(client))
                {
                    return;
                }

                if (!ReferenceEquals(dialogue, client.mainDialogue) && !IsInDialogueChain(client.mainDialogue, dialogue))
                {
                    return;
                }

                TryRewriteDialogue(client);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 食物银行对话替换失败: " + ex.Message);
            }
        }

        public static void OnItemAddedToCounters(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            try
            {
                StoreClient client = CurrentClient();
                if (!TryResolveFullPrice(client, out _))
                {
                    return;
                }

                item.RemoveItemFeatureByID(FoodBankFullPriceRules.HalfPriceFeatureId);
            }
            catch
            {
            }
        }

        static void WrapHalfPriceHandler(StoreClient client)
        {
            client.onItemAddedToCounters = delegate(GameItem item)
            {
                if (item == null || !GeneralHelper.IsItemOwned(item))
                {
                    return;
                }

                if (TryResolveFullPrice(client, out _))
                {
                    item.RemoveItemFeatureByID(FoodBankFullPriceRules.HalfPriceFeatureId);
                    return;
                }

                item.AddItemFeature(ItemFeatureList.DiscountSell50());
            };
        }

        static void TryRewriteDialogue(StoreClient client)
        {
            if (client == null || rewrittenClients.Contains(client))
            {
                return;
            }

            if (!TryResolveFullPrice(client, out _))
            {
                return;
            }

            Dialogue root = client.mainDialogue;
            if (root == null)
            {
                return;
            }

            string speaker = string.IsNullOrEmpty(client.displayName) ? "CLIENT" : client.displayName;
            string[] lines =
            {
                Loc.Text(
                    "food_bank_full_price_1",
                    "主人……我在下层区银行工作。"),
                Loc.Text(
                    "food_bank_full_price_2",
                    "如果是你，我会全价买下食物的。"),
                Loc.Text(
                    "food_bank_full_price_3",
                    "预算用完后，捐赠也是非常可以的呢♥")
            };

            // 参考特殊访客 CreateIntroDialogue：只改文案，保留链路与 endAction。
            Dialogue node = root;
            for (int i = 0; i < lines.Length && node != null; i++)
            {
                node.SetText(speaker, lines[i]);
                node = node.nextDialogue;
            }

            rewrittenClients.Add(client);
            Debug.Log("[苗床顾客侵蚀] 食物银行苗床好感≥200：全价购买并替换问候对话");
        }

        static bool IsInDialogueChain(Dialogue root, Dialogue target)
        {
            Dialogue node = root;
            int guard = 0;
            while (node != null && guard++ < 32)
            {
                if (ReferenceEquals(node, target))
                {
                    return true;
                }

                node = node.nextDialogue;
            }

            return false;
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
    }

    [HarmonyPatch(typeof(StoreClientList), nameof(StoreClientList.CreateFoodBankBuyer))]
    static class FoodBankFullPriceCreatePatch
    {
        static void Postfix(StoreClient __result)
        {
            FoodBankFullPrice.OnFoodBankCreated(__result);
        }
    }

    [HarmonyPatch(typeof(DialogUIManager), nameof(DialogUIManager.StartDialogue))]
    static class FoodBankFullPriceDialoguePatch
    {
        static void Prefix(Dialogue dialogue)
        {
            FoodBankFullPrice.OnDialogueStarting(dialogue);
        }
    }

    [HarmonyPatch(typeof(GameItem), nameof(GameItem.OnAddedToClientArea))]
    static class FoodBankFullPriceClientAreaPatch
    {
        static void Postfix(GameItem __instance)
        {
            FoodBankFullPrice.OnItemAddedToCounters(__instance);
        }
    }
}
