using System;
using HarmonyLib;
using LazyBearTechnology;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Asylum.SkipSermon
{
    internal sealed class SermonPrompt : IDisposable
    {
        private GameObject? overlay;
        private Canvas? canvas;
        private RectTransform? panel;
        private TextMeshProUGUI? label;

        internal void Show()
        {
            if (overlay == null)
            {
                Create();
            }

            // Match the game's pixel UI scale without inheriting its cinematic visibility.
            canvas!.scaleFactor = Mathf.Max(1f, LazyUI.ScaleFactor);
            label!.text = LLBase.L("ui_skip");
            overlay!.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        internal void Hide()
        {
            if (overlay != null)
            {
                overlay.SetActive(false);
            }
        }

        private void Create()
        {
            var source = LazyUI.Get<UICinematicsSkipWidget>();
            var sourceLabel = (TextMeshProUGUI)AccessTools.Field(
                typeof(UICinematicsSkipWidget), "labelText").GetValue(source);
            var sourceKeycap = source.transform.Find("EscTip");
            if (sourceKeycap == null)
            {
                throw new InvalidOperationException("The game's skip widget no longer contains its Esc keycap.");
            }

            // A standalone overlay avoids parent CanvasGroups, hidden HUD roots, clipping,
            // world-space canvas settings, and the native widget's hold-to-skip lifecycle.
            overlay = new GameObject("Asylum.SermonSkipOverlay", typeof(RectTransform), typeof(Canvas));
            overlay.SetActive(false);
            Object.DontDestroyOnLoad(overlay);
            canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = LazyUI.Get<UICinematic>().GetComponent<Canvas>().sortingOrder + 1;

            var panelObject = new GameObject(
                "SermonSkipPrompt", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            panel = panelObject.GetComponent<RectTransform>();
            panel.SetParent(overlay.transform, false);
            panel.anchorMin = new Vector2(1f, 0f);
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(1f, 0f);
            panel.anchoredPosition = new Vector2(-12f, 12f);
            panel.localScale = Vector3.one;

            var layout = panelObject.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var fitter = panelObject.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Copy only the native visual elements, retaining their sprites, fonts,
            // materials and language-aware text styles rather than the whole widget.
            var keycap = Object.Instantiate(sourceKeycap.gameObject, panel, false);
            keycap.transform.localScale = Vector3.one;
            foreach (var platformElement in keycap.GetComponents<LazyPlatformDependentElement>())
            {
                platformElement.enabled = false;
            }

            keycap.SetActive(true);
            label = Object.Instantiate(sourceLabel, panel, false);
            label.transform.localScale = Vector3.one;
            label.enabled = true;
            label.gameObject.SetActive(true);

            foreach (var graphic in panel.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
                graphic.canvasRenderer.SetAlpha(1f);
            }

            foreach (var group in panel.GetComponentsInChildren<CanvasGroup>(true))
            {
                group.alpha = 1f;
                group.interactable = false;
                group.blocksRaycasts = false;
            }
        }

        public void Dispose()
        {
            if (overlay != null)
            {
                Object.Destroy(overlay);
            }
        }
    }
}
