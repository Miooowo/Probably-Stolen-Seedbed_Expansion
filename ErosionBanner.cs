using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lewd_Meme_Seedbed_Expansion
{
    static class ErosionBanner
    {
        const float Gap = 6f;
        const float FallbackHeight = 48f;

        static GameObject banner;
        static float timer;

        public static void Show(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            ReputationUIManager ui = ReputationUIManager.Instance;
            if (ui == null || ui.reputationNotifier == null)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 没有找到声望提示条，侵蚀结果没有显示: " + message);
                return;
            }

            Ensure(ui.reputationNotifier);
            if (banner == null)
            {
                return;
            }

            foreach (TextMeshProUGUI label in banner.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                label.text = message;
            }

            PlaceBelow(ui.reputationNotifier);
            banner.SetActive(true);
            timer = Duration(ui);
        }

        public static void Tick()
        {
            if (banner == null || !banner.activeSelf)
            {
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                banner.SetActive(false);
            }
        }

        static void Ensure(GameObject source)
        {
            if (banner != null)
            {
                return;
            }

            banner = Object.Instantiate(source, source.transform.parent);
            banner.name = "ErosionResultBanner";
            banner.SetActive(false);
            LayoutElement layout = banner.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = banner.AddComponent<LayoutElement>();
            }

            layout.ignoreLayout = true;
        }

        static void PlaceBelow(GameObject source)
        {
            RectTransform from = source.GetComponent<RectTransform>();
            RectTransform to = banner.GetComponent<RectTransform>();
            if (from == null || to == null)
            {
                return;
            }

            to.SetParent(from.parent, false);
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.sizeDelta = from.sizeDelta;
            to.localScale = from.localScale;
            to.localRotation = from.localRotation;
            float height = from.rect.height;
            if (height < 1f)
            {
                height = from.sizeDelta.y;
            }

            if (height < 1f)
            {
                height = FallbackHeight;
            }

            // 声望提示条占原位。侵蚀结果用同一张提示条的复制品，固定在它下方，不进布局，避免挤到同一个位置。
            to.anchoredPosition = from.anchoredPosition + new Vector2(0f, -(height + Gap));
        }

        static float Duration(ReputationUIManager ui)
        {
            float seconds = ReputationUIManager.NOTIFIER_SECONDS;
            if (EmporiumOption.Instance != null && !EmporiumOption.Instance.autoNextDialog)
            {
                seconds += ReputationUIManager.NOTIFIER_MANUAL_ADVANCE_BONUS;
            }

            if (ui.reputationNotifier.activeSelf && ui.notifierTimer > 0.5f)
            {
                seconds = ui.notifierTimer;
            }

            return seconds;
        }
    }

    [HarmonyPatch(typeof(ReputationUIManager), "Update")]
    static class ErosionBannerTick
    {
        static void Postfix()
        {
            ErosionBanner.Tick();
        }
    }
}
