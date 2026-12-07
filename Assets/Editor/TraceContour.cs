// ============================================================
//  CONTRÔLE — LE CONTOUR ÉPOUSE-T-IL VRAIMENT LA FORME ?
// ------------------------------------------------------------
//  L'interface ne se photographie pas en tête : elle se dessine à
//  l'écran, et il n'y en a pas. Le halo, LUI, se photographie — il
//  passe par des commandes graphiques directes et finit dans une
//  image, pas dans une fenêtre.
//
//  On peut donc vérifier sans le téléphone la seule question qui
//  compte : le liseré suit-il la silhouette réelle, et n'y a-t-il
//  AUCUN trait à l'intérieur de l'arme ? C'est précisément là que la
//  méthode précédente échouait.
// ============================================================

using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class TraceContour
{
    private const string SCENE = "Assets/Scenes/Partie.unity";
    private const string DOSSIER = "Rendus";

    [MenuItem("BLANKSHOT/Contrôle — le contour lumineux")]
    public static void DepuisLeMenu() { Courir(); }

    public static void EnLigneDeCommande() { Courir(); }

    private static void Courir()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);

        var dispo = Object.FindFirstObjectByType<Disposition>();
        var vue = Object.FindFirstObjectByType<VueJeu>();
        if (dispo == null || vue == null) { Echouer("Scène incomplète."); return; }

        dispo.Appliquer();
        dispo.PlacerCamera(Disposition.Vue.Principale);

        var cam = Camera.main;
        var fusil = vue.fusil;
        if (cam == null || fusil == null) { Echouer("Caméra ou fusil absent."); return; }

        Directory.CreateDirectory(DOSSIER);

        //  MÊME TAILLE POUR LES DEUX. Le halo se dimensionne sur l'écran ;
        //  photographier la scène à une autre taille ferait glisser la
        //  silhouette par rapport à l'arme, et on croirait à un défaut
        //  de calage alors que ce serait le contrôle qui mentirait.
        //  Le format d'un téléphone, et non les 640x480 que Unity
        //  donne à un éditeur sans fenêtre. Le halo se dimensionne sur
        //  la CAMÉRA : lui donner une image de cette taille suffit à
        //  ce que tout se calcule à la bonne échelle.
        const int LARGE = 1080, HAUT = 1920;

        var rt = new RenderTexture(LARGE, HAUT, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        var scene = Lire(rt);

        var contour = new ContourLumineux();
        contour.Preparer(fusil, cam);

        if (contour.Image == null)
        {
            Echouer("Aucun halo produit — nuanceur manquant ou aucune forme reliée.");
            return;
        }

        var halo = Lire((RenderTexture)contour.Image);
        contour.Liberer();

        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);

        //  Deux images : le halo seul sur fond sombre — c'est là qu'un
        //  trait intérieur se verrait — et le halo posé sur la scène.
        Ecrire(DOSSIER + "/contour-seul.png", SurFondSombre(halo));
        Ecrire(DOSSIER + "/contour-sur-scene.png", Poser(scene, halo));

        //  Et une mesure, parce qu'une image se regarde mais ne se
        //  compare pas : quelle part de l'écran le halo occupe-t-il ?
        //  Un contour normal en couvre quelques pour cent. Beaucoup
        //  plus voudrait dire qu'il bave ; presque rien, qu'il est
        //  invisible.
        int allumes = 0;
        var p = halo.GetPixels();
        for (int i = 0; i < p.Length; i++) if (p[i].a > 0.05f) allumes++;

        //  ------------------------------------------------------------
        //  LE CALAGE, MESURÉ ET NON REGARDÉ
        //  ------------------------------------------------------------
        //  Une image composée peut mentir : si MON montage retourne le
        //  halo, je verrai un décalage qui n'existe pas — ou l'inverse.
        //  On compare donc deux nombres : où la caméra projette l'arme,
        //  et où le halo s'allume. S'ils se répondent, c'est calé ;
        //  s'ils sont symétriques par rapport au milieu, c'est retourné.
        float hx0 = 1e9f, hy0 = 1e9f, hx1 = -1e9f, hy1 = -1e9f;
        for (int y = 0; y < halo.height; y++)
            for (int x = 0; x < halo.width; x++)
                if (p[y * halo.width + x].a > 0.05f)
                {
                    //  En fraction de l'image, pour comparer des tailles
                    //  différentes sans se tromper d'échelle.
                    float fx = x / (float)halo.width, fy = y / (float)halo.height;
                    hx0 = Mathf.Min(hx0, fx); hx1 = Mathf.Max(hx1, fx);
                    hy0 = Mathf.Min(hy0, fy); hy1 = Mathf.Max(hy1, fy);
                }

        float ax0 = 1e9f, ay0 = 1e9f, ax1 = -1e9f, ay1 = -1e9f;
        foreach (var r in fusil.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled) continue;
            if (r.GetComponentInParent<DouilleEjectable>() != null) continue;
            var b = r.bounds;
            for (int k = 0; k < 8; k++)
            {
                var coin = new Vector3((k & 1) == 0 ? b.min.x : b.max.x,
                                       (k & 2) == 0 ? b.min.y : b.max.y,
                                       (k & 4) == 0 ? b.min.z : b.max.z);
                var v = cam.WorldToViewportPoint(coin);
                if (v.z <= 0f) continue;
                ax0 = Mathf.Min(ax0, v.x); ax1 = Mathf.Max(ax1, v.x);
                ay0 = Mathf.Min(ay0, v.y); ay1 = Mathf.Max(ay1, v.y);
            }
        }

        var cal = new System.Text.StringBuilder();
        cal.AppendLine("CALAGE DU HALO (en fraction de l'image, Y depuis le bas)");
        cal.AppendLine("  l'arme, projetée : x " + ax0.ToString("F3") + " → " + ax1.ToString("F3")
                       + "   y " + ay0.ToString("F3") + " → " + ay1.ToString("F3"));
        cal.AppendLine("  le halo, allumé  : x " + hx0.ToString("F3") + " → " + hx1.ToString("F3")
                       + "   y " + hy0.ToString("F3") + " → " + hy1.ToString("F3"));
        cal.AppendLine("  si le halo était retourné, on lirait y "
                       + (1f - ay1).ToString("F3") + " → " + (1f - ay0).ToString("F3"));
        Debug.Log(cal.ToString());

        Debug.Log("CONTRÔLE DU CONTOUR\n"
                  + "  image      : " + halo.width + "×" + halo.height + "\n"
                  + "  halo       : " + (100f * allumes / p.Length).ToString("F2") + " % de l'écran\n"
                  + "  rendus     : " + DOSSIER + "/contour-seul.png et contour-sur-scene.png");

        Object.DestroyImmediate(halo);
        Object.DestroyImmediate(scene);
    }

    private static Texture2D Photographier(Camera cam, int l, int h)
    {
        var rt = new RenderTexture(l, h, 24, RenderTextureFormat.ARGB32);
        var avant = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = avant;

        var t = Lire(rt);
        rt.Release();
        Object.DestroyImmediate(rt);
        return t;
    }

    private static Texture2D Lire(RenderTexture rt)
    {
        var avant = RenderTexture.active;
        RenderTexture.active = rt;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        t.Apply();
        RenderTexture.active = avant;
        return t;
    }

    private static Texture2D SurFondSombre(Texture2D halo)
    {
        var o = new Texture2D(halo.width, halo.height, TextureFormat.RGBA32, false);
        var p = halo.GetPixels();
        var q = new Color[p.Length];
        var fond = new Color(0.07f, 0.06f, 0.08f, 1f);
        for (int i = 0; i < p.Length; i++)
            q[i] = Color.Lerp(fond, Color.white, p[i].a);
        o.SetPixels(q); o.Apply();
        return o;
    }

    private static Texture2D Poser(Texture2D scene, Texture2D halo)
    {
        var o = new Texture2D(scene.width, scene.height, TextureFormat.RGBA32, false);
        var s = scene.GetPixels();
        var hp = halo.GetPixels();
        var q = new Color[s.Length];

        for (int y = 0; y < scene.height; y++)
        {
            for (int x = 0; x < scene.width; x++)
            {
                int i = y * scene.width + x;

                //  Le halo est en demi-résolution : on le relit à
                //  l'échelle de la scène.
                int hx = x * halo.width / scene.width;
                int hy = y * halo.height / scene.height;
                float a = hp[hy * halo.width + hx].a;

                q[i] = Color.Lerp(s[i], Color.white, a);
                q[i].a = 1f;
            }
        }
        o.SetPixels(q); o.Apply();
        return o;
    }

    private static void Ecrire(string chemin, Texture2D t)
    {
        File.WriteAllBytes(chemin, t.EncodeToPNG());
        Object.DestroyImmediate(t);
    }

    private static void Echouer(string texte)
    {
        Debug.LogError("CONTRÔLE DU CONTOUR — " + texte);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
