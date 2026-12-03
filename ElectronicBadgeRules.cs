using System;

namespace Lewd_Meme_Seedbed_Expansion
{
    public enum BadgeCorner
    {
        TopLeft = 0,
        TopRight = 1,
        BottomLeft = 2,
        BottomRight = 3
    }

    [Flags]
    public enum CornerOccupancy
    {
        None = 0,
        TopLeft = 1 << 0,
        TopRight = 1 << 1,
        BottomLeft = 1 << 2,
        BottomRight = 1 << 3
    }

    public readonly struct BadgePlacement
    {
        public readonly BadgeCorner Corner;
        public readonly float X;
        public readonly float YFromTop;
        public readonly float Width;
        public readonly float Height;
        public readonly float FontSize;
        public readonly bool InsetDodged;

        public BadgePlacement(BadgeCorner corner, float x, float yFromTop, float width, float height, float fontSize, bool insetDodged)
        {
            Corner = corner;
            X = x;
            YFromTop = yFromTop;
            Width = width;
            Height = height;
            FontSize = fontSize;
            InsetDodged = insetDodged;
        }
    }

    public static class ElectronicBadgeRules
    {
        public const float EdgeMargin = 1f;
        public const float DefaultDodgeInsetY = 12f;
        public const float HorizontalPadding = 6f;
        public const float VerticalPadding = 4f;
        public const float MinFontSize = 5f;
        public const float LargeCardFontSize = 8f;
        public const float SmallCardFontSize = 6.5f;
        public const float MinBadgeHeight = 9f;
        public const float MaxBadgeHeight = 13f;

        static readonly BadgeCorner[] PriorityOrder =
        {
            BadgeCorner.TopLeft,
            BadgeCorner.TopRight,
            BadgeCorner.BottomRight,
            BadgeCorner.BottomLeft
        };

        public static bool ShouldShow(bool hasElectronicMarker, bool isDebugMenu)
        {
            return hasElectronicMarker && !isDebugMenu;
        }

        public static CornerOccupancy FlagOf(BadgeCorner corner)
        {
            switch (corner)
            {
                case BadgeCorner.TopLeft:
                    return CornerOccupancy.TopLeft;
                case BadgeCorner.TopRight:
                    return CornerOccupancy.TopRight;
                case BadgeCorner.BottomLeft:
                    return CornerOccupancy.BottomLeft;
                case BadgeCorner.BottomRight:
                    return CornerOccupancy.BottomRight;
                default:
                    return CornerOccupancy.None;
            }
        }

        // Matches Workshop 3830844233 (MachineStatusBadges) Mod.Corners strings as well as short/localized variants.
        public static BadgeCorner ParseMachineStatusCorner(string value, BadgeCorner fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            string trimmed = value.Trim();
            if (trimmed.IndexOf("左上", StringComparison.Ordinal) >= 0
                || trimmed.IndexOf("Top left", StringComparison.OrdinalIgnoreCase) >= 0
                || string.Equals(trimmed, "TopLeft", StringComparison.OrdinalIgnoreCase))
            {
                return BadgeCorner.TopLeft;
            }

            if (trimmed.IndexOf("右上", StringComparison.Ordinal) >= 0
                || trimmed.IndexOf("Top right", StringComparison.OrdinalIgnoreCase) >= 0
                || string.Equals(trimmed, "TopRight", StringComparison.OrdinalIgnoreCase))
            {
                return BadgeCorner.TopRight;
            }

            if (trimmed.IndexOf("左下", StringComparison.Ordinal) >= 0
                || trimmed.IndexOf("Bottom left", StringComparison.OrdinalIgnoreCase) >= 0
                || string.Equals(trimmed, "BottomLeft", StringComparison.OrdinalIgnoreCase))
            {
                return BadgeCorner.BottomLeft;
            }

            if (trimmed.IndexOf("右下", StringComparison.Ordinal) >= 0
                || trimmed.IndexOf("Bottom right", StringComparison.OrdinalIgnoreCase) >= 0
                || string.Equals(trimmed, "BottomRight", StringComparison.OrdinalIgnoreCase))
            {
                return BadgeCorner.BottomRight;
            }

            return fallback;
        }

