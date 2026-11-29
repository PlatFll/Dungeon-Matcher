using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One press pose for every painted layer. The layout and raycast rectangle stay fixed.</summary>
[DisallowMultipleComponent]
public sealed class MenuButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IPointerEnterHandler, IPointerExitHandler, ISubmitHandler
{
    private const float TapHold = .045f;
    private const float ReleaseTime = .15f;
    private readonly List<Graphic> graphics = new List<Graphic>();
    private readonly List<MenuButtonSurface> surfaces = new List<MenuButtonSurface>();
    private Button button;
    private MenuCue click;
    private int? pointer;
    private bool held, releasing, rebound;
    private float holdUntil, releaseStart, releaseFrom, pose;

    public static void Attach(Button target, MenuCue sound = MenuCue.Press)
    {
        if (!target.TryGetComponent<MenuButtonFeedback>(out var feedback))
        {
            feedback = target.gameObject.AddComponent<MenuButtonFeedback>();
            feedback.button = target;
            if (target.gameObject.scene.name == "MainMenu")
                target.onClick.AddListener(feedback.OnClick);
        }
        feedback.click = sound;
    }

    private void OnClick() => MenuSoundPlayer.Play(click);

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || pointer.HasValue || !button.IsInteractable()) return;
        pointer = e.pointerId;
        held = true;
        Press();
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (pointer != e.pointerId) return;
        pointer = null;
        if (held) Release(!e.dragging && button.IsInteractable());
        held = false;
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (pointer != e.pointerId || !held) return;
        held = false;
        Release(false);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (pointer != e.pointerId || held || e.dragging || !button.IsInteractable()) return;
        held = true;
        Press();
    }

    public void OnSubmit(BaseEventData e)
    {
        if (held || !isActiveAndEnabled || !button.IsInteractable()) return;
        Press();
        Release(true);
    }

    private void Press()
    {
        // Some controls build or replace their icon and label after the Button is attached.
        surfaces.Clear();
        GetComponentsInChildren(true, graphics);
        foreach (var g in graphics)
        {
            if (g is TMP_SubMeshUI || g.GetComponentInParent<Button>(true) != button) continue;
            if (!g.TryGetComponent<MenuButtonSurface>(out var surface))
                surface = g.gameObject.AddComponent<MenuButtonSurface>();
            surface.Bind(this);
            surfaces.Add(surface);
        }
        holdUntil = Time.unscaledTime + TapHold;
        releasing = false;
        SetPose(1f);
    }

    private void Release(bool pop)
    {
        releasing = true;
        rebound = pop;
        releaseFrom = pose;
        releaseStart = pop ? Mathf.Max(Time.unscaledTime, holdUntil) : Time.unscaledTime;
    }

    private void LateUpdate()
    {
        if (held && !button.IsInteractable())
        {
            pointer = null;
            held = false;
            Release(false);
        }
        if (!releasing || Time.unscaledTime < releaseStart) return;
        float t = Mathf.Clamp01((Time.unscaledTime - releaseStart) / ReleaseTime);
        float remaining = 1f - t;
        SetPose(releaseFrom * remaining * remaining * (rebound ? 1f - 4f * t : 1f));
        if (t >= 1f) releasing = false;
    }

    private void SetPose(float amount)
    {
        pose = amount;
        foreach (var surface in surfaces)
            if (surface != null) surface.Refresh();
    }

    internal void SurfacePose(RectTransform layer, out float scale, out Vector3 offset, out float shade)
    {
        shade = button != null && button.targetGraphic != null && layer == button.targetGraphic.rectTransform ? 1f - .16f * Mathf.Max(0, pose) : 1f;
        scale = 1f;
        offset = Vector3.zero;
        if (pose == 0 || PresentationPreferences.ReducedMotion) return;
        var face = (RectTransform)transform;
        scale = 1f - .10f * pose;
        Vector3 center = layer.InverseTransformPoint(face.TransformPoint(face.rect.center));
        float depth = Mathf.Clamp(face.rect.height * .05f, 1f, 4f);
        Vector3 down = layer.InverseTransformVector(face.TransformVector(Vector3.down * depth));
        offset = center * (1f - scale) + down * pose;
    }

    private void OnDisable()
    {
        pointer = null;
        held = releasing = false;
        if (pose != 0) SetPose(0);
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) OnDisable();
    }
}
