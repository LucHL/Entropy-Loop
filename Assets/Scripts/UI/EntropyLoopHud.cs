using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Entropy Loop HUD. Reuses the scene's real cards and gameplay managers.</summary>
public sealed class EntropyLoopHud : MonoBehaviour
{
    static readonly Color Ivory = new Color32(241, 232, 213, 255);
    static readonly Color Gold = new Color32(194, 166, 111, 255);
    static readonly Color Violet = new Color32(184, 105, 255, 255);
    static readonly Color Ink = new Color32(18, 13, 29, 250);
    [SerializeField] Transform canvas;
    [SerializeField] RectTransform manaDock, handRoot;
    [SerializeField] TMP_FontAsset bodyFont;
    [SerializeField] TMP_Text phase, manaValue, remaining;
    [SerializeField] Button battle, draw, shop;
    [SerializeField] Image[] manaGems;
    [SerializeField] Image[] cardFrames;
    [SerializeField] HandSlot[] slots;
    [SerializeField] Transform journalPanel;
    [SerializeField] GameLogUI journalView;
    [SerializeField] TMP_Text journalCount, journalEmpty;
    readonly HashSet<int> styledLogRows = new();
    [SerializeField] Transform resultPanel;
    [SerializeField] TMP_Text resultTitle, resultMessage, resultAction;
    [SerializeField] Image resultDivider;
    bool built;
    int lastMana = -1;
    int lastMaxMana = -1;

    IEnumerator Start()
    {
        yield return null;
        AlignTutorialTargets();
        built = true;
        Refresh();
    }

    void LateUpdate() { if (built) { Refresh(); RefreshJournal(); } }

    public void ShowResult(bool victory)
    {
        if (!resultTitle || !resultAction) return;
        resultTitle.text = victory ? "VICTOIRE" : "DÉFAITE";
        resultTitle.color = victory ? new Color32(255, 225, 155, 255) : new Color32(231, 157, 202, 255);
        resultDivider.color = victory ? Gold : Violet;
        resultMessage.text = victory ? "Le néant recule. Votre voyage continue." : "La boucle n’est pas brisée. Tentez une nouvelle stratégie.";
        resultAction.text = victory ? "CONTINUER" : "RÉESSAYER";
        if (resultPanel.gameObject.activeInHierarchy) resultPanel.SetAsLastSibling();
    }

    void RefreshJournal()
    {
        if (!journalView || !journalPanel.gameObject.activeInHierarchy) return;
        int count = journalView.log_parent.childCount;
        journalCount.text = count + (count == 1 ? " ÉVÉNEMENT" : " ÉVÉNEMENTS") + "  •  LES PLUS RÉCENTS EN PREMIER";
        journalEmpty.gameObject.SetActive(count == 0);
        foreach (Transform child in journalView.log_parent)
        {
            if (!styledLogRows.Add(child.GetInstanceID())) continue;
            var row = child.GetComponent<LogTemplateUI>();
            if (!row || !row.text) continue;
            var group = child.GetComponent<LayoutGroup>();
            if (group) group.enabled = false;
            var fitter = child.GetComponent<ContentSizeFitter>();
            if (fitter) fitter.enabled = false;
            var background = child.GetComponent<Image>() ?? child.gameObject.AddComponent<Image>();
            background.sprite = null; background.color = new Color32(29, 21, 42, 255); background.raycastTarget = false;
            FormatJournalRow(row.text);
            row.text.alignment = TextAlignmentOptions.MidlineLeft;
            row.text.textWrappingMode = TextWrappingModes.Normal;
            Stretch(row.text.rectTransform);
            row.text.rectTransform.offsetMin = new Vector2(70, 14);
            row.text.rectTransform.offsetMax = new Vector2(-22, -14);
            if (row.icon)
            {
                Place(row.icon.transform, new Vector2(0, .5f), new Vector2(33, 0), new Vector2(36, 36));
                row.icon.preserveAspect = true; row.icon.raycastTarget = false;
            }
            var element = child.GetComponent<LayoutElement>() ?? child.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = Mathf.Max(68, row.text.GetPreferredValues(row.text.text, 850, 0).y + 28);
            Art("Violet accent", child, null, new Vector2(0, .5f), new Vector2(2, 0), new Vector2(3, 32)).color = Violet;
        }
    }

    public void RefreshJournalHistory() => StartCoroutine(ShowJournalHistory());

