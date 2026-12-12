using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CombatHudReadyHalo : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var r = rectTransform.rect;
        // Light spills outside the frame without resizing the button or its hit area.
        Vector2[] shape = { new(-.34f, .39f), new(.34f, .39f), new(.48f, 0), new(.34f, -.39f), new(-.34f, -.39f), new(-.48f, 0) };
        float[] spread = { 0, 3, 10, 20 };
        float[] opacity = { .15f, 1f, .35f, 0 };
        for (int ring = 0; ring < spread.Length; ring++)
        {
            foreach (var p in shape)
            {
                var position = new Vector2(p.x * r.width, p.y * r.height);
                position += position.normalized * spread[ring];
                var tint = color;
                tint.a *= opacity[ring];
                vh.AddVert((Vector3)(r.center + position), tint, Vector2.zero);
            }
            if (ring == 0) continue;
            for (int i = 0; i < shape.Length; i++)
            {
                int next = (i + 1) % shape.Length;
                int a = (ring - 1) * shape.Length, b = ring * shape.Length;
                vh.AddTriangle(a + i, b + i, a + next);
                vh.AddTriangle(a + next, b + i, b + next);
            }
        }
    }
}
