// ============================================================
//  CONTRÔLE — LE VISAGE EST-IL BIEN POSÉ SUR LE CRÂNE ?
// ------------------------------------------------------------
//  Un dessin plat posé sur une sphère : trois choses peuvent rater, et
//  aucune ne se voit en lisant le code.
//
//   - LA PLACE. Trop haut, il monte sur le front ; trop bas, il glisse
//     sous le menton. Les deux points noirs qu'il remplace étaient à
//     0,055 de hauteur, et c'est le seul repère qu'on ait.
//   - LA TAILLE. Trop grand, il déborde de la boule et ses coins se
//     découpent dans le vide ; trop petit, c'est un timbre-poste.
//   - LA PROFONDEUR. À ras de la surface, les coins du plan
//     s'enfoncent dans la sphère et le visage se retrouve amputé.
//
//  On photographie donc l'adversaire portant chaque expression, dans
//  la lumière réelle de la scène, et on regarde.
// ============================================================

using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class TraceVisages
{
    private const string SCENE = "Assets/Scenes/Partie.unity";
    private const string DOSSIER = "Rendus";

    private static readonly string[] EXPRESSIONS =
    {
        "defaut", "observe", "encaisse", "etourdi", "menotte", "boit",
        "protege", "charge", "vise", "soulage", "gagne", "perd",
    };

    [MenuItem("BLANKSHOT/Contrôle — les visages")]
    public static void DepuisLeMenu() { Courir(); }

    public static void EnLigneDeCommande() { Courir(); }

    private static void Courir()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);

        var dispo = Object.FindFirstObjectByType<Disposition>();
        if (dispo == null) { Echouer("Scène incomplète."); return; }

        dispo.Appliquer();
        dispo.PlacerCamera(Disposition.Vue.Principale);

        var cam = Camera.main;
        if (cam == null || dispo.tete == null) { Echouer("Caméra ou tête absente."); return; }

        var visage = dispo.tete.GetComponentInChildren<VisageAdverse>(true);
        if (visage == null)
        {
            Echouer("Aucun visage sur la tête — la planche « defaut » manque-t-elle ?");
            return;
        }

        //  ------------------------------------------------------------
        //  CE QUI EMPÊCHE UN PLAN D'APPARAÎTRE, dans l'ordre où il faut
        //  le vérifier. Chacun de ces états se lit ; aucun ne se devine.
        var racine = dispo.tete.Find("Visage");
        var dessin = visage.transform;
        var peau = visage.GetComponent<MeshRenderer>();

        var etat = new System.Text.StringBuilder();
        etat.AppendLine("ÉTAT DU VISAGE");
        etat.AppendLine("  planche « defaut » chargée : " + VisageAdverse.Disponible());
        etat.AppendLine("  racine allumée             : "
                        + (racine != null && racine.gameObject.activeSelf));
        etat.AppendLine("  dessin allumé              : " + dessin.gameObject.activeInHierarchy);
        etat.AppendLine("  rendu actif                : " + (peau != null && peau.enabled));
        etat.AppendLine("  texture posée              : "
                        + (peau != null && peau.sharedMaterial != null
                           && peau.sharedMaterial.mainTexture != null));

        //  LE SENS DU PLAN, MESURÉ SUR SA NORMALE ET NON SUR SON
        //  ORIENTATION. Ma première version lisait `transform.forward`
        //  et annonçait « on voit sa face » alors qu'on voyait son dos :
        //  le maillage porte sa propre normale, et le demi-tour du
        //  transform la retourne. Les deux sont opposées ici.
        var maille = visage.GetComponent<MeshFilter>();
        var n0 = maille != null && maille.sharedMesh != null
                 && maille.sharedMesh.normals.Length > 0
                 ? maille.sharedMesh.normals[0] : Vector3.forward;

        var versCam = (cam.transform.position - dessin.position).normalized;
        float face = Vector3.Dot(dessin.TransformDirection(n0), versCam);
        etat.AppendLine("  normale vers la caméra     : " + face.ToString("F2")
                        + (face > 0f ? "   (on voit sa FACE)" : "   (on voit son DOS — supprimé)"));
        Debug.Log(etat.ToString());

        Directory.CreateDirectory(DOSSIER);

        //  UN CADRAGE SERRÉ SUR SA TÊTE. La vue de jeu la montre à un
        //  huitième de l'écran : à cette taille, un défaut de placement
        //  d'un demi-centimètre reste invisible. On s'approche.
        var avantPos = cam.transform.position;
        var avantRot = cam.transform.rotation;
        float avantChamp = cam.fieldOfView;

        var t = dispo.tete;
        float rayon = t.lossyScale.y * 0.5f;
        cam.transform.position = t.position + new Vector3(0f, 0f, -rayon * 4.6f);
        cam.transform.LookAt(t.position);
        cam.fieldOfView = 34f;

        const int C = 4, L = 3, T = 300;
        var planche = new Texture2D(C * T, L * T, TextureFormat.RGB24, false);

        for (int i = 0; i < EXPRESSIONS.Length; i++)
        {
            visage.Montrer(EXPRESSIONS[i]);

            //  Une image est posée sur-le-champ : le composant règle sa
            //  matière dans `Montrer`, il n'y a rien à attendre.
            var vue = Photographier(cam, T, T);
            planche.SetPixels((i % C) * T, (L - 1 - i / C) * T, T, T, vue.GetPixels());
            Object.DestroyImmediate(vue);
        }

        planche.Apply();
        File.WriteAllBytes(DOSSIER + "/visages.png", planche.EncodeToPNG());
        Object.DestroyImmediate(planche);

        cam.transform.position = avantPos;
        cam.transform.rotation = avantRot;
        cam.fieldOfView = avantChamp;

        Debug.Log("CONTRÔLE DES VISAGES\n"
                  + "  " + EXPRESSIONS.Length + " expressions\n"
                  + "  rendu : " + DOSSIER + "/visages.png");
    }

    private static Texture2D Photographier(Camera cam, int l, int h)
    {
        var rt = new RenderTexture(l, h, 24, RenderTextureFormat.ARGB32);
        var avant = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = avant;

        var actif = RenderTexture.active;
        RenderTexture.active = rt;
        var img = new Texture2D(l, h, TextureFormat.RGB24, false);
        img.ReadPixels(new Rect(0, 0, l, h), 0, 0);
        img.Apply();
        RenderTexture.active = actif;

        rt.Release();
        Object.DestroyImmediate(rt);
        return img;
    }

    private static void Echouer(string texte)
    {
        Debug.LogError("CONTRÔLE DES VISAGES — " + texte);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
