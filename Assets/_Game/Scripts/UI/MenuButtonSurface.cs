using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Applies the owning button's pose when uGUI or TMP rebuilds this layer's geometry.</summary>
[DisallowMultipleComponent]
public sealed class MenuButtonSurface : BaseMeshEffect
{
    private MenuButtonFeedback owner;
    private TMP_Text label;

    internal void Bind(MenuButtonFeedback feedback)
    {
        owner = feedback;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (TryGetComponent(out label)) label.OnPreRenderText += PoseText;
    }

    protected override void OnDisable()
    {
        if (label != null)
        {
            label.OnPreRenderText -= PoseText;
            label.havePropertiesChanged = true;
        }
        base.OnDisable();
    }

    internal void Refresh()
    {
        if (label != null) label.havePropertiesChanged = true;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || owner == null || label != null) return;
        owner.SurfacePose(graphic.rectTransform, out float scale, out Vector3 offset, out float shade);
        if (scale == 1f && shade == 1f && offset == Vector3.zero) return;
        var vertex = new UIVertex();
        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            vertex.position = vertex.position * scale + offset;
            if (shade != 1f)
            {
                var c = vertex.color;
                vertex.color = new Color32((byte)(c.r * shade), (byte)(c.g * shade), (byte)(c.b * shade), c.a);
            }
            mesh.SetUIVertex(vertex, i);
        }
    }

    private void PoseText(TMP_TextInfo info)
    {
        if (owner == null) return;
        owner.SurfacePose(label.rectTransform, out float scale, out Vector3 offset, out _);
        if (scale == 1f && offset == Vector3.zero) return;
        // TMP emits fresh glyph geometry separately from uGUI, one mesh per font material.
        for (int m = 0; m < info.materialCount; m++)
        {
            var mesh = info.meshInfo[m];
            for (int i = 0; i < mesh.vertexCount; i++)
                mesh.vertices[i] = mesh.vertices[i] * scale + offset;
        }
    }
}
