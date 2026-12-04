using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Asylum.FolioPlanner
{
    internal static class Ui
    {
        internal static readonly Color Paper = new Color(0.78f, 0.73f, 0.63f, 0.98f);
        internal static Color Ink = new Color(0.48f, 0.35f, 0.22f);
        internal static float BodyFontSize = 24;
        internal static TMP_FontAsset? Font;
        internal static Material? FontMaterial;

        internal static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        internal static void Stretch(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        internal static Image Background(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = NativeTheme.CardSprite;
            image.type = image.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            return image;
        }

        internal static TextMeshProUGUI Label(Transform parent, string text)
        {
            var rect = Rect("Label", parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null)
            {
                label.font = Font;
                label.fontSharedMaterial = FontMaterial;
            }

            label.text = text;
            label.spriteAsset = NativeTheme.RuneSprites;
            // The planner's logical units are twice the book's native units.
            label.fontSize = BodyFontSize;
            label.fontStyle = FontStyles.Normal;
            label.color = Ink;
            label.richText = true;
            label.raycastTarget = false;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        internal static Button Button(Transform parent, string text, Action action, float width = 90)
        {
            var rect = Rect(text, parent);
            var image = Background(rect, Color.white);
            image.sprite = NativeTheme.ButtonSprite;
            image.type = image.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action());
            var label = Label(rect, text);
            Stretch(label.rectTransform, 4);
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.98f, 0.88f, 0.66f);
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = width;
            layout.preferredHeight = 36;
            layout.minHeight = 32;
            return button;
        }

        internal static HorizontalLayoutGroup Row(Transform parent, float height = 40)
        {
            var rect = Rect("Row", parent);
            var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            rect.gameObject.AddComponent<LayoutElement>().minHeight = height;
            return row;
        }

        internal static VerticalLayoutGroup Column(RectTransform rect, int padding = 8)
        {
            var group = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(padding, padding, padding, padding);
            group.spacing = 10;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            return group;
        }

        internal static RectTransform Scroll(Transform parent)
        {
            var root = Rect("Results", parent);
            root.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", root);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hitArea = viewport.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            Column(content);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;
            return content;
        }

        internal static void Clear(Transform parent)
        {
            for (var index = parent.childCount - 1; index >= 0; index--)
            {
                var child = parent.GetChild(index).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        internal static void Divider(Transform parent)
        {
            var rect = Rect("Recipe divider", parent);
            var line = rect.gameObject.AddComponent<Image>();
            line.color = new Color(0.43f, 0.32f, 0.22f, 0.65f);
            line.raycastTarget = false;
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 1;
        }
    }
}
