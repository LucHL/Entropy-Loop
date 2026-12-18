using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Réglages d'accessibilité, appliqués à tout le jeu :
// - taille du texte : chaque texte TextMeshPro (scène, ATH créé par code, prefabs instanciés) est mis à l'échelle,
//   y compris les textes en taille automatique (bornes min/max) ;
// - daltonisme : filtre de couleur sur toute l'image, interface comprise (caméra d'interface dédiée).
public class AccessibilityManager : MonoBehaviour
{
    public event System.Action<float> OnFontScaleChanged;
    public static AccessibilityManager Instance { get; private set; }

    private const string COLORBLIND_KEY = "colorblind_mode";
    private const string FONTSCALE_KEY = "font_scale";

    public ColorBlindFilter.Mode ColorBlindMode { get; private set; }
    public float FontScale { get; private set; } = 1f;

    // ---- taille du texte : les tailles d'origine sont rangées sur le texte lui-même (AccessibilityTextSize),
    // pour qu'un clone d'un texte déjà agrandi (options d'un menu déroulant...) ne soit pas agrandi deux fois ----
    bool applyingText;

    // ---- daltonisme : canevas passés sur la caméra d'interface filtrée ----
    readonly HashSet<Canvas> convertedCanvases = new();
    float nextCanvasCheck;

    // Toujours présent, même en lançant directement une scène de jeu depuis l'éditeur
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureInstance()
    {
        if (Instance == null)
            new GameObject("AccessibilityManager").AddComponent<AccessibilityManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadSettings();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
    }

    void Start()
    {
        ApplyFontScaleToScene();
        ApplyColorBlindMode();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyFontScaleToScene();
        ApplyColorBlindMode();
    }

    void Update()
    {
        // interfaces créées après le chargement (ATH, popups...) : on les rattache au filtre
        if (ColorBlindMode != ColorBlindFilter.Mode.None && Time.unscaledTime >= nextCanvasCheck) {
            nextCanvasCheck = Time.unscaledTime + 1f;
            UpdateCanvases(true);
        }
    }

    void LoadSettings()
    {
        ColorBlindMode = (ColorBlindFilter.Mode)PlayerPrefs.GetInt(COLORBLIND_KEY, 0);
        FontScale = PlayerPrefs.GetFloat(FONTSCALE_KEY, 1f);
        BugTracker.Info($"[Accessibility] Réglages chargés : daltonisme={ColorBlindMode}, police={FontScale}.");
    }

    // ================================================================ Daltonisme

    public void SetColorBlindMode(ColorBlindFilter.Mode mode)
    {
        ColorBlindMode = mode;
        PlayerPrefs.SetInt(COLORBLIND_KEY, (int)mode);
        PlayerPrefs.Save();
        ApplyColorBlindMode();
    }

    // Le filtre est un effet d'image : il ne voit que ce que dessinent les caméras. L'interface (en "Overlay")
    // est dessinée après elles. Quand un filtre est choisi, l'interface passe sur une caméra dédiée, rendue en
    // dernier, qui porte le filtre : il s'applique alors à toute l'image (décor 3D + interface).
    // La caméra est orthographique et cadrée au pixel : l'interface garde son échelle normale
    // (une interface minuscule rendait les textes TextMeshPro invisibles).
    public void ApplyColorBlindMode()
    {
        bool active = ColorBlindMode != ColorBlindFilter.Mode.None;

        // les filtres posés sur les caméras des scènes ne servent plus (sinon l'image serait filtrée deux fois)
        foreach (ColorBlindFilter sceneFilter in FindObjectsByType<ColorBlindFilter>(FindObjectsSortMode.None))
            if (sceneFilter != uiFilter)
                sceneFilter.SetMode(ColorBlindFilter.Mode.None);

        if (active) {
            EnsureUICamera();
            uiCamera.gameObject.SetActive(true);
            uiFilter.SetMode(ColorBlindMode);
        } else if (uiCamera != null) {
            uiCamera.gameObject.SetActive(false);
        }

        UpdateCanvases(active);
    }

    Camera uiCamera;
    ColorBlindFilter uiFilter;

