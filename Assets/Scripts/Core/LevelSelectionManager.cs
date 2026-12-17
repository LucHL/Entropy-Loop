using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelSelectManager : MonoBehaviour, IDataPersistence
{
    private const int LevelsPerZone = 10;

    [Header("References")]
    [SerializeField] GameObject levelBtnPrefab;
    [SerializeField] List<SelectLevelButtonData> allBtnType;
    [SerializeField] GameObject linePrefab;
    [SerializeField] Transform parentsPosition;
    [SerializeField] LevelDetailPanelUI detailPanel;
    [SerializeField] TextMeshProUGUI CurrentMaxLevelReachText;

    [Header("Zone Navigation & Clouds")]
    [SerializeField] Button prevZoneButton;
    [SerializeField] Button nextZoneButton;
    [SerializeField] TextMeshProUGUI zoneTitleText;
    [SerializeField] GameObject cloudOverlay;
    [SerializeField] bool lockFutureZonesWithClouds = true;
    [SerializeField] bool startOnFirstZone = false;

    [Header("Configs Zigzag")]
    [SerializeField] float horizontalSpacing = 180f;
    [SerializeField] float verticalAmplitude = 120f;
    [SerializeField] float frequency = 1.0f;
    [SerializeField] bool fitBetweenBounds = true;
    [SerializeField] float minX = 180f;
    [SerializeField] float maxX = 1650f;

    [Header("Zones")]
    [SerializeField] GameObject[] zoneBackgrounds;

    private LevelData[] levels;
    private int currentZoneIndex = 0;
    private int totalZones = 1;

    void Awake()
    {
        if (prevZoneButton != null)
            prevZoneButton.onClick.AddListener(PreviousZone);

        if (nextZoneButton != null)
            nextZoneButton.onClick.AddListener(NextZone);
    }

    public void LoadData(GameData data)
    {
        GenerateLevels();
    }

    public void SaveData(GameData data)
    {
    }

    public void PreviousZone()
    {
        if (currentZoneIndex > 0) {
            currentZoneIndex--;
            RefreshCurrentZone();
        }
    }

    public void NextZone()
    {
        if (currentZoneIndex < totalZones - 1) {
            currentZoneIndex++;
            RefreshCurrentZone();
        }
    }

    void GenerateLevels()
    {
        if (GameManager.instance == null || GameManager.instance.alllevelData == null)
            return;

        levels = GameManager.instance.alllevelData;
        totalZones = Mathf.Max(1, Mathf.CeilToInt(levels.Length / (float)LevelsPerZone));

        if (CurrentMaxLevelReachText != null)
            CurrentMaxLevelReachText.text = "Niveau " + GameManager.instance.maxLevelFinish + " / " + levels.Length;

        if (startOnFirstZone) {
            currentZoneIndex = 0;
        } else {
            int activeLevel = Mathf.Max(1, GameManager.instance.maxLevelFinish + 1);
            int targetLevelIndex = Mathf.Clamp(activeLevel - 1, 0, Mathf.Max(0, levels.Length - 1));
            currentZoneIndex = Mathf.Clamp(targetLevelIndex / LevelsPerZone, 0, totalZones - 1);
        }

        RefreshCurrentZone();

        BugTracker.Info("[LevelSelectionManager] All levels are successfuly generated.");
    }

    private void RefreshCurrentZone()
    {
        foreach (Transform child in parentsPosition) {
            Destroy(child.gameObject);
        }

        UpdateZoneBackgrounds();
        UpdateNavigationButtons();

        int startIndex = currentZoneIndex * LevelsPerZone;
        int endIndex = Mathf.Min(startIndex + LevelsPerZone, levels.Length);
        int countInZone = Mathf.Max(0, endIndex - startIndex);

        RectTransform contentRect = parentsPosition as RectTransform;
        if (contentRect != null) {
            contentRect.anchoredPosition = new Vector2(0f, contentRect.anchoredPosition.y);
        }

        float startX = minX;
        float effectiveSpacing = horizontalSpacing;

        if (fitBetweenBounds && countInZone > 1) {
            float span = Mathf.Max(100f, maxX - minX);
            effectiveSpacing = span / (countInZone - 1);
        } else if (countInZone == 1) {
            startX = (minX + maxX) * 0.5f;
        }

        Vector2 previousPosition = Vector2.zero;
        bool hasAnyLevel = countInZone > 0;

        for (int localIdx = 0; localIdx < countInZone; localIdx++) {
            int globalIdx = startIndex + localIdx;
            LevelData levelItem = levels[globalIdx];
            bool isBoss = (globalIdx + 1) % LevelsPerZone == 0;

            GameObject btn = InstantiateLevelButtonPrefab(levelItem.panelDetail.levelZone, isBoss, out Sprite levelSprite);
            if (btn == null)
                continue;

            RectTransform rt = btn.GetComponent<RectTransform>();

            float posX = startX + (localIdx * effectiveSpacing);
            float posY = Mathf.Sin(localIdx * frequency) * verticalAmplitude;

            Vector2 currentPosition = new Vector2(posX, posY);
            rt.anchoredPosition = currentPosition;

            LevelButtonUI ui = btn.GetComponent<LevelButtonUI>();
            if (ui != null) {
                ui.Init(levelItem, (selectedLevelData) => {
                    if (detailPanel != null) {
                        detailPanel.ShowPanel(selectedLevelData);
                        detailPanel.SetIslandSprite(levelSprite);
                    }
                });
            }

            if (localIdx > 0 && linePrefab != null) {
                CreateConnectingLine(previousPosition, currentPosition);
            }

            previousPosition = currentPosition;
        }

        int firstLevelNumber = startIndex + 1;
        int lastLevelNumber = Mathf.Max(firstLevelNumber, endIndex);

        if (zoneTitleText != null) {
            zoneTitleText.text = $"Zone {currentZoneIndex + 1} (Niveaux {firstLevelNumber}-{lastLevelNumber})";
        }

        bool isZoneLockedByProgression = lockFutureZonesWithClouds &&
            (firstLevelNumber > GameManager.instance.maxLevelFinish + 1);

        if (cloudOverlay != null) {
            cloudOverlay.SetActive(!hasAnyLevel || isZoneLockedByProgression);
        }
    }

    private void UpdateZoneBackgrounds()
    {
        if (zoneBackgrounds == null || zoneBackgrounds.Length == 0)
            return;

        for (int i = 0; i < zoneBackgrounds.Length; i++) {
            if (zoneBackgrounds[i] != null) {
                zoneBackgrounds[i].SetActive(i == currentZoneIndex);
            }
        }
    }

    private void UpdateNavigationButtons()
    {
        if (prevZoneButton != null) {
            prevZoneButton.interactable = currentZoneIndex > 0;
        }

        if (nextZoneButton != null) {
            nextZoneButton.interactable = currentZoneIndex < totalZones - 1;
        }
    }

    void CreateConnectingLine(Vector2 posA, Vector2 posB)
    {
        GameObject lineObj = Instantiate(linePrefab, parentsPosition);
        lineObj.transform.SetAsFirstSibling();

        RectTransform lineRt = lineObj.GetComponent<RectTransform>();

        Vector2 direction = posB - posA;
        float distance = direction.magnitude;
        Vector2 middlePoint = (posA + posB) / 2f;

        lineRt.anchoredPosition = middlePoint;
        lineRt.sizeDelta = new Vector2(distance, lineRt.sizeDelta.y);

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        lineRt.rotation = Quaternion.Euler(0, 0, angle);
    }

    public void UpdateLevels()
    {
        GenerateLevels();
    }

    private GameObject InstantiateLevelButtonPrefab(string name, bool isBoss, out Sprite assignedSprite)
    {
        assignedSprite = null;

        SelectLevelButtonData currentBtn = null;
        foreach (SelectLevelButtonData btnType in allBtnType) {
            if (btnType.spriteName == name && btnType.isBossLevel == isBoss) {
                currentBtn = btnType;
                break;
            }
        }

        if (currentBtn == null) {
            BugTracker.Error("[Level Selection] Failed to load sprite for zone: " + name);
            return null;
        }

        GameObject btn = Instantiate(levelBtnPrefab, parentsPosition);

        Image btnImage = btn.GetComponent<Image>();
        if (btnImage != null) {
            btnImage.sprite = currentBtn.levelSprite;
            assignedSprite = currentBtn.levelSprite;
        }

        return btn;
    }
}
