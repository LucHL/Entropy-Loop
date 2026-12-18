using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Apparence du bouton de niveau : disponible, terminé ou verrouillé, et mis en avant (niveau en cours)
[RequireComponent(typeof(Button))]
public class LevelButtonSkin : MonoBehaviour
{
    public enum LevelState { Available, Completed, Locked }

    [SerializeField] LevelState state = LevelState.Available;
    [Tooltip("Niveau en cours : affiché avec le cadre mis en avant en permanence.")]
    [SerializeField] bool isCurrent = false;

    [Header("Textes")]
    public TextMeshProUGUI numberText;
    public TextMeshProUGUI titleText;

    [Header("Icône d'état (dans la case de gauche, à la place du numéro)")]
    [Tooltip("Icône d'état à gauche et cadres sans symbole. Décoché : numéro à gauche et symbole dessiné à droite.")]
    [SerializeField] bool useStateIcon = true;
    [SerializeField] Color lockedFrameColor = new Color32(120, 110, 135, 255);
    public Image stateIcon;
    [SerializeField] Sprite iconCompleted;
    [SerializeField] Sprite iconCurrent;
    [SerializeField] Sprite iconLocked;

    [Header("Sprites")]
    [SerializeField] Sprite normal;
    [SerializeField] Sprite normalSelected;
    [SerializeField] Sprite completed;
    [SerializeField] Sprite completedSelected;
    [SerializeField] Sprite locked;

    [Header("Couleurs du texte")]
    [SerializeField] Color textColor = new Color32(241, 232, 213, 255);
    [SerializeField] Color lockedTextColor = new Color32(140, 128, 150, 255);

    public LevelState State => state;

    void Awake()
    {
        Apply();
    }

    void OnValidate()
    {
        Apply();
    }

    public void SetState(LevelState newState, bool current = false)
    {
        state = newState;
        isCurrent = current;
        Apply();
    }

    public void SetTexts(string number, string title)
    {
        if (numberText != null)
            numberText.text = number;
        if (titleText != null)
            titleText.text = title;
    }

    void Apply()
    {
        Button button = GetComponent<Button>();
        Image image = button.targetGraphic as Image;
        if (image == null)
            return;

        // Avec l'icône d'état, on prend les cadres sans symbole (la coche / le cadenas dessinés à droite
        // deviendraient minuscules en petit et feraient doublon) ; un niveau verrouillé est assombri.
        bool iconFrames = useStateIcon && stateIcon != null;
        Sprite lockedFrame = iconFrames ? normal : locked;
        Sprite baseSprite = state switch {
            LevelState.Completed when iconFrames => isCurrent ? normalSelected : normal,
            LevelState.Completed => isCurrent ? completedSelected : completed,
            LevelState.Locked => lockedFrame,
            _ => isCurrent ? normalSelected : normal,
        };
        Sprite highlight = state == LevelState.Completed && !iconFrames ? completedSelected : normalSelected;

        image.sprite = baseSprite;
        image.color = iconFrames && state == LevelState.Locked ? lockedFrameColor : Color.white;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState {
            highlightedSprite = highlight,
            pressedSprite = highlight,
            selectedSprite = baseSprite,
            disabledSprite = lockedFrame,
        };
        button.interactable = state != LevelState.Locked;

        Color color = state == LevelState.Locked ? lockedTextColor : textColor;
        if (numberText != null)
            numberText.color = color;
        if (titleText != null)
            titleText.color = color;

        // l'icône d'état remplace le numéro quand elle existe pour cet état
        Sprite icon = !useStateIcon ? null : state switch {
            LevelState.Completed => iconCompleted,
            LevelState.Locked => iconLocked,
            _ => isCurrent ? iconCurrent : null,
        };
        if (stateIcon != null) {
            stateIcon.sprite = icon;
            stateIcon.enabled = icon != null;
        }
        if (numberText != null)
            numberText.enabled = stateIcon == null || icon == null;
    }
}
