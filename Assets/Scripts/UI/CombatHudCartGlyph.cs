using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CombatHudCartGlyph : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Line(vh, new Vector2(-15, 10), new Vector2(-11, 10));
        Line(vh, new Vector2(-11, 10), new Vector2(-7, -5));
        Line(vh, new Vector2(-10, 5), new Vector2(14, 5));
        Line(vh, new Vector2(14, 5), new Vector2(10, -5));
        Line(vh, new Vector2(10, -5), new Vector2(-7, -5));
        Line(vh, new Vector2(-8, 0), new Vector2(12, 0));
        Line(vh, new Vector2(-6, -10), new Vector2(-3, -10));
        Line(vh, new Vector2(7, -10), new Vector2(10, -10));
    }

    void Line(VertexHelper vh, Vector2 a, Vector2 b)
    {
        Vector2 n = Vector2.Perpendicular((b - a).normalized) * 1.2f;
        int index = vh.currentVertCount;
        vh.AddVert(a - n, color, Vector2.zero);
        vh.AddVert(a + n, color, Vector2.zero);
        vh.AddVert(b + n, color, Vector2.zero);
        vh.AddVert(b - n, color, Vector2.zero);
        vh.AddTriangle(index, index + 1, index + 2);
        vh.AddTriangle(index, index + 2, index + 3);
    }
}
