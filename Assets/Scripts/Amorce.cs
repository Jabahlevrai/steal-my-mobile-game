// ============================================================
//  AMORCE
// ------------------------------------------------------------
//  Fait démarrer le jeu quelle que soit la scène ouverte.
//
//  Sans ça, appuyer sur Play dans la mauvaise scène ne produisait
//  rien du tout — et rien à l'écran ne disait pourquoi. Tant qu'on
//  est en cubes gris, mieux vaut que ça marche toujours.
//
//  Ce fichier disparaîtra quand il y aura de vraies scènes (menu,
//  partie, boutique) entre lesquelles naviguer.
// ============================================================

using UnityEngine;

public static class Amorce
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AuDemarrage()
    {
        // Déjà présent dans la scène ? On ne fait rien.
        if (Object.FindFirstObjectByType<VueJeu>() != null) return;

        var go = new GameObject("Jeu (créé automatiquement)");
        go.AddComponent<VueJeu>();
    }
}
