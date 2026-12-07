// ============================================================
//  CONTRÔLE — LES LETTRES SE LISENT-ELLES À L'ENDROIT ?
// ------------------------------------------------------------
//  Un afficheur est SYMÉTRIQUE, et c'est tout le danger. L'écran du
//  téléphone le dit déjà : un « 2 » retourné est un « 5 » — une
//  forme parfaitement valide, qui ne casse rien et ment poliment.
//  Sur des lettres qui annoncent la pose d'une main, un instrument
//  lu en miroir raconterait n'importe quoi avec le plus grand aplomb.
//
//  REGARDER L'IMAGE NE SUFFIT PAS, et c'est la leçon de
//  `TraceVisages` : il annonçait « on voit sa face » alors qu'on
//  voyait le dos du plan, parce qu'il lisait l'orientation de l'objet
//  au lieu de la normale. Un contrôle qui interroge l'objet croit
//  l'objet. Celui-ci n'interroge rien : il PHOTOGRAPHIE, et il compte
//  des pixels.
//
//  CE QU'IL MESURE. Deux nombres, en pixels, et leur SIGNE est toute
//  la réponse :
//
//    - de combien l'encre est décalée à gauche ou à droite du centre
//      de l'étiquette ;
//    - de combien elle est décalée en haut ou en bas.
//
//  On affiche pour cela des codes dont on connaît le déséquilibre :
//
//    « P  »  le P occupe la case de GAUCHE, et son dessin pèse en
//            HAUT (barre du haut, montants supérieurs, barres du
//            milieu ; en bas il ne reste que le pied gauche).
//    «  L »  le L occupe la case de DROITE, et pèse en BAS.
//
//  Si l'étiquette était retournée horizontalement, les deux décalages
//  gauche/droite changeraient de signe. Si elle était retournée
//  verticalement, ce seraient les deux autres. Aucun de ces deux
//  défauts ne peut passer.
//
//  ET SURTOUT — « MM » NE PROUVERAIT RIEN. Un code symétrique reste
//  identique dans un miroir : c'est exactement le piège du « 8 » que
//  la planche du téléphone évite en montrant un 2 et un 5. Les codes
//  d'épreuve sont donc choisis pour n'être pas leur propre miroir.
//
//  COMMENT L'ENCRE EST ISOLÉE. Par DIFFÉRENCE : une image étiquette
//  éteinte, une image étiquette allumée, et on ne garde que les
//  pixels qui ont changé. Chercher « les pixels jaunes » aurait été
//  plus court et faux — la lampe de la pièce est jaune elle aussi,
//  et l'instrument aurait mesuré l'abat-jour.
//
//  Lancement :
//      -executeMethod TraceLettres.EnLigneDeCommande
// ============================================================

