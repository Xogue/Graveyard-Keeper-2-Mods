using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Asylum.FolioPlanner
{
    public sealed class PinBoard : MonoBehaviour
    {
        private readonly List<Plan> plans = new List<Plan>();
        private RectTransform? content;
        private RectTransform? board;
        private Button? removeAll;

        internal void Initialize()
        {
            var nativeRoot = GUIElements.Instance.Root;
            var rect = (RectTransform)transform;
            rect.SetParent(nativeRoot, false);
            Ui.Stretch(rect);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            var nativeCanvas = nativeRoot.GetComponentInParent<Canvas>();
            if (nativeCanvas != null)
            {
                canvas.sortingLayerID = nativeCanvas.sortingLayerID;
                canvas.additionalShaderChannels = nativeCanvas.additionalShaderChannels;
            }

            canvas.sortingOrder = 600; // Above ordinary windows, below native tooltips and blackouts.
            gameObject.AddComponent<GraphicRaycaster>();
            board = Ui.Rect("Pinned combinations", transform);
            board.anchorMin = new Vector2(1, 0.5f);
            board.anchorMax = board.anchorMin;
            board.pivot = new Vector2(1, 0.5f);
            board.anchoredPosition = new Vector2(-24, 0);
            board.sizeDelta = new Vector2(370, 520);
            Ui.Background(board, Ui.Paper);
            Ui.Column(board);
            var header = Ui.Row(board);
            var title = Ui.Label(header.transform, "Pinned alchemy (drag)");
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var drag = header.gameObject.AddComponent<PinDrag>();
            drag.Board = board;
            Ui.Background((RectTransform)header.transform, new Color(0, 0, 0, 0.15f));
            content = Ui.Scroll(board);
            content.GetComponent<VerticalLayoutGroup>().spacing = 24;
            removeAll = Ui.Button(board, "Remove all", Clear, 140);
            removeAll.gameObject.SetActive(false);
            Resize();
        }

        private void Resize()
        {
            if (board == null)
            {
                return;
            }

            var area = ((RectTransform)transform).rect;
            var scale = Mathf.Max(0.01f, Mathf.Min(area.width / 1920, area.height / 1080));
            board.localScale = new Vector3(scale, scale, 1);
            if (board.anchoredPosition.x < -area.width || board.anchoredPosition.x > 0)
            {
                board.anchoredPosition = new Vector2(-24 * scale, 0);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            Resize();
        }

        internal void Add(Plan plan)
        {
            if (plans.Exists(existing => existing.Key == plan.Key && existing.Target.Equals(plan.Target)))
            {
                return;
            }

            plans.Add(plan);
            Redraw();
        }

        private void Clear()
        {
            plans.Clear();
            Redraw();
        }

        private void Redraw()
        {
            if (board == null || content == null)
            {
                return;
            }

            board.gameObject.SetActive(plans.Count > 0);
            removeAll?.gameObject.SetActive(plans.Count > 1);
            Ui.Clear(content);
            foreach (var plan in plans)
            {
                if (plan != plans[0])
                {
                    Ui.Divider(content);
                }

                ResultCards.Draw(content, plan, "X", () =>
                {
                    plans.Remove(plan);
                    Redraw();
                }, pinned: true);
            }
        }
    }

    public sealed class PinDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        internal RectTransform? Board;
        private Vector2 offset;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Board != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)Board.parent, eventData.position, eventData.pressEventCamera, out var point))
            {
                offset = (Vector2)Board.localPosition - point;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Board == null)
            {
                return;
            }

            var parent = (RectTransform)Board.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out var point))
            {
                var desired = point + offset;
                var bounds = parent.rect;
                var width = Board.rect.width * Board.localScale.x;
                var halfHeight = Board.rect.height * Board.localScale.y * 0.5f;
                desired.x = Mathf.Clamp(desired.x, bounds.xMin + width, bounds.xMax);
                desired.y = Mathf.Clamp(desired.y, bounds.yMin + halfHeight, bounds.yMax - halfHeight);
                Board.localPosition = new Vector3(desired.x, desired.y, 0);
            }
        }
    }
}
