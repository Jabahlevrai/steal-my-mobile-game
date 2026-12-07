// ============================================================
//  LES LETTRES SUR LES MAINS — un instrument, pas une décoration
// ------------------------------------------------------------
//  Chaque main porte une étiquette de deux caractères qui dit dans
//  QUELLE POSE elle se croit. « MR » quand elle est au repos, un
//  autre code dès qu'un scénario la prend en charge.
//
//  À quoi ça sert : on peut regarder une planche de contact et voir
//  d'un coup d'œil si la bonne pose part au bon moment — au lieu de
//  juger une silhouette et de se convaincre qu'elle a l'air juste.
//  C'est la même idée que le reste des contrôles : lire un signe
//  écrit plutôt qu'interpréter une image.
//
//  IL N'Y A AUCUN TEXTE 3D DANS CE PROJET — ni police, ni
//  TextMeshPro. Les lettres sont donc faites en barres, comme
//  l'écran du téléphone. Sept segments suffisent pour un chiffre
//  mais pas pour un M ni un R : il en faut QUATORZE, avec les
//  quatre diagonales et les deux montants du milieu. C'est le
//  vocabulaire standard des afficheurs alphanumériques, il ne
//  s'invente pas et se relit d'un coup d'œil.
//
//  POURQUOI PAS UNE ÉTIQUETTE DESSINÉE PAR-DESSUS L'IMAGE. C'était
//  la solution facile — `GUI.Label` est déjà utilisé partout dans
//  VueJeu. Mais `Planches` et `CaptureEcran` fabriquent leurs images
//  avec `cam.Render()`, qui ne dessine QUE la scène : l'IMGUI n'y
//  apparaît pas. L'instrument aurait été invisible exactement là où
//  on en a besoin.
//
//  TROIS PIÈGES DU DÉPÔT, ÉVITÉS ICI EXPRÈS :
//
//   - Les mains ont une échelle qui n'est pas uniforme
//     (0,34 × 0,26 × 0,40) — c'est le défaut que l'écran du
//     téléphone avait déjà rencontré, et il est PIRE ici. Une
//     étiquette enfant qui se tourne vers la caméra ne serait pas
//     seulement étirée : ses axes ne coïncidant plus avec ceux de la
//     main, elle serait CISAILLÉE, et aucune correction d'échelle ne
//     rattrape un cisaillement. L'étiquette n'est donc PAS fille de
//     la main : elle est sa sœur, et elle la suit.
//
//   - `Disposition.Peindre` repeint TOUS les enfants. La racine
//     s'appelle « Lettres » et ce nom est dans `PAS_REPEINT` : sans
//     ça les barres prendraient la couleur de la main et
//     disparaîtraient dedans.
//
//   - La matière est NON ÉCLAIRÉE. La scène est volontairement
//     sombre, et Jabah a refusé qu'on éclaire les mains pendant la
//     visée. Un instrument qu'on ne peut lire que dans les scènes
//     claires ne sert à rien.
//
//  ET LE PIÈGE PROPRE À UN AFFICHEUR : IL EST SYMÉTRIQUE.
//  L'écran du téléphone le dit déjà — un « 2 » retourné est un « 5 »
//  parfaitement valide. Pour des lettres c'est pire : un instrument
//  qui se lit en miroir mentirait poliment sur tout ce qu'il annonce.
//  L'étiquette se tourne donc vers la caméra en plaçant son DOS du
//  côté opposé, jamais par un miroir d'échelle.
//
//  CE POINT N'EST PAS ENCORE VÉRIFIÉ PAR UN OUTIL. Il le sera par un
//  `TraceLettres` qui rendra une image d'un code choisi exprès pour
//  n'être pas son propre miroir — « MM » resterait « MM » retourné et
//  ne prouverait rien. Tant que cet outil n'existe pas, ce fichier
//  repose sur un raisonnement, pas sur une mesure.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

public static class LettresMains
{
    //  Le code que porte une main qui ne fait rien. C'est celui qu'on
    //  doit voir entre deux actions, et le seul qui doive revenir.
    public const string REPOS = "MR";

