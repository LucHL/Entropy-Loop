using UnityEngine;
using TMPro;

// Ancien marqueur "ce texte suit la taille d'accessibilité".
// L'AccessibilityManager met maintenant à l'échelle tous les textes du jeu : ce composant ne fait plus rien
// (le garder évite des scripts manquants sur les objets qui le portent ; il peut être retiré).
[RequireComponent(typeof(TextMeshProUGUI))]
public class ScalableText : MonoBehaviour
{
}
