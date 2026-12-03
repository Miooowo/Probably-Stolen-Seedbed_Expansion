using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MidnightPawn.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lewd_Meme_Seedbed_Expansion
{
    static class ElectronicMaidenBadge
    {
        const string BadgeObjectName = "ElectronicMaidenBadge";
        const string BadgeTextObjectName = "ElectronicMaidenBadgeText";
        const string PillSpriteName = "ElectronicMaidenBadgePill";
        const string MachineStatusModId = "MachineStatusBadges";
        const string MachineStatusOverlayName = "MachineStatusBadges overlay";

        static readonly Color TextBaseColor = new Color(0.92f, 0.99f, 1f, 1f);
        static readonly Color PillBaseColor = Color.white;

        sealed class BadgeNodes
        {
            public TreeNodeRender RealRoot;
            public TreeNodeRender RealText;
            public TreeNodeRender FakeRoot;
            public TreeNodeRender FakeText;

            public void Dispose()
            {
                DestroyNode(RealRoot);
                DestroyNode(FakeRoot);
                RealRoot = null;
                RealText = null;
                FakeRoot = null;
                FakeText = null;
            }

            static void DestroyNode(TreeNodeRender node)
            {
                if (node != null && node.gameObject != null)
                {
                    UnityEngine.Object.Destroy(node.gameObject);
                }
            }
        }

        static bool enabled;
        static ConditionalWeakTable<GameItemElement, BadgeNodes> table = new ConditionalWeakTable<GameItemElement, BadgeNodes>();
        static readonly List<WeakReference<GameItemElement>> tracked = new List<WeakReference<GameItemElement>>();
        static readonly Vector3[] worldCornerScratch = new Vector3[4];

        static Texture2D pillTexture;
        static Sprite pillSprite;

        static bool configSubscribed;
        static ConfigEntry<bool> msbShowStatus;
        static ConfigEntry<bool> msbShowMeters;
        static ConfigEntry<string> msbStatusPosition;
        static ConfigEntry<string> msbMeterPosition;

        public static void Enable()
        {
            enabled = true;
            TryHookMachineStatusConfig();
            RefreshAllKnownOwned();
        }

        public static void Disable()
        {
            enabled = false;
            UnhookMachineStatusConfig();
            DisposeAllTracked();
            ReleasePillAsset();
        }

        public static void Refresh(GameItemElement element)
        {
            if (element == null || element.IsDestroyed())
            {
                return;
            }

            if (!enabled)
            {
                Remove(element);
                return;
            }

            if (!ElectronicBadgeRules.ShouldShow(element.IsTag(ElectronicMaiden.Marker), element.isDebugMenu))
            {
                Remove(element);
                return;
            }

            try
            {
                TryHookMachineStatusConfig();
                BadgeNodes nodes = GetOrCreate(element);
                if (nodes == null)
                {
                    return;
                }

                string label = LabelText();
                CornerOccupancy occupied = DetectOccupiedCorners(element);

                UpdateSide(
                    element.middle,
                    element.background,
                    ref nodes.RealRoot,
                    ref nodes.RealText,
                    element,
                    label,
                    occupied,
                    element.background != null && element.background.image != null && element.background.image.enabled,
                    element.background != null && element.background.image != null ? element.background.image.color : Color.white);

                UpdateSide(
                    element.fakeMiddle,
                    element.fakeBackground,
                    ref nodes.FakeRoot,
                    ref nodes.FakeText,
                    element,
                    label,
                    occupied,
                    element.fakeBackground != null && element.fakeBackground.image != null && element.fakeBackground.image.enabled,
                    element.fakeBackground != null && element.fakeBackground.image != null ? element.fakeBackground.image.color : Color.white);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 刷新电子苗床角标失败: " + ex.Message);
            }
        }

        public static void SyncRealVisibility(GameItemElement element, bool visible)
        {
            if (element == null || element.IsDestroyed())
            {
                return;
            }

            if (!enabled || !ElectronicBadgeRules.ShouldShow(element.IsTag(ElectronicMaiden.Marker), element.isDebugMenu))
            {
                Remove(element);
                return;
            }

            if (!table.TryGetValue(element, out BadgeNodes nodes) || nodes.RealRoot == null)
            {
                if (visible)
                {
                    Refresh(element);
                }

                return;
            }

            Color tint = element.background != null && element.background.image != null
                ? element.background.image.color
                : Color.white;
            ApplyVisibilityAndTint(nodes.RealRoot, nodes.RealText, visible, tint);
            if (visible)
            {
                BringToFront(nodes.RealRoot);
            }
        }

        public static void SyncFakeVisibility(GameItemElement element, bool visible, Color tint)
        {
            if (element == null || element.IsDestroyed())
            {
                return;
            }

            if (!enabled || !ElectronicBadgeRules.ShouldShow(element.IsTag(ElectronicMaiden.Marker), element.isDebugMenu))
            {
                Remove(element);
                return;
            }

            if (!table.TryGetValue(element, out BadgeNodes nodes) || nodes.FakeRoot == null)
            {
                if (visible)
                {
                    Refresh(element);
                }

                return;
            }

            if (visible)
            {
                string label = LabelText();
                CornerOccupancy occupied = DetectOccupiedCorners(element);
                UpdateSide(element.fakeMiddle, element.fakeBackground, ref nodes.FakeRoot, ref nodes.FakeText, element, label, occupied, true, tint);
            }
            else
            {
                ApplyVisibilityAndTint(nodes.FakeRoot, nodes.FakeText, false, tint);
            }
        }

        public static void RefreshFakePlacement(GameItemElement element)
        {
            if (!enabled || element == null || element.IsDestroyed())
            {
                return;
            }

            if (!ElectronicBadgeRules.ShouldShow(element.IsTag(ElectronicMaiden.Marker), element.isDebugMenu))
            {
                Remove(element);
                return;
            }

            if (!table.TryGetValue(element, out BadgeNodes nodes) || nodes.FakeRoot == null)
            {
                return;
            }

            bool visible = element.fakeBackground != null && element.fakeBackground.image != null && element.fakeBackground.image.enabled;
            Color tint = element.fakeBackground != null && element.fakeBackground.image != null
                ? element.fakeBackground.image.color
                : Color.white;
            string label = LabelText();
            CornerOccupancy occupied = DetectOccupiedCorners(element);
            UpdateSide(element.fakeMiddle, element.fakeBackground, ref nodes.FakeRoot, ref nodes.FakeText, element, label, occupied, visible, tint);
        }

        public static void OnPinOverlay(GameItemElement element)
        {
            if (!enabled || element == null || element.IsDestroyed())
            {
                return;
            }

            if (!ElectronicBadgeRules.ShouldShow(element.IsTag(ElectronicMaiden.Marker), element.isDebugMenu))
            {
                Remove(element);
                return;
            }

            if (table.TryGetValue(element, out BadgeNodes nodes))
            {
                BringToFront(nodes.RealRoot);
                BringToFront(nodes.FakeRoot);
            }
        }

        public static void OnWindowOpened(PixelWindow window)
        {
            if (!enabled || window == null || window.childElement == null)
            {
                return;
            }

            try
            {
                GraphNodeStorage storage = window.childElement as GraphNodeStorage;
                if (storage == null)
                {
                    return;
                }

                GameInventory direct = storage as GameInventory;
                if (direct != null)
                {
                    RefreshInventory(direct);
                    return;
                }

                List<GameInventory> inventories = GraphUtils.FindChildrenType<GameInventory>(storage);
                if (inventories == null)
                {
                    return;
                }

                for (int i = 0; i < inventories.Count; i++)
                {
                    RefreshInventory(inventories[i]);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 窗口打开时刷新电子苗床角标失败: " + ex.Message);
            }
        }

        public static void Remove(GameItemElement element)
        {
            if (element == null)
            {
                return;
            }

            if (table.TryGetValue(element, out BadgeNodes nodes))
            {
                nodes.Dispose();
                table.Remove(element);
            }

            CleanupOrphanNodes(element.middle);
            CleanupOrphanNodes(element.fakeMiddle);
        }

        static void RefreshInventory(GameInventory inventory)
        {
            if (inventory == null || inventory.childItems == null)
            {
                return;
            }

            List<GameItem> children = inventory.childItems;
            for (int i = 0; i < children.Count; i++)
            {
                GameItemElement element = children[i] as GameItemElement;
                if (element != null && element.IsTag(ElectronicMaiden.Marker))
                {
                    Refresh(element);
                }
            }
        }

        static void RefreshAllKnownOwned()
        {
            try
            {
                List<GameItem> owned = ItemLife.AllOwned();
                if (owned != null)
                {
                    for (int i = 0; i < owned.Count; i++)
                    {
                        GameItemElement element = owned[i] as GameItemElement;
                        if (element != null && element.IsTag(ElectronicMaiden.Marker))
                        {
                            Refresh(element);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 初始化电子苗床角标失败: " + ex.Message);
            }

            RefreshAllTracked();
        }

        static void RefreshAllTracked()
        {
            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                if (!tracked[i].TryGetTarget(out GameItemElement element) || element == null || element.IsDestroyed())
                {
                    tracked.RemoveAt(i);
                    continue;
                }

                Refresh(element);
            }
        }

        static void DisposeAllTracked()
        {
            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                if (tracked[i].TryGetTarget(out GameItemElement element) && element != null)
                {
                    Remove(element);
                }
            }

            tracked.Clear();
            table = new ConditionalWeakTable<GameItemElement, BadgeNodes>();
        }

        static BadgeNodes GetOrCreate(GameItemElement element)
        {
            if (table.TryGetValue(element, out BadgeNodes existing))
            {
                return existing;
            }

            BadgeNodes created = new BadgeNodes();
            table.Add(element, created);
            tracked.Add(new WeakReference<GameItemElement>(element));
            return created;
        }

        static string LabelText()
        {
            string text = Loc.Text("electronic_badge", "电子");
            return string.IsNullOrWhiteSpace(text) ? "电子" : text.Trim();
        }

        static void UpdateSide(
            TreeNodeRender parent,
            TreeNodeRender background,
            ref TreeNodeRender root,
            ref TreeNodeRender textNode,
            GameItemElement element,
            string label,
            CornerOccupancy occupied,
            bool visible,
            Color tint)
        {
            if (parent == null || parent.rectTransform == null)
            {
                return;
            }

            if (root == null)
            {
                CleanupOrphanNodes(parent);
                if (!CreateBadgeNodes(parent, out root, out textNode))
                {
                    return;
                }
            }

            if (root.rectTransform.parent != parent.rectTransform)
            {
                root.SetParent(parent);
            }

            ComputeCardBounds(parent, background, element, out float originX, out float originY, out float cardW, out float cardH);
            BadgePlacement placement = ElectronicBadgeRules.ComputePlacement(cardW, cardH, label, occupied);

            RectTransform rt = root.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.localScale = Vector3.one;
            rt.localEulerAngles = Vector3.zero;
            rt.sizeDelta = new Vector2(placement.Width, placement.Height);
            rt.anchoredPosition = new Vector2(originX + placement.X, originY - placement.YFromTop);

            if (textNode != null && textNode.text != null)
            {
                TextMeshProUGUI tmp = textNode.text;
                TMP_FontAsset resolvedFont = ResolveFont(tmp.font, label);
                if (resolvedFont != null && tmp.font != resolvedFont)
                {
                    tmp.font = resolvedFont;
                }

                if (tmp.text != label)
                {
                    tmp.text = label;
                }

                tmp.enableAutoSizing = false;
                tmp.fontSize = placement.FontSize;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.enableWordWrapping = false;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.raycastTarget = false;
            }

            ApplyVisibilityAndTint(root, textNode, visible, tint);
            if (visible)
            {
                BringToFront(root);
            }
        }

        static bool CreateBadgeNodes(TreeNodeRender parent, out TreeNodeRender root, out TreeNodeRender textNode)
        {
            root = null;
            textNode = null;
            if (RenderHandler.current == null || parent == null)
            {
                return false;
            }

            TreeNodeRender pill = TreeNodeRender.Instantiate();
            if (pill == null || pill.image == null || pill.rectTransform == null)
            {
                if (pill != null)
                {
                    UnityEngine.Object.Destroy(pill.gameObject);
                }

                return false;
            }

            pill.SetParent(parent);
            pill.gameObject.name = BadgeObjectName;
            pill.image.sprite = EnsurePillSprite();
            pill.image.type = Image.Type.Sliced;
            pill.image.pixelsPerUnitMultiplier = 1f;
            pill.image.color = PillBaseColor;
            pill.image.raycastTarget = false;
            pill.image.enabled = false;

            TreeNodeRender labelNode = TreeNodeRender.InstantiateText();
            if (labelNode == null || labelNode.text == null || labelNode.rectTransform == null)
            {
                if (labelNode != null)
                {
                    UnityEngine.Object.Destroy(labelNode.gameObject);
                }

                UnityEngine.Object.Destroy(pill.gameObject);
                return false;
            }

            labelNode.SetParent(pill);
            labelNode.gameObject.name = BadgeTextObjectName;
            RectTransform textRt = labelNode.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.pivot = new Vector2(0.5f, 0.5f);
            textRt.offsetMin = new Vector2(1.5f, 0.5f);
            textRt.offsetMax = new Vector2(-1.5f, -0.5f);
            textRt.localScale = Vector3.one;
            textRt.localEulerAngles = Vector3.zero;

            TextMeshProUGUI tmp = labelNode.text;
            tmp.color = TextBaseColor;
            tmp.raycastTarget = false;
            tmp.enabled = false;

            root = pill;
            textNode = labelNode;
            return true;
        }

        static void ApplyVisibilityAndTint(TreeNodeRender root, TreeNodeRender textNode, bool visible, Color itemTint)
        {
            if (root != null && root.image != null)
            {
                root.image.enabled = visible;
                root.image.color = new Color(
                    PillBaseColor.r * itemTint.r,
                    PillBaseColor.g * itemTint.g,
                    PillBaseColor.b * itemTint.b,
                    PillBaseColor.a * itemTint.a);
            }

            if (textNode != null && textNode.text != null)
            {
                textNode.text.enabled = visible;
                textNode.text.color = new Color(
                    TextBaseColor.r * itemTint.r,
                    TextBaseColor.g * itemTint.g,
                    TextBaseColor.b * itemTint.b,
                    TextBaseColor.a * itemTint.a);
            }
        }

        static void BringToFront(TreeNodeRender node)
        {
            if (node == null || node.rectTransform == null || node.image == null || !node.image.enabled)
            {
                return;
            }

            Transform parent = node.rectTransform.parent;
            if (parent != null && node.rectTransform.GetSiblingIndex() != parent.childCount - 1)
            {
                node.rectTransform.SetAsLastSibling();
            }
        }

        static void ComputeCardBounds(
            TreeNodeRender parent,
            TreeNodeRender background,
            GameItemElement element,
            out float originX,
            out float originY,
            out float width,
            out float height)
        {
            Rect parentRect = parent.rectTransform.rect;
            if (background != null && background.rectTransform != null)
            {
                Rect bgRect = background.rectTransform.rect;
                if (bgRect.width >= 1f && bgRect.height >= 1f)
                {
                    background.rectTransform.GetWorldCorners(worldCornerScratch);
                    float minX = float.PositiveInfinity;
                    float maxX = float.NegativeInfinity;
                    float minY = float.PositiveInfinity;
                    float maxY = float.NegativeInfinity;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 local = parent.rectTransform.InverseTransformPoint(worldCornerScratch[i]);
                        if (local.x < minX) minX = local.x;
                        if (local.x > maxX) maxX = local.x;
                        if (local.y < minY) minY = local.y;
                        if (local.y > maxY) maxY = local.y;
                    }

                    float projectedW = maxX - minX;
                    float projectedH = maxY - minY;
                    if (projectedW >= 8f && projectedH >= 8f)
                    {
                        originX = minX - parentRect.xMin;
                        originY = maxY - parentRect.yMax;
                        width = projectedW;
                        height = projectedH;
                        return;
                    }
                }
            }

            if (parentRect.width >= 8f && parentRect.height >= 8f)
            {
                originX = 0f;
                originY = 0f;
                width = parentRect.width;
                height = parentRect.height;
                return;
            }

            int grid = UISettings.current != null && UISettings.current.gridSize > 0 ? UISettings.current.gridSize : 16;
            GridShape shape = element.modifiedShape ?? element.shape;
            originX = 0f;
            originY = 0f;
            width = shape != null && shape.width > 0 ? shape.width * grid : 64f;
            height = shape != null && shape.height > 0 ? shape.height * grid : 64f;
        }

        static CornerOccupancy DetectOccupiedCorners(GameItemElement element)
        {
            CornerOccupancy occupied = CornerOccupancy.None;

            // 1. Respect Workshop 3830844233 (MachineStatusBadges) configured corners via native ModConfig.Find
            //    (zero reflection, zero dependency on MachineStatusBadges.dll).
            ModConfig msbConfig = ModConfig.Find(MachineStatusModId);
            if (msbConfig != null)
            {
                bool showStatus = ReadBool(msbConfig, "showStatus", true);
                bool showMeters = ReadBool(msbConfig, "showMeters", true);
                string statusPos = ReadString(msbConfig, "statusPosition", null);
                string meterPos = ReadString(msbConfig, "meterPosition", null);
                occupied |= ElectronicBadgeRules.OccupiedByMachineStatusBadges(true, showStatus, statusPos, showMeters, meterPos);
            }

            // 2. Inspect live sibling nodes on middle & handler for vanilla / third-party corner overlays.
            if (element.middle != null)
            {
                Transform middleTransform = element.middle.transform;
                for (int i = 0; i < middleTransform.childCount; i++)
                {
                    Transform child = middleTransform.GetChild(i);
                    if (child == null || !child.gameObject.activeSelf || child.name == BadgeObjectName)
                    {
                        continue;
                    }

                    if (child.name == "MarkOverlay")
                    {
                        Image img = child.GetComponent<Image>();
                        if (img != null && img.enabled)
                        {
                            occupied |= CornerOccupancy.TopLeft;
                        }

                        continue;
                    }

                    if (child.name == MachineStatusOverlayName)
                    {
                        Image img = child.GetComponent<Image>();
                        if (img != null && img.enabled && msbConfig == null)
                        {
                            // Fallback if overlay exists without ModConfig: reserve default 3830844233 corners.
                            occupied |= CornerOccupancy.TopRight | CornerOccupancy.BottomLeft;
                        }

                        continue;
                    }

                    TextMeshProUGUI text = child.GetComponent<TextMeshProUGUI>();
                    if (text != null && text.enabled && !string.IsNullOrEmpty(text.text))
                    {
                        // Vanilla stackCountText sits at TopLeft of middle.
                        occupied |= CornerOccupancy.TopLeft;
                    }
                }
            }

            if (element.handler != null)
            {
                Transform handlerTransform = element.handler.transform;
                for (int i = 0; i < handlerTransform.childCount; i++)
                {
                    Transform child = handlerTransform.GetChild(i);
                    if (child == null || !child.gameObject.activeSelf)
                    {
                        continue;
                    }

                    if (child.name == "SND_Lock")
                    {
                        occupied |= CornerOccupancy.BottomRight;
                    }
                    else if (child.name == "SND_Page")
                    {
                        occupied |= CornerOccupancy.BottomLeft;
                    }
                    else if (child.name == "SND_Label")
                    {
                        RectTransform labelRt = child as RectTransform;
                        RectTransform handlerRt = element.handler.rectTransform;
                        if (labelRt != null && handlerRt != null && handlerRt.rect.height > 1f)
                        {
                            float relY = labelRt.anchoredPosition.y / handlerRt.rect.height;
                            if (relY >= 0.55f)
                            {
                                occupied |= CornerOccupancy.TopLeft | CornerOccupancy.TopRight;
                            }
                            else if (relY <= 0.25f)
                            {
                                occupied |= CornerOccupancy.BottomLeft | CornerOccupancy.BottomRight;
                            }
                        }
                    }
                }
            }

            return occupied;
        }

        static bool ReadBool(ModConfig config, string key, bool fallback)
        {
            ConfigEntry entry = config.Get(key);
            if (entry != null && entry.BoxedValue is bool value)
            {
                return value;
            }

            return fallback;
        }

        static string ReadString(ModConfig config, string key, string fallback)
        {
            ConfigEntry entry = config.Get(key);
            if (entry != null && entry.BoxedValue is string value)
            {
                return value;
            }

            return fallback;
        }

        static void TryHookMachineStatusConfig()
        {
            if (configSubscribed)
            {
                return;
            }

            ModConfig cfg = ModConfig.Find(MachineStatusModId);
            if (cfg == null)
            {
                return;
            }

            msbShowStatus = cfg.Get("showStatus") as ConfigEntry<bool>;
            msbShowMeters = cfg.Get("showMeters") as ConfigEntry<bool>;
            msbStatusPosition = cfg.Get("statusPosition") as ConfigEntry<string>;
            msbMeterPosition = cfg.Get("meterPosition") as ConfigEntry<string>;

            if (msbShowStatus != null) msbShowStatus.OnChanged += OnMachineStatusBoolChanged;
            if (msbShowMeters != null) msbShowMeters.OnChanged += OnMachineStatusBoolChanged;
            if (msbStatusPosition != null) msbStatusPosition.OnChanged += OnMachineStatusStringChanged;
            if (msbMeterPosition != null) msbMeterPosition.OnChanged += OnMachineStatusStringChanged;
            configSubscribed = true;
        }

        static void UnhookMachineStatusConfig()
        {
            if (!configSubscribed)
            {
                return;
            }

            if (msbShowStatus != null) msbShowStatus.OnChanged -= OnMachineStatusBoolChanged;
            if (msbShowMeters != null) msbShowMeters.OnChanged -= OnMachineStatusBoolChanged;
            if (msbStatusPosition != null) msbStatusPosition.OnChanged -= OnMachineStatusStringChanged;
            if (msbMeterPosition != null) msbMeterPosition.OnChanged -= OnMachineStatusStringChanged;
            msbShowStatus = null;
            msbShowMeters = null;
            msbStatusPosition = null;
            msbMeterPosition = null;
            configSubscribed = false;
        }

        static void OnMachineStatusBoolChanged(bool _)
        {
            if (enabled)
            {
                RefreshAllTracked();
            }
        }

        static void OnMachineStatusStringChanged(string _)
        {
            if (enabled)
            {
                RefreshAllTracked();
            }
        }

        static void CleanupOrphanNodes(TreeNodeRender parent)
        {
            if (parent == null)
            {
                return;
            }

            Transform t = parent.transform;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Transform child = t.GetChild(i);
                if (child != null && child.name == BadgeObjectName)
                {
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }
        }

        static TMP_FontAsset ResolveFont(TMP_FontAsset current, string label)
        {
            if (FontSupports(current, label))
            {
                return current;
            }

            FontLoader loader = FontLoader.Instance;
            if (loader != null)
            {
                bool hasCjk = ContainsCjk(label);
                if (hasCjk && FontSupports(loader.simplifiedChineseFont, label))
                {
                    return loader.simplifiedChineseFont;
                }

                if (FontSupports(loader.notoSans_Bold, label))
                {
                    return loader.notoSans_Bold;
                }

                if (FontSupports(loader.notoSans, label))
                {
                    return loader.notoSans;
                }

                if (FontSupports(loader.simplifiedChineseFont, label))
                {
                    return loader.simplifiedChineseFont;
                }
            }

            if (TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            return current;
        }

        static bool FontSupports(TMP_FontAsset font, string label)
        {
            if (font == null || string.IsNullOrEmpty(label))
            {
                return false;
            }

            try
            {
                return font.HasCharacters(label);
            }
            catch
            {
                return false;
            }
        }

        static bool ContainsCjk(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] >= '\u2E80')
                {
                    return true;
                }
            }

            return false;
        }

        // Crisp 16x16 9-slice pixel-art chamfered pill:
        // 1px dark outer rim (#0A0E18F0), 1px cyber-cyan frame (#48E0F5FF), dark slate fill (#161C2CEB).
        static Sprite EnsurePillSprite()
        {
            if (pillSprite != null)
            {
                return pillSprite;
            }

            const int size = 16;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 rim = new Color32(10, 14, 24, 240);
            Color32 border = new Color32(72, 224, 245, 255);
            Color32 fill = new Color32(22, 28, 44, 235);

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool cornerOuter = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
                    bool edgeOuter = x == 0 || x == size - 1 || y == 0 || y == size - 1;
                    bool edgeInner = x == 1 || x == size - 2 || y == 1 || y == size - 2;

                    Color32 c;
                    if (cornerOuter)
                    {
                        c = clear;
                    }
                    else if (edgeOuter)
                    {
                        c = rim;
                    }
                    else if (edgeInner)
                    {
                        c = border;
                    }
                    else
                    {
                        c = fill;
                    }

                    pixels[y * size + x] = c;
                }
            }

            pillTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
                hideFlags = HideFlags.HideAndDontSave
            };
            pillTexture.SetPixels32(pixels);
            pillTexture.Apply(false, true);

            pillSprite = Sprite.Create(
                pillTexture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(2f, 2f, 2f, 2f));
            pillSprite.name = PillSpriteName;
            pillSprite.hideFlags = HideFlags.HideAndDontSave;
            return pillSprite;
        }

        static void ReleasePillAsset()
        {
            if (pillSprite != null)
            {
                UnityEngine.Object.Destroy(pillSprite);
                pillSprite = null;
            }

            if (pillTexture != null)
            {
                UnityEngine.Object.Destroy(pillTexture);
                pillTexture = null;
            }
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.HandleInnateModSprite))]
    static class ElectronicBadgeDrawPatch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.Refresh(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.ValidatePartialSprite))]
    [HarmonyPriority(Priority.Last)]
    static class ElectronicBadgePartialSpritePatch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.Refresh(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), "UpdatePinOverlay")]
    static class ElectronicBadgePinLayerPatch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.OnPinOverlay(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.ToggleBackground), new[] { typeof(bool), typeof(float), typeof(float) })]
    static class ElectronicBadgeRealVisibilityPatch
    {
        static void Postfix(GameItemElement __instance, bool __0)
        {
            ElectronicMaidenBadge.SyncRealVisibility(__instance, __0);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.ToggleFakeBackground), new[] { typeof(bool), typeof(Vector4) })]
    static class ElectronicBadgeFakeVisibilityPatch
    {
        static void Postfix(GameItemElement __instance, bool __0, Vector4 __1)
        {
            ElectronicMaidenBadge.SyncFakeVisibility(__instance, __0, (Color)__1);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.UpdateRectTransform))]
    static class ElectronicBadgeTransformPatch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.Refresh(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.GridFlipX))]
    static class ElectronicBadgeFlipXPatch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.RefreshFakePlacement(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.GridFlipY))]
    static class ElectronicBadgeFlipYPatch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.RefreshFakePlacement(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.GridRotCCW))]
    static class ElectronicBadgeRotCCWPatch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.RefreshFakePlacement(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.GridRotCW))]
    static class ElectronicBadgeRotCWPatch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.RefreshFakePlacement(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.GridRot180))]
    static class ElectronicBadgeRot180Patch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.RefreshFakePlacement(__instance);
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.Destroy))]
    static class ElectronicBadgeDestroyPatch
    {
        static void Postfix(GameItemElement __instance)
        {
            ElectronicMaidenBadge.Remove(__instance);
        }
    }

    [HarmonyPatch(typeof(PixelWindow), nameof(PixelWindow.Show), new Type[0])]
    static class ElectronicBadgeShowWindowPatch
    {
        static void Postfix(PixelWindow __instance)
        {
            ElectronicMaidenBadge.OnWindowOpened(__instance);
        }
    }

    [HarmonyPatch(typeof(PixelWindow), nameof(PixelWindow.Show), new[] { typeof(Vector2), typeof(Vector2), typeof(bool) })]
    static class ElectronicBadgeShowPositionedWindowPatch
    {
        static void Postfix(PixelWindow __instance)
        {
            ElectronicMaidenBadge.OnWindowOpened(__instance);
        }
    }
}
