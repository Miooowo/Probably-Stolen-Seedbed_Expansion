using MidnightPawn.Game;

namespace Lewd_Meme_Seedbed_Expansion
{
    // 伦警官运行时识别：稳定身份键 + 立绘源，兼容旧 special:security* 捕获。
    static class OfficerLun
    {
        public const string Marker = "OFFICER_LUN_MAIDEN";
        public const string IdentityKey = OfficerLunRules.IdentityKey;
        public const string SpriteName = OfficerLunRules.SpriteName;

        public static bool Is(StoreClient client)
        {
            if (client == null)
            {
                return false;
            }

            return OfficerLunRules.IsClient(client.identifier, client.spriteName, client.displayName);
        }

        public static bool IsMaiden(GameItem item)
        {
            if (item == null || !item.IsTag("MAIDEN_FEMALE"))
            {
                return false;
            }

            if (item.IsTag(Marker))
            {
                return true;
            }

            string key = ItemFactory.GetStr(item, "MAIDEN_IDENTITY_KEY");
            string spriteSrc = ItemFactory.GetStr(item, "MAIDEN_SPRITE_SRC");
            string name = ItemFactory.GetStr(item, "MAIDEN_NAME");
            if (!OfficerLunRules.IsMaiden(key, spriteSrc, name)
                && !OfficerLunRules.IsDisplayName(item.name))
            {
                return false;
            }

            item.EnableTag(Marker);
            Normalize(item);
            return true;
        }

        public static void Normalize(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            string key = ItemFactory.GetStr(item, "MAIDEN_IDENTITY_KEY");
            string spriteSrc = ItemFactory.GetStr(item, "MAIDEN_SPRITE_SRC");
            string name = ItemFactory.GetStr(item, "MAIDEN_NAME");
            if (string.IsNullOrEmpty(name))
            {
                name = item.name;
            }

            string stable = OfficerLunRules.PreferStableKey(key, spriteSrc, name);
            if (!string.IsNullOrEmpty(stable) && stable != key)
            {
                ItemFactory.SetStr(item, "MAIDEN_IDENTITY_KEY", stable);
            }

            if (string.IsNullOrEmpty(spriteSrc) && OfficerLunRules.IsDisplayName(name))
            {
                ItemFactory.SetStr(item, "MAIDEN_SPRITE_SRC", SpriteName);
            }

            item.EnableTag(Marker);
            item.EnableTag(SpecialNpc.Marker);
        }

        public static void Keep(GameItem maiden, GameItem source)
        {
            if (maiden == null || source == null)
            {
                return;
            }

            if (!source.IsTag(Marker) && !OfficerLunRules.IsMaiden(
                    ItemFactory.GetStr(source, "MAIDEN_IDENTITY_KEY"),
                    ItemFactory.GetStr(source, "MAIDEN_SPRITE_SRC"),
                    ItemFactory.GetStr(source, "MAIDEN_NAME")))
            {
                return;
            }

            Normalize(maiden);
        }
    }
}
