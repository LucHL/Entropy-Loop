using TMPro;
using UnityEngine;

// Le bouton s'élargit pour contenir son libellé : le texte garde la même taille d'un bouton à l'autre
// (au lieu de rapetisser quand le mot est long). Le bouton ne descend pas sous sa largeur de base.
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class ButtonFitToLabel : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [Tooltip("Largeur minimale : celle du dessin du bouton.")]
    [SerializeField] float minWidth = 160;

    string fittedText;
    float fittedSize = -1;

    void OnEnable()
    {
        Fit();
    }

    void LateUpdate()
    {
        // le texte ou sa taille (accessibilité) peuvent changer pendant le jeu
        if (label != null && (label.text != fittedText || !Mathf.Approximately(label.fontSize, fittedSize)))
            Fit();
    }

    public void Fit()
    {
        if (label == null)
            return;
        fittedText = label.text;
        fittedSize = label.fontSize;

        // marges du libellé dans le bouton (côté icône compris)
        RectTransform labelRect = label.rectTransform;
        float margins = labelRect.offsetMin.x - labelRect.offsetMax.x;
        float width = Mathf.Max(minWidth, label.GetPreferredValues(label.text).x + margins);

        RectTransform rect = (RectTransform)transform;
        if (!Mathf.Approximately(rect.sizeDelta.x, width))
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
    }
}
