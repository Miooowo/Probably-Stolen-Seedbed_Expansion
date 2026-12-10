namespace Lewd_Meme_Seedbed_Expansion
{
    // 「侵蚀免费领取柜台上在售苗床」的纯匹配规则：
    // 访客为特殊 NPC 拓展中的导师/乔/房东/杰克逊/乔治奥/亚瑟时，
    // 仅认领柜台上未持有、且带对应访客标记（或导师立绘兜底）的 maiden_lower。
    public static class ListedSeedbedRules
    {
        public const string MarkerMentor = "LEWD_MEME_SPECIALNPC_MENTOR";
        public const string MarkerJoe = "LEWD_MEME_SPECIALNPC_JOE";
        public const string MarkerLandlord = "LEWD_MEME_SPECIALNPC_LANDLORD";
        public const string MarkerJackson = "LEWD_MEME_SPECIALNPC_JACKSON";
        public const string MarkerGeorgio = "LEWD_MEME_SPECIALNPC_GEORGIO";
        public const string MarkerArthur = "LEWD_MEME_SPECIALNPC_ARTHUR";

        public const string KeyMentor = "mentor";
        public const string KeyJoe = "joe";
        public const string KeyLandlord = "landlord";
        public const string KeyJackson = "jackson";
        public const string KeyGeorgio = "georgio";
        public const string KeyArthur = "arthur";

        public const string MentorSpriteSrc = "mentor";
        public const string MentorItemNameFallback = "导师";

        public static string ResolveVisitorKey(string clientId, bool isMentor, bool isJacksonByName)
        {
            if (isMentor)
            {
                return KeyMentor;
            }

            if (string.IsNullOrEmpty(clientId))
            {
                return null;
            }

            if (clientId == "lewd_meme_SpecialNPC.mentor" || clientId == "lewd_meme_SpecialNPC.iris")
            {
                return KeyMentor;
            }

            if (clientId == "lewd_meme_SpecialNPC.joe" || clientId == "lewd_meme_SpecialNPC.vera")
            {
                return KeyJoe;
            }

            if (clientId == "lewd_meme_SpecialNPC.landlord")
            {
                return KeyLandlord;
            }

            if (clientId == "lewd_meme_SpecialNPC.jackson")
            {
                return KeyJackson;
            }

            if (clientId == "lewd_meme_SpecialNPC.georgio")
            {
                return KeyGeorgio;
            }

            if (clientId == "lewd_meme_SpecialNPC.arthur")
            {
                return KeyArthur;
            }

            // 原版杰克逊商店访客也会被名字识别，但没有 SpecialNPC 上架苗床，不能按 jackson 键领取。
            if (isJacksonByName)
            {
                return null;
            }

            return null;
        }

        public static string MarkerForKey(string visitorKey)
        {
            if (visitorKey == KeyMentor)
            {
                return MarkerMentor;
            }

            if (visitorKey == KeyJoe)
            {
                return MarkerJoe;
            }

            if (visitorKey == KeyLandlord)
            {
                return MarkerLandlord;
            }

            if (visitorKey == KeyJackson)
            {
                return MarkerJackson;
            }

            if (visitorKey == KeyGeorgio)
            {
                return MarkerGeorgio;
            }

            if (visitorKey == KeyArthur)
            {
                return MarkerArthur;
            }

            return null;
        }

        public static string CaptureIdentityKey(string visitorKey)
        {
            if (visitorKey == KeyMentor)
            {
                return FamiliarBodyMatchRules.MentorIdentityKey;
            }

            if (visitorKey == KeyJackson)
            {
                return "special:inventor";
            }

            if (string.IsNullOrEmpty(visitorKey))
            {
                return null;
            }

            return "special:lewd_meme_SpecialNPC." + visitorKey;
        }

        public static bool IsMatchingListing(
            string visitorKey,
            bool itemIsMaidenLower,
            bool itemIsOwned,
            bool hasMentorMarker,
            bool hasJoeMarker,
            bool hasLandlordMarker,
            bool hasJacksonMarker,
            bool hasGeorgioMarker,
            bool hasArthurMarker,
            string spriteSrc,
            string itemName,
            string mentorLocalizedName)
        {
            if (string.IsNullOrEmpty(visitorKey) || !itemIsMaidenLower || itemIsOwned)
            {
                return false;
            }

            if (visitorKey == KeyMentor)
            {
                if (hasMentorMarker)
                {
                    return true;
                }

                string mentorName = string.IsNullOrEmpty(mentorLocalizedName)
                    ? MentorItemNameFallback
                    : mentorLocalizedName;
                return spriteSrc == MentorSpriteSrc && itemName == mentorName;
            }

            if (visitorKey == KeyJoe)
            {
                return hasJoeMarker;
            }

            if (visitorKey == KeyLandlord)
            {
                return hasLandlordMarker;
            }

            if (visitorKey == KeyJackson)
            {
                return hasJacksonMarker;
            }

            if (visitorKey == KeyGeorgio)
            {
                return hasGeorgioMarker;
            }

            if (visitorKey == KeyArthur)
            {
                return hasArthurMarker;
            }

            return false;
        }
    }
}
