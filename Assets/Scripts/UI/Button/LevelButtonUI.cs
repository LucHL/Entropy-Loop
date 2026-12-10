using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class LevelButtonUI : MonoBehaviour
{
    public TextMeshProUGUI levelText;
    [Tooltip("Plaque sous l'île : numéro, \"Niveau N\", coche si terminé, cadenas si verrouillé.")]
    public LevelButtonSkin plate;

    private LevelData levelData;
    private Action<LevelData> onClickCallback;
    private Button thisButton;

    void Awake()
    {
        thisButton = GetComponent<Button>();
        if (thisButton != null) {
            thisButton.onClick.AddListener(OnClick);
        }
    }

    public void Init(LevelData data, Action<LevelData> callback)
    {
        levelData = data;
        onClickCallback = callback;

        int level = levelData.currentlevel;
        int finished = GameManager.instance.maxLevelFinish;
        bool completed = level <= finished;
        bool locked = level > finished + 1;

        levelText.text = "Niveau " + level;

        if (completed)
            levelText.color = new Color32(81, 255, 0, 255);

        if (level == GameManager.instance.maxLevelReach)
            levelText.color = new Color32(159, 76, 221, 255);

        if (plate != null) {
            plate.SetTexts(level.ToString(), "Niveau " + level);
            plate.SetState(
                completed ? LevelButtonSkin.LevelState.Completed
                    : locked ? LevelButtonSkin.LevelState.Locked
                    : LevelButtonSkin.LevelState.Available,
                current: level == finished + 1);
        }

        if (locked)
            GetComponent<Button>().interactable = false;
    }

    public void OnClick()
    {
        onClickCallback?.Invoke(levelData);
    }
}