    IEnumerator ShowJournalHistory()
    {
        // Let the original panel and GameLogUI start first, then show the existing history.
        // New live entries continue through the original GameLogUI subscription.
        yield return null;
        if (!journalPanel || !GameLogManager.Instance) yield break;
        GameLogUI view = null;
        foreach (var candidate in FindObjectsByType<GameLogUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (candidate.log_parent && candidate.log_parent.IsChildOf(journalPanel)) { view = candidate; break; }
        if (!view || !view.log_template) yield break;
        styledLogRows.Clear();
        foreach (Transform child in view.log_parent) Destroy(child.gameObject);
        foreach (var entry in GameLogManager.Instance.logs)
        {
            var row = Instantiate(view.log_template, view.log_parent);
            row.GetComponent<LogTemplateUI>().Setup(entry);
        }
        Canvas.ForceUpdateCanvases();
        var scroll = view.GetComponent<ScrollRect>();
        if (scroll) scroll.verticalNormalizedPosition = 1;
    }

    void AlignTutorialTargets()
    {
        // Move only the existing HUD highlight/click regions to follow their controls.
        // Tutorial progression, wording, buttons and callbacks are not changed.
        Canvas.ForceUpdateCanvases();
        AlignTutorialTarget(2, manaDock);
        AlignTutorialTarget(3, draw.transform as RectTransform);
        AlignTutorialRect(canvas.Find("Tutorial/Step3/Next") as RectTransform, draw.transform as RectTransform);
        AlignTutorialTarget(4, handRoot);
        if (slots.Length > 0)
        {
            AlignTutorialTarget(5, slots[0].transform as RectTransform);
            AlignTutorialRect(canvas.Find("Tutorial/Step5/Background/BlockRayCast") as RectTransform, slots[0].transform as RectTransform);
        }
        var preview = canvas.Find("Deck/CardSelected") as RectTransform;
        AlignTutorialTarget(6, preview);
        AlignTutorialTarget(7, preview, new Rect(0, .86f, .18f, .14f));
        AlignTutorialTarget(8, preview, new Rect(0, 0, 1, .38f));
        AlignTutorialTarget(9, shop.transform as RectTransform);
        AlignTutorialRect(canvas.Find("Tutorial/Step9/Background/BlockRayCast") as RectTransform, shop.transform as RectTransform);
        AlignTutorialTarget(14, battle.transform as RectTransform);
    }

    void AlignTutorialTarget(int step, RectTransform control, Rect? region = null)
    {
        var proxy = canvas.Find("Tutorial/Step" + step + "/Background/Target") as RectTransform;
        AlignTutorialRect(proxy, control, region);
    }

    static void AlignTutorialRect(RectTransform proxy, RectTransform control, Rect? region = null)
    {
        if (!proxy || !control) return;
        var corners = new Vector3[4];
        control.GetWorldCorners(corners);
        var r = region ?? new Rect(0, 0, 1, 1);
        var size = corners[2] - corners[0];
        var min = proxy.parent.InverseTransformPoint(corners[0] + Vector3.Scale(size, new Vector3(r.xMin, r.yMin, 0)));
        var max = proxy.parent.InverseTransformPoint(corners[0] + Vector3.Scale(size, new Vector3(r.xMax, r.yMax, 0)));
        proxy.localScale = Vector3.one;
        proxy.localRotation = Quaternion.identity;
        proxy.pivot = new Vector2(.5f, .5f);
        proxy.localPosition = (min + max) * .5f;
        proxy.sizeDelta = new Vector2(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y));
    }

    void Refresh()
    {
        var loop = GameLoopManager.instance;
        var deck = DeckManager.instance;
        if (!loop || !deck) return;
        bool running = loop.isGameRunning;
        bool paused = GameManager.instance && GameManager.instance.isPaused;
        bool ready = GameModeManager.selectedDeck != null;
        bool modal = (journalPanel && journalPanel.gameObject.activeInHierarchy)
            || (resultPanel && resultPanel.gameObject.activeInHierarchy)
            || (ShopManager.instance && ShopManager.instance.IsOpen);
        phase.text = running ? "COMBAT EN COURS" : "PRÉPARATION";
        battle.interactable = !running && !paused && !modal && ready && loop.playerUnits.Exists(u => u && u.activeInHierarchy);
        bool full = true;
        for (int i = 0; i < slots.Length; i++)
            if (cardFrames[i]) cardFrames[i].gameObject.SetActive(slots[i] && slots[i].gameObject.activeSelf && !slots[i].IsEmpty());
        foreach (var slot in slots)
        {
            if (!slot) continue;
            if (slot.IsEmpty()) full = false;
            var b = slot.GetComponent<Button>();
            if (b) b.interactable = !running && !paused && !modal && ready;
        }
        draw.interactable = !running && !paused && !modal && ready && !full && deck.deck != null && deck.deck.Count > 0;

        shop.interactable = ready && !paused;
        if (remaining && deck.deck != null) remaining.text = deck.deck.Count.ToString();
        var mana = ManaManager.instance;
        if (mana && (lastMana != mana.currentMana || lastMaxMana != mana.maxMana))
        {
            lastMana = mana.currentMana;
            lastMaxMana = mana.maxMana;
            manaValue.text = "MANA  " + lastMana + " / " + lastMaxMana;
            for (int i = 0; i < manaGems.Length; i++)
                manaGems[i].color = i < lastMana ? Color.white : new Color32(62, 44, 76, 230);
        }
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform r)
    {
        r.localScale = Vector3.one;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static void Place(Transform target, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var r = target as RectTransform;
        if (!r) return;
        var layout = r.GetComponent<LayoutGroup>();
        if (layout) layout.enabled = false;
        var fitter = r.GetComponent<ContentSizeFitter>();
        if (fitter) fitter.enabled = false;
        r.localScale = Vector3.one;
        r.localRotation = Quaternion.identity;
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(.5f, .5f);
        r.anchoredPosition = position;
        r.sizeDelta = size;
    }

    Image Art(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var r = NewRect(name, parent);
        Place(r, anchor, position, size);
        var image = r.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = sprite ? Color.white : Ink;
        image.raycastTarget = false;
        return image;
    }

    void FormatJournalRow(TMP_Text label)
    {
        label.font = bodyFont;
        label.fontSize = 22;
        label.enableAutoSizing = false;
        label.fontStyle = FontStyles.Normal;
        label.color = Ivory;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

}
