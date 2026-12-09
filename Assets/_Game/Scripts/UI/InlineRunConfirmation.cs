using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Keeps a destructive run action on its original button and ties both taps to the same save.</summary>
public sealed class InlineRunConfirmation : MonoBehaviour, IDeselectHandler
{
    private static InlineRunConfirmation armed;
    private TMP_Text label;
    private string original, runId;
    private float until;

    public static bool Accept(Button button, string prompt, string id)
    {
        var current = button.GetComponent<InlineRunConfirmation>() ?? button.gameObject.AddComponent<InlineRunConfirmation>();
        bool confirmed = armed == current && id == current.runId && Time.unscaledTime < current.until;
        if (armed) armed.Cancel();
        if (confirmed) return true;
        EventSystem.current?.SetSelectedGameObject(button.gameObject);
        armed = current;
        current.label = button.GetComponentInChildren<TMP_Text>();
        current.original = current.label.text;
        current.label.text = prompt;
        current.runId = id;
        current.until = Time.unscaledTime + 4;
        return false;
    }

    private void Update() { if (armed == this && Time.unscaledTime >= until) Cancel(); }
    public void OnDeselect(BaseEventData data) => Cancel();
    private void OnDisable() => Cancel();
    private void OnApplicationFocus(bool focus) { if (!focus) Cancel(); }

    private void Cancel()
    {
        if (armed != this) return;
        if (label) label.text = original;
        armed = null;
    }
}
