using UnityEngine;
using UnityEngine.UI;

namespace Asylum.FolioPlanner
{
    // A blank, pixel-edged bookmark; no baked category symbol or redistributed texture.
    public sealed class BookmarkGraphic : MaskableGraphic
    {
        internal bool Selected;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = rectTransform.rect;
            Polygon(mesh, bounds, new Color(0.20f, 0.19f, 0.24f));
            Polygon(mesh, Inset(bounds, 1), new Color(0.52f, 0.51f, 0.61f));
            Polygon(mesh, Inset(bounds, 2), new Color(0.34f, 0.33f, 0.41f));
            Polygon(mesh, Inset(bounds, 3), Selected
                ? new Color(0.36f, 0.33f, 0.47f)
                : new Color(0.27f, 0.24f, 0.36f));
        }

        private static Rect Inset(Rect rect, float amount)
        {
            return Rect.MinMaxRect(rect.xMin + amount, rect.yMin + amount, rect.xMax - amount, rect.yMax - amount);
        }

        private void Polygon(VertexHelper mesh, Rect rect, Color shade)
        {
            var points = new[]
            {
                new Vector2(rect.xMin + 1, rect.yMax),
                new Vector2(rect.xMax - 1, rect.yMax),
                new Vector2(rect.xMax, rect.yMax - 1),
                new Vector2(rect.xMax, rect.yMin + 5),
                new Vector2(rect.center.x, rect.yMin),
                new Vector2(rect.xMin, rect.yMin + 5),
                new Vector2(rect.xMin, rect.yMax - 1)
            };
            var start = mesh.currentVertCount;
            mesh.AddVert(rect.center, shade * color, Vector2.zero);
            foreach (var point in points)
            {
                mesh.AddVert(point, shade * color, Vector2.zero);
            }

            for (var index = 0; index < points.Length; index++)
            {
                mesh.AddTriangle(start, start + index + 1, start + (index + 1) % points.Length + 1);
            }
        }
    }
}
