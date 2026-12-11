using System;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 原版具名治安角色 officer_lun（中文常显示为「伦警官」）：
    // 主模组 SpecialClients 因 sprite 含 "lun" / 显示名含「警官」将其排除出 GuestBox，
    // 改走本模组 SpecialNpc；若按来访 identifier 生成 special:… 键，
    // 同脸不同来访类型（检查 / 征用采购等）会与已捕获苗床对不上。
    public static class OfficerLunRules
    {
        public const string SpriteName = "officer_lun";
        public const string IdentityKey = "special:officer_lun";
        public const string DisplayNameHint = "伦警官";

        static readonly string[] LegacyIdentityKeys =
        {
            "special:securityInspector",
            "special:secRequisitionOfficer",
            "special:securityOfficer",
            "special:securityOfficerRevokePermit",
            "special:securityOfficerAugAllClear",
        };

        public static bool IsSprite(string spriteName)
        {
            return !string.IsNullOrEmpty(spriteName)
                && spriteName.Equals(SpriteName, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsDisplayName(string displayName)
        {
            return !string.IsNullOrEmpty(displayName)
                && displayName.IndexOf(DisplayNameHint, StringComparison.Ordinal) >= 0;
        }

        public static bool IsClient(string identifier, string spriteName, string displayName)
        {
            if (IsSprite(spriteName) || IsDisplayName(displayName))
            {
                return true;
            }

            return !string.IsNullOrEmpty(identifier)
                && identifier.Equals("lun", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsLegacyIdentityKey(string identityKey)
        {
            if (string.IsNullOrEmpty(identityKey))
            {
                return false;
            }

            for (int i = 0; i < LegacyIdentityKeys.Length; i++)
            {
                if (identityKey.Equals(LegacyIdentityKeys[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // 苗床是否属于伦警官：稳定键、officer_lun 立绘源，或旧来访键+伦警官名。
        public static bool IsMaiden(string identityKey, string spriteSrc, string itemName = null)
        {
            if (IsSprite(spriteSrc))
            {
                return true;
            }

            if (!string.IsNullOrEmpty(identityKey)
                && identityKey.Equals(IdentityKey, StringComparison.Ordinal))
            {
                return true;
            }

            return IsLegacyIdentityKey(identityKey) && IsDisplayName(itemName);
        }

        // 访客/客人格身份键归一：立绘或显示名指向伦警官时落到稳定键。
        public static string PreferStableKey(string existingKey, string spriteName, string displayName)
        {
            if (IsSprite(spriteName) || IsDisplayName(displayName))
            {
                return IdentityKey;
            }

            if (!string.IsNullOrEmpty(existingKey)
                && existingKey.Equals(IdentityKey, StringComparison.Ordinal))
            {
                return IdentityKey;
            }

            return existingKey;
        }
    }
}
