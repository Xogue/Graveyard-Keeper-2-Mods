using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Asylum.FolioPlanner
{
    internal static class ResultCards
    {
        internal static void Draw(
            Transform parent,
            Plan plan,
            string buttonText,
            Action buttonAction,
            Action<Ingredient>? choose = null,
            bool pinned = false)
        {
            var card = Ui.Rect("Combination", parent);
            var layout = Ui.Column(card, 2);
            layout.spacing = pinned ? 4 : 8;

            if (pinned)
            {
                layout.padding.right = 40;
                var remove = Ui.Button(card, "X", buttonAction, 32);
                remove.GetComponent<LayoutElement>().ignoreLayout = true;
                var rect = (RectTransform)remove.transform;
                rect.anchorMin = Vector2.one;
                rect.anchorMax = Vector2.one;
                rect.pivot = Vector2.one;
                rect.anchoredPosition = new Vector2(-2, -2);
                rect.sizeDelta = new Vector2(32, 32);
                ((Image)remove.targetGraphic).color = Color.clear;
                remove.GetComponentInChildren<TextMeshProUGUI>().color = new Color(0.75f, 0.08f, 0.05f);
            }
            else
            {
                var header = Ui.Row(card, 36);
                header.childAlignment = TextAnchor.MiddleRight;
                if (!plan.IsExact)
                {
                    var title = Ui.Label(header.transform, "Near match");
                    title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                }

                Ui.Button(header.transform, buttonText, buttonAction, 80);
            }

            var signed = plan.Ingredients.Any(item => item.Elements.Red < 0 || item.Elements.Green < 0 || item.Elements.Blue < 0);
            var displayed = signed
                ? plan.Ingredients.Select(item => new { Item = item, Count = 1 })
                : plan.Ingredients.GroupBy(item => item.Id).Select(group => new { Item = group.First(), Count = group.Count() });
            foreach (var entry in displayed)
            {
                var item = entry.Item;
                var row = Ui.Row(card, pinned ? 54 : 64);
                row.childAlignment = TextAnchor.MiddleLeft;
                var cell = NativeTheme.IngredientCell(row.transform, item, () => choose?.Invoke(item), size: 48);
                cell.cell.Draw(new Item(item.Id, entry.Count), drawCounter: entry.Count > 1, forceDrawCounter: entry.Count > 1);
                var description = Ui.Rect("Ingredient description", row.transform);
                Ui.Column(description, 0).spacing = 2;
                var width = description.gameObject.AddComponent<LayoutElement>();
                width.minWidth = 0;
                width.preferredWidth = 0;
                width.flexibleWidth = 1;
                var name = Ui.Label(description, item.Name);
                name.richText = false;
                Ui.Label(description, NativeTheme.Runes(item.Elements));
            }

            if (!plan.IsExact)
            {
                if (plan.Missing.Total > 0)
                {
                    var row = Ui.Row(card, pinned ? 54 : 64);
                    row.childAlignment = TextAnchor.MiddleLeft;
                    var cell = NativeTheme.IngredientCell(row.transform, null, () => { }, size: 48);
                    cell.plusObj.SetActive(false);
                    cell.cell.LazyButton.interactable = false;
                    var question = Ui.Label(cell.cell.transform, "?");
                    Ui.Stretch(question.rectTransform, 4);
                    question.alignment = TextAlignmentOptions.Center;
                    question.color = new Color(0.78f, 0.06f, 0.04f);
                    question.enableAutoSizing = true;
                    question.fontSizeMin = 8;
                    question.fontSizeMax = 48;
                    var description = Ui.Rect("Missing ingredient description", row.transform);
                    Ui.Column(description, 0).spacing = 2;
                    var width = description.gameObject.AddComponent<LayoutElement>();
                    width.minWidth = 0;
                    width.preferredWidth = 0;
                    width.flexibleWidth = 1;
                    Ui.Label(description, "MISSING");
                    Ui.Label(description, NativeTheme.Runes(plan.Missing));
                }

                if (plan.Excess.Total > 0)
                {
                    Ui.Label(card, "Excess   " + NativeTheme.Runes(plan.Excess));
                }

            }
        }
    }
}
