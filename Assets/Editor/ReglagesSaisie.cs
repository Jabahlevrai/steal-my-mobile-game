// ============================================================
//  SAISIE : ACCEPTER LES DEUX SYSTÈMES
// ------------------------------------------------------------
//  Le projet a été créé avec le NOUVEAU système de saisie d'Unity,
//  alors que VueJeu.cs lit la souris avec l'ANCIEN (Input.GetMouse...).
//  Résultat sur le téléphone : une exception à chaque image et aucun
//  clic qui passe.
//
//  On bascule le réglage sur « les deux ». C'est la solution des
//  projets en cours de migration : le code ancien continue de
//  marcher, et le nouveau système reste disponible pour plus tard.
//
//  Le jour où l'interface sera refaite, on pourra passer VueJeu au
//  nouveau système et remettre ce réglage sur « nouveau seulement ».
// ============================================================

using UnityEditor;
using UnityEngine;

public static class ReglagesSaisie
{
    // 0 = ancien seulement, 1 = nouveau seulement, 2 = les deux
    //
    //  On prend « ancien seulement » et non « les deux ».
    //
    //  Avec « les deux », le nouveau système démarre lui aussi et lance
    //  « InputUpdateType.None is not a valid update mask » : il attend
    //  une configuration que ce projet n'a pas, puisque rien n'utilise
    //  encore le nouveau système. Le désactiver franchement évite de
    //  traîner une erreur pour un système dont on ne se sert pas.
    //
    //  À rebasculer sur 1 le jour où l'interface sera refaite avec le
    //  nouveau système.
    private const int ANCIEN_SEULEMENT = 0;

    [MenuItem("BLANKSHOT/Régler la saisie sur l'ancien système")]
    public static void Appliquer()
    {
        var reglages = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (reglages == null || reglages.Length == 0)
        {
            Debug.LogError("Saisie : impossible d'ouvrir les réglages du projet.");
            return;
        }

        var objet = new SerializedObject(reglages[0]);
        var propriete = objet.FindProperty("activeInputHandler");
        if (propriete == null)
        {
            Debug.LogError("Saisie : réglage « activeInputHandler » introuvable.");
            return;
        }

        if (propriete.intValue == ANCIEN_SEULEMENT)
        {
            Debug.Log("Saisie : déjà réglée sur l'ancien système.");
            return;
        }

        propriete.intValue = ANCIEN_SEULEMENT;
        objet.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();

        Debug.Log("Saisie : réglée sur l'ANCIEN système, celui que VueJeu utilise.");
    }
}
