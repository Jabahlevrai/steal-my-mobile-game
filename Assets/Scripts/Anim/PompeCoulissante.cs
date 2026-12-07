// ============================================================
//  LA POMPE QUI COULISSE
// ------------------------------------------------------------
//  Posé par Modeles.Fusil sur l'avant-bois, ce petit mouchard
//  retient deux nombres : où la pompe se repose, et de combien elle
//  peut reculer.
//
//  POURQUOI ICI ET PAS DANS L'ANIMATION
//  Ces deux nombres se déduisent de la longueur du fusil, connue au
//  moment où on le construit — et seulement là. Les recalculer dans
//  l'animation obligerait à retrouver la longueur, donc à connaître
//  Disposition depuis le code d'animation. Le jour où je changerais
//  les proportions de l'arme, la course de la pompe dériverait sans
//  rien casser de visible : elle rentrerait dans le boîtier, ou ne
//  bougerait plus assez pour se voir.
//
//  Écrit là où l'information existe, il ne peut pas se désaccorder.
// ============================================================

using UnityEngine;

public class PompeCoulissante : MonoBehaviour
{
    [Tooltip("Position de repos, avant-bois en avant.")]
    public Vector3 repos;

    [Tooltip("Recul maximal en Z. Négatif : la pompe recule vers la crosse.")]
    public float course = -0.1f;

    public void Regler(Vector3 repos, float course)
    {
        this.repos = repos;
        this.course = course;
        transform.localPosition = repos;
    }

    // Fraction de 0 (en avant) à 1 (complètement reculée).
    public void Reculer(float fraction)
    {
        transform.localPosition = repos + new Vector3(0f, 0f, course * Mathf.Clamp01(fraction));
    }
}
