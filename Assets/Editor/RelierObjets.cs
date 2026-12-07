// ============================================================
//  RELIER LES OBJETS
// ------------------------------------------------------------
//  Remplit les cases du script VueJeu en cherchant les objets de
//  la scène PAR LEUR NOM.
//
//  À utiliser une fois, après avoir placé ou remplacé des objets.
//  Ensuite le lien est enregistré dans la scène : tu peux renommer
//  et déplacer sans rien casser.
//
//  Noms attendus :
//     Table        Fusil        Adversaire
//     Case_Moi_0 … Case_Moi_7   (4 à gauche puis 4 à droite)
//     Case_Adv_0 … Case_Adv_7
//
//  Si un nom manque, l'outil le dit clairement au lieu de laisser
//  une case vide que tu découvrirais en jouant.
// ============================================================

using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RelierObjets
{
    [MenuItem("BLANKSHOT/Relier les objets de la scène")]
    public static void Relier()
    {
        var vue = Object.FindFirstObjectByType<VueJeu>();
        if (vue == null)
        {
            EditorUtility.DisplayDialog("Relier les objets",
                "Aucun objet portant le script VueJeu dans la scène.\n\n" +
                "Crée un objet vide, ajoute-lui le script VueJeu, puis relance.",
                "D'accord");
            return;
        }

        var tout = TousLesTransforms();
        var rapport = new StringBuilder();
        int manquants = 0;

        vue.table = Chercher(tout, "Table", rapport, ref manquants);
        vue.fusil = Chercher(tout, "Fusil", rapport, ref manquants);
        vue.adversaire = Chercher(tout, "Adversaire", rapport, ref manquants);

        if (vue.mesCases == null || vue.mesCases.Length != 8) vue.mesCases = new Transform[8];
        if (vue.sesCases == null || vue.sesCases.Length != 8) vue.sesCases = new Transform[8];

        for (int i = 0; i < 8; i++)
        {
            vue.mesCases[i] = Chercher(tout, "Case_Moi_" + i, rapport, ref manquants);
            vue.sesCases[i] = Chercher(tout, "Case_Adv_" + i, rapport, ref manquants);
        }

        EditorUtility.SetDirty(vue);
        EditorSceneManager.MarkSceneDirty(vue.gameObject.scene);

        if (manquants == 0)
        {
            Debug.Log("Tous les objets sont reliés (19 sur 19).\n" +
                      "Tu peux maintenant les renommer et les déplacer librement : " +
                      "le lien est enregistré dans la scène.");
        }
        else
        {
            Debug.LogWarning("Objets reliés, mais " + manquants + " introuvable(s) :\n" + rapport +
                             "\nVérifie les noms, ou dépose l'objet à la main dans la case " +
                             "correspondante de l'Inspector du « Jeu ».");
        }
    }

    // On parcourt aussi les objets désactivés : les emplacements vides
    // le sont souvent, et ils doivent quand même être reliés.
    private static List<Transform> TousLesTransforms()
    {
        var liste = new List<Transform>();
        var scene = SceneManager.GetActiveScene();
        foreach (var racine in scene.GetRootGameObjects())
        {
            liste.AddRange(racine.GetComponentsInChildren<Transform>(true));
        }
        return liste;
    }

    private static Transform Chercher(List<Transform> tout, string nom,
                                      StringBuilder rapport, ref int manquants)
    {
        foreach (var t in tout)
        {
            if (t.name == nom) return t;
        }
        rapport.AppendLine("   introuvable : " + nom);
        manquants++;
        return null;
    }
}
