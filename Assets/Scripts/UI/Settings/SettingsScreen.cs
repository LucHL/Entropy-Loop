using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class SettingsScript : MonoBehaviour
{
    [SerializeField] Toggle fullscreenTog;
    [SerializeField] Toggle vsincTog;

    [Header("GRAPHIC")]
    [SerializeField] TMP_Dropdown graphicsDropdown;
    [SerializeField] TMP_Dropdown resolutionDropdown;

    [Header("AUDIO")]
    [SerializeField] Slider MasterVolume;
    [SerializeField] Slider MusicVolume;
    [SerializeField] Slider SfxVolume;
    [SerializeField] AudioMixer MainAudioMixer;
    public AudioMixer Mixer => MainAudioMixer;

    [Header("ACCESSIBILITY")]
    [SerializeField] TMP_Dropdown colorBlindDropdown;
    [SerializeField] Slider fontScaleSlider;

    [Header("SYSTEM")]
    [SerializeField] TextMeshProUGUI logFilePath;

    private readonly List<Vector2Int> resolutions = new();

    void Awake()
    {
        logFilePath.text = BugTracker.logPath;

        float volume;
        MainAudioMixer.GetFloat("MasterVolume", out volume);
        MasterVolume.value = Mathf.Pow(10f, volume / 20f);
        MainAudioMixer.GetFloat("MusicVolume", out volume);
        MusicVolume.value = Mathf.Pow(10f, volume / 20f);
        MainAudioMixer.GetFloat("SfxVolume", out volume);
        SfxVolume.value = Mathf.Pow(10f, volume / 20f);

        SetupResolutionDropdown();

        // Les réglages graphiques s'appliquent dès qu'on touche au contrôle, comme le reste du panneau.
        // Certains contrôles appellent déjà ces fonctions depuis la scène : un second appel est sans effet.
        if (graphicsDropdown != null)
            graphicsDropdown.onValueChanged.AddListener(_ => ChangeGraphicsQuality());
        if (resolutionDropdown != null)
            resolutionDropdown.onValueChanged.AddListener(_ => ChangeResolution());
        if (fullscreenTog != null)
            fullscreenTog.onValueChanged.AddListener(SetFullScreen);
        if (vsincTog != null)
            vsincTog.onValueChanged.AddListener(SetVSync);
    }

    void OnEnable()
    {
        SyncGraphicsControls();
    }

    void OnDisable()
    {
        // Écrit les réglages sur le disque à la fermeture du panneau, pas à chaque mouvement de curseur
        PlayerPrefs.Save();
    }

    void Start()
    {
        // Initialise les contrôles d'accessibilité avec les valeurs sauvegardées
        if (AccessibilityManager.Instance != null)
        {
            if (colorBlindDropdown != null)
                colorBlindDropdown.value = (int)AccessibilityManager.Instance.ColorBlindMode;
            if (fontScaleSlider != null)
                fontScaleSlider.value = AccessibilityManager.Instance.FontScale;
        }
    }

    /* AUDIO */
    public void ChangeMasterVolume()
    {
        AudioPreferences.Set(MainAudioMixer, "MasterVolume", MasterVolume.value);
    }
    public void ChangeMusicVolume()
    {
        AudioPreferences.Set(MainAudioMixer, "MusicVolume", MusicVolume.value);
    }
    public void ChangeSfxVolume()
    {
        AudioPreferences.Set(MainAudioMixer, "SfxVolume", SfxVolume.value);
    }

    /* GRAPHICS */
    public void ChangeGraphicsQuality()
    {
        if (graphicsDropdown != null)
            GraphicsPreferences.SetQuality(graphicsDropdown.value);
    }
    public void SetFullScreen(bool fullScreen)
    {
        GraphicsPreferences.SetFullscreen(fullScreen);
    }
    public void SetVSync(bool enabled)
    {
        GraphicsPreferences.SetVSync(enabled);
    }
    public void ChangeResolution()
    {
        if (resolutionDropdown == null)
            return;

        int index = resolutionDropdown.value;
        if (index < 0 || index >= resolutions.Count)
            return;

        GraphicsPreferences.SetResolution(resolutions[index].x, resolutions[index].y);
    }
    public void ApplyGraphics()
    {
        ChangeGraphicsQuality();
        ChangeResolution();
        if (fullscreenTog != null)
            SetFullScreen(fullscreenTog.isOn);
        if (vsincTog != null)
            SetVSync(vsincTog.isOn);
    }

    // Liste les résolutions de l'écran, une seule fois chacune (sans les variantes de fréquence)
    void SetupResolutionDropdown()
    {
        if (resolutionDropdown == null)
            return;

        resolutions.Clear();
        foreach (Resolution res in Screen.resolutions) {
            var size = new Vector2Int(res.width, res.height);
            if (!resolutions.Contains(size))
                resolutions.Add(size);
        }
        // La résolution en cours peut ne pas être dans la liste (fenêtre redimensionnée, éditeur)
        if (!resolutions.Contains(GraphicsPreferences.Resolution))
            resolutions.Add(GraphicsPreferences.Resolution);
        resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

        List<string> options = new List<string>();
        foreach (Vector2Int size in resolutions)
            options.Add($"{size.x} x {size.y}");

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
    }

    // Affiche les réglages graphiques en cours sans les réappliquer
    void SyncGraphicsControls()
    {
        if (graphicsDropdown != null) {
            graphicsDropdown.SetValueWithoutNotify(GraphicsPreferences.Quality);
            graphicsDropdown.RefreshShownValue();
        }
        if (resolutionDropdown != null) {
            int index = resolutions.IndexOf(GraphicsPreferences.Resolution);
            if (index >= 0) {
                resolutionDropdown.SetValueWithoutNotify(index);
                resolutionDropdown.RefreshShownValue();
            }
        }
        if (fullscreenTog != null)
            fullscreenTog.SetIsOnWithoutNotify(GraphicsPreferences.Fullscreen);
        if (vsincTog != null)
            vsincTog.SetIsOnWithoutNotify(GraphicsPreferences.VSync);
    }

    /* ACCESSIBILITY */
    public void ChangeColorBlindMode()
    {
        if (AccessibilityManager.Instance != null)
            AccessibilityManager.Instance.SetColorBlindMode((ColorBlindFilter.Mode)colorBlindDropdown.value);
    }
    public void ChangeFontScale()
    {
        BugTracker.Info($"[Settings] ChangeFontScale appelé : {fontScaleSlider.value}");
        if (AccessibilityManager.Instance != null)
            AccessibilityManager.Instance.SetFontScale(fontScaleSlider.value);
        else
            BugTracker.Warning("[Settings] AccessibilityManager.Instance est null !");
    }

    public void CloseSettingsScreen()
    {
        GameManager.instance.ResumeGame();
    }

    /* SYSTEM */
    public void ResetLogFile()
    {
        BugTracker.ResetBugTrackerFile();
    }

    public void ResetSaveFile()
    {
        DataPersistenceManager.instance.ResetSaveFile();
    }
}

