using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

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
    [SerializeField] RectTransform inspectionPanel;
    [SerializeField] TMP_Text inspectionText;
    [SerializeField] Image cardPreview;
    [SerializeField] GameObject cardShade;
    readonly List<RaycastResult> pointerHits = new();
    PointerEventData pointer;
    bool inspectingUnit;
    [SerializeField] AudioSource actionAudio;
    [SerializeField] AudioClip drawSound, battleSound, impactSound;
    float lastImpactSound = float.NegativeInfinity;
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

    void LateUpdate() { if (built) { Refresh(); RefreshJournal(); UpdateInspection(); } }

    public void OnCardDrawn(HandSlot slot)
    {
        PlayActionSound(drawSound, .35f);
        StartCoroutine(Pulse(slot.GetComponent<Image>(), Violet));
    }

    public void OnBattleStarted()
    {
        PlayActionSound(battleSound, .42f);
        StartCoroutine(Pulse(phase.GetComponentInParent<Image>(), Gold));
    }

    public void PlayImpact()
    {
        if (Time.unscaledTime - lastImpactSound < .12f) return;
        lastImpactSound = Time.unscaledTime;
        PlayActionSound(impactSound, .22f);
    }

    void PlayActionSound(AudioClip clip, float volume)
    {
        if (actionAudio && clip) actionAudio.PlayOneShot(clip, volume);
    }

    static IEnumerator Pulse(Image image, Color tint)
    {
        if (!image) yield break;
        var flash = image.gameObject.AddComponent<Outline>();
        flash.useGraphicAlpha = false;
        float start = Time.unscaledTime;
        const float duration = .28f;
        while (flash)
        {
            float t = (Time.unscaledTime - start) / duration;
            if (t >= 1f) break;
            tint.a = 1f - t;
            flash.effectColor = tint;
            flash.effectDistance = Vector2.one * Mathf.Lerp(2f, 6f, t);
            yield return null;
        }
        if (flash) Destroy(flash);
    }

    public bool IsInspectingUnit => inspectingUnit;

    public Units GetPointedUnit()
    {
        if (!Camera.main || !EventSystem.current || (GameManager.instance && GameManager.instance.isPaused)
            || (ShopManager.instance && ShopManager.instance.IsOpen) || cardShade.activeInHierarchy
            || (journalPanel && journalPanel.gameObject.activeInHierarchy)
            || (resultPanel && resultPanel.gameObject.activeInHierarchy)
            || GameModeManager.selectedDeck == null)
            return null;

        if (pointer == null) pointer = new PointerEventData(EventSystem.current);
        pointer.Reset();
        pointer.position = Input.mousePosition;
        pointerHits.Clear();
        EventSystem.current.RaycastAll(pointer, pointerHits);
        foreach (var hitUI in pointerHits)
            if (hitUI.gameObject.CompareTag("BlockClick") || hitUI.gameObject.GetComponentInParent<Selectable>())
                return null;

        var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out var hit)) return null;
        var unit = hit.collider.GetComponentInParent<Units>();
        return unit && unit.isAlive ? unit : null;
    }

    void UpdateInspection()
    {
        if (inspectingUnit)
        {
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Escape))
            {
                cardPreview.gameObject.SetActive(false);
                cardShade.SetActive(false);
                inspectionPanel.gameObject.SetActive(false);
                inspectingUnit = false;
            }
            return;
        }

        var unit = GetPointedUnit();
        inspectionPanel.gameObject.SetActive(unit != null);
        if (!unit) return;

        string name = unit.InspectionCard ? unit.InspectionCard.cardName
            : unit.InspectionArtwork ? unit.InspectionArtwork.name
            : unit is Enemy ? "Guerrier ennemi" : unit.name.Replace("(Clone)", "").Trim();
        float tileSize = VoidMapGeneratorGPU.instance ? VoidMapGeneratorGPU.instance.chessTile : 1f;
        inspectionText.text = $"<b><color=#C2A66F>{name}</color></b>\n"
            + $"{(unit.team == UnitsTeam.Player ? "Allié" : "Ennemi")}   •   Mana {unit.manaCost}\n"
            + $"PV {Mathf.CeilToInt(Mathf.Max(0, unit.hp))} / {Mathf.CeilToInt(unit.totalHealth)}\n"
            + $"Attaque {unit.damagePerAttack:0.##}   •   Défense {unit.defense:0.##}\n"
            + $"Portée {unit.attackRange / Mathf.Max(.01f, tileSize):0.##}   •   Cadence {unit.attackRate:0.##}";

        var parent = (RectTransform)inspectionPanel.parent;
        var bounds = parent.rect;
        var hudCanvas = canvas.GetComponent<Canvas>();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Input.mousePosition,
            hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : hudCanvas.worldCamera, out var local);
        var half = inspectionPanel.rect.size * .5f;
        float x = Mathf.Clamp(local.x + half.x + 18, bounds.xMin + half.x, bounds.xMax - half.x);
        float y = Mathf.Clamp(local.y - half.y - 18, bounds.yMin + half.y, bounds.yMax - half.y);
        inspectionPanel.anchoredPosition = new Vector2(x, y);

        if (!Input.GetMouseButtonDown(1) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            return;

        inspectingUnit = true;
        var artwork = unit.InspectionCard && unit.InspectionCard.cardImage
            ? unit.InspectionCard.cardImage : unit.InspectionArtwork;
        cardShade.SetActive(true);
        cardPreview.sprite = artwork;
        cardPreview.gameObject.SetActive(artwork != null);
        inspectionPanel.gameObject.SetActive(!artwork);
        inspectionPanel.anchoredPosition = Vector2.zero;
    }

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
        // The tutorial zones follow the HUD controls every frame (TutorialHole.Follow);
        // the click catchers follow their own target buttons. Step 5 (commander card)
        // and the shop steps are wired in the scene.
        // Tutorial progression, wording, buttons and callbacks are not changed.
        FollowTutorialStep(2, manaDock);
        FollowTutorialStep(3, draw.transform as RectTransform);
        FollowTutorialStep(4, handRoot);
        var preview = canvas.Find("Deck/CardSelected") as RectTransform;
        FollowTutorialStep(6, preview);
        FollowTutorialStep(7, preview, new Rect(0, .86f, .18f, .14f));
        FollowTutorialStep(8, preview, new Rect(0, 0, 1, .38f));
        FollowTutorialStep(9, shop.transform as RectTransform);
        FollowTutorialStep(14, battle.transform as RectTransform);
    }

    void FollowTutorialStep(int step, RectTransform control, Rect? region = null)
    {
        var hole = canvas.Find("Tutorial/Step" + step + "/Background")?.GetComponent<TutorialHole>();
        if (hole && control) hole.Follow(control, region);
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
