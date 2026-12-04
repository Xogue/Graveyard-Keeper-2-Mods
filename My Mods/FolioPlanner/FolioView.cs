using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LazyBearTechnology;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Asylum.FolioPlanner
{
    public sealed class FolioView : MonoBehaviour
    {
        private const int PageSize = 8;
        private UIAlchemyFolioWindow? window;
        private RectTransform? panel;
        private RectTransform? body;
        private RectTransform? results;
        private GameObject? nativeContent;
        private GameObject? nativeEmpty;
        private GameObject? tabParent;
        private UIFolioWindowTab? plannerTab;
        private TextMeshProUGUI? status;
        private TextMeshProUGUI? pageLabel;
        private Button? previous;
        private Button? next;
        private Button? twoSlotsButton;
        private Button? threeSlotsButton;
        private readonly int[] targets = new int[3];
        private readonly TextMeshProUGUI?[] targetLabels = new TextMeshProUGUI?[3];
        private readonly UIAlchemyIngredient?[] preferenceCells = new UIAlchemyIngredient?[3];
        private readonly Ingredient?[] preferences = new Ingredient?[3];
        private List<Ingredient> ingredients = new List<Ingredient>();
        private bool impossible;
        private SearchResult found = new SearchResult();
        private int slots = 3;
        private int page;
        private int selectingSlot = -1;
        private bool active;
        private bool contentWasActive;
        private bool emptyWasActive;
        private bool tabParentWasActive;
        internal bool IsPlannerActive => active;

        internal void Opened(UIAlchemyFolioWindow owner, UIAlchemyFolioWindowData data)
        {
            window = owner;
            RestoreNative();
            ingredients = Plugin.Discovered();
            var benchSlots = data.WgoData?.Definition?.inventorySize ?? 0;
            if (benchSlots == 2 || benchSlots == 3)
            {
                slots = benchSlots;
            }

            if (slots == 2)
            {
                preferences[2] = null;
            }

            for (var index = 0; index < preferences.Length; index++)
            {
                var selected = preferences[index];
                preferences[index] = selected == null ? null : ingredients.FirstOrDefault(item => item.EquivalentIds.Contains(selected.Id));
            }

            if (panel == null)
            {
                Build(owner);
            }

            plannerTab!.gameObject.SetActive(true);
            plannerTab.SetState(false);
            plannerTab.transform.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)plannerTab.transform.parent);
            if (tabParent != null)
            {
                tabParentWasActive = tabParent.activeSelf;
                tabParent.SetActive(true);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)plannerTab.transform.parent);

            RefreshControls();
        }

        private void Build(UIAlchemyFolioWindow owner)
        {
            NativeTheme.Initialize(owner);
            var scroll = (LazyScrollRect)AccessTools.Field(typeof(UIAlchemyFolioWindow), "scrollRect").GetValue(owner);
            nativeContent = scroll.gameObject;
            nativeEmpty = (GameObject)AccessTools.Field(typeof(UIAlchemyFolioWindow), "emptyObject").GetValue(owner);
            tabParent = (GameObject)AccessTools.Field(typeof(UIAlchemyFolioWindow), "tabsParent").GetValue(owner);
            var tabs = (List<UIFolioWindowTab>)AccessTools.Field(typeof(UIAlchemyFolioWindow), "tabs").GetValue(owner);
            var template = tabs.First();
            plannerTab = Instantiate(template, template.transform.parent);
            plannerTab.name = "Asylum.FolioPlanner.Tab";
            plannerTab.Init(_ => ShowPlanner());
            plannerTab.SetState(false);
            NativeTheme.PlannerSymbol(plannerTab);

            // Give the new bookmark its own layout footprint; do not paint over an existing tab.
            var tabRect = (RectTransform)plannerTab.transform;
            tabRect.sizeDelta = new Vector2(39, 28);
            var tabLayout = plannerTab.GetComponent<LayoutElement>() ?? plannerTab.gameObject.AddComponent<LayoutElement>();
            tabLayout.ignoreLayout = false;
            tabLayout.preferredWidth = 39;
            tabLayout.minWidth = 39;
            tabLayout.preferredHeight = 28;
            plannerTab.transform.SetAsLastSibling();
            var strip = plannerTab.transform.parent.GetComponent<HorizontalLayoutGroup>();
            if (strip != null)
            {
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)strip.transform);
            }

            var source = (RectTransform)scroll.transform;
            panel = Ui.Rect("Asylum.FolioPlanner.Content", source.parent);
            panel.anchorMin = source.anchorMin;
            panel.anchorMax = source.anchorMax;
            panel.pivot = source.pivot;
            panel.sizeDelta = source.sizeDelta;
            panel.anchoredPosition = source.anchoredPosition;
            panel.localRotation = source.localRotation;
            panel.localScale = source.localScale;
            body = Ui.Rect("Planner layout", panel);
            body.anchorMin = new Vector2(0.5f, 0.5f);
            body.anchorMax = body.anchorMin;
            body.localScale = new Vector3(0.5f, 0.5f, 1);
            ResizeBody();
            var left = Ui.Rect("Left page - controls", body);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(0.5f, 1);
            left.offsetMin = new Vector2(10, 8);
            left.offsetMax = new Vector2(-20, -8);
            Ui.Column(left, 0).spacing = 4;
            Ui.Label(left, "Alchemy planner");

            var runeNames = new[] { "rune_r", "rune_g", "rune_b" };
            for (var index = 0; index < 3; index++)
            {
                var element = index;
                var row = Ui.Row(left, 36);
                row.childAlignment = TextAnchor.MiddleCenter;
                Ui.Button(row.transform, "-", () => ChangeTarget(element, -1), 38);
                targetLabels[index] = Ui.Label(row.transform, runeNames[index].FontIcon() + " 0");
                targetLabels[index]!.gameObject.AddComponent<LayoutElement>().preferredWidth = 100;
                Ui.Button(row.transform, "+", () => ChangeTarget(element, 1), 38);
            }

            var runeSpacing = Ui.Rect("Space below rune selectors", left);
            runeSpacing.gameObject.AddComponent<LayoutElement>().preferredHeight = 12;
            var preferenceRow = Ui.Row(left, 54);
            preferenceRow.childAlignment = TextAnchor.MiddleCenter;
            for (var index = 0; index < 3; index++)
            {
                var slot = index;
                preferenceCells[index] = NativeTheme.IngredientCell(
                    preferenceRow.transform, null, () => OpenPicker(slot), () => SelectIngredient(slot, null), 48);
            }

            var clearRow = Ui.Row(left, 36);
            clearRow.childAlignment = TextAnchor.MiddleCenter;
            Ui.Button(clearRow.transform, "Clear items", ClearPreferences, 150);
            var spacer = Ui.Rect("Space before bench filters", left);
            spacer.gameObject.AddComponent<LayoutElement>().preferredHeight = 16;
            var benchRow = Ui.Row(left, 36);
            benchRow.childAlignment = TextAnchor.MiddleCenter;
            twoSlotsButton = Ui.Button(benchRow.transform, "2 slots", () => SetBench(2), 110);
            threeSlotsButton = Ui.Button(benchRow.transform, "3 slots", () => SetBench(3), 110);

            var right = Ui.Rect("Right page - results", body);
            right.anchorMin = new Vector2(0.5f, 0);
            right.anchorMax = Vector2.one;
            right.offsetMin = new Vector2(20, 8);
            right.offsetMax = new Vector2(-10, -8);
            Ui.Column(right, 0).spacing = 8;
            status = Ui.Label(right, "Choose your target totals.");
            results = Ui.Scroll(right);
            var pager = Ui.Row(right, 36);
            pager.childForceExpandWidth = true;
            previous = Ui.Button(pager.transform, "<", () => ChangePage(-1), 44);
            pageLabel = Ui.Label(pager.transform, "");
            pageLabel.alignment = TextAlignmentOptions.Center;
            pageLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            next = Ui.Button(pager.transform, ">", () => ChangePage(1), 44);
            Ui.Button(pager.transform, "Powder", ShowPowderNote, 108);
            panel.gameObject.SetActive(false);
        }

        private void ShowPowderNote()
        {
            if (results == null || status == null)
            {
                return;
            }

            selectingSlot = 3;
            status.text = "Alchemic powder";
            Ui.Clear(results);
            Ui.Button(results, "Back", DrawPage, 90);
            Ui.Label(results, "Alchemic powder can substitute an item with any rune combination. Use powder with matching runes. Powder combinations are omitted from the results.");
            UpdatePager();
            ResetScroll();
        }

        private void ResizeBody()
        {
            if (panel != null && body != null)
            {
                body.sizeDelta = panel.rect.size * 2;
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            ResizeBody();
        }

        private void ShowPlanner()
        {
            if (window == null || panel == null || nativeContent == null || active)
            {
                return;
            }

            try
            {
                contentWasActive = nativeContent.activeSelf;
                emptyWasActive = nativeEmpty != null && nativeEmpty.activeSelf;
                active = true;
                nativeContent.SetActive(false);
                nativeEmpty?.SetActive(false);
                foreach (var tab in window.GetComponentsInChildren<UIFolioWindowTab>(true))
                {
                    tab.SetState(tab == plannerTab);
                }

                panel.gameObject.SetActive(true);
                ResizeBody();
                panel.SetAsLastSibling();
                Search();
            }
            catch (Exception exception)
            {
                RestoreNative();
                Plugin.Instance?.Report(exception);
            }
        }

        internal void RestoreNative()
        {
            if (active)
            {
                nativeContent?.SetActive(contentWasActive);
                nativeEmpty?.SetActive(emptyWasActive);
            }

            active = false;
            selectingSlot = -1;
            panel?.gameObject.SetActive(false);
            plannerTab?.SetState(false);
        }

        private void ChangeTarget(int element, int delta)
        {
            targets[element] = Math.Max(0, Math.Min(5, targets[element] + delta));
            RefreshControls();
            Search();
        }

        private void ClearPreferences()
        {
            Array.Clear(preferences, 0, preferences.Length);
            RefreshControls();
            Search();
        }

        private void SetBench(int value)
        {
            slots = value;
            if (slots == 2)
            {
                preferences[2] = null;
            }

            RefreshControls();
            Search();
        }

        private void RefreshControls()
        {
            var names = new[] { "rune_r", "rune_g", "rune_b" };
            for (var index = 0; index < 3; index++)
            {
                if (targetLabels[index] != null)
                {
                    targetLabels[index]!.text = names[index].FontIcon() + " " + targets[index];
                }

                var slot = index;
                var cell = preferenceCells[index];
                if (cell != null)
                {
                    NativeTheme.DrawCell(cell, preferences[index], () => OpenPicker(slot), () => SelectIngredient(slot, null));
                    cell.cell.LazyButton.interactable = index < slots;
                    var fade = cell.GetComponent<CanvasGroup>() ?? cell.gameObject.AddComponent<CanvasGroup>();
                    fade.alpha = index < slots ? 1 : 0.35f;
                    fade.blocksRaycasts = index < slots;
                }
            }

            if (twoSlotsButton != null && threeSlotsButton != null)
            {
                twoSlotsButton.interactable = slots != 2;
                threeSlotsButton.interactable = slots != 3;
            }
        }

        private void SelectIngredient(int slot, Ingredient? ingredient)
        {
            if (slot >= slots)
            {
                return;
            }

            preferences[slot] = ingredient;
            RefreshControls();
            Search();
        }

        private void RequireIngredient(Ingredient ingredient)
        {
            var slot = Array.FindIndex(preferences, 0, slots, item => item == null);
            if (slot < 0)
            {
                status!.text = "All preference slots are filled. Clear or replace one to choose another item.";
                return;
            }

            SelectIngredient(slot, ingredient);
        }

        private void OpenPicker(int slot)
        {
            if (slot >= slots || results == null || status == null)
            {
                return;
            }

            selectingSlot = slot;
            Ui.Clear(results);
            status.text = $"Choose a discovered ingredient for slot {slot + 1}.";
            var controls = Ui.Row(results, 30);
            Ui.Button(controls.transform, "Back", DrawPage, 75);
            Ui.Button(controls.transform, "Clear slot", () => SelectIngredient(slot, null), 100);
            var sorted = ingredients.OrderBy(item => item.Name, StringComparer.CurrentCulture).ToArray();
            for (var index = 0; index < sorted.Length; index++)
            {
                var row = Ui.Row(results, 64);
                row.childForceExpandWidth = true;
                foreach (var item in sorted.Skip(index).Take(1))
                {
                    var entry = Ui.Rect(item.Name, row.transform);
                    Ui.Background(entry, new Color(0.96f, 0.91f, 0.8f));
                    var horizontal = entry.gameObject.AddComponent<HorizontalLayoutGroup>();
                    horizontal.padding = new RectOffset(4, 4, 4, 4);
                    horizontal.spacing = 6;
                    horizontal.childAlignment = TextAnchor.MiddleLeft;
                    horizontal.childControlWidth = true;
                    horizontal.childControlHeight = true;
                    horizontal.childForceExpandWidth = false;
                    horizontal.childForceExpandHeight = false;
                    var layout = entry.gameObject.AddComponent<LayoutElement>();
                    layout.flexibleWidth = 1;
                    layout.preferredWidth = 0;
                    layout.minWidth = 0;
                    NativeTheme.IngredientCell(entry, item, () => SelectIngredient(slot, item), size: 48);
                    var description = Ui.Rect("Description", entry);
                    Ui.Column(description, 0).spacing = 2;
                    description.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    Ui.Label(description, item.Name).richText = false;
                    Ui.Label(description, NativeTheme.Runes(item.Elements));
                    Ui.Button(entry, "Use", () => SelectIngredient(slot, item), 48);
                }
            }

            UpdatePager();
            ResetScroll();
        }

        private void Search()
        {
            page = 0;
            var target = new Elements(targets[0], targets[1], targets[2]);
            found = target.Total == 0
                ? new SearchResult()
                : Planner.Search(ingredients, target, slots, requiredIds: preferences.Take(slots)
                    .Where(item => item != null).Select(item => item!.Id));
            impossible = target.Total > 0 && found.ExactCount == 0
                && Planner.ExceedsRuneCapacity(target, slots, preferences.Take(slots)
                    .Where(item => item != null).Select(item => item!));
            DrawPage();
        }

        private void ChangePage(int delta)
        {
            page = Math.Max(0, Math.Min(Math.Max(0, (found.Plans.Count - 1) / PageSize), page + delta));
            DrawPage();
        }

        private void DrawPage()
        {
            selectingSlot = -1;
            if (results == null || status == null)
            {
                return;
            }

            Ui.Clear(results);
            var target = new Elements(targets[0], targets[1], targets[2]);
            status.text = target.Total == 0
                ? "Choose target runes on the left."
                : found.ExactCount > 0
                    ? $"{found.ExactCount} matches"
                    : impossible ? "Impossible with these settings" : "Closest matches";
            if (impossible)
            {
                Ui.Label(results, $"No exact combination is possible with {slots} slots and these selected items. Nearby options:");
            }
            if (target.Total > 0 && found.Plans.Count == 0)
            {
                Ui.Label(results, "No usable combination. Try changing the selected items or bench size.");
            }

            foreach (var plan in found.Plans.Skip(page * PageSize).Take(PageSize))
            {
                if (plan != found.Plans[page * PageSize])
                {
                    Ui.Divider(results);
                }

                ResultCards.Draw(results, plan, "Pin", () => Plugin.Instance?.Pin(plan), RequireIngredient);
            }

            UpdatePager();
            ResetScroll();
        }

        private void UpdatePager()
        {
            if (pageLabel != null)
            {
                pageLabel.text = selectingSlot >= 0
                    ? ""
                    : found.Plans.Count == 0 ? "" : $"{page + 1}/{(found.Plans.Count + PageSize - 1) / PageSize}";
            }

            if (previous != null && next != null)
            {
                previous.interactable = selectingSlot < 0 && page > 0;
                next.interactable = selectingSlot < 0 && (page + 1) * PageSize < found.Plans.Count;
            }
        }

        private void ResetScroll()
        {
            if (results != null)
            {
                Canvas.ForceUpdateCanvases();
                results.GetComponentInParent<ScrollRect>().verticalNormalizedPosition = 1;
            }
        }

        internal void ResetSession()
        {
            RestoreNative();
            Array.Clear(targets, 0, targets.Length);
            Array.Clear(preferences, 0, preferences.Length);
            ingredients.Clear();
            found = new SearchResult();
            if (results != null)
            {
                Ui.Clear(results);
            }

            RefreshControls();
        }

        private void OnDisable()
        {
            RestoreNative();
            if (tabParent != null)
            {
                tabParent.SetActive(tabParentWasActive);
            }
        }

        private void OnDestroy()
        {
            RestoreNative();
            if (panel != null)
            {
                Destroy(panel.gameObject);
            }

            if (plannerTab != null)
            {
                Destroy(plannerTab.gameObject);
            }
        }
    }
}