// Réglages graphiques du joueur (qualité, résolution, plein écran, synchro verticale).
// Ils sont sauvegardés dans les PlayerPrefs et réappliqués à chaque lancement du jeu.
public static class GraphicsPreferences
{
    const string QualityKey = "graphics_quality";
    const string FullscreenKey = "graphics_fullscreen";
    const string VSyncKey = "graphics_vsync";
    const string WidthKey = "graphics_width";
    const string HeightKey = "graphics_height";

    // Niveaux de qualité du projet proposés dans les paramètres, dans l'ordre du menu
    // déroulant : BASSE, MOYENNE, HAUTE, ULTRA. On passe par le nom car l'indice d'un
    // niveau n'est pas le même dans l'éditeur et dans un build (niveaux exclus retirés).
    static readonly string[] QualityLevelNames = { "Low", "Medium", "High", "Ultra" };

    public static int Quality { get; private set; }
    public static bool Fullscreen { get; private set; }
    public static bool VSync { get; private set; }
    public static Vector2Int Resolution { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        bool hasQuality = PlayerPrefs.HasKey(QualityKey);
        bool hasVSync = PlayerPrefs.HasKey(VSyncKey);
        bool hasScreen = PlayerPrefs.HasKey(FullscreenKey) || PlayerPrefs.HasKey(WidthKey);

        Quality = hasQuality ? ClampQuality(PlayerPrefs.GetInt(QualityKey)) : OptionForCurrentLevel();
        if (hasQuality)
            ApplyQuality();

        // Sans choix du joueur, on garde la synchro verticale prévue par le niveau de qualité
        VSync = hasVSync ? PlayerPrefs.GetInt(VSyncKey) != 0 : QualitySettings.vSyncCount > 0;
        if (hasVSync)
            ApplyVSync();

        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
        Resolution = new Vector2Int(
            PlayerPrefs.GetInt(WidthKey, Screen.width),
            PlayerPrefs.GetInt(HeightKey, Screen.height));
        if (hasScreen)
            ApplyScreen();
    }

    public static void SetQuality(int option)
    {
        option = ClampQuality(option);
        if (option == Quality)
            return;

        Quality = option;
        PlayerPrefs.SetInt(QualityKey, option);
        PlayerPrefs.Save();

        ApplyQuality();
        // Changer de niveau de qualité remet la synchro verticale du niveau : on remet celle du joueur
        ApplyVSync();
        BugTracker.Info($"[Graphics] Qualité : {QualityLevelNames[option]}.");
    }

