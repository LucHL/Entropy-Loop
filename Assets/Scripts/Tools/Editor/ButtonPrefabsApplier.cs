using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Pose les prefabs de boutons (Tools > UI > Build Button Prefabs) dans le jeu : menu principal, sélection de niveau
// (plaques des îles), panneau Paramètres, livre de sélection de deck, histoire et tuto.
// Les contrôles qui ont déjà un prefab (onglets, sliders, menus déroulants, îles...) le gardent : le builder les rhabille.
// Chaque bouton remplacé garde sa place, son nom, son état, ses actions, ses comportements (pulsation...)
// et les références qui pointaient vers lui.
public static class ButtonPrefabsApplier
{
    const string Jeu = "Assets/Prefabs/UI/Button/Jeu/";
    const string Settings = "Assets/Prefabs/UI/Button/Settings/";
    const string Menu = "Assets/Prefabs/UI/Button/Menu/";
    const string IslandPrefab = "Assets/Prefabs/UI/Button/Level Selection/levelBtn.prefab";
    const string LevelSelectionPrefab = "Assets/Prefabs/UI/Canvas/LevelSelection.prefab";
    // plaque sous chaque île : LevelButton réduit d'un bloc (les îles sont espacées de 180 px)
    const float PlateScale = 0.5f;

    const string OptionsPanelPrefab = "Assets/Prefabs/UI/Options Panel.prefab";
    const string DeckSelectionPrefab = "Assets/Prefabs/UI/Canvas/DeckSelectionList.prefab";
    const string ExistingToggle = "Assets/Prefabs/UI/Button/Menu & Settings/Toggle.prefab";
    const string ExistingDropdown = "Assets/Prefabs/UI/Button/Menu & Settings/Dropdown.prefab";
    const string PanelSprite = "Assets/Art/Button/Boutons Settings/Panels/panel_section.png";
    const string TitleFontPath = "Assets/Art/Fonts/Cinzel SDF.asset";
    const string BodyFontPath = "Assets/Art/Fonts/Comfortaa SDF.asset";
    static readonly Color Ivory = new Color32(241, 232, 213, 255);
    static readonly Color Gold = new(0.82f, 0.64f, 0.36f, 1f);
    static readonly Color Muted = new Color32(170, 158, 180, 255);

    enum Sizing
    {
        Native,      // taille du prefab, centré sur l'ancien bouton
        KeepRect,    // même rectangle que l'ancien bouton
        KeepWidth,   // largeur visible de l'ancien bouton, hauteur selon les proportions du dessin
        KeepHeight,  // hauteur visible de l'ancien bouton, largeur selon les proportions du dessin
        Fixed,       // taille donnée par la règle, centré sur l'ancien bouton
    }

    class Rule
    {
        public string asset;                  // scène ou prefab à modifier
        public Func<GameObject, bool> match;  // boutons concernés
        public string prefab;
        public Sizing sizing;
        public Vector2 size;                  // pour Sizing.Fixed
        public string label;                  // null : libellé du prefab
        public bool centerOnGraphic;          // centrer sur l'image cliquable (ex. la case d'une case à cocher)
    }

