// ============================================================
//  DIAGNOSTIC
// ------------------------------------------------------------
//  Affiche la position, la rotation et l'échelle réelles de tous
//  les objets importants de la scène, plus les réglages de la
//  caméra.
//
//  Sert quand Jabah a déplacé des choses à la main : le fichier de
//  scène contient bien ses valeurs, mais éparpillées entre des
//  dizaines de blocs. Ceci les rassemble en une liste lisible.
//
//      Unity.exe -batchmode -quit -projectPath "..." \
//                -executeMethod Diagnostic.EnLigneDeCommande
// ============================================================

using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Diagnostic
{
    private const string SCENE = "Assets/Scenes/Partie.unity";

    [MenuItem("BLANKSHOT/Afficher l'état de la scène")]
    public static void DepuisLeMenu()
    {
        Afficher();
    }

    public static void EnLigneDeCommande()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        Afficher();
    }

    private static void Afficher()
    {
        var s = new StringBuilder();
        s.AppendLine("=== ETAT REEL DE LA SCENE ===");

        var cam = Camera.main;
        if (cam != null)
        {
            s.AppendLine(string.Format(
                "CAMERA   position ({0:0.###} ; {1:0.###} ; {2:0.###})   " +
                "rotation X {3:0.##}   champ {4:0.#}",
                cam.transform.position.x, cam.transform.position.y, cam.transform.position.z,
                cam.transform.eulerAngles.x, cam.fieldOfView));
        }

        string[] noms =
        {
            "Table", "Fusil", "Tete", "Buste", "MainGauche", "MainDroite",
            "Mur", "Sol", "Lampe", "Cadre", "Etagere",
            "Case_Moi_0", "Case_Moi_1", "Case_Moi_2", "Case_Moi_3",
            "Case_Moi_4", "Case_Moi_5", "Case_Moi_6", "Case_Moi_7",
            "Case_Adv_0", "Case_Adv_4",
        };

        foreach (var nom in noms)
        {
            var go = Trouver(nom);
            if (go == null) { s.AppendLine(nom + " : ABSENT"); continue; }

            var t = go.transform;
            s.AppendLine(string.Format(
                "{0,-12} pos ({1,7:0.###} ; {2,6:0.###} ; {3,7:0.###})   " +
                "echelle ({4,6:0.###} ; {5,6:0.###} ; {6,6:0.###})",
                nom, t.position.x, t.position.y, t.position.z,
                t.localScale.x, t.localScale.y, t.localScale.z));
        }

        // Le détail du fusil : quinze pièces, et une seule mal placée
        // suffit à casser la lecture de l'arme.
        var fusil = Trouver("Fusil");
        if (fusil != null)
        {
            // Le dessus du plateau, mesuré et non supposé : le cylindre
            // d'Unity fait DEUX unités de haut, pas une. Une pièce du
            // fusil sous cette ligne est invisible, quoi que dise sa
            // position.
            float dessusTable = 0f;
            var table = Trouver("Table");
            if (table != null)
            {
                var rt = table.GetComponent<Renderer>();
                if (rt != null) dessusTable = rt.bounds.max.y;
            }

            s.AppendLine();
            s.AppendLine("=== PIECES DU FUSIL ===");
            s.AppendLine(string.Format("dessus du plateau : y = {0:0.###}", dessusTable));
            s.AppendLine(string.Format("ancre        rotation ({0:0.#} ; {1:0.#} ; {2:0.#})   echelle {3:0.##}",
                fusil.transform.eulerAngles.x, fusil.transform.eulerAngles.y,
                fusil.transform.eulerAngles.z, fusil.transform.localScale.x));

            foreach (var enfant in fusil.GetComponentsInChildren<Transform>(true))
            {
                if (enfant == fusil.transform) continue;

                var mr = enfant.GetComponent<MeshRenderer>();
                if (mr == null) continue;

                // Les limites RÉELLES dans le monde, mesurées par Unity.
                // Calculer à la main l'encombrement d'une pièce tournée et
                // mise à l'échelle mène à l'erreur : localScale s'applique
                // AVANT la rotation, et lossyScale ne dit pas l'emprise.
                var b = mr.bounds;
                s.AppendLine(string.Format(
                    "  {0,-12} z {1,6:0.###}→{2,6:0.###}   hauteur {3,6:0.###}→{4,6:0.###}" +
                    "   {5}   #{6}",
                    enfant.name, b.min.z, b.max.z, b.min.y, b.max.y,
                    b.max.y > dessusTable ? "sort de " + (b.max.y - dessusTable).ToString("0.###")
                                          : "*** ENFOUI ***",
                    mr.sharedMaterial == null ? "SANS MATIERE"
                        : ColorUtility.ToHtmlStringRGB(mr.sharedMaterial.color)
                          + "  " + (mr.sharedMaterial.shader == null
                                    ? "SANS SHADER" : mr.sharedMaterial.shader.name)));
            }
        }

        EchelleDuMonde(s);
        QuiMasque("Crosse", s);

        // Un objet est-il visiblement deforme ? Utile pour reperer une
        // tete ovale au lieu de ronde.
        var tete = Trouver("Tete");
        if (tete != null)
        {
            var e = tete.transform.localScale;
            float ecart = Mathf.Max(e.x, e.y, e.z) - Mathf.Min(e.x, e.y, e.z);
            s.AppendLine();
            s.AppendLine(ecart > 0.01f
                ? string.Format("ATTENTION : la tete n'est PAS ronde, ecart de {0:0.###} entre ses axes.", ecart)
                : "La tete est parfaitement ronde.");
        }

        Debug.Log(s.ToString());
    }

    // ------------------------------------------------------------
    //  L'ÉCHELLE DU MONDE
    // ------------------------------------------------------------
    //  Traduit les tailles de la scène en centimètres, en prenant le
    //  FUSIL comme mètre étalon : un fusil à pompe fait 105 cm, c'est
    //  le seul objet du jeu dont on connaisse la vraie taille.
    //
    //  À quoi ça sert : le jour où une main devra saisir l'arme ou
    //  prendre un objet, les trois doivent être à la même échelle. Une
    //  main de 40 cm ne tient rien de crédible, et on ne s'en aperçoit
    //  qu'une fois l'animation faite. Autant le savoir avant.
    //
    //  Repères d'un adulte, pour comparer :
    //      main            19 cm de long, 9 de large
    //      canette         12 cm de haut, 6,6 de diamètre
    //      téléphone       15 x 7 cm
    //      menottes        20 cm

    private const float FUSIL_REEL_CM = 105f;

    private static void EchelleDuMonde(StringBuilder s)
    {
        var fusil = Trouver("Fusil");
        if (fusil == null) return;

        var b = Encombrement(fusil);
        float longueurFusil = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (longueurFusil < 0.001f) return;

        float cm = FUSIL_REEL_CM / longueurFusil;

        s.AppendLine();
        s.AppendLine("=== ECHELLE DU MONDE ===");
        s.AppendLine(string.Format(
            "fusil : {0:0.###} unités pour {1:0} cm   →   1 unité = {2:0.#} cm",
            longueurFusil, FUSIL_REEL_CM, cm));
        s.AppendLine();

        Mesurer(s, "Fusil", cm, "long 105");
        Mesurer(s, "MainGauche", cm, "19 x 9 x 4");
        Mesurer(s, "MaMainGauche", cm, "19 x 9 x 4");
        Mesurer(s, "Tete", cm, "22 de large");
        Mesurer(s, "Buste", cm, "45 de large");

        // Un emplacement par objet : ce sont eux qu'une main devra
        // prendre, donc ce sont eux qui doivent être à l'échelle.
        for (int i = 0; i < 8; i++) Mesurer(s, "Case_Moi_" + i, cm, null);
    }

    private static void Mesurer(StringBuilder s, string nom, float cm, string attendu)
    {
        var go = Trouver(nom);
        if (go == null) { s.AppendLine(string.Format("  {0,-14} ABSENT", nom)); return; }

        var b = Encombrement(go);
        if (b.size.sqrMagnitude < 1e-8f) { s.AppendLine(string.Format("  {0,-14} rien de visible", nom)); return; }

        string quoi = "";
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            var racine = r.transform;
            while (racine.parent != null && racine.parent != go.transform) racine = racine.parent;
            if (racine.name.StartsWith("Modele_")) { quoi = racine.name.Substring(7); break; }
        }

        s.AppendLine(string.Format(
            "  {0,-14} {1,5:0.#} x {2,5:0.#} x {3,5:0.#} cm   {4}{5}",
            nom, b.size.x * cm, b.size.y * cm, b.size.z * cm,
            quoi, attendu == null ? "" : "   (réel : " + attendu + ")"));
    }

    // L'encombrement réel : seuls les rendus ALLUMÉS comptent. Chaque
    // emplacement porte les sept objets du jeu, six éteints — les
    // compter tous donnerait la taille du plus gros, pas de celui qu'on
    // voit.
    private static Bounds Encombrement(GameObject go)
    {
        var b = new Bounds(go.transform.position, Vector3.zero);
        bool premier = true;

        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (premier) { b = r.bounds; premier = false; }
            else b.Encapsulate(r.bounds);
        }

        return premier ? new Bounds(go.transform.position, Vector3.zero) : b;
    }

    // ------------------------------------------------------------
    //  QUI MASQUE QUOI
    // ------------------------------------------------------------
    //  Une pièce peut être parfaitement modelée, bien placée, bien
    //  colorée — et invisible parce qu'une autre est devant. À l'œil,
    //  ça ressemble exactement à une pièce absente.
    //
    //  On tire un rayon de la caméra vers le dessus de la pièce et on
    //  liste ce qu'il traverse avant d'y arriver. Pas de collisions
    //  nécessaires : on teste les limites des rendus.

    private static void QuiMasque(string nomPiece, StringBuilder s)
    {
        var cam = Camera.main;
        var piece = Trouver(nomPiece);
        if (cam == null || piece == null) return;

        var mrPiece = piece.GetComponent<Renderer>();
        if (mrPiece == null) return;

        // On vise le sommet de la pièce : le point le plus exposé.
        var vise = new Vector3(mrPiece.bounds.center.x,
                               mrPiece.bounds.max.y - 0.005f,
                               mrPiece.bounds.center.z);
        var depart = cam.transform.position;
        var rayon = new Ray(depart, (vise - depart).normalized);
        float distanceCible = Vector3.Distance(depart, vise);

        s.AppendLine();
        s.AppendLine("=== CE QUI PASSE DEVANT " + nomPiece.ToUpper() + " ===");
        s.AppendLine(string.Format("caméra → sommet de la pièce : {0:0.###} de distance", distanceCible));

        bool trouve = false;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.gameObject == piece || !r.enabled) continue;

            float d;
            if (!r.bounds.IntersectRay(rayon, out d)) continue;
            if (d >= distanceCible) continue;   // derrière la pièce, sans effet

            trouve = true;
            s.AppendLine(string.Format("  {0,-16} coupe le rayon à {1:0.###}   (dessus à y {2:0.###})",
                r.gameObject.name, d, r.bounds.max.y));
        }

        if (!trouve) s.AppendLine("  rien : la pièce est dégagée.");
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