    // ------------------------------------------------------------
    //  POSER UNE ÉTIQUETTE SUR UNE MAIN
    // ------------------------------------------------------------
    //  Idempotent : appelé deux fois sur la même main, il rend la
    //  même étiquette au lieu d'en empiler une seconde. `Appliquer`
    //  de Disposition repasse à chaque coup de curseur dans
    //  l'éditeur — sans ça on accumulerait des dizaines d'étiquettes
    //  superposées sans jamais s'en apercevoir.

    public static EtiquetteMain Poser(Transform main)
    {
        if (main == null) return null;

        var existante = Trouver(main);
        if (existante != null) return existante;

        var go = new GameObject("Lettres");
        go.transform.SetParent(main.parent, false);

        var e = go.AddComponent<EtiquetteMain>();
        e.main = main;
        e.Construire();
        e.Montrer(REPOS);
        return e;
    }

    //  L'étiquette est SŒUR de la main, pas fille : on la retrouve donc
    //  en parcourant la fratrie, et on l'identifie par la main qu'elle
    //  déclare suivre. Chercher par le nom marcherait aujourd'hui et
    //  casserait le jour où deux mains vivent sous le même parent —
    //  c'est justement le cas de MainGauche et MainDroite.
    public static EtiquetteMain Trouver(Transform main)
    {
        if (main == null) return null;

        var parent = main.parent;
        if (parent == null) return null;

        for (int i = 0; i < parent.childCount; i++)
        {
            var e = parent.GetChild(i).GetComponent<EtiquetteMain>();
            if (e != null && e.main == main) return e;
        }
        return null;
    }

    //  Retirer proprement — l'instrument doit pouvoir s'éteindre sans
    //  laisser de trace, sinon on finit par livrer un jeu couvert de
    //  lettres.
    public static void Retirer(Transform main)
    {
        var e = Trouver(main);
        if (e == null) return;

        if (Application.isPlaying) Object.Destroy(e.gameObject);
        else Object.DestroyImmediate(e.gameObject);
    }

    // ------------------------------------------------------------
    //  QUEL CODE POUR QUEL SCENARIO
    // ------------------------------------------------------------
    //  Tous les scenarios passent par `VueJeu.Jouer`, et chacun porte
    //  un nom. La table est donc ICI, en un seul endroit, plutot que
    //  semee dans vingt appels — c est la meme raison qui a fait
    //  rassembler les instants du son dans VueJeu.
    //
    //  A QUI SONT LES MAINS. On le lit dans le nom : un scenario qui
    //  commence par « je », « j » ou « on me » est le mien, un
    //  scenario en « il » est le sien. C est une regle sur du texte,
    //  donc fragile — mais l alternative etait de faire passer le
    //  camp par vingt signatures, et une erreur de camp SE VOIT
    //  immediatement sur l ecran, alors qu une erreur de signature se
    //  serait glissee partout.
    //
    //  UN NOM INCONNU DONNE « ?? », JAMAIS « MR ». Une main qui bouge
    //  en affichant « au repos » serait un instrument qui ment, et
    //  c est precisement le defaut qu on cherche a eviter : une valeur
    //  par defaut qui signifie deja quelque chose est un piege.

    public enum Camp { Moi, Lui, LesDeux, Aucun }

    private struct Pose
    {
        public string code;
        public Camp camp;
        public Pose(string c, Camp q) { code = c; camp = q; }
    }