    public static void SetVSync(bool enabled)
    {
        if (enabled == VSync)
            return;

        VSync = enabled;
        PlayerPrefs.SetInt(VSyncKey, enabled ? 1 : 0);
        PlayerPrefs.Save();

        ApplyVSync();
        BugTracker.Info($"[Graphics] Synchro verticale : {(enabled ? "activée" : "désactivée")}.");
    }

    public static void SetFullscreen(bool fullscreen)
    {
        if (fullscreen == Fullscreen)
            return;

        Fullscreen = fullscreen;
        SaveScreen();
        ApplyScreen();
        BugTracker.Info($"[Graphics] Plein écran : {(fullscreen ? "activé" : "désactivé")}.");
    }

    public static void SetResolution(int width, int height)
    {
        var resolution = new Vector2Int(width, height);
        if (resolution == Resolution)
            return;

        Resolution = resolution;
        SaveScreen();
        ApplyScreen();
        BugTracker.Info($"[Graphics] Résolution : {width} x {height}.");
    }

    static void SaveScreen()
    {
        PlayerPrefs.SetInt(FullscreenKey, Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(WidthKey, Resolution.x);
        PlayerPrefs.SetInt(HeightKey, Resolution.y);
        PlayerPrefs.Save();
    }

    static void ApplyQuality()
    {
        int level = System.Array.IndexOf(QualitySettings.names, QualityLevelNames[Quality]);
        if (level < 0) {
            // Niveau absent du projet : on prend le plus proche dans la liste disponible
            int last = QualitySettings.names.Length - 1;
            level = Mathf.RoundToInt(Quality / (float)(QualityLevelNames.Length - 1) * last);
        }
        QualitySettings.SetQualityLevel(level, true);
    }

    static void ApplyVSync()
    {
        QualitySettings.vSyncCount = VSync ? 1 : 0;
    }

    static void ApplyScreen()
    {
        // Sans effet dans l'éditeur Unity : la fenêtre de jeu garde sa taille
        Screen.SetResolution(Resolution.x, Resolution.y,
            Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    static int ClampQuality(int option)
    {
        return Mathf.Clamp(option, 0, QualityLevelNames.Length - 1);
    }

    // Option du menu qui correspond au niveau de qualité actif (celui par défaut du projet)
    static int OptionForCurrentLevel()
    {
        string[] names = QualitySettings.names;
        int level = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, names.Length - 1);

        int option = System.Array.IndexOf(QualityLevelNames, names[level]);
        if (option >= 0)
            return option;

        if (names.Length <= 1)
            return QualityLevelNames.Length - 1;
        return ClampQuality(Mathf.RoundToInt(level / (float)(names.Length - 1) * (QualityLevelNames.Length - 1)));
    }
}

// Volumes choisis par le joueur : sauvegardés dans les PlayerPrefs et remis sur le mixer à chaque lancement.
public static class AudioPreferences
{
    static readonly string[] Parameters = { "MasterVolume", "MusicVolume", "SfxVolume" };
    const string KeyPrefix = "audio_";
    const float MinVolume = 0.0001f; // -80 dB, le minimum des curseurs

    static AudioMixer mixer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyNextFrame();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyNextFrame();
    }

    // Le mixer ignore les valeurs réglées pendant le chargement d'une scène : on attend la frame suivante
    static async void ApplyNextFrame()
    {
        try {
            await Awaitable.NextFrameAsync();
        } catch (System.OperationCanceledException) {
            return;
        }
        Apply();
    }

    public static void Set(AudioMixer target, string parameter, float volume)
    {
        volume = Mathf.Clamp(volume, MinVolume, 1f);
        if (target != null) {
            mixer = target;
            target.SetFloat(parameter, ToDecibels(volume));
        }
        PlayerPrefs.SetFloat(KeyPrefix + parameter, volume);
    }

    static void Apply()
    {
        if (!Application.isPlaying)
            return;

        AudioMixer target = FindMixer();
        if (target == null)
            return;

        foreach (string parameter in Parameters) {
            if (PlayerPrefs.HasKey(KeyPrefix + parameter))
                target.SetFloat(parameter, ToDecibels(PlayerPrefs.GetFloat(KeyPrefix + parameter)));
        }
    }

    // Le mixer est référencé par le panneau des paramètres, présent (désactivé) dans le menu et en jeu
    static AudioMixer FindMixer()
    {
        if (mixer != null)
            return mixer;

        foreach (SettingsScript settings in Object.FindObjectsByType<SettingsScript>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            if (settings.Mixer != null) {
                mixer = settings.Mixer;
                break;
            }
        }
        return mixer;
    }

    static float ToDecibels(float volume)
    {
        return Mathf.Log10(Mathf.Clamp(volume, MinVolume, 1f)) * 20f;
    }
}