    static readonly Rule[] Rules = {
        // ---- Menu principal ----
        new() { asset = "Assets/Scenes/Menu.unity", prefab = Menu + "PlayButton.prefab", sizing = Sizing.KeepWidth,
                match = go => PathIs(go, "MenuCanvas/MainMenu/Play") },
        new() { asset = "Assets/Scenes/Menu.unity", prefab = Menu + "SettingsButton.prefab", sizing = Sizing.KeepWidth,
                match = go => PathIs(go, "MenuCanvas/MainMenu/Settings") },
        new() { asset = "Assets/Scenes/Menu.unity", prefab = Menu + "QuitButton.prefab", sizing = Sizing.Fixed, size = new Vector2(110, 110),
                match = go => PathIs(go, "MenuCanvas/MainMenu/Quit") },
        new() { asset = "Assets/Scenes/Menu.unity", prefab = Menu + "DeckButton.prefab", sizing = Sizing.KeepHeight,
                match = go => PathIs(go, "MenuCanvas/MainMenu/Button Deck Manager") },

        // ---- Panneau Paramètres (les onglets, sliders, menus déroulants... gardent leur prefab, déjà rhabillé) ----
        new() { asset = OptionsPanelPrefab, prefab = Settings + "ResetButton.prefab", sizing = Sizing.Native, label = "EFFACER",
                match = go => go.TryGetComponent(out Button b) && CallsAny(b, "ResetSaveFile", "ResetLogFile") },
        // case à cocher posée à la main (pas le prefab) -> prefab Toggle existant (interrupteur)
        new() { asset = OptionsPanelPrefab, prefab = ExistingToggle, sizing = Sizing.Native, centerOnGraphic = true,
                match = go => go.GetComponent<Toggle>() != null && !PrefabUtility.IsPartOfPrefabInstance(go) && !InPath(go, "Template") },
        // menu déroulant posé à la main (daltonisme) -> prefab Dropdown existant
        new() { asset = OptionsPanelPrefab, prefab = ExistingDropdown, sizing = Sizing.KeepRect,
                match = go => go.GetComponent<TMP_Dropdown>() != null && !PrefabUtility.IsPartOfPrefabInstance(go) },

        // ---- Sélection de niveau ----
        new() { asset = LevelSelectionPrefab, prefab = Jeu + "BackButton.prefab", sizing = Sizing.Native, label = "MENU",
                match = go => go.name == "Back To Menu Btn" },
        new() { asset = LevelSelectionPrefab, prefab = Menu + "PlayButton.prefab", sizing = Sizing.KeepWidth, label = "ENTREZ DANS L'ARÈNE",
                match = go => go.name == "ActionButton" && go.transform.parent != null && go.transform.parent.name == "LevelDetailPanel" },

        // ---- Livre de sélection de deck : même bouton que "Jouer" ----
        new() { asset = DeckSelectionPrefab, prefab = Menu + "PlayButton.prefab", sizing = Sizing.KeepWidth, label = "SÉLECTIONNER CE DECK",
                match = go => go.name == "SelectButton" },

        // ---- Histoire ----
        new() { asset = "Assets/Scenes/Story.unity", prefab = Jeu + "NextButton.prefab", sizing = Sizing.Native,
                match = go => PathIs(go, "Canvas/Button/Next") },
        new() { asset = "Assets/Scenes/Story.unity", prefab = Jeu + "SkipButton.prefab", sizing = Sizing.Native,
                match = go => PathIs(go, "Canvas/Button/Skip") },
        new() { asset = "Assets/Scenes/Story.unity", prefab = Jeu + "NextButton.prefab", sizing = Sizing.Native, label = "NIVEAU SUIVANT",
                match = go => PathIs(go, "Canvas/EndStory/Continue") },
        new() { asset = "Assets/Scenes/Story.unity", prefab = Jeu + "BackButton.prefab", sizing = Sizing.Native, label = "MENU",
                match = go => PathIs(go, "Canvas/EndStory/Home") },

        // ---- Tuto : Suivant / Retour (les zones de clic invisibles du tuto ne sont pas touchées) ----
        new() { asset = "Assets/Scenes/Game.unity", prefab = Jeu + "NextButton.prefab", sizing = Sizing.Native,
                match = go => InPath(go, "Tutorial/Step") && go.transform.parent.name == "Button" && go.name.StartsWith("Next") && !IsClickCatcher(go) },
        new() { asset = "Assets/Scenes/Game.unity", prefab = Jeu + "PreviousButton.prefab", sizing = Sizing.Native,
                match = go => InPath(go, "Tutorial/Step") && go.transform.parent.name == "Button" && go.name == "Back" },
    };

