using UnityEngine;

// Tailles d'origine d'un texte (échelle 1) et dernières tailles posées par l'accessibilité.
// Ajouté automatiquement en jeu ; copié avec l'objet quand le jeu le clone.
public class AccessibilityTextSize : MonoBehaviour
{
    public float size, min, max;
    public float appliedSize, appliedMin, appliedMax;
}
