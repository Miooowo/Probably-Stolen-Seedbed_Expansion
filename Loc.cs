using System;

namespace Lewd_Meme_Seedbed_Expansion
{
    static class Loc
    {
        public static string Text(string key, string fallback)
        {
            return Text(key, fallback, Array.Empty<object>());
        }

        public static string Text(string key, string fallback, params object[] args)
        {
            try
            {
                string found = ModHelper.GetLocalized(ModEntry.ModId, key, args);
                if (!string.IsNullOrEmpty(found) && found != key)
                {
                    return found;
                }
            }
            catch (Exception)
            {
            }

            if (args != null && args.Length > 0)
            {
                try
                {
                    return string.Format(fallback, args);
                }
                catch (FormatException)
                {
                    return fallback;
                }
            }

            return fallback;
        }
    }
}