    // composants de l'ancien bouton à ne pas reporter (le prefab a déjà les siens, ou ils casseraient le nouveau rendu)
    static readonly HashSet<Type> NotCarried = new() {
        typeof(Transform), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button),
        typeof(Outline), typeof(Shadow), typeof(AnimeButton), typeof(LayoutElement),
    };

    [MenuItem("Tools/UI/Apply Button Prefabs To Menu")]
    public static void ApplyAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        foreach (string prefab in Rules.Select(r => r.prefab).Distinct())
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefab) == null) {
                Debug.LogError($"[ButtonPrefabsApplier] {prefab} introuvable : lance d'abord Tools > UI > Build Button Prefabs.");
                return;
            }

        int total = 0;
        foreach (var group in Rules.GroupBy(r => r.asset)) {
            Rule[] rules = group.ToArray();
            if (group.Key.EndsWith(".prefab"))
                total += EditPrefab(group.Key, root => ApplyRules(new[] { root }, rules, group.Key));
            else
                total += EditScene(group.Key, roots => ApplyRules(roots, rules, group.Key));
        }

        AddLevelPlates();
        EditPrefab(OptionsPanelPrefab, root => { StyleSettingsPanel(root); return 0; });
        EditPrefab(DeckSelectionPrefab, root => { OpaqueDeckSelection(root); return 0; });
        AssetDatabase.SaveAssets();
        Debug.Log($"[ButtonPrefabsApplier] {total} boutons remplacés.");
    }

    // ---------------------------------------------------------------- Ouverture des assets

    static int EditPrefab(string path, Func<GameObject, int> edit)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try {
            int count = edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return count;
        } finally {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static int EditScene(string path, Func<GameObject[], int> edit)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try {
            int count = edit(scene.GetRootGameObjects());
            if (count > 0) {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return count;
        } finally {
            if (!wasOpen)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    // ---------------------------------------------------------------- Remplacement

    static int ApplyRules(GameObject[] roots, Rule[] rules, string assetPath)
    {
        List<(GameObject old, Rule rule)> targets = new();
        foreach (GameObject root in roots)
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) {
                GameObject go = t.gameObject;
                if (go.GetComponent<Selectable>() == null)
                    continue;
                // on ne touche pas à l'intérieur des autres prefabs (sauf un bouton qui est lui-même une instance, ex. ButtonMenu)
                if (PrefabUtility.IsPartOfPrefabInstance(go) && !PrefabUtility.IsOutermostPrefabInstanceRoot(go))
                    continue;
                Rule rule = rules.FirstOrDefault(r => r.match(go));
                if (rule == null)
                    continue;
                // déjà remplacé par ce prefab lors d'un passage précédent : on n'y touche plus
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(go)
                    && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == rule.prefab)
                    continue;
                targets.Add((go, rule));
            }

        Dictionary<Object, Object> remap = new();
        foreach (var (old, rule) in targets)
            Replace(old, rule, remap);

        RetargetReferences(roots, targets.Select(t => t.old).ToList(), remap);
        foreach (var (old, _) in targets)
            Object.DestroyImmediate(old);

        if (targets.Count > 0)
            Debug.Log($"[ButtonPrefabsApplier] {assetPath} : {targets.Count} boutons remplacés.");
        return targets.Count;
    }

    static void Replace(GameObject old, Rule rule, Dictionary<Object, Object> remap)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rule.prefab);
        GameObject neu = (GameObject)PrefabUtility.InstantiatePrefab(prefab, old.transform.parent);
        neu.transform.SetSiblingIndex(old.transform.GetSiblingIndex());
        neu.name = old.name;
        neu.SetActive(old.activeSelf);
        neu.tag = old.tag;
        neu.layer = old.layer;

        Vector2 prefabSize = ((RectTransform)prefab.transform).sizeDelta;
        Place((RectTransform)neu.transform, (RectTransform)old.transform, prefabSize, rule);
        ScaleWithHeight(neu, prefabSize.y);

        Selectable oldSelectable = old.GetComponent<Selectable>();
        Selectable selectable = neu.GetComponent<Selectable>();
        if (oldSelectable is Button oldButton && selectable is Button button)
            CopyProperty(oldButton, button, "m_OnClick");
        if (oldSelectable is Toggle oldToggle && selectable is Toggle toggle) {
            CopyProperty(oldToggle, toggle, "onValueChanged");
            toggle.SetIsOnWithoutNotify(oldToggle.isOn);
        }
        if (oldSelectable is TMP_Dropdown oldDropdown && selectable is TMP_Dropdown dropdown) {
            dropdown.options = oldDropdown.options.Select(o => new TMP_Dropdown.OptionData(o.text, o.image, o.color)).ToList();
            dropdown.SetValueWithoutNotify(oldDropdown.value);
            dropdown.RefreshShownValue();
            CopyProperty(oldDropdown, dropdown, "m_OnValueChanged");
        }
        if (oldSelectable != null && selectable != null)
            selectable.interactable = oldSelectable.interactable;

        TMP_Text label = neu.GetComponentInChildren<TMP_Text>(true);
        if (label != null && rule.label != null)
            label.text = rule.label;

        // comportements de l'ancien bouton (pulsation sur la musique...) reportés sur le nouveau
        foreach (MonoBehaviour behaviour in old.GetComponents<MonoBehaviour>()) {
            if (behaviour == null || NotCarried.Contains(behaviour.GetType()) || neu.GetComponent(behaviour.GetType()) != null)
                continue;
            Component copy = neu.AddComponent(behaviour.GetType());
            EditorUtility.CopySerialized(behaviour, copy);
        }

        foreach (Component component in neu.GetComponentsInChildren<Component>(true))
            if (component != null)
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);

        // les références vers l'ancien bouton (scripts, tuto, actions) pointeront vers le nouveau
        remap[old] = neu;
        foreach (Component component in old.GetComponents<Component>()) {
            if (component == null)
                continue;
            Component match = neu.GetComponent(component.GetType());
            if (match != null)
                remap[component] = match;
        }
        TMP_Text oldLabel = old.GetComponentInChildren<TMP_Text>(true);
        if (oldLabel != null && label != null) {
            remap[oldLabel] = label;
            remap[oldLabel.gameObject] = label.gameObject;
        }
    }

    static void Place(RectTransform rect, RectTransform old, Vector2 prefabSize, Rule rule)
    {
        rect.localRotation = old.localRotation;

        // Un parent peut être écrasé dans un sens (ex. sections des Paramètres à 46 % en largeur) :
        // on règle l'échelle du bouton pour qu'il soit proportionné à l'écran, quel que soit son parent.
        Vector2 parentScale = ParentScale(old);

        if (rule.sizing == Sizing.KeepRect) {
            rect.anchorMin = old.anchorMin;
            rect.anchorMax = old.anchorMax;
            rect.pivot = old.pivot;
            Vector2 seen = new(old.localScale.x * parentScale.x, old.localScale.y * parentScale.y);
            float uniform = Mathf.Approximately(seen.y, 0) ? 1 : seen.y;
            rect.localScale = Compensated(uniform, parentScale);
            rect.sizeDelta = new Vector2(old.sizeDelta.x * seen.x / uniform, old.sizeDelta.y * seen.y / uniform);
            rect.anchoredPosition = old.anchoredPosition;
            return;
        }

        // Centré sur l'ancien bouton. On part de sa position par rapport à son ancrage (anchoredPosition) :
        // dans une scène ouverte sans être affichée, Unity ne recalcule ni les coordonnées "monde"
        // ni localPosition (valeur périmée du fichier, souvent zéro), mais anchoredPosition est toujours juste.
        Vector2 pointInOld = Vector2.Scale(new Vector2(0.5f, 0.5f) - old.pivot, old.sizeDelta);   // centre, depuis le pivot
        Selectable oldSelectable = old.GetComponent<Selectable>();
        if (rule.centerOnGraphic && oldSelectable != null && oldSelectable.targetGraphic != null)
            pointInOld = CenterFromPivot(oldSelectable.targetGraphic.rectTransform, old);
        Vector2 center = old.anchoredPosition + (Vector2)(old.localRotation * Vector2.Scale(pointInOld, old.localScale));
        // taille visible de l'ancien bouton, dans les unités de l'écran
        Vector2 visible = new(old.rect.width * old.localScale.x * parentScale.x, old.rect.height * old.localScale.y * parentScale.y);
        // mêmes ancres que l'ancien bouton (ancrage ponctuel) : sa position d'ancrage reste valable
        bool pointAnchor = old.anchorMin == old.anchorMax;
        rect.anchorMin = rect.anchorMax = pointAnchor ? old.anchorMin : new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Compensated(1, parentScale);
        rect.sizeDelta = rule.sizing switch {
            Sizing.KeepWidth => new Vector2(visible.x, visible.x * prefabSize.y / prefabSize.x),
            Sizing.KeepHeight => new Vector2(visible.y * prefabSize.x / prefabSize.y, visible.y),
            Sizing.Fixed => rule.size,
            _ => prefabSize,
        };
        rect.anchoredPosition = center;
    }

    // Produit des échelles des parents jusqu'au Canvas racine (exclu : son échelle n'est calculée qu'à l'affichage)
    static Vector2 ParentScale(Transform t)
    {
        Vector2 scale = Vector2.one;
        for (Transform p = t.parent; p != null; p = p.parent) {
            if (p.TryGetComponent(out Canvas canvas) && canvas.isRootCanvas)
                break;
            scale = new Vector2(scale.x * p.localScale.x, scale.y * p.localScale.y);
        }
        return scale;
    }

    // Échelle locale qui donne une échelle "vue" uniforme malgré celle des parents
    static Vector3 Compensated(float seen, Vector2 parentScale)
    {
        float x = Mathf.Approximately(parentScale.x, 0) ? seen : seen / parentScale.x;
        float y = Mathf.Approximately(parentScale.y, 0) ? seen : seen / parentScale.y;
        return new Vector3(x, y, 1);
    }

    // Centre d'un descendant, mesuré depuis le pivot d'un ancêtre, à partir des ancrages et tailles
    // (ni coordonnées "monde" ni localPosition, qui peuvent être périmées)
    static Vector2 CenterFromPivot(RectTransform child, RectTransform ancestor)
    {
        Vector2 point = Vector2.Scale(new Vector2(0.5f, 0.5f) - child.pivot, child.sizeDelta);
        for (RectTransform t = child; t != null && t != ancestor; t = t.parent as RectTransform) {
            RectTransform parent = t.parent as RectTransform;
            if (parent == null)
                break;
            // point d'ancrage (ancrage ponctuel) depuis le pivot du parent
            Vector2 anchor = Vector2.Scale(t.anchorMin - parent.pivot, parent.sizeDelta);
            point = anchor + t.anchoredPosition + (Vector2)(t.localRotation * Vector2.Scale(point, t.localScale));
        }
        return point;
    }

    // Centre d'un descendant exprimé dans le repère d'un ancêtre, sans passer par les coordonnées "monde"
    static Vector3 PointInAncestor(RectTransform child, RectTransform ancestor)
    {
        Vector3 point = child.rect.center;
        for (Transform t = child; t != null && t != ancestor; t = t.parent)
            point = t.localPosition + t.localRotation * Vector3.Scale(point, t.localScale);
        return point;
    }

    // Bouton agrandi en hauteur : les bords étirables et le texte grandissent dans la même proportion,
    // sinon la bande du milieu s'étire seule et écrase l'icône dessinée (triangle, roue...)
    static void ScaleWithHeight(GameObject neu, float prefabHeight)
    {
        float height = ((RectTransform)neu.transform).sizeDelta.y;
        if (prefabHeight <= 0 || Mathf.Approximately(height, prefabHeight))
            return;
        float k = height / prefabHeight;

        if (neu.TryGetComponent(out Image image) && image.type == Image.Type.Sliced)
            image.pixelsPerUnitMultiplier /= k;
        foreach (TMP_Text label in neu.GetComponentsInChildren<TMP_Text>(true)) {
            if (label.enableAutoSizing)
                label.fontSizeMax *= k;
            else
                label.fontSize *= k;
            label.rectTransform.offsetMin *= k;
            label.rectTransform.offsetMax *= k;
        }
    }

    static void CopyProperty(Object from, Object to, string propertyName)
    {
        SerializedProperty source = new SerializedObject(from).FindProperty(propertyName);
        SerializedObject target = new(to);
        target.CopyFromSerializedProperty(source);
        target.ApplyModifiedPropertiesWithoutUndo();
    }

    static void RetargetReferences(GameObject[] roots, List<GameObject> olds, Dictionary<Object, Object> remap)
    {
        HashSet<Transform> oldTransforms = new(olds.SelectMany(o => o.GetComponentsInChildren<Transform>(true)));
        foreach (GameObject root in roots)
            foreach (Component component in root.GetComponentsInChildren<Component>(true)) {
                if (component == null || oldTransforms.Contains(component.transform))
                    continue;
                SerializedObject so = new(component);
                SerializedProperty property = so.GetIterator();
                bool changed = false;
                while (property.Next(true)) {
                    if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null)
                        continue;
                    if (remap.TryGetValue(property.objectReferenceValue, out Object replacement)) {
                        property.objectReferenceValue = replacement;
                        changed = true;
                    }
                }
                if (changed) {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    if (PrefabUtility.IsPartOfPrefabInstance(component))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                }
            }
    }

    // ---------------------------------------------------------------- Plaques des niveaux

    // Chaque île de la carte reçoit une plaque LevelButton : numéro, "Niveau N", coche / cadenas selon l'état
    // (rempli par LevelButtonUI.Init). L'ancien texte "Level N" est masqué.
    static void AddLevelPlates()
    {
        GameObject platePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Jeu + "LevelButton.prefab");
        if (platePrefab == null) {
            Debug.LogError("[ButtonPrefabsApplier] LevelButton.prefab introuvable : lance d'abord Tools > UI > Build Button Prefabs.");
            return;
        }

        EditPrefab(IslandPrefab, root => {
            LevelButtonUI ui = root.GetComponent<LevelButtonUI>();
            Transform existing = root.transform.Find("LevelPlate");
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            GameObject plate = (GameObject)PrefabUtility.InstantiatePrefab(platePrefab, root.transform);
            plate.name = "LevelPlate";

            // l'île a une échelle non uniforme : la plaque la compense pour garder ses proportions
            Vector3 islandScale = root.transform.localScale;
            RectTransform rect = (RectTransform)plate.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
            rect.pivot = new Vector2(0.5f, 1);
            // taille du dessin d'origine, réduite d'un bloc : bords, icônes et textes gardent leurs proportions
            rect.sizeDelta = ((RectTransform)platePrefab.transform).sizeDelta;
            rect.localScale = new Vector3(PlateScale / islandScale.x, PlateScale / islandScale.y, 1);
            rect.anchoredPosition = new Vector2(0, -6 / islandScale.y);

            // purement visuelle : les clics passent à l'île
            foreach (Graphic graphic in plate.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            LevelButtonSkin skin = plate.GetComponent<LevelButtonSkin>();
            if (skin.titleText != null) {
                skin.titleText.fontSizeMin = 14;
                skin.titleText.fontSizeMax = 28;
            }

            foreach (Component component in plate.GetComponentsInChildren<Component>(true))
                if (component != null)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);

            if (ui != null) {
                ui.plate = skin;
                if (ui.levelText != null)
                    ui.levelText.gameObject.SetActive(false);
            }
            return 1;
        });

        // la grande île du panneau de détail n'est qu'une illustration : pas de plaque
        EditPrefab(LevelSelectionPrefab, root => {
            foreach (LevelButtonUI island in root.GetComponentsInChildren<LevelButtonUI>(true)) {
                Transform plate = island.transform.Find("LevelPlate");
                if (plate == null)
                    continue;
                plate.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(plate.gameObject);
            }
            return 0;
        });
    }

    // ---------------------------------------------------------------- Panneau Paramètres

    // Panneaux dessinés, polices de l'ATH, proportions des onglets et onglet "Général" sélectionné à l'ouverture
    static void StyleSettingsPanel(GameObject root)
    {
        Sprite panel = AssetDatabase.LoadAssetAtPath<Sprite>(PanelSprite);
        TMP_FontAsset titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
        TMP_FontAsset bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);

        // colonne des onglets et zone de contenu
        foreach (string name in new[] { "Options", "Settings" }) {
            Transform t = root.transform.Find(name);
            if (t == null || !t.TryGetComponent(out Image image) || panel == null)
                continue;
            image.sprite = panel;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2;
            image.color = Color.white;
        }

        // Les sections sont écrasées en largeur (0.46) et les anciens contrôles compensaient par un étirement inverse.
        // Chaque contrôle doit apparaître avec la même échelle en largeur et en hauteur à l'écran,
        // sinon ses bords dessinés et son texte sont déformés (« EFFACER », interrupteur, liste du menu déroulant...).
        foreach (Selectable control in root.GetComponentsInChildren<Selectable>(true)) {
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(control.gameObject))
                continue;
            RectTransform rect = (RectTransform)control.transform;
            Vector2 parentScale = ParentScale(rect);
            Vector2 seen = new(rect.localScale.x * parentScale.x, rect.localScale.y * parentScale.y);
            if (Mathf.Approximately(seen.x, seen.y) || Mathf.Approximately(seen.y, 0))
                continue;

            string source = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(control.gameObject);
            bool newPrefab = source.StartsWith(Jeu) || source.StartsWith(Settings) || source.StartsWith(Menu);
            if (newPrefab) {
                // nouveau bouton : taille de son dessin
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(source);
                rect.sizeDelta = ((RectTransform)asset.transform).sizeDelta;
                rect.localScale = Compensated(1, parentScale);
                // le texte reprend les réglages du prefab (un passage précédent l'avait rapetissé)
                foreach (TMP_Text label in control.GetComponentsInChildren<TMP_Text>(true)) {
                    PrefabUtility.RevertObjectOverride(label, InteractionMode.AutomatedAction);
                    PrefabUtility.RevertObjectOverride(label.rectTransform, InteractionMode.AutomatedAction);
                }
                if (control.TryGetComponent(out Image frame))
                    PrefabUtility.RevertObjectOverride(frame, InteractionMode.AutomatedAction);
            } else {
                // ancien contrôle : on garde sa largeur visible
                if (rect.anchorMin.x == rect.anchorMax.x)
                    rect.sizeDelta = new Vector2(rect.sizeDelta.x * seen.x / seen.y, rect.sizeDelta.y);
                rect.localScale = Compensated(seen.y, parentScale);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
        }

        // textes du panneau (pas ceux des contrôles, qui ont leur propre style)
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true)) {
            if (PrefabUtility.IsPartOfPrefabInstance(text) || text.GetComponentInParent<Selectable>(true) != null)
                continue;
            switch (text.name) {
                case "SettingsTitle":
                    Restyle(text, titleFont, Ivory);
                    OneLine(text);
                    break;
                case "Title":
                    Restyle(text, titleFont, Gold);
                    OneLine(text);
                    break;
                case "Label":
                    Restyle(text, bodyFont, Ivory);
                    FitInBox(text);
                    break;
                case "LogFile":
                    Restyle(text, bodyFont, Muted);
                    OneLine(text);
                    text.fontSize = Mathf.Min(text.fontSize, 22);
                    break;
            }
        }

        LayoutSettingsSections(root);

        foreach (NavTab tab in root.GetComponentsInChildren<NavTab>(true)) {
            RectTransform rect = (RectTransform)tab.transform;
            Image image = tab.GetComponent<Image>();
            if (image != null && image.sprite != null)
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, rect.sizeDelta.x * image.sprite.rect.height / image.sprite.rect.width);

            SerializedObject so = new(tab);
            so.FindProperty("selectedOnStart").boolValue = tab.name == "General";
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tab);

            // texte proportionné à l'onglet, avec des marges pour ne pas toucher le cadre
            float height = rect.sizeDelta.y;
            foreach (TMP_Text label in tab.GetComponentsInChildren<TMP_Text>(true)) {
                label.enableAutoSizing = true;
                label.fontSizeMin = 10;
                label.fontSizeMax = height * 0.42f;
                OneLine(label);
                label.rectTransform.offsetMin = new Vector2(height * 0.3f, height * 0.12f);
                label.rectTransform.offsetMax = new Vector2(-height * 0.3f, -height * 0.12f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                PrefabUtility.RecordPrefabInstancePropertyModifications(label.rectTransform);
            }
        }
    }

    // Un libellé trop long passe sur deux lignes dans sa boîte et rapetisse si besoin,
    // au lieu de déborder sous le contrôle voisin
    static void FitInBox(TMP_Text text)
    {
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        if (text.enableAutoSizing)
            return;
        float size = text.fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = size * 0.6f;
    }

    // Livre de sélection de deck : fond opaque, les boutons du menu ne se devinent plus derrière
    static void OpaqueDeckSelection(GameObject root)
    {
        DeckSelectionManager manager = root.GetComponent<DeckSelectionManager>();
        if (manager == null)
            return;
        manager.menuBackdropAlpha = 1f;
        manager.gameBackdropAlpha = 1f;
        if (manager.backdrop != null) {
            Color color = manager.backdrop.color;
            color.a = 1f;
            manager.backdrop.color = color;
        }
    }

    // Cinzel et Comfortaa sont plus larges que l'ancienne police : sans ça les textes passent à la ligne
    static void OneLine(TMP_Text text)
    {
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
    }

    // ---- Mise en page commune des onglets du panneau Paramètres ----
    // Chaque onglet avait été placé à la main (espacements, colonnes et échelles différents) :
    // même grille partout, en unités de l'écran (échelle 1), à partir du bord du panneau.
    const float SectionMargin = 50;     // marge gauche du titre et des libellés
    const float TitleTop = 40;          // haut du titre sous le bord du panneau
    const float FirstRowTop = 130;      // centre de la première ligne sous le bord du panneau
    const float RowHeight = 80;
    const float LabelWidth = 340;
    const float ControlColumn = 430;    // bord gauche des contrôles depuis le bord du panneau
    static readonly Vector2 SliderSize = new(320, 24);
    static readonly Vector2 DropdownSize = new(300, 44);

    static void LayoutSettingsSections(GameObject root)
    {
        RectTransform panel = root.transform.Find("Settings") as RectTransform;
        if (panel == null)
            return;

        foreach (Transform child in panel) {
            if (child is not RectTransform section || !section.name.EndsWith("Settings"))
                continue;

            section.localScale = Vector3.one;
            Record(section);
            // bords du panneau dans le repère de la section
            float left = -panel.rect.width * panel.pivot.x - section.localPosition.x;
            float top = panel.rect.height * (1 - panel.pivot.y) - section.localPosition.y;

            if (section.Find("Title") is RectTransform title) {
                Place(title, new Vector2(0, 1), new Vector2(left + SectionMargin, top - TitleTop), new Vector2(800, 70));
                if (title.TryGetComponent(out TMP_Text titleText))
                    titleText.alignment = TextAlignmentOptions.TopLeft;
            }

            // lignes dans l'ordre où elles apparaissaient, de haut en bas
            var rows = section.Cast<Transform>()
                .OfType<RectTransform>()
                .Where(r => r.name != "Title" && FindLabel(r) != null)
                .OrderByDescending(r => r.localPosition.y + FindLabel(r).localPosition.y * r.localScale.y)
                .ToList();

            float y = top - FirstRowTop;
            foreach (RectTransform row in rows) {
                Place(row, new Vector2(0.5f, 0.5f), new Vector2(left, y), new Vector2(0, RowHeight));

                RectTransform label = FindLabel(row);
                Place(label, new Vector2(0, 0.5f), new Vector2(SectionMargin, 0), new Vector2(LabelWidth, RowHeight - 8));
                if (label.TryGetComponent(out TMP_Text labelText))
                    labelText.alignment = TextAlignmentOptions.MidlineLeft;

                Selectable control = row.GetComponentsInChildren<Selectable>(true)
                    .FirstOrDefault(s => s.transform.parent == row);
                if (control != null) {
                    RectTransform rect = (RectTransform)control.transform;
                    if (control is Toggle) {
                        // interrupteur : dessin centré sur la racine (taille nulle)
                        float width = control.targetGraphic != null ? control.targetGraphic.rectTransform.rect.width : 72;
                        Place(rect, new Vector2(0.5f, 0.5f), new Vector2(ControlColumn + width / 2, 0), rect.sizeDelta);
                    } else {
                        Vector2 size = control switch {
                            Slider => SliderSize,
                            TMP_Dropdown => DropdownSize,
                            _ => rect.sizeDelta,
                        };
                        Place(rect, new Vector2(0, 0.5f), new Vector2(ControlColumn, 0), size);
                    }
                }
                y -= RowHeight;
            }
        }
    }

    static RectTransform FindLabel(Transform row)
    {
        Transform label = row.Find("Label");
        return label != null && label.GetComponent<TMP_Text>() != null ? (RectTransform)label : null;
    }

    // Ancré au centre du parent, échelle 1
    static void Place(RectTransform rect, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Record(rect);
    }

    static void Record(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target))
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    static void Restyle(TMP_Text text, TMP_FontAsset font, Color color)
    {
        if (font != null)
            text.font = font;
        text.fontStyle = FontStyles.Normal;
        text.color = color;
    }

    // ---------------------------------------------------------------- Critères

    static string PathOf(GameObject go)
    {
        string path = go.name;
        for (Transform t = go.transform.parent; t != null; t = t.parent)
            path = t.name + "/" + path;
        return path;
    }

    static bool PathIs(GameObject go, string path) => PathOf(go) == path;
    static bool InPath(GameObject go, string part) => PathOf(go).Contains(part);
    static bool IsClickCatcher(GameObject go) => go.GetComponent<TutorialClickCatcher>() != null;

    static bool CallsAny(Button button, params string[] methods)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            if (methods.Contains(button.onClick.GetPersistentMethodName(i)))
                return true;
        return false;
    }
}
