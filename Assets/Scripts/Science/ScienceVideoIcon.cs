using UnityEngine;
using UnityEngine.UI;

namespace ScienceEducation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ScienceVideoIcon : MaskableGraphic
    {
        public enum Shape { Triangle, Square, Speaker }
        [SerializeField] Shape shape;

        public void Show(Shape value)
        {
            if (shape == value) return;
            shape = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width, rect.height) / 24f;
            void Point(float x, float y) =>
                mesh.AddVert(rect.center + new Vector2(x, y) * scale, color, Vector2.zero);
            void Quad()
            {
                int i = mesh.currentVertCount - 4;
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }
            if (shape == Shape.Triangle)
            {
                Point(-6, 9); Point(9, 0); Point(-6, -9);
                mesh.AddTriangle(0, 1, 2);
                return;
            }
            if (shape == Shape.Square)
            {
                Point(-7, 7); Point(7, 7); Point(7, -7); Point(-7, -7);
                Quad();
                return;
            }
            Point(-11, 4); Point(-7, 4); Point(-7, -4); Point(-11, -4);
            Quad();
            Point(-7, 4); Point(-1, 9); Point(-1, -9); Point(-7, -4);
            Quad();
            // 两道同心圆弧表示扬声器声波。
            for (int radius = 6; radius <= 10; radius += 4)
            {
                for (int j = 0; j <= 16; j++)
                {
                    float angle = (48 - 6 * j) * Mathf.Deg2Rad;
                    float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                    Point((radius - 1) * x, (radius - 1) * y);
                    Point((radius + 1) * x, (radius + 1) * y);
                    if (j == 0) continue;
                    int i = mesh.currentVertCount - 4;
                    mesh.AddTriangle(i, i + 1, i + 3);
                    mesh.AddTriangle(i, i + 3, i + 2);
                }
            }
        }
    }
}