using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class TraceLettres
{
    private const string SCENE = "Assets/Scenes/Partie.unity";
    private const string DOSSIER = "Rendus";

    //  Le format d'un téléphone, comme les autres contrôles : c'est la
    //  taille à laquelle tout le reste se calcule.
    private const int LARGE = 1080, HAUT = 1920;

    //  En dessous, on ne mesure plus rien de fiable : deux douzaines de
    //  pixels peuvent venir d'un bord d'antialiasing.
    private const int ENCRE_MINIMUM = 120;

    //  Un décalage plus petit que ça n'est pas un décalage, c'est du
    //  bruit. L'écart attendu vaut plusieurs dizaines de pixels.
    private const float MARGE = 3f;

    [MenuItem("BLANKSHOT/Contrôle — les lettres sur les mains")]
    public static void DepuisLeMenu() { Courir(); }

    public static void EnLigneDeCommande() { Courir(); }

    private static void Courir()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);

        var dispo = Object.FindFirstObjectByType<Disposition>();
        if (dispo == null) { Echouer("Scène incomplète : pas de Disposition."); return; }

        dispo.Appliquer();
        dispo.PlacerCamera(Disposition.Vue.Principale);

        var cam = Camera.main;
        if (cam == null) { Echouer("Pas de caméra principale."); return; }

        //  LA MAIN GAUCHE DE L'ADVERSAIRE. Elle est en travers de la
        //  table, entièrement dans le champ, et loin des miennes qui
        //  frôlent le bas de l'image.
        var main = dispo.mainGauche;
        if (main == null) { Echouer("La main gauche de l'adversaire est absente."); return; }

        //  UNE SEULE ÉTIQUETTE DANS LA SCÈNE. Une deuxième ajouterait
        //  son encre à la différence et déplacerait le centre mesuré
        //  vers elle — on lirait un décalage qui ne veut rien dire.
        LettresMains.Retirer(dispo.mainDroite);
        LettresMains.Retirer(dispo.maMainGauche);
        LettresMains.Retirer(dispo.maMainDroite);

        var etiquette = LettresMains.Poser(main);
        if (etiquette == null) { Echouer("L'étiquette n'a pas pu être posée."); return; }

        etiquette.Recaler();

        Directory.CreateDirectory(DOSSIER);

        var rt = new RenderTexture(LARGE, HAUT, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        //  Le centre de l'étiquette PROJETÉ dans l'image : c'est le
        //  point par rapport auquel les décalages ont un sens. Il ne
        //  vient pas de l'orientation de l'objet — seulement de sa
        //  position, que personne ne conteste.
        //
        //  APRÈS l'attribution de l'image à la caméra, et pas avant.
        //  `WorldToScreenPoint` répond dans la taille d'image que la
        //  caméra a AU MOMENT où on l'interroge : en ligne de commande
        //  elle vaut 640 × 480 tant qu'on ne lui a rien donné. Le centre
        //  se calculait donc dans un cadre, l'encre se mesurait dans un
        //  autre, et l'outil annonçait un décalage de 855 pixels vers le
        //  haut pour DEUX épreuves qui penchent en sens contraire — une
        //  réponse impossible, seule preuve que c'était lui qui mentait.
        var centre = cam.WorldToScreenPoint(etiquette.transform.position);
        if (centre.z <= 0f)
        {
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Echouer("L'étiquette est derrière la caméra.");
            return;
        }

        //  UNE PREMIÈRE IMAGE JETÉE, ET ELLE N'EST PAS SUPERFLUE.
        //
        //  La toute première image où une barre apparaît la dessine
        //  NOIRE. La suivante la dessine juste — les mêmes barres, la
        //  même matière, le même nuanceur. Mesuré : « P » à
        //  (0,00 0,00 0,00) puis « L », qui rallume deux des mêmes
        //  barres, à (0,99 0,86 0,30).
        //
        //  J'AI CRU QUE C'ÉTAIT LA COMPILATION DES NUANCEURS et j'ai
        //  essayé de la rendre synchrone : aucun effet. La cause reste
        //  inconnue — quelque chose n'est prêt qu'après un premier
        //  rendu. Ce qui est SÛR, parce que mesuré, c'est qu'une image
        //  jetée d'avance suffit. On écrit donc ce qu'on sait, et pas
        //  l'explication qu'on aurait aimé avoir.
        //
        //  Tous les segments allumés : « 88 » n'en laisse aucun de
        //  côté, donc aucun ne peut être noir au moment de mesurer.
        etiquette.Montrer("88");
        etiquette.Recaler();
        cam.Render();

        //  L'image de référence : étiquette éteinte. Deux espaces, donc
        //  aucun segment allumé — et non l'objet désactivé, qui
        //  changerait aussi les ombres et les reflets alentour.
        etiquette.Montrer("  ");
        etiquette.Recaler();
        cam.Render();
        var eteinte = Lire(rt);

        bool bon = true;

        bon &= Epreuve(cam, rt, etiquette, eteinte, centre,
                       "P ", "le P, à gauche et lourd du haut",
                       aGauche: true, enHaut: true);

        bon &= Epreuve(cam, rt, etiquette, eteinte, centre,
                       " L", "le L, à droite et lourd du bas",
                       aGauche: false, enHaut: false);

        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);

        etiquette.Montrer(LettresMains.REPOS);

        bon &= LaTableSuitLesScenarios();

        if (!bon) { Echouer("les lettres ne se lisent pas comme elles devraient."); return; }

        Debug.Log("CONTRÔLE DES LETTRES — les deux épreuves passent : "
                  + "l'étiquette n'est ni en miroir ni à l'envers.");
    }

    // ------------------------------------------------------------
    //  LA TABLE DES CODES SUIT-ELLE ENCORE LES SCÉNARIOS ?
    // ------------------------------------------------------------
    //  C'est par là que ça lâchera. Le jour où quelqu'un renomme
    //  « il boit le soda », la table ne reconnaîtra plus rien et les
    //  mains afficheront « ?? » — sans que rien ne casse, sans erreur,
    //  sans que personne le remarque avant de lire une planche.
    //
    //  On ne compare donc pas la table à une liste recopiée, qui
    //  vieillirait exactement en même temps qu'elle. On va LIRE les
    //  noms dans le code source des animations, tels qu'ils y sont
    //  écrits aujourd'hui.

    private const string SOURCE = "Assets/Scripts/Anim/Animations.cs";

    //  Le début d'une expression, jusqu'au premier « + » qui n'est pas
    //  dans une chaîne. Un « + » entre guillemets fait partie du texte
    //  et ne coupe rien.
    private static string AvantLePremierPlus(string corps)
    {
        bool dansUneChaine = false;

        for (int i = 0; i < corps.Length; i++)
        {
            char c = corps[i];

            //  Pas de gestion des guillemets echappes : aucun nom de
            //  scenario n'en contient, et un cas qui ne se produit pas
            //  est un cas qu'on n'a pas a coder.
            if (c == '"')
                dansUneChaine = !dansUneChaine;
            else if (c == '+' && !dansUneChaine)
                return corps.Substring(0, i);
        }
        return corps;
    }

    private static bool LaTableSuitLesScenarios()
    {
        if (!File.Exists(SOURCE))
        {
            Debug.LogError("CONTRÔLE DES LETTRES — " + SOURCE + " est introuvable : "
                           + "la table des codes n'a pas pu être confrontée aux "
                           + "scénarios. Ce contrôle-là n'a rien vérifié.");
            return false;
        }

        var texte = File.ReadAllText(SOURCE);

        //  Les noms sont les chaînes passées à `new Scenario(...)`.
        //
        //  ON S'ARRÊTE AU PREMIER « + ». Le nom du tir est ASSEMBLÉ :
        //  « je tire » + « sur l'autre » + « — réelle ». Les morceaux
        //  qui suivent le premier plus ne commencent aucun nom, et les
        //  compter faisait crier le contrôle sur quatre faux défauts —
        //  « sur moi-même » et « — vide » n'ont pas à figurer dans une
        //  table de poses. Ce qui compte est ce qui peut COMMENCER un
        //  nom, puisque c'est par le début qu'on le reconnaît.
        var trouves = new System.Collections.Generic.List<string>();
        foreach (System.Text.RegularExpressions.Match m in
                 System.Text.RegularExpressions.Regex.Matches(
                     texte, @"new Scenario\((?<corps>[^;]*?)\)\s*;",
                     System.Text.RegularExpressions.RegexOptions.Singleline))
        {
            foreach (System.Text.RegularExpressions.Match g in
                     System.Text.RegularExpressions.Regex.Matches(
                         AvantLePremierPlus(m.Groups["corps"].Value),
                         "\"(?<nom>[^\"]*)\""))
            {
                var nom = g.Groups["nom"].Value.Trim();
                if (nom.Length > 2 && !trouves.Contains(nom)) trouves.Add(nom);
            }
        }

        if (trouves.Count == 0)
        {
            Debug.LogError("CONTRÔLE DES LETTRES — aucun nom de scénario n'a été "
                           + "trouvé dans " + SOURCE + ". La lecture du source a "
                           + "échoué : ce contrôle ne prouve rien.");
            return false;
        }

        int inconnus = 0;
        foreach (var nom in trouves)
        {
            LettresMains.Camp camp;
            bool connu;
            string code = LettresMains.CodeDe(nom, out camp, out connu);

            if (connu) continue;

            inconnus++;
            Debug.LogError("CONTRÔLE DES LETTRES — le scénario « " + nom + " » n'a "
                           + "pas de code dans la table : les mains afficheraient « "
                           + code + " ». Ajoute-le à LettresMains.TABLE.");
        }

        Debug.Log("  la table des codes — " + trouves.Count + " noms de scénarios lus "
                  + "dans le source, " + (trouves.Count - inconnus) + " reconnus, "
                  + inconnus + " inconnus.");

        return inconnus == 0;
    }

    // ------------------------------------------------------------
    //  UNE ÉPREUVE
    // ------------------------------------------------------------

    private static bool Epreuve(Camera cam, RenderTexture rt, EtiquetteMain etiquette,
                                Texture2D eteinte, Vector3 centre,
                                string code, string quoi, bool aGauche, bool enHaut)
    {
        etiquette.Montrer(code);
        etiquette.Recaler();
        cam.Render();
        var allumee = Lire(rt);

        int pixels;
        Vector2 foyer;
        Color teinte;
        Difference(eteinte, allumee, out pixels, out foyer, out teinte);

        Ecrire(allumee, "lettres-" + code.Trim().ToLowerInvariant() + ".png");
        Object.DestroyImmediate(allumee);

        if (pixels < ENCRE_MINIMUM)
        {
            Debug.LogError("CONTRÔLE DES LETTRES — « " + code + " » n'a allumé que "
                           + pixels + " pixels (il en faut au moins " + ENCRE_MINIMUM
                           + "). L'étiquette est cachée, hors champ, ou trop petite : "
                           + "rien n'a été mesuré.");
            return false;
        }

        float dx = foyer.x - centre.x;
        float dy = foyer.y - centre.y;

        //  L'ENCRE EST-ELLE LISIBLE ? Une étiquette parfaitement placée
        //  et parfaitement noire dans une pièce sombre ne se lit pas :
        //  géométriquement juste, pratiquement inutile. On compare donc
        //  la CLARTÉ mesurée à celle qu'on a demandée. Pas la teinte
        //  exacte — le rendu la déplace un peu, et un contrôle qui se
        //  fâche pour trois centièmes ne sert qu'à être désactivé.
        float clairVoulu = Clarte(EtiquetteMain.ENCRE);
        float clairVu = Clarte(teinte);
        bool lisible = clairVu > clairVoulu * 0.45f;

        bool xJuste = aGauche ? dx < -MARGE : dx > MARGE;
        bool yJuste = enHaut ? dy > MARGE : dy < -MARGE;

        Debug.Log("  « " + code + " » — " + quoi + "\n"
                  + "      encre        : " + pixels + " pixels\n"
                  + "      horizontal   : " + dx.ToString("F1") + " px  ("
                  + (dx < 0f ? "à gauche" : "à droite") + ", attendu "
                  + (aGauche ? "à gauche" : "à droite") + ")  "
                  + (xJuste ? "OK" : "FAUX") + "\n"
                  + "      vertical     : " + dy.ToString("F1") + " px  ("
                  + (dy > 0f ? "en haut" : "en bas") + ", attendu "
                  + (enHaut ? "en haut" : "en bas") + ")  "
                  + (yJuste ? "OK" : "FAUX") + "\n"
                  + "      encre vue    : " + Dire(teinte) + "  clarté "
                  + clairVu.ToString("F2") + "\n"
                  + "      encre voulue : " + Dire(EtiquetteMain.ENCRE) + "  clarté "
                  + clairVoulu.ToString("F2") + "   "
                  + (lisible ? "OK" : "TROP SOMBRE") + "\n"
                  + "      nuanceur     : " + EtiquetteMain.nuanceur);

        if (!xJuste)
            Debug.LogError("CONTRÔLE DES LETTRES — « " + code + " » : l'encre est du "
                           + "mauvais côté. L'étiquette est lue EN MIROIR.");

        if (!yJuste)
            Debug.LogError("CONTRÔLE DES LETTRES — « " + code + " » : l'encre est du "
                           + "mauvais côté en hauteur. L'étiquette est À L'ENVERS.");

        if (!lisible)
            Debug.LogError("CONTRÔLE DES LETTRES — « " + code + " » : l'encre sort à "
                           + "une clarté de " + clairVu.ToString("F2") + " au lieu de "
                           + clairVoulu.ToString("F2") + ". Les lettres sont là mais "
                           + "on ne les lit pas. Nuanceur retenu : « "
                           + EtiquetteMain.nuanceur + " ».");

        return xJuste && yJuste && lisible;
    }

    //  La clarté perçue, et non la moyenne des trois canaux : l'œil
    //  compte le vert pour les trois quarts et le bleu pour presque
    //  rien. Une encre jaune vif et un gris moyen ont la même moyenne
    //  brute et ne se lisent pas pareil du tout.
    private static float Clarte(Color c)
    {
        return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
    }

    private static string Dire(Color c)
    {
        return "(" + c.r.ToString("F2") + " " + c.g.ToString("F2")
             + " " + c.b.ToString("F2") + ")";
    }

    // ------------------------------------------------------------
    //  CE QUI A CHANGÉ ENTRE DEUX IMAGES
    // ------------------------------------------------------------
    //  Le nombre de pixels allumés, et leur centre. Rien d'autre : pas
    //  de reconnaissance de forme, pas de seuil de couleur. Ce qui a
    //  changé entre l'étiquette éteinte et l'étiquette allumée ne peut
    //  être QUE l'étiquette.

    private static void Difference(Texture2D avant, Texture2D apres,
                                   out int pixels, out Vector2 foyer, out Color teinte)
    {
        var a = avant.GetPixels32();
        var b = apres.GetPixels32();

        pixels = 0;
        foyer = Vector2.zero;
        teinte = Color.black;

        if (a.Length != b.Length) return;

        double sx = 0.0, sy = 0.0;
        double sr = 0.0, sv = 0.0, sb = 0.0;
        int large = avant.width;

        for (int i = 0; i < a.Length; i++)
        {
            int d = Mathf.Abs(a[i].r - b[i].r)
                  + Mathf.Abs(a[i].g - b[i].g)
                  + Mathf.Abs(a[i].b - b[i].b);

            //  Le seuil écarte le bruit de rendu d'une image à l'autre
            //  sans écarter un bord de barre à demi couvert.
            if (d < 40) continue;

            pixels++;
            sx += i % large;
            sy += i / large;

            sr += b[i].r; sv += b[i].g; sb += b[i].b;
        }

        if (pixels > 0)
        {
            foyer = new Vector2((float)(sx / pixels), (float)(sy / pixels));
            teinte = new Color((float)(sr / pixels / 255.0),
                               (float)(sv / pixels / 255.0),
                               (float)(sb / pixels / 255.0));
        }
    }

    // ------------------------------------------------------------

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

    private static void Ecrire(Texture2D image, string nom)
    {
        File.WriteAllBytes(Path.Combine(DOSSIER, nom), image.EncodeToPNG());
    }

    private static void Echouer(string texte)
    {
        Debug.LogError("CONTRÔLE DES LETTRES — " + texte);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