    //  « -- » veut dire : ce scenario ne touche pas aux mains. Ce n est
    //  pas la meme chose que « au repos », et surtout pas la meme chose
    //  qu inconnu.
    private static readonly System.Collections.Generic.Dictionary<string, Pose> TABLE =
        new System.Collections.Generic.Dictionary<string, Pose>
    {
        { "je tire",                     new Pose("TI", Camp.Moi) },
        { "il tire",                     new Pose("TI", Camp.Lui) },
        { "je bois le soda",             new Pose("SO", Camp.Moi) },
        { "il boit le soda",             new Pose("SO", Camp.Lui) },
        { "je regarde a la loupe",       new Pose("LO", Camp.Moi) },
        { "il regarde a la loupe",       new Pose("LO", Camp.Lui) },
        { "j'inverse",                   new Pose("IN", Camp.Moi) },
        { "il inverse",                  new Pose("IN", Camp.Lui) },
        { "je consulte le telephone",    new Pose("TE", Camp.Moi) },
        { "il consulte son telephone",   new Pose("TE", Camp.Lui) },
        { "je bois la potion",           new Pose("PO", Camp.Moi) },
        { "il boit la potion",           new Pose("PO", Camp.Lui) },
        { "j'hypercharge l'arme",        new Pose("HY", Camp.Moi) },
        { "il hypercharge l'arme",       new Pose("HY", Camp.Lui) },
        { "on me menotte",               new Pose("ME", Camp.Moi) },
        { "il est menotte",              new Pose("ME", Camp.Lui) },
        { "on me libere",                new Pose("LI", Camp.Moi) },
        { "il est libere",               new Pose("LI", Camp.Lui) },
        { "il encaisse un coup",         new Pose("EN", Camp.Lui) },
        { "il encaisse une hypercharge", new Pose("EN", Camp.Lui) },
        { "le fusil change de main",     new Pose("CM", Camp.LesDeux) },

        { "l'arme tombe sur la table",   new Pose("--", Camp.Aucun) },
        { "le bouclier encaisse",        new Pose("--", Camp.Aucun) },
        { "le bouclier renonce",         new Pose("--", Camp.Aucun) },
        { "le sort me designe",          new Pose("--", Camp.Aucun) },
        { "le sort le designe",          new Pose("--", Camp.Aucun) },
        { "le coffre arrive",            new Pose("--", Camp.Aucun) },
        { "le coffre s'ouvre",           new Pose("--", Camp.Aucun) },
        { "le coffre se referme",        new Pose("--", Camp.Aucun) },
        { "un objet se presente",        new Pose("--", Camp.Aucun) },
        { "il rejoint sa place",         new Pose("--", Camp.Aucun) },
    };

    //  LE NOM EST RAMENE A SA FORME NUE avant d etre cherche : sans
    //  accents, en minuscules, et sans ce qui suit un tiret. « je tire
    //  sur l autre — reelle » et « je tire sur moi-meme — vide » sont
    //  la meme pose des mains ; les distinguer aurait demande quatre
    //  entrees qui disent toutes « TI ».
    public static string FormeNue(string nom)
    {
        if (string.IsNullOrEmpty(nom)) return "";

        int tiret = nom.IndexOf('—');
        if (tiret >= 0) nom = nom.Substring(0, tiret);

        nom = nom.Trim().ToLowerInvariant();

        var sb = new System.Text.StringBuilder(nom.Length);
        foreach (char c in nom.Normalize(System.Text.NormalizationForm.FormD))
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(c);

        return sb.ToString();
    }

    //  Le code d un scenario, et le camp concerne. `connu` dit si la
    //  table savait repondre — le seul moyen de distinguer « rien a
    //  faire » de « je n en sais rien ».
    public static string CodeDe(string nomDuScenario, out Camp camp, out bool connu)
    {
        string nu = FormeNue(nomDuScenario);

        foreach (var entree in TABLE)
        {
            if (nu.StartsWith(entree.Key))
            {
                camp = entree.Value.camp;
                connu = true;
                return entree.Value.code;
            }
        }

        camp = Camp.LesDeux;
        connu = false;
        return "??";
    }

    //  ANNONCER CE QUE LE SCENARIO VA FAIRE AUX MAINS.
    //  Appele une fois, au depart, depuis `VueJeu.Jouer` — le seul
    //  passage oblige de tous les scenarios.
    public static void Annoncer(string nomDuScenario, Transform mesMains0,
                                Transform mesMains1, Transform sesMains0,
                                Transform sesMains1)
    {
        Camp camp;
        bool connu;
        string code = CodeDe(nomDuScenario, out camp, out connu);

        //  Un scenario qui ne touche pas aux mains les laisse comme
        //  elles sont. Les remettre a « MR » ici effacerait un « ME »
        //  parfaitement exact : une main menottee reste menottee
        //  pendant que le coffre arrive.
        if (connu && camp == Camp.Aucun) return;

        if (camp == Camp.Moi || camp == Camp.LesDeux)
        {
            Dire(mesMains0, code);
            Dire(mesMains1, code);
        }

        if (camp == Camp.Lui || camp == Camp.LesDeux)
        {
            Dire(sesMains0, code);
            Dire(sesMains1, code);
        }
    }

