using UnityEngine;
using UnityEngine.UI;

// 共用的浅绿胶囊与线描房屋，按按钮尺寸绘制。
public sealed class HomeBadge : MaskableGraphic
{
    public bool iconOnly;
    public bool hideCapsule;
    static readonly Color32 Ink = new Color32(32, 111, 79, 255);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        if (!iconOnly && !hideCapsule)
        {
            Capsule(mesh, rect, new Color32(150, 202, 175, 255));
            rect.xMin += 1.25f;
            rect.xMax -= 1.25f;
            rect.yMin += 1.25f;
            rect.yMax -= 1.25f;
            Capsule(mesh, rect, new Color32(234, 248, 239, 255));
        }
        var tint = iconOnly || hideCapsule ? (Color32)color : Ink;
        var center = iconOnly ? rect.center : new Vector2(rect.xMin + 25, rect.center.y);
        var points = new[] {
            new Vector2(-10, 0), new Vector2(0, 9), new Vector2(10, 0),
            new Vector2(8, 2), new Vector2(8, -8), new Vector2(2, -8),
            new Vector2(2, -2), new Vector2(-2, -2), new Vector2(-2, -8),
            new Vector2(-8, -8), new Vector2(-8, 2)
        };
        for (int i = 1; i < points.Length; i++)
        {
            if (i == 3) continue;
            var a = center + points[i - 1];
            var b = center + points[i];
            var d = (b - a).normalized;
            var n = Vector2.Perpendicular(d);
            int start = mesh.currentVertCount;
            mesh.AddVert(a - d + n, tint, Vector2.zero);
            mesh.AddVert(b + d + n, tint, Vector2.zero);
            mesh.AddVert(b + d - n, tint, Vector2.zero);
            mesh.AddVert(a - d - n, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }

    static void Capsule(VertexHelper mesh, Rect rect, Color32 tint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(rect.center, tint, Vector2.zero);
        const int steps = 24;
        float radius = rect.height / 2;
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? rect.xMax - radius : rect.xMin + radius;
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.PI * (.5f - side - (float)i / steps);
                var point = new Vector2(x + radius * Mathf.Cos(angle), rect.center.y + radius * Mathf.Sin(angle));
                int index = mesh.currentVertCount;
                mesh.AddVert(point, tint, Vector2.zero);
                if (index > start + 1) mesh.AddTriangle(start, index - 1, index);
            }
        }
        mesh.AddTriangle(start, mesh.currentVertCount - 1, start + 1);
    }
}
