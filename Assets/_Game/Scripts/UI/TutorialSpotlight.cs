using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One dimmer with windows projected from the live HUD and board.
/// Touch openings are independent of the visible windows.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TutorialSpotlight : MaskableGraphic, ICanvasRaycastFilter, IPointerClickHandler
{
    private readonly List<Rect> holes = new List<Rect>();
    private readonly List<Rect> bands = new List<Rect>();
    private Rect first, second;
    private bool passSwap;
    private int primaryStart;
    private float unit, arrowTravel;
    public Action<Vector2> Tapped;
    // A visible window can be descriptive. Only this specific live menu control accepts touch.
    internal RectTransform AllowedButton { get; set; }

    public void SetFocus(List<Rect> targets, int outlinedFrom, float scale, Rect source, Rect destination)
    {
        bool same = targets.Count == holes.Count && primaryStart == outlinedFrom && unit == scale;
        for (int i = 0; same && i < targets.Count; i++) same = holes[i] == targets[i];
        bool swap = source.width > 0;
        float travel = swap && !PresentationPreferences.ReducedMotion
            ? Mathf.Round(Mathf.Sin(Time.unscaledTime * 6) * 3) : 0;
        if (same && first == source && second == destination && travel == arrowTravel) return;
        holes.Clear();
        holes.AddRange(targets);
        primaryStart = outlinedFrom;
        unit = scale;
        first = source;
        second = destination;
        passSwap = swap;
        arrowTravel = travel;
        SetVerticesDirty();
    }

    public bool IsRaycastLocationValid(Vector2 position, Camera eventCamera) =>
        (!AllowedButton || !GameplayPixelLayoutController.ScreenRect(AllowedButton).Contains(position)) &&
        (!passSwap || (!first.Contains(position) && !second.Contains(position)));

    public void OnPointerClick(PointerEventData data) => Tapped?.Invoke(data.position);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        bands.Clear();
        bands.Add(new Rect(0, 0, rectTransform.rect.width, rectTransform.rect.height));
        // Cut out each window only once, even when HUD highlights overlap.
        foreach (var hole in holes)
        {
            for (int i = bands.Count - 1; i >= 0; i--)
            {
                Rect b = bands[i];
                if (!b.Overlaps(hole)) continue;
                bands.RemoveAt(i);
                float left = Mathf.Max(b.xMin, hole.xMin), right = Mathf.Min(b.xMax, hole.xMax);
                if (b.xMin < left) bands.Add(Rect.MinMaxRect(b.xMin,b.yMin,left,b.yMax));
                if (b.xMax > right) bands.Add(Rect.MinMaxRect(right,b.yMin,b.xMax,b.yMax));
                if (b.yMin < hole.yMin) bands.Add(Rect.MinMaxRect(left,b.yMin,right,hole.yMin));
                if (b.yMax > hole.yMax) bands.Add(Rect.MinMaxRect(left,hole.yMax,right,b.yMax));
            }
        }
        foreach (Rect b in bands) Quad(mesh, b, new Color32(11, 6, 25, 187));
        var gold = new Color32(255,211,91,255);
        for (int i = primaryStart; i < holes.Count; i++)
        {
            var h = holes[i];
            float arm = Mathf.Min(7 * unit, h.width / 4, h.height / 4);
            for (int k = 0; k < 4; k++)
            {
                bool left = k < 2, bottom = k % 2 == 0;
                float x = left ? h.xMin : h.xMax, y = bottom ? h.yMin : h.yMax;
                Quad(mesh, new Rect(left ? x : x-arm, bottom ? y : y-2*unit, arm, 2*unit), gold);
                Quad(mesh, new Rect(left ? x : x-2*unit, bottom ? y : y-arm, 2*unit, arm), gold);
            }
        }
        if (!passSwap) return;
        // The guided swaps are vertical. Draw the arrow across their shared edge.
        float sign = Mathf.Sign(second.center.y - first.center.y);
        Vector2 tip = (second.center + first.center) * .5f + Vector2.up * (sign * (7+arrowTravel) * unit);
        for (int pass = 1; pass >= 0; pass--)
        {
            Color32 ink = pass == 1 ? new Color32(42,17,35,255) : gold;
            for (int i = 0; i < 7; i++)
            {
                float half = (i+1+pass)*unit;
                Quad(mesh, new Rect(tip.x-half,tip.y-(i*sign+pass)*unit,half*2,(1+2*pass)*unit), ink);
            }
            Quad(mesh, new Rect(tip.x-(2+pass)*unit,tip.y-(sign > 0 ? 14+pass : -6+pass)*unit,
                (4+2*pass)*unit,(8+2*pass)*unit), ink);
        }
    }

    private void Quad(VertexHelper mesh, Rect area, Color32 ink)
    {
        int n = mesh.currentVertCount;
        var offset = rectTransform.rect.min;
        mesh.AddVert(offset + area.min, ink, Vector2.zero);
        mesh.AddVert(offset + new Vector2(area.xMin, area.yMax), ink, Vector2.zero);
        mesh.AddVert(offset + area.max, ink, Vector2.zero);
        mesh.AddVert(offset + new Vector2(area.xMax, area.yMin), ink, Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2);
        mesh.AddTriangle(n,n+2,n+3);
    }
}
