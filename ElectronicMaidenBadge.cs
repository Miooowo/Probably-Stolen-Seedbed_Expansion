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
        const string BadgeSpritePrefix = "ElectronicMaidenBadgeSprite_";
        const string MachineStatusModId = "MachineStatusBadges";
        const string MachineStatusOverlayName = "MachineStatusBadges overlay";

        sealed class BadgeNodes
        {
            public TreeNodeRender RealRoot;
            public TreeNodeRender FakeRoot;

            public void Dispose()
            {
                DestroyNode(RealRoot);
                DestroyNode(FakeRoot);
                RealRoot = null;
                FakeRoot = null;
            }

            static void DestroyNode(TreeNodeRender node)
            {
                if (node != null && node.gameObject != null)
                {
                    UnityEngine.Object.Destroy(node.gameObject);
                }
            }
        }

        sealed class CachedBadgeSprite
        {
            public Texture2D Texture;
            public Sprite Sprite;

            public void Dispose()
            {
                if (Sprite != null)
                {
                    UnityEngine.Object.Destroy(Sprite);
                    Sprite = null;
                }

                if (Texture != null)
                {
                    UnityEngine.Object.Destroy(Texture);
                    Texture = null;
                }
            }
        }

        static bool enabled;
        static ConditionalWeakTable<GameItemElement, BadgeNodes> table = new ConditionalWeakTable<GameItemElement, BadgeNodes>();
        static readonly List<WeakReference<GameItemElement>> tracked = new List<WeakReference<GameItemElement>>();
        static readonly Vector3[] worldCornerScratch = new Vector3[4];
        static readonly Dictionary<string, CachedBadgeSprite> spriteCache = new Dictionary<string, CachedBadgeSprite>(StringComparer.Ordinal);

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
            ReleaseSpriteCache();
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
                    element,
                    label,
                    occupied,
                    element.background != null && element.background.image != null && element.background.image.enabled,
                    element.background != null && element.background.image != null ? element.background.image.color : Color.white);

                UpdateSide(
                    element.fakeMiddle,
                    element.fakeBackground,
                    ref nodes.FakeRoot,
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
            ApplyVisibilityAndTint(nodes.RealRoot, visible, tint);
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
                UpdateSide(element.fakeMiddle, element.fakeBackground, ref nodes.FakeRoot, element, label, occupied, true, tint);
            }
            else
            {
                ApplyVisibilityAndTint(nodes.FakeRoot, false, tint);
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
            UpdateSide(element.fakeMiddle, element.fakeBackground, ref nodes.FakeRoot, element, label, occupied, visible, tint);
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
                if (!CreateBadgeNode(parent, out root))
                {
                    return;
                }
            }

            if (root.rectTransform.parent != parent.rectTransform)
            {
                root.SetParent(parent);
            }

            Sprite sprite = GetOrCreateBadgeSprite(label);
            if (root.image != null && root.image.sprite != sprite)
            {
                root.image.sprite = sprite;
                root.image.type = Image.Type.Simple;
                root.image.preserveAspect = false;
                root.image.raycastTarget = false;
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

            ApplyVisibilityAndTint(root, visible, tint);
            if (visible)
            {
                BringToFront(root);
            }
        }

        // Single-Image badge node (no child TMP_Text) so Image-based BaseMeshEffect animations
        // (such as Workshop 3845689275 ImmersiveItemUI IconPose) move frame and text as one locked quad.
        static bool CreateBadgeNode(TreeNodeRender parent, out TreeNodeRender root)
        {
            root = null;
            if (RenderHandler.current == null || parent == null)
            {
                return false;
            }

            TreeNodeRender node = TreeNodeRender.Instantiate();
            if (node == null || node.image == null || node.rectTransform == null)
            {
                if (node != null)
                {
                    UnityEngine.Object.Destroy(node.gameObject);
                }

                return false;
            }

            node.SetParent(parent);
            node.gameObject.name = BadgeObjectName;
            node.image.type = Image.Type.Simple;
            node.image.preserveAspect = false;
            node.image.color = Color.white;
            node.image.raycastTarget = false;
            node.image.enabled = false;

            root = node;
            return true;
        }

        static void ApplyVisibilityAndTint(TreeNodeRender root, bool visible, Color itemTint)
        {
            if (root != null && root.image != null)
            {
                root.image.enabled = visible;
                root.image.color = itemTint;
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
                            occupied |= CornerOccupancy.TopRight | CornerOccupancy.BottomLeft;
                        }

                        continue;
                    }

                    TextMeshProUGUI text = child.GetComponent<TextMeshProUGUI>();
                    if (text != null && text.enabled && !string.IsNullOrEmpty(text.text))
                    {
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

        static Sprite GetOrCreateBadgeSprite(string label)
        {
            string key = string.IsNullOrWhiteSpace(label) ? "电子" : label.Trim();
            if (spriteCache.TryGetValue(key, out CachedBadgeSprite cached) && cached.Sprite != null)
            {
                return cached.Sprite;
            }

            BadgeBitmap bitmap = ElectronicBadgeRasterizer.Render(key);
            int w = bitmap.Width;
            int h = bitmap.Height;

            // Unity Texture2D.SetPixels32 expects bottom-up row order (y = 0 is bottom edge).
            Color32[] pixels = new Color32[w * h];
            for (int yTop = 0; yTop < h; yTop++)
            {
                int srcRow = yTop * w;
                int dstRow = (h - 1 - yTop) * w;
                for (int x = 0; x < w; x++)
                {
                    BadgeRgba32 c = bitmap.PixelsTopDown[srcRow + x];
                    pixels[dstRow + x] = new Color32(c.R, c.G, c.B, c.A);
                }
            }

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
                hideFlags = HideFlags.HideAndDontSave
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, w, h),
                new Vector2(0.5f, 0.5f),
                100f * bitmap.Scale,
                0,
                SpriteMeshType.FullRect);
            sprite.name = BadgeSpritePrefix + key;
            sprite.hideFlags = HideFlags.HideAndDontSave;

            if (cached != null)
            {
                cached.Dispose();
            }

            spriteCache[key] = new CachedBadgeSprite { Texture = tex, Sprite = sprite };
            return sprite;
        }

        static void ReleaseSpriteCache()
        {
            foreach (KeyValuePair<string, CachedBadgeSprite> kv in spriteCache)
            {
                kv.Value.Dispose();
            }

            spriteCache.Clear();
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