    public static void Dire(Transform main, string code)
    {
        var e = Trouver(main);
        if (e != null) e.Montrer(code);
    }
}

// ============================================================
//  L'ÉTIQUETTE ELLE-MÊME
// ============================================================

[ExecuteAlways]
public class EtiquetteMain : MonoBehaviour
{
    // ------------------------------------------------------------
    //  LES QUATORZE SEGMENTS
    // ------------------------------------------------------------
    //
    //        ---- a ----
    //       | \    |    / |
    //       f  h   i   j  b
    //       |   \  |  /   |
    //        -g1-     -g2-
    //       |   /  |  \   |
    //       e  k   l   m  c
    //       | /    |    \ |
    //        ---- d ----
    //
    //  L'ordre des bits est celui-là, et les masques plus bas s'y
    //  réfèrent. Il est écrit une fois ici : une table de masques
    //  dont on ne sait plus dans quel ordre elle se lit est une table
    //  perdue.

    private static readonly string[] ORDRE =
        { "a", "b", "c", "d", "e", "f", "g1", "g2", "h", "i", "j", "k", "l", "m" };

    private const int A = 1 << 0, B = 1 << 1, C = 1 << 2, D = 1 << 3;
    private const int E = 1 << 4, F = 1 << 5, G1 = 1 << 6, G2 = 1 << 7;
    private const int H = 1 << 8, I = 1 << 9, J = 1 << 10;
    private const int K = 1 << 11, L = 1 << 12, M = 1 << 13;

    //  L'alphabet. Rien d'inventé : c'est la table standard d'un
    //  afficheur à quatorze segments. Les chiffres sont là aussi,
    //  parce qu'un code de pose finira par vouloir en porter un.
    private static readonly Dictionary<char, int> ALPHABET = new Dictionary<char, int>
    {
        { 'A', A|B|C|E|F|G1|G2 },   { 'B', A|B|C|D|G2|I|L },
        { 'C', A|D|E|F },           { 'D', A|B|C|D|I|L },
        { 'E', A|D|E|F|G1|G2 },     { 'F', A|E|F|G1 },
        { 'G', A|C|D|E|F|G2 },      { 'H', B|C|E|F|G1|G2 },
        { 'I', A|D|I|L },           { 'J', B|C|D|E },
        { 'K', E|F|G1|J|M },        { 'L', D|E|F },
        { 'M', B|C|E|F|H|J },       { 'N', B|C|E|F|H|M },
        { 'O', A|B|C|D|E|F },       { 'P', A|B|E|F|G1|G2 },
        { 'Q', A|B|C|D|E|F|M },     { 'R', A|B|E|F|G1|G2|M },
        { 'S', A|C|D|F|G1|G2 },     { 'T', A|I|L },
        { 'U', B|C|D|E|F },         { 'V', E|F|J|K },
        { 'W', B|C|E|F|K|M },       { 'X', H|J|K|M },
        { 'Y', H|J|L },             { 'Z', A|D|J|K },

        { '0', A|B|C|D|E|F },       { '1', B|C },
        { '2', A|B|D|E|G1|G2 },     { '3', A|B|C|D|G1|G2 },
        { '4', B|C|F|G1|G2 },       { '5', A|C|D|F|G1|G2 },
        { '6', A|C|D|E|F|G1|G2 },   { '7', A|B|C },
        { '8', A|B|C|D|E|F|G1|G2 }, { '9', A|B|C|D|F|G1|G2 },

        { '-', G1|G2 },             { ' ', 0 },
        { '?', A|B|G2|L },
    };

    //  Deux caractères : c'est ce qui tient au-dessus d'une main sans
    //  la couvrir, et deux lettres suffisent à nommer une pose.
    public const int CARACTERES = 2;

