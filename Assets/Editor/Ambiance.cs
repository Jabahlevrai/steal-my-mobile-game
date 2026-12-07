// ============================================================
//  AMBIANCE
// ------------------------------------------------------------
//  Ajoute à la scène EXISTANTE ce qui lui manque pour ressembler à
//  la maquette : une vraie lampe qui éclaire, et un assombrissement
//  des bords de l'image.
//
//  IMPORTANT : cet outil n'efface RIEN. Il ajoute ce qui manque et
//  ne touche pas à ce que Jabah a placé. On peut le relancer autant
//  de fois qu'on veut.
//
//      Unity.exe -batchmode -quit -projectPath "..." \
//                -executeMethod Ambiance.EnLigneDeCommande
// ============================================================

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Ambiance
{
    private const string SCENE = "Assets/Scenes/Partie.unity";
    private const string PROFIL = "Assets/Settings/AmbianceProfil.asset";

    [MenuItem("BLANKSHOT/Ajouter l'ambiance (lampe et vignettage)")]
    public static void DepuisLeMenu()
    {
        Installer();
        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    public static void EnLigneDeCommande()
    {
        var scene = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        Installer();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Installer()
    {
        var dispo = Object.FindFirstObjectByType<Disposition>();
        if (dispo == null)
        {
            Debug.LogError("Aucun objet Disposition dans la scène.");
            return;
        }

        // --- 1. La lampe devient une vraie source de lumière ---
        var existante = Trouver("LampeLumiere");
        GameObject lampeGo;
        if (existante != null)
        {
            lampeGo = existante;
        }
        else
        {
            lampeGo = new GameObject("LampeLumiere");
            if (dispo.lampe != null) lampeGo.transform.SetParent(dispo.lampe.parent, false);
            Debug.Log("Ambiance : lumière de la lampe ajoutée.");
        }

        var l = lampeGo.GetComponent<Light>();
        if (l == null) l = lampeGo.AddComponent<Light>();
        l.type = LightType.Point;
        dispo.lumiereLampe = l;

        // --- 1bis. Le plafonnier invisible au-dessus de la table ---
        // C'est la source qui creuse la flaque de lumière au centre.
        // Elle n'a aucun objet visible : seule sa lumière compte.
        var plafGo = Trouver("Plafonnier");
        if (plafGo == null)
        {
            plafGo = new GameObject("Plafonnier");
            Debug.Log("Ambiance : plafonnier ajouté au-dessus de la table.");
        }
        var lp = plafGo.GetComponent<Light>();
        if (lp == null) lp = plafGo.AddComponent<Light>();
        lp.type = LightType.Point;
        dispo.plafonnier = lp;

        // --- 2. Le vignettage : les bords de l'image tombent dans le noir ---
        var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL);
        if (profil == null)
        {
            var dossier = Path.GetDirectoryName(PROFIL).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(dossier)) AssetDatabase.CreateFolder("Assets", "Settings");

            profil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profil, PROFIL);
            Debug.Log("Ambiance : profil de vignettage créé.");
        }

        // On règle les valeurs à CHAQUE passage, que le profil soit neuf
        // ou non. Sinon, corriger un réglage obligerait à supprimer le
        // fichier à la main.
        Vignette vignette;
        if (!profil.TryGet(out vignette)) vignette = profil.Add<Vignette>(true);
        vignette.intensity.overrideState = true;
        // Il absorbe la ligne du lambris et fait plonger les coins.
        // À 0,52 puis 0,44 il assombrissait encore trop : 0,34 marque
        // les angles sans manger le décor du fond.
        vignette.intensity.value = 0.34f;
        vignette.smoothness.overrideState = true;
        vignette.smoothness.value = 0.55f;
        vignette.color.overrideState = true;
        vignette.color.value = new Color(0.08f, 0.03f, 0.03f);

        ColorAdjustments couleurs;
        if (!profil.TryGet(out couleurs)) couleurs = profil.Add<ColorAdjustments>(true);
        couleurs.postExposure.overrideState = true;
        couleurs.postExposure.value = 0.15f;
        couleurs.contrast.overrideState = true;
        couleurs.contrast.value = 12f;
        couleurs.colorFilter.overrideState = true;
        couleurs.colorFilter.value = new Color(1f, 0.95f, 0.88f);
        // Pas de saturation ajoutée : cumulée avec une lampe chaude sur
        // des couleurs déjà vives, elle virait à l'orange fluo.
        couleurs.saturation.overrideState = true;
        couleurs.saturation.value = -6f;

        EditorUtility.SetDirty(profil);
        AssetDatabase.SaveAssets();

        var volumeGo = Trouver("Ambiance");
        if (volumeGo == null)
        {
            volumeGo = new GameObject("Ambiance");
            Debug.Log("Ambiance : volume ajouté.");
        }
        var volume = volumeGo.GetComponent<Volume>();
        if (volume == null) volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = profil;

        // --- 3. La caméra doit accepter le post-traitement ---
        var cam = Camera.main;
        if (cam != null)
        {
            var donnees = cam.GetComponent<UniversalAdditionalCameraData>();
            if (donnees == null) donnees = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            donnees.renderPostProcessing = true;
            donnees.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }

        // --- 4. Les éléments de décor qui manquaient ---
        // Ajoutés seulement s'ils n'existent pas : on ne remplace jamais
        // ce que Jabah a déjà placé.
        var racine = dispo.mur != null ? dispo.mur.parent : null;

        if (dispo.cordon == null)
            dispo.cordon = Creer("Cordon", PrimitiveType.Cylinder, racine);
        if (dispo.lambris == null)
            dispo.lambris = Creer("Lambris", PrimitiveType.Cube, racine);
        if (dispo.chaise == null)
            dispo.chaise = Creer("Chaise", PrimitiveType.Cube, racine);

        // Les mains du joueur, au bord de la table devant lui. La scène
        // n'en avait que deux, celles d'en face.
        if (dispo.maMainGauche == null)
            dispo.maMainGauche = Creer("MaMainGauche", PrimitiveType.Sphere,
                                       dispo.mainGauche != null ? dispo.mainGauche.parent : racine);
        if (dispo.maMainDroite == null)
            dispo.maMainDroite = Creer("MaMainDroite", PrimitiveType.Sphere,
                                       dispo.mainDroite != null ? dispo.mainDroite.parent : racine);

        // --- 4bis. L'objet qui dessine le rideau noir ---
        var rideauGo = Trouver("RideauNoir");
        if (rideauGo == null)
        {
            rideauGo = new GameObject("RideauNoir");
            Debug.Log("Ambiance : objet du rideau noir ajouté.");
        }
        if (rideauGo.GetComponent<RideauAffichage>() == null)
            rideauGo.AddComponent<RideauAffichage>();

        // --- 5. Les ombres de contact ---
        AjouterOmbresDeContact();

        // --- 6. On applique tout de suite pour voir le résultat ---
        dispo.Appliquer();
        EditorUtility.SetDirty(dispo);
    }

    // ------------------------------------------------------------
    //  Ombres de contact
    // ------------------------------------------------------------
    //  Sans elles, chaque objet posé sur la table a l'air de flotter :
    //  rien ne marque le point où il touche le bois. Le SSAO assombrit
    //  les creux et les jonctions — c'est discret mais c'est ce qui
    //  ancre les objets dans la scène.
    //
    //  L'API des « Renderer Features » d'URP n'est pas publique de façon
    //  stable : on passe donc par la réflexion, et on prévient si ça
    //  échoue plutôt que de laisser croire que c'est en place.

    private static void AjouterOmbresDeContact()
    {
        var pipeline = UniversalRenderPipeline.asset;
        if (pipeline == null)
        {
            Debug.LogWarning("Ombres de contact : aucun rendu URP actif.");
            return;
        }

        // On récupère la liste des données de rendu du pipeline.
        var champ = typeof(UniversalRenderPipelineAsset).GetField(
            "m_RendererDataList",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (champ == null)
        {
            Prevenir();
            return;
        }

        var liste = champ.GetValue(pipeline) as ScriptableRendererData[];
        if (liste == null || liste.Length == 0 || liste[0] == null)
        {
            Prevenir();
            return;
        }

        var donnees = liste[0];

        foreach (var f in donnees.rendererFeatures)
        {
            if (f != null && f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"))
            {
                Debug.Log("Ombres de contact : déjà en place.");
                return;
            }
        }

        var type = System.Type.GetType(
            "UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion, Unity.RenderPipelines.Universal.Runtime");
        if (type == null)
        {
            Prevenir();
            return;
        }

        var feature = ScriptableObject.CreateInstance(type) as ScriptableRendererFeature;
        if (feature == null)
        {
            Prevenir();
            return;
        }

        feature.name = "OmbresDeContact";
        donnees.rendererFeatures.Add(feature);

        AssetDatabase.AddObjectToAsset(feature, donnees);
        EditorUtility.SetDirty(donnees);
        AssetDatabase.SaveAssets();

        Debug.Log("Ombres de contact : SSAO ajouté au rendu.");
    }

    private static void Prevenir()
    {
        Debug.LogWarning(
            "Ombres de contact : ajout automatique impossible sur cette version d'Unity.\n" +
            "À faire à la main, une seule fois :\n" +
            "  Assets > Settings > sélectionner le Renderer (PC_Renderer)\n" +
            "  bouton « Add Renderer Feature » > Screen Space Ambient Occlusion");
    }

    // Retrouve un objet par son nom, ou le fabrique s'il manque.
    private static Transform Creer(string nom, PrimitiveType type, Transform parent)
    {
        var existant = Trouver(nom);
        if (existant != null) return existant.transform;

        var go = GameObject.CreatePrimitive(type);
        go.name = nom;
        if (parent != null) go.transform.SetParent(parent, false);
        Debug.Log("Ambiance : " + nom + " ajouté à la scène.");
        return go.transform;
    }

    private static GameObject Trouver(string nom)
    {
        foreach (var go in Object.FindObjectsByType<GameObject>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go.name == nom) return go;
        }
        return null;
    }
}
