// ============================================================
//  CAPTURE D'ÉCRAN
// ------------------------------------------------------------
//  Rend la scène telle qu'elle apparaîtra sur un téléphone, et
//  enregistre une image.
//
//  POURQUOI
//  Pour que Claude puisse VOIR le résultat sans que Jabah ait à
//  ouvrir Unity, cadrer, capturer et envoyer. Il lance la commande,
//  regarde l'image, corrige, recommence — comme on le faisait avec
//  Expo Go.
//
//  Deux façons de l'utiliser :
//   - depuis Unity : menu BLANKSHOT > Capturer l'écran
//   - depuis une console, Unity fermé :
//       Unity.exe -batchmode -quit -projectPath "..." \
//                 -executeMethod CaptureEcran.EnLigneDeCommande
// ============================================================

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CaptureEcran
{
    // Format d'un téléphone en portrait, moitié de la définition réelle
    // pour que l'image reste légère.
    // Le format du VRAI téléphone, pas celui de la maquette.
    //
    //  La maquette est en 9:16 (0,5625). Le Motorola Edge 50 Neo fait
    //  1080 x 2400, soit 0,45 — bien plus étroit. À champ de vision
    //  égal, on y voit 20 % de moins en largeur : des objets qui
    //  tenaient dans mes rendus sortaient de son écran.
    //
    //  On calibre donc sur le téléphone. La maquette reste la référence
    //  pour la composition, pas pour le cadrage.
    private const int LARGEUR = 540;
    private const int HAUTEUR = 1200;

    private const string SCENE = "Assets/Scenes/Partie.unity";
    private const string SORTIE = "Captures";

    [MenuItem("BLANKSHOT/Capturer l'écran")]
    public static void DepuisLeMenu()
    {
        Capturer("apercu");
        AssetDatabase.Refresh();
    }

    // Appelée en ligne de commande, Unity fermé.
    public static void EnLigneDeCommande()
    {
        // On ouvre la scène de jeu : en mode console, aucune n'est chargée.
        if (File.Exists(SCENE))
        {
            EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        }
        else
        {
            Debug.LogError("Scène introuvable : " + SCENE +
                           ". Lance d'abord BLANKSHOT > Départ > Reconstruire la scène grise.");
            return;
        }

        LesDeuxVues();
    }

    [MenuItem("BLANKSHOT/Aperçu vue objets")]
    public static void BasculerVue()
    {
        var d = Object.FindFirstObjectByType<Disposition>();
        if (d == null) { Debug.LogError("Aucun Disposition dans la scène."); return; }

        // Bascule d'une vue à l'autre. La vue Scene et la vue Game
        // suivent immédiatement, sans avoir à lancer le jeu.
        d.vueActive = d.vueActive == Disposition.Vue.Objets
            ? Disposition.Vue.Principale
            : Disposition.Vue.Objets;
        d.PlacerCamera(d.vueActive);
        EditorUtility.SetDirty(d);

        Debug.Log("Vue active : " + d.vueActive);
    }

    // Photographie les deux cadrages d'affilée, pour pouvoir les
    // comparer. Remet la vue active en partant, pour ne pas laisser
    // la scène dans un état inattendu.
    public static void LesDeuxVues()
    {
        var d = Object.FindFirstObjectByType<Disposition>();
        if (d == null) { Capturer("apercu"); return; }

        d.PlacerCamera(Disposition.Vue.Principale);
        Capturer("apercu");

        d.PlacerCamera(Disposition.Vue.Objets);
        Capturer("apercu-objets");

        d.PlacerCamera(d.vueActive);
    }

    // ------------------------------------------------------------
    //  GROS PLAN SUR UN OBJET
    // ------------------------------------------------------------
    //  Rend un seul objet, cadré serré, sur trois angles. Vu de loin
    //  sur la table, une pièce de deux centimètres fait dix pixels :
    //  impossible de distinguer « mal modelée » de « pas affichée ».
    //  Ceci enlève le doute.
    //
    //  La caméra se place d'après les limites RÉELLES mesurées par
    //  Unity, pas d'après des positions supposées.

    public static void GrosPlan(string nomObjet)
    {
        var cible = Trouver(nomObjet);
        if (cible == null) { Debug.LogError("Objet introuvable : " + nomObjet); return; }

        var limites = new Bounds(cible.transform.position, Vector3.zero);
        bool premier = true;
        foreach (var r in cible.GetComponentsInChildren<Renderer>())
        {
            if (premier) { limites = r.bounds; premier = false; }
            else limites.Encapsulate(r.bounds);
        }
        if (premier) { Debug.LogError("Rien à rendre dans " + nomObjet); return; }

        var centre = limites.center;

        // On éteint tout le reste de la scène. Une pièce sombre devant la
        // table brune, ou à moitié dans le plateau, ne se distingue pas
        // d'une pièce absente : sur fond neutre, si. Rien n'est enregistré,
        // la scène retrouve son état en sortant.
        var eteints = new System.Collections.Generic.List<Renderer>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.transform.IsChildOf(cible.transform) || !r.enabled) continue;
            r.enabled = false;
            eteints.Add(r);
        }

        var support = new GameObject("CameraGrosPlan");
        var cam = support.AddComponent<Camera>();
        cam.fieldOfView = 40f;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 100f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.11f, 0.13f);

        const int LARGE = 900, HAUT = 500;
        cam.aspect = LARGE / (float)HAUT;

        // LE PROFIL SE DÉDUIT DE L'OBJET, il n'est pas fixé d'avance.
        //
        // Ces trois angles étaient donnés en dur dans le repère de la
        // pièce — comme trois trépieds vissés au sol. Le jour où j'ai
        // couché le fusil sur le flanc, le trépied « de côté » s'est
        // retrouvé à le photographier par en dessous : l'angle le plus
        // utile était perdu, sans que rien ne le signale.
        //
        // On regarde donc l'objet selon son axe le plus MINCE : c'est
        // toujours de là qu'on voit sa plus grande silhouette, donc son
        // vrai profil. Un fusil couché, debout, ou tourné d'un huitième
        // de tour — la règle tient dans tous les cas.
        //
        // Une réserve : si ce côté mince est justement le dessus — le
        // cas d'une arme posée à plat —, le « profil » referait la photo
        // du joueur et je perdrais encore un angle sur trois. On prend
        // alors le deuxième plus mince, pour que les trois vues montrent
        // trois choses différentes.
        var e = limites.extents;
        var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
        var tailles = new[] { e.x, e.y, e.z };
        System.Array.Sort(tailles, axes);

        var profil = axes[0] == Vector3.up ? axes[1] : axes[0];

        var angles = new[]
        {
            // Ce que voit le joueur : toujours d'au-dessus, légèrement
            // en retrait. C'est le seul angle qui doit rester fixe.
            new { nom = "dessus", dir = new Vector3(0f, 1f, -0.35f) },

            // Le profil, un peu surélevé pour ne pas être à ras.
            new { nom = "profil", dir = profil + Vector3.up * 0.2f },

            // Entre les deux.
            new { nom = "trois",  dir = profil * 0.8f + new Vector3(0f, 0.6f, -0.5f) },
        };

        foreach (var a in angles)
        {
            support.transform.position = centre + a.dir.normalized * 10f;
            support.transform.LookAt(centre);

            // Le recul, cadré sur l'encombrement RÉEL vu sous cet angle.
            // Une sphère englobante donnerait un objet minuscule au centre
            // d'un cadre vide : un fusil fait deux mètres de long pour vingt
            // centimètres d'épaisseur.
            float dl = 0f, dh = 0f, dp = 0f;
            foreach (var coin in Coins(limites))
            {
                var v = coin - centre;
                dl = Mathf.Max(dl, Mathf.Abs(Vector3.Dot(v, support.transform.right)));
                dh = Mathf.Max(dh, Mathf.Abs(Vector3.Dot(v, support.transform.up)));
                dp = Mathf.Max(dp, Mathf.Abs(Vector3.Dot(v, support.transform.forward)));
            }

            float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * cam.aspect;
            float recul = Mathf.Max(dl / tanH, dh / tanV) * 1.12f + dp;

            support.transform.position = centre + a.dir.normalized * recul;
            support.transform.LookAt(centre);
            Capturer("gros-" + nomObjet.ToLower() + "-" + a.nom, cam, LARGE, HAUT);
        }

        Object.DestroyImmediate(support);
        foreach (var r in eteints) r.enabled = true;
    }

    // La vue du joueur, mais avec un seul objet allumé. Sert à séparer
    // deux causes qui donnent la même image : une pièce mal modelée, et
    // une pièce correcte que la table recouvre.
    public static void SeulDansLaVueDeJeu(string nomObjet)
    {
        var cible = Trouver(nomObjet);
        if (cible == null) { Debug.LogError("Objet introuvable : " + nomObjet); return; }

        var eteints = new System.Collections.Generic.List<Renderer>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.transform.IsChildOf(cible.transform) || !r.enabled) continue;
            r.enabled = false;
            eteints.Add(r);
        }

        Capturer("seul-" + nomObjet.ToLower());

        foreach (var r in eteints) r.enabled = true;
    }

    // Repeint une pièce en magenta et rend la vue du joueur. Aucune
    // couleur du jeu n'en approche : là où il y a du magenta, il y a la
    // pièce, et nulle part ailleurs. Ça répond en une image à « est-elle
    // affichée ? » et « où exactement ? ».
    public static void Surligner(string nomPiece)
    {
        var piece = Trouver(nomPiece);
        if (piece == null) { Debug.LogError("Pièce introuvable : " + nomPiece); return; }

        var r = piece.GetComponent<Renderer>();
        if (r == null) { Debug.LogError(nomPiece + " n'a pas de rendu."); return; }

        var avant = r.sharedMaterial;
        var vif = new Material(avant);
        if (vif.HasProperty("_BaseColor")) vif.SetColor("_BaseColor", Color.magenta);
        if (vif.HasProperty("_Color")) vif.SetColor("_Color", Color.magenta);
        r.sharedMaterial = vif;

        Capturer("surligne-" + nomPiece.ToLower());

        r.sharedMaterial = avant;
        Object.DestroyImmediate(vif);
    }

    public static void SurlignerEnLigneDeCommande()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var d = Object.FindFirstObjectByType<Disposition>();
        if (d != null) d.PlacerCamera(Disposition.Vue.Principale);
        Surligner("Crosse");
    }

    public static void FusilSeulEnLigneDeCommande()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var d = Object.FindFirstObjectByType<Disposition>();
        if (d != null) d.PlacerCamera(Disposition.Vue.Principale);
        SeulDansLaVueDeJeu("Fusil");
    }

    [MenuItem("BLANKSHOT/Gros plan sur le fusil")]
    public static void GrosPlanFusil()
    {
        GrosPlan("Fusil");
        AssetDatabase.Refresh();
    }

    public static void GrosPlanEnLigneDeCommande()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        GrosPlan("Fusil");
    }

    private static Vector3[] Coins(Bounds b)
    {
        var c = b.center;
        var e = b.extents;
        return new[]
        {
            c + new Vector3( e.x,  e.y,  e.z), c + new Vector3( e.x,  e.y, -e.z),
            c + new Vector3( e.x, -e.y,  e.z), c + new Vector3( e.x, -e.y, -e.z),
            c + new Vector3(-e.x,  e.y,  e.z), c + new Vector3(-e.x,  e.y, -e.z),
            c + new Vector3(-e.x, -e.y,  e.z), c + new Vector3(-e.x, -e.y, -e.z),
        };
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

    public static void Capturer(string nom)
    {
        Capturer(nom, Camera.main, LARGEUR, HAUTEUR);
    }

    public static void Capturer(string nom, Camera cam, int largeur, int hauteur)
    {
        if (cam == null)
        {
            Debug.LogError("Aucune caméra marquée MainCamera dans la scène.");
            return;
        }

        // On rend hors écran, dans une image à la taille d'un téléphone.
        var cible = new RenderTexture(largeur, hauteur, 24, RenderTextureFormat.ARGB32);
        cible.antiAliasing = 4;

        var ancienneCible = cam.targetTexture;
        var ancienActif = RenderTexture.active;

        cam.targetTexture = cible;
        cam.Render();

        RenderTexture.active = cible;
        var image = new Texture2D(largeur, hauteur, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, largeur, hauteur), 0, 0);
        image.Apply();

        cam.targetTexture = ancienneCible;
        RenderTexture.active = ancienActif;

        var dossier = Path.Combine(Directory.GetCurrentDirectory(), SORTIE);
        Directory.CreateDirectory(dossier);
        var chemin = Path.Combine(dossier, nom + ".png");
        File.WriteAllBytes(chemin, image.EncodeToPNG());

        Object.DestroyImmediate(image);
        cible.Release();
        Object.DestroyImmediate(cible);

        Debug.Log("Capture enregistrée : " + chemin);
    }
}