    // --- Les mesures, en unités du monde ---
    private const float HAUTEUR_CAR = 0.300f;   // hauteur d'un caractère
    private const float LARGEUR_CAR = 0.185f;   // demi-largeur × 2
    private const float ECART = 0.075f;         // blanc entre deux caractères
    private const float TRAIT = 0.045f;         // épaisseur d'une barre
    private const float RELIEF = 0.020f;        // épaisseur dans la profondeur
    private const float AU_DESSUS = 0.55f;      // de combien elle flotte

    //  PUBLIQUE : `TraceLettres` compare la couleur qu'il mesure dans
    //  l'image à celle-ci. Une constante recopiée dans le contrôle
    //  serait la même valeur écrite deux fois, et le jour où l'une
    //  bouge l'autre ment.
    public static readonly Color ENCRE = new Color(0.99f, 0.86f, 0.30f);

    [Tooltip("La main que cette étiquette suit. Elle n'en est PAS fille : " +
             "une main a une échelle qui n'est pas uniforme.")]
    public Transform main;

    //  Les barres, rangées par caractère puis par segment. On les tient
    //  ici plutôt que de les rechercher par nom à chaque changement :
    //  `Montrer` peut être appelé à chaque image d'un scénario.
    private readonly List<Transform[]> barres = new List<Transform[]>();

    private string codeAffiche;

    // ------------------------------------------------------------
    //  FABRIQUER LES BARRES
    // ------------------------------------------------------------

    void OnEnable() { Construire(); }

    public void Construire()
    {
        if (barres.Count > 0) return;

        //  RECOLLER AVANT DE REFABRIQUER. `barres` n'est pas sérialisé :
        //  après chaque recompilation il est vide alors que les barres,
        //  elles, sont toujours dans la scène. Refabriquer d'office en
        //  empilerait un jeu par recompilation — invisible à l'œil,
        //  puisqu'elles se superposent exactement.
        if (transform.childCount > 0)
        {
            for (int n = 0; n < transform.childCount; n++)
            {
                var car = transform.GetChild(n);
                var reprises = new Transform[ORDRE.Length];
                for (int i = 0; i < ORDRE.Length; i++)
                    reprises[i] = car.Find(ORDRE[i]);
                barres.Add(reprises);
            }
            return;
        }

        //  Le dessin se fait dans le plan XY : +X à droite, +Y en haut,
        //  et l'épaisseur part vers +Z. L'étiquette tournera ensuite son
        //  +Z À L'OPPOSÉ de la caméra, donc on la regarde par sa face
        //  -Z — celle où la gauche est à gauche.
        float demiL = LARGEUR_CAR * 0.5f;
        float demiH = HAUTEUR_CAR * 0.5f;

        float total = CARACTERES * LARGEUR_CAR + (CARACTERES - 1) * ECART;
        float depart = -total * 0.5f + demiL;

        for (int n = 0; n < CARACTERES; n++)
        {
            var racine = new GameObject("Car" + n);
            racine.transform.SetParent(transform, false);
            racine.transform.localPosition =
                new Vector3(depart + n * (LARGEUR_CAR + ECART), 0f, 0f);

            var t = racine.transform;
            var mesBarres = new Transform[ORDRE.Length];

            //  Les longueurs sont RÉDUITES DE L'ÉPAISSEUR : deux barres
            //  qui se touchent bout à bout à angle droit se recouvrent
            //  sur un carré de la taille du trait, et le coin devient
            //  un pâté. C'est visible dès qu'on regarde un 8.
            float longue = LARGEUR_CAR - TRAIT;
            float haute = demiH - TRAIT;
            float diagX = demiL - TRAIT * 0.5f;
            float diagY = demiH - TRAIT * 0.5f;
            float diagL = Mathf.Sqrt(diagX * diagX + diagY * diagY) - TRAIT;
            float pente = Mathf.Atan2(diagY, diagX) * Mathf.Rad2Deg;

            mesBarres[0]  = Barre(t, "a",  new Vector3(0f, demiH, 0f), 0f, longue);
            mesBarres[1]  = Barre(t, "b",  new Vector3(demiL, demiH * 0.5f, 0f), 90f, haute);
            mesBarres[2]  = Barre(t, "c",  new Vector3(demiL, -demiH * 0.5f, 0f), 90f, haute);
            mesBarres[3]  = Barre(t, "d",  new Vector3(0f, -demiH, 0f), 0f, longue);
            mesBarres[4]  = Barre(t, "e",  new Vector3(-demiL, -demiH * 0.5f, 0f), 90f, haute);
            mesBarres[5]  = Barre(t, "f",  new Vector3(-demiL, demiH * 0.5f, 0f), 90f, haute);
            mesBarres[6]  = Barre(t, "g1", new Vector3(-demiL * 0.5f, 0f, 0f), 0f, demiL - TRAIT);
            mesBarres[7]  = Barre(t, "g2", new Vector3(demiL * 0.5f, 0f, 0f), 0f, demiL - TRAIT);
            mesBarres[8]  = Barre(t, "h",  new Vector3(-demiL * 0.5f, demiH * 0.5f, 0f), -pente, diagL);
            mesBarres[9]  = Barre(t, "i",  new Vector3(0f, demiH * 0.5f, 0f), 90f, haute);
            mesBarres[10] = Barre(t, "j",  new Vector3(demiL * 0.5f, demiH * 0.5f, 0f), pente, diagL);
            mesBarres[11] = Barre(t, "k",  new Vector3(-demiL * 0.5f, -demiH * 0.5f, 0f), pente, diagL);
            mesBarres[12] = Barre(t, "l",  new Vector3(0f, -demiH * 0.5f, 0f), 90f, haute);
            mesBarres[13] = Barre(t, "m",  new Vector3(demiL * 0.5f, -demiH * 0.5f, 0f), -pente, diagL);

            barres.Add(mesBarres);
        }
    }

