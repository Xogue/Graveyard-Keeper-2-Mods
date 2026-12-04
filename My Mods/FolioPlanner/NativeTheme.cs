using System;
using System.Linq;
using HarmonyLib;
using LazyBearTechnology;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Asylum.FolioPlanner
{
    internal static class NativeTheme
    {
        private static UIAlchemyIngredient? ingredientTemplate;
        internal static Sprite? ButtonSprite { get; private set; }
        internal static Sprite? PanelSprite { get; private set; }
        internal static Sprite? CardSprite { get; private set; }
        internal static TMP_SpriteAsset? RuneSprites { get; private set; }

        internal static Sprite Sprite(string name)
        {
            return LazySingletonSO<EasySpritesCollection>.Instance.GetSprite(name);
        }

        internal static void Initialize(UIAlchemyFolioWindow folio)
        {
            var widget = folio.GetComponentsInChildren<UIAlchemyFormulaWidget>(true).FirstOrDefault()
                ?? Resources.FindObjectsOfTypeAll<UIAlchemyFormulaWidget>().FirstOrDefault();
            var borrowed = widget == null;
            if (widget == null)
            {
                widget = UIPrefabsPooler.Instance.GetElementFromPool<UIAlchemyFormulaWidget>((RectTransform)folio.transform);
                widget.Init();
            }

            var fontSource = (TextMeshProUGUI)AccessTools.Field(typeof(UIAlchemyFormulaWidget), "nameLabel").GetValue(widget);
            Ui.Font = fontSource.font;
            Ui.FontMaterial = fontSource.font.material;
            Ui.Ink = fontSource.color;
            Ui.BodyFontSize = fontSource.fontSize * 2;
            Debug.Log($"[FolioPlanner] Native item font: {fontSource.font.name}; native size: {fontSource.fontSize}.");
            if (borrowed)
            {
                widget.DeInit();
                widget.Hide();
                UIPrefabsPooler.Instance.ReleaseElementToPool(widget);
            }
            RuneSprites = Resources.FindObjectsOfTypeAll<TMP_SpriteAsset>()
                .FirstOrDefault(asset => asset.spriteCharacterTable != null && asset.spriteCharacterTable.Any(character => character.name == "rune_r"))
                ?? TMP_Settings.defaultSpriteAsset;

            var table = LazyUI.GetWindow<UIAlchemyWindow>();
            ingredientTemplate = (UIAlchemyIngredient)AccessTools.Field(typeof(UIAlchemyWindow), "ingredientPrefab").GetValue(table);
            var create = (LazyButton)AccessTools.Field(typeof(UIAlchemyWindow), "createBtn").GetValue(table);
            ButtonSprite = (create.targetGraphic as Image)?.sprite
                ?? create.GetComponentsInChildren<Image>(true).FirstOrDefault(image => image.sprite != null)?.sprite;
            PanelSprite = folio.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(image => image.gameObject.name == "BookBg")?.sprite;
            CardSprite = Sprite("widget_items_cell-folio_item_cell");
        }

        internal static UIAlchemyIngredient IngredientCell(Transform parent, Ingredient? ingredient, Action choose, Action? clear = null, float size = 64)
        {
            if (ingredientTemplate == null)
            {
                throw new InvalidOperationException("Native alchemy ingredient cell is unavailable.");
            }

            var holder = Ui.Rect("Ingredient slot", parent);
            var layout = holder.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = size;
            layout.preferredHeight = size;
            layout.minWidth = size;
            var copy = UnityEngine.Object.Instantiate(ingredientTemplate, holder);
            var rect = (RectTransform)copy.transform;
            var cellRect = (RectTransform)copy.cell.transform;
            var nativeSize = cellRect.rect.width > 0 ? cellRect.rect.width : 42;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(nativeSize, nativeSize);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one * (size / nativeSize);
            if (cellRect != rect)
            {
                cellRect.anchorMin = new Vector2(0.5f, 0.5f);
                cellRect.anchorMax = cellRect.anchorMin;
                cellRect.anchoredPosition = Vector2.zero;
                if (cellRect.rect.width <= 0 || cellRect.rect.height <= 0)
                {
                    cellRect.sizeDelta = new Vector2(nativeSize, nativeSize);
                }
            }
            copy.gameObject.SetActive(true);
            DrawCell(copy, ingredient, choose, clear);
            return copy;
        }

        internal static void DrawCell(UIAlchemyIngredient cell, Ingredient? ingredient, Action choose, Action? clear = null)
        {
            cell.cell.ClearCallbacks();
            if (ingredient == null)
            {
                cell.cell.DrawEmptyInteractable();
            }
            else
            {
                cell.cell.Draw(new Item(ingredient.Id), drawCounter: false);
            }

            cell.plusObj.SetActive(ingredient == null);
            cell.cell.OnItemCellPress = _ => choose();
            cell.cell.OnItemCellPress2 = _ => clear?.Invoke();
        }

        internal static string Runes(Elements elements)
        {
            return $"{("rune_r").FontIcon()} {elements.Red}   {("rune_g").FontIcon()} {elements.Green}   {("rune_b").FontIcon()} {elements.Blue}";
        }

        internal static void PlannerSymbol(UIFolioWindowTab tab)
        {
            var button = (LazyButton)AccessTools.Field(typeof(UIFolioWindowTab), "button").GetValue(tab);
            button.transition = Selectable.Transition.ColorTint;
            button.spriteState = new SpriteState();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f);
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1;
            button.colors = colors;
            foreach (var state in new[] { "activeObj", "inactiveObj", "highlightedObj" })
            {
                var go = (GameObject?)AccessTools.Field(typeof(UIFolioWindowTab), state).GetValue(tab);
                if (go == null)
                {
                    continue;
                }

                foreach (var image in go.GetComponentsInChildren<Image>(true))
                {
                    image.enabled = false;
                }

                var shape = Ui.Rect("Blank bookmark", go.transform);
                Ui.Stretch(shape);
                shape.anchoredPosition += new Vector2(0, -5);
                var graphic = shape.gameObject.AddComponent<BookmarkGraphic>();
                graphic.Selected = state == "activeObj";
                graphic.raycastTarget = true;
                if (state == "inactiveObj")
                {
                    button.targetGraphic = graphic;
                }

                var caption = Ui.Label(shape, "Plan");
                caption.fontSize = 15;
                caption.color = new Color(0.94f, 0.86f, 0.68f);
                caption.alignment = TextAlignmentOptions.Center;
                caption.rectTransform.anchorMin = new Vector2(0, 0.5f);
                caption.rectTransform.anchorMax = Vector2.one;
                caption.rectTransform.offsetMin = new Vector2(2, 0);
                caption.rectTransform.offsetMax = new Vector2(-2, -2);
                var names = new[] { "rune_r", "rune_g", "rune_b" };
                RectTransform? greenRune = null;
                for (var index = 0; index < names.Length; index++)
                {
                    var rune = Ui.Label(shape, names[index].FontIcon());
                    rune.fontSize = 11;
                    rune.alignment = TextAlignmentOptions.Center;
                    rune.rectTransform.anchorMin = new Vector2(0.5f, 0.35f);
                    rune.rectTransform.anchorMax = rune.rectTransform.anchorMin;
                    rune.rectTransform.sizeDelta = new Vector2(13, 13);
                    rune.rectTransform.anchoredPosition = new Vector2((index - 1) * 6, 0);
                    if (index == 1)
                    {
                        greenRune = rune.rectTransform;
                    }
                }

                greenRune?.SetAsLastSibling();
            }
        }
    }
}
