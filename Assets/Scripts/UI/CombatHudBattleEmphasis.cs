using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CombatHudBattleEmphasis : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    [SerializeField] Button button;
    [SerializeField] TMP_Text caption;
    [SerializeField] CombatHudReadyHalo halo;
    bool hovered;

    void LateUpdate()
    {
        if (!button || !halo) return;
        bool ready = button.IsInteractable();
        halo.enabled = ready;
        caption.color = ready ? new Color32(255, 244, 219, 255) : new Color32(191, 180, 199, 255);
        if (!ready) return;
        float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * .8f);
        halo.color = new Color( .72f, .3f, 1f, hovered ? .95f : Mathf.Lerp(.38f, .72f, pulse));
    }

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData data) { hovered = true; }
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData data) { hovered = false; }
    void OnDisable() { hovered = false; if (halo) halo.enabled = false; }
}
