using System;
using System.Collections.Generic;
using HarmonyLib;
using MidnightPawn;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 主模组 ClientFilter 第 3 层仅放行 female/male/scavfemale/scavmale 前缀，
    // 遗漏了原版改造体立绘键 aug*（augLLFemale* / augLLMale* / augBM* / augUL*），
    // 导致改造体不生成客人格、无法进入侵蚀与电子苗床/击杀链路。
    // 这里在本模组侧用合规 Harmony 补丁打通改造体全链路，不修改主模组文件。
    static class AugmentSupport
    {
        public const string IdentityKey = "改造体";

        public static bool IsAugSpriteName(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName) || spriteName.IndexOf(':') >= 0)
            {
                return false;
            }

            return spriteName.StartsWith("aug", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsVanillaAug(StoreClient client)
        {
            if (client == null || !client.isAug)
            {
                return false;
            }

            try
            {
                if (!string.IsNullOrEmpty(client.sourceModId))
                {
                    return false;
                }
            }
            catch
            {
            }

            try
            {
                if (SpecialClients.IsAny(client))
                {
                    return false;
                }
            }
            catch
            {
            }

            return true;
        }

        public static string FemaleAugSpriteFor(StoreClient client, string currentSprite)
        {
            string lower = string.IsNullOrEmpty(currentSprite) ? "" : currentSprite.ToLowerInvariant();
            if (lower.StartsWith("augul", StringComparison.Ordinal))
            {
                return SpriteDict.GetRandomAugUpperFemaleSpriteName();
            }

            if (lower.StartsWith("augbm", StringComparison.Ordinal))
            {
                return SpriteDict.GetRandomAugBMFemaleSpriteName();
            }

            if (lower.StartsWith("augll", StringComparison.Ordinal))
            {
                return SpriteDict.GetRandomAugLowerFemaleSpriteName();
            }

            string faction = client == null ? null : client.clientFaction;
            if (faction == "FACTION_UPPER_LEVEL")
            {
                return SpriteDict.GetRandomAugUpperFemaleSpriteName();
            }

            if (faction == "FACTION_BLACK_MARKET")
            {
                return SpriteDict.GetRandomAugBMFemaleSpriteName();
            }

            return SpriteDict.GetRandomAugLowerFemaleSpriteName();
        }

        public static bool TryForceFemaleAugSprite(StoreClient client)
        {
            if (!IsVanillaAug(client))
            {
                return false;
            }

            string sprite = client.spriteName;
            if (!IsAugSpriteName(sprite))
            {
                return false;
            }

            LocGenderHelper.LocGender gender;
            try
            {
                gender = LocGenderHelper.GetClientGender(client);
            }
            catch
            {
                gender = LocGenderHelper.LocGender.Male;
            }

            if (gender == LocGenderHelper.LocGender.Female)
            {
                return true;
            }

            float femaleChance = ModSettings.FemaleClientChance;
            if (femaleChance < 0.999f && UnityEngine.Random.value > femaleChance)
            {
                return true;
            }

            string next = FemaleAugSpriteFor(client, sprite);
            if (!string.IsNullOrEmpty(next))
            {
                client.spriteName = next;
                client.possibleSprites = new List<string> { next };
                Debug.Log("[苗床顾客侵蚀] 改造体立绘转为女性: " + (client.identifier ?? "?") + " " + sprite + " → " + next);
            }

            return true;
        }

        public static ClientPool.CharacterData CreateFreshAugCharacter(StoreClient client)
        {
            string surname;
            string given;
            string name = NameGen.RandomNameParts(out surname, out given);
            string seed = (client.identifier ?? "aug") + "#" + name;
            return new ClientPool.CharacterData
            {
                name = name,
                surname = surname,
                given = given,
                sprite = client.spriteName,
                force = ItemFactory.RollAttr(),
                intel = ItemFactory.RollAttr(),
                charm = ItemFactory.RollAttr(),
                body = MaidenIdentity.StablePick(MaidenTraits.BODIES, seed, "body"),
                breast = MaidenIdentity.StablePick(MaidenTraits.BREASTS, seed, "breast"),
                identityCn = IdentityKey,
                virgin = true,
                analVirgin = true,
                augmented = true
            };
        }

        public static string FactionFromAugSprite(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName))
            {
                return null;
            }

            string lower = spriteName.ToLowerInvariant();
            if (lower.StartsWith("augul", StringComparison.Ordinal))
            {
                return "上层区";
            }

            if (lower.StartsWith("augbm", StringComparison.Ordinal))
            {
                return "黑市";
            }

            if (lower.StartsWith("augll", StringComparison.Ordinal))
            {
                return "下层区";
            }

            return null;
        }
    }

    [HarmonyPatch(typeof(ClientFilter), nameof(ClientFilter.IsVanillaSpriteName))]
    static class AugVanillaSpritePatch
    {
        static void Postfix(string spriteName, ref bool __result)
        {
            if (!__result && AugmentSupport.IsAugSpriteName(spriteName))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(ClientFilter), nameof(ClientFilter.CanOverride))]
    static class AugCanOverridePatch
    {
        static void Postfix(StoreClient client, ref bool __result)
        {
            if (!__result && AugmentSupport.IsVanillaAug(client))
            {
                __result = true;
            }
        }
    }

    // 保留改造体 aug* 视觉特征：原 ForceFemale 会把 aug*Male* 换成普通人类女性立绘，这里改为对应阵营的 aug*Female*。
    [HarmonyPatch(typeof(PatchAllFemaleClients), nameof(PatchAllFemaleClients.ForceFemale))]
    static class AugForceFemalePatch
    {
        static bool Prefix(StoreClient client)
        {
            try
            {
                return !AugmentSupport.TryForceFemaleAugSprite(client);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 改造体立绘转换失败: " + ex.Message);
                return true;
            }
        }
    }

    // MakeDisguisedAug 在 AddClient 之后才改写 spriteName，可能把已转女性的顾客改回男性 aug* 或其他男性立绘。
    [HarmonyPatch(typeof(AugHelper), nameof(AugHelper.MakeDisguisedAug))]
    static class DisguisedAugForceFemalePatch
    {
        static void Postfix(StoreClient storeClient)
        {
            if (storeClient == null || !AugmentSupport.IsVanillaAug(storeClient))
            {
                return;
            }

            try
            {
                if (!AugmentSupport.TryForceFemaleAugSprite(storeClient))
                {
                    PatchAllFemaleClients.ForceFemale(storeClient);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 伪装改造体立绘处理失败: " + ex.Message);
            }
        }
    }

    [HarmonyPatch(typeof(ClientPool), nameof(ClientPool.CategoryOf), new[] { typeof(StoreClient) })]
    static class AugPoolCategoryPatch
    {
        static void Postfix(StoreClient client, ref string __result)
        {
            if (client != null && client.isAug)
            {
                __result = AugmentSupport.IdentityKey;
            }
        }
    }

    // 改造体不进入普通人类顾客池复用：避免覆盖伪装名/aug*立绘，也不把 aug* 立绘污染到普通顾客池。
    [HarmonyPatch(typeof(ClientPool), nameof(ClientPool.Resolve))]
    static class AugPoolResolvePatch
    {
        static bool Prefix(StoreClient client, ref ClientPool.CharacterData __result)
        {
            if (client == null || !client.isAug)
            {
                return true;
            }

            try
            {
                __result = AugmentSupport.CreateFreshAugCharacter(client);
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 改造体独立角色生成失败: " + ex.Message);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(ClientPool), nameof(ClientPool.SaveSocial))]
    static class AugPoolSkipSaveSocialPatch
    {
        static bool Prefix(string category)
        {
            return category != AugmentSupport.IdentityKey;
        }
    }

    [HarmonyPatch(typeof(MaidenIdentity), nameof(MaidenIdentity.FactionFromSprite))]
    static class AugFactionFromSpritePatch
    {
        static void Postfix(string spriteName, ref string __result)
        {
            string faction = AugmentSupport.FactionFromAugSprite(spriteName);
            if (!string.IsNullOrEmpty(faction))
            {
                __result = faction;
            }
        }
    }
}
