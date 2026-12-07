// ============================================================
//  L'AFFICHAGE DU RIDEAU
// ------------------------------------------------------------
//  Dessine le noir par-dessus tout le reste.
//
//  POURQUOI UN COMPOSANT À PART, ET PAS UNE LIGNE DANS VueJeu
//  J'avais mis l'appel à la fin de OnGUI de VueJeu. Ça marche en
//  jeu — et seulement en jeu. Or on teste les animations depuis le
//  menu BLANKSHOT, sans lancer la partie : là, aucun OnGUI ne
//  tourne, et le rideau ne s'affichait nulle part. Jabah a lancé
//  l'animation et n'a rien vu.
//
//  ExecuteAlways le fait tourner AUSSI dans l'éditeur. On voit donc
//  le fondu en cliquant dans le menu, exactement comme on le verra
//  en jeu.
//
//  DefaultExecutionOrder(1000) le fait dessiner APRÈS tous les
//  autres : un rideau sous l'interface ne cacherait rien.
// ============================================================

using UnityEngine;

[ExecuteAlways]
[DefaultExecutionOrder(1000)]
public class RideauAffichage : MonoBehaviour
{
    private void OnGUI()
    {
        Rideau.Dessiner();
    }
}
