// ============================================================
//  CONSTRUCTEUR DE SCÈNE
// ------------------------------------------------------------
//  Fabrique la scène de jeu d'un seul clic, avec de VRAIS objets
//  posés dans la scène — que tu peux sélectionner, déplacer, et
//  remplacer par tes modèles importés.
//
//  Les objets créés sont automatiquement reliés au script VueJeu.
//  Si tu remplaces un cube par un modèle, fais glisser le nouveau
//  dans la case correspondante de l'Inspector du "Jeu".
//
//  Si tu casses tout, relance ce menu : la scène est refaite à
//  l'identique en une seconde.
// ============================================================

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConstruireScene
{
    private const string DOSSIER = "Assets/Scenes";
    private const string CHEMIN = DOSSIER + "/Partie.unity";

    // Volontairement rangé dans un sous-menu « Départ » : cet outil ne
    // sert qu'UNE FOIS, au tout début. Après, la scène t'appartient et
    // la reconstruire effacerait ton travail.
    // Version sans question, appelée en ligne de commande par Claude
    // pour reconstruire et photographier la scène sans déranger Jabah.
    // À n'utiliser QUE tant que la scène n'a pas été personnalisée.
    public static void EnLigneDeCommande()
    {
        Batir();
    }

    [MenuItem("BLANKSHOT/Départ/Reconstruire la scène grise (EFFACE TOUT)")]
    public static void Construire()
    {
        bool ok = EditorUtility.DisplayDialog(
            "ATTENTION — reconstruction complète",
            "Cet outil ne sert qu'au tout premier démarrage.\n\n" +
            "Il EFFACE la scène ouverte et écrase " + CHEMIN + " : " +
            "tous tes déplacements d'objets, tes modèles importés et tes " +
            "réglages seront perdus.\n\n" +
            "Si tu as déjà travaillé sur la scène, annule et utilise " +
            "plutôt « BLANKSHOT > Relier les objets de la scène ».\n\n" +
            "Effacer et reconstruire ?",
            "Effacer et reconstruire", "Annuler");
        if (!ok) return;

        Batir();
    }

    private static void Batir()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- La caméra, posée à ta place, penchée sur la table ---
        //
        //  Ces quatre valeurs ne sont pas choisies au jugé : elles ont été
        //  calculées pour reproduire le cadrage de la maquette, en projetant
        //  les points clés de la scène et en cherchant les réglages qui les
        //  placent à la bonne hauteur d'écran.
        //
        //     bord du fond de la table  ->  46 % de la hauteur
        //     sommet du mannequin       ->  19 %
        //     bout du fusil             ->  52 %
        //     crosse du fusil           ->  85 %
        //     bord proche               ->  hors écran, coupé en bas
        //
        //  Le champ de vision d'Unity est VERTICAL : 79° en portrait, cela
        //  ne fait qu'environ 48° en largeur. Rien d'extrême.
        var camGo = new GameObject("Camera");
        var cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 2.9f, -2.6f);
        camGo.transform.rotation = Quaternion.Euler(34f, 0f, 0f);
        cam.fieldOfView = 79f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.09f, 0.10f);

        // --- La lumière, chaude et venue d'en haut, comme la maquette ---
        var lightGo = new GameObject("Lumiere");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.93f, 0.82f);
        light.intensity = 1.5f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(52f, -25f, 0f);

        // --- Le décor, posé dans la scène et non fabriqué au vol ---
        var racine = new GameObject("Decor");
        var decor = DecorProvisoire.Fabriquer(racine.transform);

        // Les emplacements sont cachés en jeu quand ils sont vides, mais
        // on les laisse visibles dans l'éditeur pour pouvoir les placer.
        foreach (var t in decor.mesCases) if (t != null) t.gameObject.SetActive(true);
        foreach (var t in decor.sesCases) if (t != null) t.gameObject.SetActive(true);

        // --- Le jeu, relié à tout ce qui précède ---
        var jeuGo = new GameObject("Jeu");
        var vue = jeuGo.AddComponent<VueJeu>();
        vue.table = decor.table;
        vue.fusil = decor.fusil;
        vue.adversaire = decor.adversaire;
        vue.mesCases = decor.mesCases;
        vue.sesCases = decor.sesCases;

        // --- Les réglages de disposition ---
        // C'est par ces curseurs qu'on place tout, plutôt qu'à la souris.
        var dispo = jeuGo.AddComponent<Disposition>();
        dispo.mur = decor.mur;
        dispo.sol = decor.sol;
        dispo.lumiere = light;
        dispo.tete = decor.tete;
        dispo.buste = decor.buste;
        dispo.mainGauche = decor.mainGauche;
        dispo.mainDroite = decor.mainDroite;
        dispo.lampe = decor.lampe;
        dispo.cadre = decor.cadre;
        dispo.etagere = decor.etagere;
        dispo.Appliquer();

        EditorUtility.SetDirty(dispo);
        EditorUtility.SetDirty(vue);
        EditorSceneManager.MarkSceneDirty(scene);

        if (!AssetDatabase.IsValidFolder(DOSSIER)) AssetDatabase.CreateFolder("Assets", "Scenes");
        EditorSceneManager.SaveScene(scene, CHEMIN);

        Debug.Log("Scène construite et enregistrée dans " + CHEMIN + ".\n" +
                  "Tous les objets sont dans la hiérarchie, sous « Decor » : " +
                  "tu peux les déplacer et les remplacer.\n" +
                  "Appuie sur Play pour jouer.");
    }
}
