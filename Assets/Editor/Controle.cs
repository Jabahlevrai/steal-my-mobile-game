// ============================================================
//  CONTRÔLE AUTOMATIQUE DE LA COMPOSITION
// ------------------------------------------------------------
//  Vérifie, chiffres à l'appui, que rien ne sort du cadre ni de la
//  table, et compare les proportions à celles mesurées sur la
//  maquette.
//
//  POURQUOI CE FICHIER EXISTE
//  Trois fois de suite, une correction en a cassé une autre : les
//  objets sortaient du cadre, le bas de la chaise apparaissait en
//  l'air, la tête écrasait le buste. À chaque fois je ne l'ai vu
//  qu'après coup, sur l'image. Ce contrôle transforme « ça a l'air
//  bon » en « voici les huit vérifications, sept passent, une
//  échoue et voici de combien ».
//
//      Unity.exe -batchmode -quit -projectPath "..." \
//                -executeMethod Controle.EnLigneDeCommande
// ============================================================

using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Controle
{
    private const string SCENE = "Assets/Scenes/Partie.unity";

    // Le format du téléphone réel : 1080 x 2400, soit 0,45.
    //
    //  C'était l'erreur la plus coûteuse de ce contrôle : il validait en
    //  9:16 (0,5625) des objets qui sortaient de l'écran d'un téléphone
    //  moderne, plus étroit de 20 %.
    private const float LARGEUR = 540f;
    private const float HAUTEUR = 1200f;

    // Marge de sécurité : un objet à moins de 1,5 % du bord est
    // considéré comme trop juste, même s'il tient techniquement.
    private const float MARGE = 0.015f;

    // Un format plus étroit que le téléphone visé, pour vérifier que la
    // limite calculée à l'exécution fait bien son travail : les objets
    // doivent se resserrer d'eux-mêmes, pas sortir de l'écran.
    private const float FORMAT_ETROIT = 0.42f;

    private static readonly List<string> Echecs = new List<string>();

    [MenuItem("BLANKSHOT/Contrôler la composition")]
    public static void DepuisLeMenu()
    {
        Verifier();
    }

    public static void EnLigneDeCommande()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        Verifier();
    }

    public static void Verifier()
    {
        Echecs.Clear();

        var cam = Camera.main;
        if (cam == null) { Debug.LogError("CONTRÔLE : pas de caméra."); return; }
        cam.aspect = LARGEUR / HAUTEUR;

        var dispo = Object.FindFirstObjectByType<Disposition>();
        var vue = Object.FindFirstObjectByType<VueJeu>();
        if (dispo == null || vue == null) { Debug.LogError("CONTRÔLE : scène incomplète."); return; }

        // On contrôle la vue principale, puis la vue de sélection : une
        // correction faite pour l'une peut casser l'autre, et c'est
        // exactement le genre d'erreur qu'on ne voit qu'après coup.
        dispo.PlacerCamera(Disposition.Vue.Principale);

        var r = new StringBuilder();
        r.AppendLine("=== CONTRÔLE DE LA COMPOSITION ===");
        r.AppendLine();

        // ---- 1. Les seize emplacements ----
        r.AppendLine("-- Emplacements d'objets --");
        VerifierCases(cam, dispo, vue.mesCases, "Moi", r);
        VerifierCases(cam, dispo, vue.sesCases, "Adv", r);
        r.AppendLine();

        // ---- 2. La table ----
        r.AppendLine("-- La table --");
        float bordProche = HauteurEcran(cam, new Vector3(0f, dispo.tableEpaisseur, -dispo.tableProfondeur * 0.5f));
        float bordFond = HauteurEcran(cam, new Vector3(0f, dispo.tableEpaisseur, dispo.tableProfondeur * 0.5f));
        r.AppendLine(Ligne("bord proche visible et haut", bordProche, 0.86f, 0.94f, "de la hauteur"));
        r.AppendLine(Ligne("bord du fond", bordFond, 0.42f, 0.49f, "de la hauteur"));
        r.AppendLine();

        // ---- 3. Le personnage ----
        r.AppendLine("-- Le personnage --");
        if (dispo.tete != null)
        {
            float largeurTete = LargeurApparente(cam, dispo.tete.position, dispo.tailleTete);
            float sommet = HauteurEcran(cam, dispo.tete.position + Vector3.up * dispo.tailleTete * 0.5f);
            r.AppendLine(Ligne("largeur de la tête", largeurTete, 0.20f, 0.27f, "de la largeur (maquette 24,7 %)"));
            r.AppendLine(Ligne("sommet du crâne", sommet, 0.15f, 0.24f, "de la hauteur (maquette 19 %)"));
        }
        if (dispo.buste != null && dispo.tete != null)
        {
            float largeurBuste = LargeurApparente(cam, dispo.buste.position, dispo.largeurBuste);
            float largeurTete = LargeurApparente(cam, dispo.tete.position, dispo.tailleTete);
            float rapport = largeurTete > 0 ? largeurBuste / largeurTete : 0f;
            r.AppendLine(Ligne("buste / tête", rapport, 1.0f, 1.5f, "(maquette 1,10 : le buste est plus large)"));
        }
        r.AppendLine();

        // ---- 4. La chaise ----
        r.AppendLine("-- La chaise --");
        if (dispo.chaise != null)
        {
            // Le bas du dossier doit être caché par la table. On compare
            // sa hauteur d'écran à celle du bord du fond : s'il est
            // AU-DESSUS (valeur plus petite), il flotte en l'air.
            var bas = dispo.chaise.position - Vector3.up * dispo.chaise.localScale.y * 0.5f;
            float hBas = HauteurEcran(cam, bas);
            bool cache = hBas > bordFond;
            r.AppendLine(cache
                ? string.Format("  OK    bas du dossier caché derrière la table ({0:0.###} > {1:0.###})", hBas, bordFond)
                : Echec(string.Format("bas du dossier VISIBLE en l'air ({0:0.###} < {1:0.###} du bord de table)", hBas, bordFond)));
        }
        r.AppendLine();

        // ---- 5. Le fusil ----
        r.AppendLine("-- Le fusil --");
        if (vue.fusil != null)
        {
            float demi = dispo.fusilLongueur * 0.5f;
            float y = dispo.tableEpaisseur + dispo.fusilEpaisseur * 0.5f;
            float crosse = HauteurEcran(cam, new Vector3(0f, y, dispo.fusilDecalage - demi));
            float bout = HauteurEcran(cam, new Vector3(0f, y, dispo.fusilDecalage + demi));
            r.AppendLine(Ligne("longueur à l'écran", crosse - bout, 0.22f, 0.34f, "de la hauteur"));
            // 0,60 est la valeur validée par Jabah. J'avais écrit 0,40 à
            // 0,50 dans ce contrôle : c'est l'attente qui était fausse,
            // pas le réglage.
            r.AppendLine(Ligne("part de la table occupée", dispo.fusilRatioTable, 0.52f, 0.68f, "de la profondeur"));
        }
        r.AppendLine();

        // ---- 5bis. Le jeu entre les objets et le fusil ----
        //  Contrôle ajouté après coup : je vérifiais les bords de
        //  l'écran mais pas la distance au fusil. Résultat, en rentrant
        //  les colonnes pour qu'elles tiennent à l'écran, elles sont
        //  venues frôler l'arme — visible à l'œil, invisible au contrôle.
        float jeuFusil = (dispo.groupeCentre - dispo.groupeEcartX * 0.5f)
                         - dispo.fusilEpaisseur * 0.5f
                         - dispo.tailleObjet * 0.5f;
        r.AppendLine(Ligne("jeu entre objets et fusil", jeuFusil, 0.07f, 0.5f, "unités"));

        // ---- 6. L'écart entre les deux rangées d'un joueur ----
        //  Ce contrôle en remplace un autre, qui vérifiait qu'une bande
        //  restait LIBRE au milieu de la table pour y poser le minuteur
        //  et l'indicateur de cartouches. Ces deux objets sont abandonnés
        //  — ils passeront par l'interface — et la bande a été rendue aux
        //  objets, qui ont presque doublé de longueur.
        //
        //  La contrainte à surveiller n'est donc plus « laisse de la
        //  place au milieu » mais « les deux rangées ne se touchent pas ».
        //  Un contrôle qui protège une intention abandonnée ne protège
        //  plus rien : il échoue sur du travail correct, et on finit par
        //  ne plus le lire.
        r.AppendLine("-- Écart entre les deux rangées d'un joueur --");
        float profondeurCase = dispo.tailleObjet * dispo.objetAllongement;
        r.AppendLine(Ligne("mes rangées", dispo.mesRangeesEcart - profondeurCase,
                           0.05f, 0.60f, "unités"));
        r.AppendLine(Ligne("ses rangées", dispo.sesRangeesEcart - profondeurCase,
                           0.05f, 0.60f, "unités"));

        // ---- 7. La vue de sélection d'objet ----
        r.AppendLine();
        r.AppendLine("-- Vue de sélection d'objet --");
        dispo.PlacerCamera(Disposition.Vue.Objets);
        cam.aspect = LARGEUR / HAUTEUR;

        VerifierCases(cam, dispo, vue.mesCases, "Mes objets (vue rapprochée)", r);

        // Assez gros pour le doigt ? On mesure le plus petit des huit.
        float plusPetit = 1f;
        foreach (var t in vue.mesCases)
        {
            if (t == null) continue;
            var b = t.GetComponent<BoxCollider>();
            float largeur = b != null ? b.size.x * t.lossyScale.x : t.lossyScale.x;
            var centre = b != null ? t.TransformPoint(b.center) : t.position;
            plusPetit = Mathf.Min(plusPetit, LargeurApparente(cam, centre, largeur));
        }
        r.AppendLine(Ligne("plus petit emplacement", plusPetit, 0.09f, 1f,
                           "de la largeur (48 px suffisent au doigt)"));

        // Quelle part de l'image est occupée par autre chose que la table ?
        //
        //  Mon premier test regardait la position du CENTRE de la tête :
        //  il la trouvait au-dessus du bord et concluait « hors cadre »,
        //  alors que le bas du crâne et tout le buste restaient bien
        //  visibles. Erreur classique — mesurer un point plutôt qu'une
        //  étendue.
        //
        //  Le bon indicateur est la hauteur du bord du fond de la table :
        //  au-dessus, c'est le mur et l'adversaire ; en dessous, le jeu.
        float horsTable = HauteurEcran(cam,
            new Vector3(0f, dispo.tableEpaisseur, dispo.tableProfondeur * 0.5f));
        r.AppendLine(Ligne("part de l'image hors de la table", horsTable, 0f, 0.30f,
                           "de la hauteur (0,45 en vue normale)"));

        // ---- 8. Le téléphone le plus étroit ----
        //  Un écran plus allongé montre MOINS en largeur à champ égal.
        //  C'est ce qui m'avait échappé : je validais en 9:16 alors que
        //  les téléphones modernes sont bien plus étroits.
        r.AppendLine();
        r.AppendLine("-- Tenue sur un écran très allongé (format " + FORMAT_ETROIT + ") --");
        cam.aspect = FORMAT_ETROIT;

        // On ne se contente pas de changer la caméra : on refait le
        // placement comme si l'écran était étroit, exactement ce que le
        // jeu fera au démarrage sur un tel téléphone. Sans ça, on
        // testait une disposition calculée pour un écran plus large et
        // on lisait des dépassements qui n'auraient jamais eu lieu.
        float formatDepart = dispo.formatEditeur;
        dispo.formatEditeur = FORMAT_ETROIT;
        dispo.Appliquer();

        dispo.PlacerCamera(Disposition.Vue.Principale);
        VerifierCases(cam, dispo, vue.mesCases, "Vue normale, écran étroit", r);

        dispo.PlacerCamera(Disposition.Vue.Objets);
        VerifierCases(cam, dispo, vue.mesCases, "Vue objets, écran étroit", r);

        // On rend la scène telle qu'on l'a trouvée.
        dispo.formatEditeur = formatDepart;
        dispo.Appliquer();
        cam.aspect = LARGEUR / HAUTEUR;
        dispo.PlacerCamera(dispo.vueActive);

        // ---- Verdict ----
        r.AppendLine();
        if (Echecs.Count == 0)
        {
            r.AppendLine(">>> TOUT PASSE.");
        }
        else
        {
            r.AppendLine(">>> " + Echecs.Count + " PROBLÈME(S) :");
            foreach (var e in Echecs) r.AppendLine("      " + e);
        }

        Debug.Log(r.ToString());
    }

    // ------------------------------------------------------------

    private static void VerifierCases(Camera cam, Disposition d, Transform[] cases, string qui, StringBuilder r)
    {
        if (cases == null) return;

        int horsCadre = 0, horsTable = 0;
        float pire = 0f;
        string pireNom = "";

        for (int i = 0; i < cases.Length; i++)
        {
            var t = cases[i];
            if (t == null) continue;

            // La taille d'un emplacement se lit sur son COLLISIONNEUR,
            // plus sur son échelle : depuis que chacun porte de vrais
            // modèles, son échelle vaut 1 et c'est la boîte tactile qui
            // définit son encombrement. Mesurer l'échelle donnait des
            // emplacements de 1 × 1 × 1 — d'où des dépassements de 20 %
            // qui n'existaient pas.
            var boite = t.GetComponent<BoxCollider>();
            var demi = boite != null
                ? Vector3.Scale(boite.size, t.lossyScale) * 0.5f
                : t.lossyScale * 0.5f;
            var centreBoite = boite != null
                ? t.TransformPoint(boite.center)
                : t.position;

            float minX = 1f, maxX = 0f, minY = 1f, maxY = 0f;

            for (int c = 0; c < 8; c++)
            {
                var coin = centreBoite + new Vector3(
                    ((c & 1) == 0 ? -1f : 1f) * demi.x,
                    ((c & 2) == 0 ? -1f : 1f) * demi.y,
                    ((c & 4) == 0 ? -1f : 1f) * demi.z);

                var v = cam.WorldToViewportPoint(coin);
                minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x);
                float hy = 1f - v.y;
                minY = Mathf.Min(minY, hy); maxY = Mathf.Max(maxY, hy);
            }

            float depassement = Mathf.Max(
                Mathf.Max(MARGE - minX, maxX - (1f - MARGE)),
                Mathf.Max(MARGE - minY, maxY - (1f - MARGE)));

            if (depassement > 0f)
            {
                horsCadre++;
                if (depassement > pire) { pire = depassement; pireNom = qui + "_" + i; }
            }

            // Sur la table ? L'ellipse a pour rayons largeur/2 et profondeur/2.
            float rx = d.tableLargeur * 0.5f;
            float rz = d.tableProfondeur * 0.5f;
            float ex = (Mathf.Abs(centreBoite.x) + demi.x) / rx;
            float ez = (Mathf.Abs(centreBoite.z) + demi.z) / rz;
            if (ex * ex + ez * ez > 1f) horsTable++;
        }

        if (horsCadre == 0 && horsTable == 0)
        {
            r.AppendLine("  OK    " + qui + " : les 8 emplacements sont entiers dans le cadre et sur la table");
        }
        else
        {
            if (horsCadre > 0)
                r.AppendLine(Echec(string.Format("{0} : {1} emplacement(s) sortent du cadre (le pire, {2}, dépasse de {3:0.0} %)",
                    qui, horsCadre, pireNom, pire * 100f)));
            if (horsTable > 0)
                r.AppendLine(Echec(string.Format("{0} : {1} emplacement(s) débordent de la table", qui, horsTable)));
        }
    }

    private static float HauteurEcran(Camera cam, Vector3 monde)
    {
        return 1f - cam.WorldToViewportPoint(monde).y;
    }

    // Largeur apparente d'un objet de diamètre donné, en fraction de
    // la largeur d'écran.
    private static float LargeurApparente(Camera cam, Vector3 centre, float diametre)
    {
        var g = cam.WorldToViewportPoint(centre - cam.transform.right * diametre * 0.5f);
        var dr = cam.WorldToViewportPoint(centre + cam.transform.right * diametre * 0.5f);
        return Mathf.Abs(dr.x - g.x);
    }

    private static string Ligne(string quoi, float valeur, float min, float max, string unite)
    {
        bool ok = valeur >= min && valeur <= max;
        string txt = string.Format("{0,-32} {1,7:0.###}   attendu {2:0.##} a {3:0.##} {4}",
            quoi, valeur, min, max, unite);
        if (ok) return "  OK    " + txt;
        return Echec(txt);
    }

    private static string Echec(string texte)
    {
        Echecs.Add(texte);
        return "  ECHEC " + texte;
    }
}