    //  Une barre couchée le long de +X, qu'on fait ensuite pivoter
    //  autour de Z. Un seul cas à écrire au lieu de trois — horizontal,
    //  vertical, diagonal —, donc une seule occasion de se tromper.
    private static Transform Barre(Transform parent, string nom, Vector3 ou,
                                   float angle, float longueur)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = ou;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        go.transform.localScale = new Vector3(Mathf.Max(longueur, TRAIT), TRAIT, RELIEF);

        go.AddComponent<MeshFilter>().sharedMesh = Formes.BoiteArrondie(0.2f, 2);

        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = MatiereEncre();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;

        go.SetActive(false);
        return go.transform;
    }

    private static Material encre;

    //  Le nom du nuanceur retenu, lisible par les contrôles.
    public static string nuanceur = "(pas encore demandé)";

    private static Material MatiereEncre()
    {
        if (encre != null) return encre;

        //  Non éclairée, comme l'éclair de bouche : la scène est sombre
        //  et un instrument doit rester lisible dedans.
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");

        encre = new Material(sh);
        if (encre.HasProperty("_BaseColor")) encre.SetColor("_BaseColor", ENCRE);
        if (encre.HasProperty("_Color")) encre.SetColor("_Color", ENCRE);

        //  QUEL NUANCEUR A RÉELLEMENT ÉTÉ TROUVÉ. Les trois lignes
        //  au-dessus se rattrapent l'une l'autre en silence : si la
        //  première échoue on finit sur un nuanceur ÉCLAIRÉ, et les
        //  lettres sortent noires dans une pièce sombre sans que rien
        //  ne l'annonce. C'est exactement ce qui est arrivé.
        nuanceur = sh != null ? sh.name : "AUCUN";
        return encre;
    }

    // ------------------------------------------------------------
    //  AFFICHER UN CODE
    // ------------------------------------------------------------

    public string Code { get { return codeAffiche; } }

    public void Montrer(string code)
    {
        //  RIEN A FAIRE SI LE CODE NE CHANGE PAS. `RemettreLaMain`
        //  repasse a chaque image tant que rien ne s anime : sans cette
        //  ligne on eteindrait et rallumerait vingt-huit barres
        //  soixante fois par seconde pour afficher la meme chose.
        if (codeAffiche == code && barres.Count > 0) return;

        if (barres.Count == 0) Construire();

        //  Un code trop long est TRONQUÉ ET SIGNALÉ, pas accepté en
        //  silence : « MENOTTES » qui s'afficherait « ME » aurait l'air
        //  parfaitement normal, et on lirait un code pour un autre.
        if (code == null) code = "";
        code = code.ToUpperInvariant();

        if (code.Length > CARACTERES)
        {
            Debug.LogWarning("LETTRES : « " + code + " » dépasse " + CARACTERES
                             + " caractères, il sera tronqué.");
            code = code.Substring(0, CARACTERES);
        }

        codeAffiche = code;

        for (int n = 0; n < barres.Count; n++)
        {
            char c = n < code.Length ? code[n] : ' ';

            int masque;
            if (!ALPHABET.TryGetValue(c, out masque))
            {
                //  Un caractère inconnu montre un point d'interrogation
                //  plutôt que rien. Une étiquette vide se confond avec
                //  une étiquette éteinte — et « éteinte » veut déjà dire
                //  quelque chose.
                masque = ALPHABET['?'];
            }

            var mes = barres[n];
            for (int i = 0; i < mes.Length; i++)
            {
                if (mes[i] == null) continue;
                bool vive = (masque & (1 << i)) != 0;
                if (mes[i].gameObject.activeSelf != vive)
                    mes[i].gameObject.SetActive(vive);
            }
        }
    }

    // ------------------------------------------------------------
    //  SE TENIR DROIT, AU-DESSUS DE LA MAIN, FACE À LA CAMÉRA
    // ------------------------------------------------------------
    //  En LateUpdate : les scénarios déplacent les mains dans Update,
    //  et une étiquette placée avant eux traînerait d'une image
    //  derrière sa main. Sur un geste rapide ça se voit.

    void LateUpdate() { Recaler(); }

    //  PUBLIQUE, ET C'EST VOLONTAIRE. En ligne de commande l'éditeur ne
    //  fait pas forcément tourner `LateUpdate` avant qu'un contrôle
    //  demande une image : l'étiquette serait photographiée à sa
    //  position de la veille. Un outil qui mesure une étiquette doit
    //  pouvoir la recaler lui-même, sans attendre une boucle de jeu.
    public void Recaler()
    {
        var oeil = Camera.main;
        if (oeil == null || main == null) return;

        transform.position = main.position + Vector3.up * AU_DESSUS;

        //  LE DOS VERS LA CAMÉRA, PAS UN MIROIR. `LookRotation` fait
        //  pointer +Z dans la direction qu'on lui donne ; on lui donne
        //  donc le sens caméra → étiquette, et on regarde la face -Z,
        //  celle où le dessin n'est pas retourné. Obtenir le même
        //  résultat en inversant une échelle donnerait une image en
        //  miroir : « R » deviendrait un signe qui n'est plus une
        //  lettre, mais « MM » resterait « MM » et on ne verrait rien.
        Vector3 versMoi = transform.position - oeil.transform.position;
        if (versMoi.sqrMagnitude > 1e-6f)
            transform.rotation = Quaternion.LookRotation(versMoi, Vector3.up);

        //  L'échelle du parent — celui de la main, pas la main —, qu'on
        //  annule pour que les lettres fassent en toutes circonstances
        //  la taille écrite plus haut. S'il n'était PAS uniforme, la
        //  rotation vers la caméra cisaillerait le dessin et aucune
        //  correction ne le rattraperait : on le dit une fois plutôt que
        //  de laisser lire un instrument déformé.
        var p = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        float f = p.x;

        if (!aPrevenu &&
            (Mathf.Abs(p.y - f) > 1e-4f || Mathf.Abs(p.z - f) > 1e-4f))
        {
            Debug.LogWarning("LETTRES : le parent de « " + main.name + " » a une "
                             + "échelle qui n'est pas uniforme (" + p + "). "
                             + "L'étiquette sera déformée — à corriger avant "
                             + "de croire ce qu'elle affiche.");
            aPrevenu = true;
        }

        transform.localScale = Mathf.Approximately(f, 0f)
            ? Vector3.one
            : Vector3.one / f;
    }

    private bool aPrevenu;
}
