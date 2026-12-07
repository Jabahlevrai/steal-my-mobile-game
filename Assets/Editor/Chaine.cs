// ============================================================
//  CHAÎNE
// ------------------------------------------------------------
//  Enchaîne plusieurs outils en une seule commande, lancée depuis
//  une console avec Unity fermé.
//
//      Unity.exe -batchmode -quit \
//                -projectPath "D:\Unity dossier\Ultrashot Roulette" \
//                -executeMethod Chaine.<methode>
//
//  C'est ce qui permet de régler la scène sans ouvrir Unity :
//  modifier les valeurs, lancer, regarder l'image, recommencer.
// ============================================================

using UnityEditor.SceneManagement;
using UnityEngine;

public static class Chaine
{
    private const string SCENE = "Assets/Scenes/Partie.unity";

    // EFFACE la scène et la refait à neuf. À n'utiliser que si tout
    // est cassé — le travail fait à la main est perdu.
    public static void RebatirEtPhotographier()
    {
        Debug.Log("Chaîne : reconstruction complète de la scène…");
        ConstruireScene.EnLigneDeCommande();
        CaptureEcran.EnLigneDeCommande();
        Debug.Log("Chaîne : terminé.");
    }

    // Le chemin normal : on garde la scène, on complète ce qui manque,
    // on recale sur la maquette, on enregistre et on photographie.
    public static void MettreAJourEtPhotographier()
    {
        // Les formes AVANT tout le reste : une paroi à l'envers rend une
        // pièce invisible sans lever la moindre erreur, et on passe
        // ensuite des heures à chercher un problème de placement ou de
        // couleur qui n'existe pas.
        Debug.Log("Chaîne : contrôle des formes…");
        ControleFormes.Verifier();

        var scene = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);

        Debug.Log("Chaîne : ajout de l'ambiance et du décor manquant…");
        Ambiance.Installer();

        Debug.Log("Chaîne : recalage sur la maquette…");
        Recaler.Appliquer();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Le contrôle AVANT la capture : si quelque chose sort du cadre,
        // on le sait par les chiffres et pas seulement en regardant.
        Debug.Log("Chaîne : contrôle…");
        Controle.Verifier();

        Debug.Log("Chaîne : capture des deux vues…");
        CaptureEcran.LesDeuxVues();

        Debug.Log("Chaîne : terminé.");
    }
}