        public static CornerOccupancy OccupiedByMachineStatusBadges(
            bool modPresent,
            bool showStatus,
            string statusPosition,
            bool showMeters,
            string meterPosition)
        {
            if (!modPresent)
            {
                return CornerOccupancy.None;
            }

            CornerOccupancy occupied = CornerOccupancy.None;
            if (showStatus)
            {
                occupied |= FlagOf(ParseMachineStatusCorner(statusPosition, BadgeCorner.TopRight));
            }

            if (showMeters)
            {
                occupied |= FlagOf(ParseMachineStatusCorner(meterPosition, BadgeCorner.BottomLeft));
            }

            return occupied;
        }

        public static BadgeCorner ChooseCorner(CornerOccupancy occupied, out bool insetDodged)
        {
            for (int i = 0; i < PriorityOrder.Length; i++)
            {
                BadgeCorner candidate = PriorityOrder[i];
                if ((occupied & FlagOf(candidate)) == 0)
                {
                    insetDodged = false;
                    return candidate;
                }
            }

            insetDodged = true;
            return BadgeCorner.TopLeft;
        }

        public static float EstimateTextEmWidth(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return 1f;
            }

            float units = 0f;
            for (int i = 0; i < label.Length; i++)
            {
                char c = label[i];
                if (c >= '\u2E80')
                {
                    units += 1f;
                }
                else if (c >= 'A' && c <= 'Z')
                {
                    units += 0.62f;
                }
                else
                {
                    units += 0.55f;
                }
            }

            return units < 1f ? 1f : units;
        }

        public static BadgePlacement ComputePlacement(
            float cardWidth,
            float cardHeight,
            string label,
            CornerOccupancy occupied,
            float dodgeInsetY = DefaultDodgeInsetY)
        {
            float safeW = cardWidth > 1f ? cardWidth : 64f;
            float safeH = cardHeight > 1f ? cardHeight : 64f;
            float maxW = Math.Max(12f, safeW - EdgeMargin * 2f);
            float maxH = Math.Max(MinBadgeHeight, safeH - EdgeMargin * 2f);

            float emWidth = EstimateTextEmWidth(label);
            float targetFont = safeW >= 48f && safeH >= 48f ? LargeCardFontSize : SmallCardFontSize;
            float fontSize = targetFont;
            float rawWidth = (float)Math.Ceiling(emWidth * fontSize + HorizontalPadding);
            if (rawWidth > maxW)
            {
                float availText = Math.Max(4f, maxW - HorizontalPadding);
                float scaled = availText / emWidth;
                if (scaled < MinFontSize)
                {
                    scaled = MinFontSize;
                }
                else if (scaled > targetFont)
                {
                    scaled = targetFont;
                }

                fontSize = scaled;
                rawWidth = maxW;
            }

            float width = rawWidth > maxW ? maxW : rawWidth;
            float height = (float)Math.Ceiling(fontSize + VerticalPadding);
            if (height < MinBadgeHeight)
            {
                height = MinBadgeHeight;
            }

            float heightCap = Math.Min(MaxBadgeHeight, maxH);
            if (height > heightCap)
            {
                height = heightCap;
            }

            bool insetDodged;
            BadgeCorner corner = ChooseCorner(occupied, out insetDodged);

            bool isRight = corner == BadgeCorner.TopRight || corner == BadgeCorner.BottomRight;
            bool isBottom = corner == BadgeCorner.BottomLeft || corner == BadgeCorner.BottomRight;

            float x = isRight ? Math.Max(EdgeMargin, safeW - EdgeMargin - width) : EdgeMargin;
            float dodge = insetDodged && dodgeInsetY > 0f ? dodgeInsetY : 0f;
            float maxTop = Math.Max(EdgeMargin, safeH - EdgeMargin - height);
            float yFromTop = isBottom
                ? Math.Max(EdgeMargin, safeH - EdgeMargin - height - dodge)
                : Math.Min(maxTop, EdgeMargin + dodge);

            return new BadgePlacement(corner, x, yFromTop, width, height, fontSize, insetDodged);
        }
    }
}