    void EnsureUICamera()
    {
        if (uiCamera != null)
            return;
        GameObject go = new("Accessibility UI Camera");
        go.transform.SetParent(transform, false);
        // loin du décor : elle ne voit que les interfaces qu'on lui confie
        go.transform.position = new Vector3(0, -100000, 0);
        uiCamera = go.AddComponent<Camera>();
        uiCamera.clearFlags = CameraClearFlags.Depth;   // garde l'image des autres caméras
        uiCamera.orthographic = true;
        uiCamera.nearClipPlane = 0.1f;
        uiCamera.farClipPlane = 1000f;
        uiCamera.depth = 100;                            // rendue après toutes les caméras du jeu
        uiCamera.allowHDR = false;
        uiCamera.allowMSAA = false;
        uiFilter = go.AddComponent<ColorBlindFilter>();
        FitUICamera();
    }

    // une unité = un pixel : l'interface a la même échelle qu'en "Overlay"
    void FitUICamera()
    {
        if (uiCamera != null && !Mathf.Approximately(uiCamera.orthographicSize, Screen.height * 0.5f))
            uiCamera.orthographicSize = Screen.height * 0.5f;
    }

    void UpdateCanvases(bool filterActive)
    {
        convertedCanvases.RemoveWhere(c => c == null);

        if (!filterActive || uiCamera == null) {
            foreach (Canvas canvas in convertedCanvases)
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            convertedCanvases.Clear();
            return;
        }

        FitUICamera();
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            if (!canvas.isRootCanvas)
                continue;
            bool ours = convertedCanvases.Contains(canvas);
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && !ours)
                continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCamera;
            // l'ordre entre interfaces suit toujours leur sortingOrder
            canvas.planeDistance = 100f;
            convertedCanvases.Add(canvas);
        }
    }

    // ================================================================ Taille du texte

    public void SetFontScale(float scale)
    {
        FontScale = scale;
        PlayerPrefs.SetFloat(FONTSCALE_KEY, scale);
        PlayerPrefs.Save();
        ApplyFontScaleToScene();
        OnFontScaleChanged?.Invoke(scale);
        BugTracker.Info($"[Accessibility] Taille de police : {scale}.");
    }

    // Tous les textes chargés, y compris ceux des panneaux encore cachés
    void ApplyFontScaleToScene()
    {
        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Track(text, forceApply: true);
    }

    // Appelé par TextMeshPro à chaque fois qu'un texte est (re)généré : attrape les textes créés par code
    void OnTextChanged(Object obj)
    {
        if (!applyingText && obj is TMP_Text text)
            Track(text, forceApply: false);
    }

    void Track(TMP_Text text, bool forceApply)
    {
        if (text == null)
            return;

        if (!text.TryGetComponent(out AccessibilityTextSize sizes)) {
            sizes = text.gameObject.AddComponent<AccessibilityTextSize>();
            sizes.hideFlags = HideFlags.HideInInspector | HideFlags.DontSaveInEditor;
            sizes.size = sizes.appliedSize = text.fontSize;
            sizes.min = sizes.appliedMin = text.fontSizeMin;
            sizes.max = sizes.appliedMax = text.fontSizeMax;
            forceApply = true;
        } else {
            // un script a changé la taille depuis notre passage : c'est la nouvelle taille "normale"
            if (text.enableAutoSizing) {
                // en taille automatique, fontSize est calculé par TextMeshPro : seules les bornes comptent
                if (!Mathf.Approximately(text.fontSizeMin, sizes.appliedMin)) { sizes.min = text.fontSizeMin; forceApply = true; }
                if (!Mathf.Approximately(text.fontSizeMax, sizes.appliedMax)) { sizes.max = text.fontSizeMax; forceApply = true; }
            } else if (!Mathf.Approximately(text.fontSize, sizes.appliedSize)) {
                sizes.size = text.fontSize;
                forceApply = true;
            }
        }

        if (forceApply)
            Apply(text, sizes);
    }

    void Apply(TMP_Text text, AccessibilityTextSize sizes)
    {
        applyingText = true;
        if (text.enableAutoSizing) {
            sizes.appliedMin = sizes.min * FontScale;
            sizes.appliedMax = sizes.max * FontScale;
            if (!Mathf.Approximately(text.fontSizeMin, sizes.appliedMin))
                text.fontSizeMin = sizes.appliedMin;
            if (!Mathf.Approximately(text.fontSizeMax, sizes.appliedMax))
                text.fontSizeMax = sizes.appliedMax;
        } else {
            sizes.appliedSize = sizes.size * FontScale;
            if (!Mathf.Approximately(text.fontSize, sizes.appliedSize))
                text.fontSize = sizes.appliedSize;
        }
        applyingText = false;
    }
}
