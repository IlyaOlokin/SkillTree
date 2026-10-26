using UnityEngine;

// Geometry keeps foldout arrows independent of the text font's glyph coverage.
public sealed class PlayerStatsSectionArrow : UnityEngine.UI.MaskableGraphic
{
    [SerializeField] private bool expanded;

    public bool Expanded
    {
        get => expanded;
        set
        {
            if (expanded == value) return;
            expanded = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        float halfSize = Mathf.Max(0f, Mathf.Min(rect.width, rect.height) * 0.5f - 4f);
        if (halfSize <= 0f) return;

        Vector2 center = rect.center;
        if (expanded)
        {
            vh.AddVert(new Vector3(center.x - halfSize, center.y + halfSize), color, Vector2.zero);
            vh.AddVert(new Vector3(center.x + halfSize, center.y + halfSize), color, Vector2.zero);
            vh.AddVert(new Vector3(center.x, center.y - halfSize), color, Vector2.zero);
        }
        else
        {
            vh.AddVert(new Vector3(center.x - halfSize, center.y - halfSize), color, Vector2.zero);
            vh.AddVert(new Vector3(center.x - halfSize, center.y + halfSize), color, Vector2.zero);
            vh.AddVert(new Vector3(center.x + halfSize, center.y), color, Vector2.zero);
        }
        vh.AddTriangle(0, 1, 2);
    }
}
