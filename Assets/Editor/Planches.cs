// ============================================================
//  PLANCHES D'ANIMATION
// ------------------------------------------------------------
//  Photographie une animation à intervalles réguliers et assemble
//  les vignettes en une seule image, comme une planche de bande
//  dessinée.
//
//  POURQUOI CET OUTIL EXISTE
//  Une animation ne se juge pas en lisant son code. Et je ne peux
//  pas la regarder tourner : il faudrait que Jabah lance le jeu et
//  filme son téléphone à chaque essai.
//
//  Comme un geste est une FONCTION de l'instant (voir Geste.cs), on
//  peut lui demander « pose-toi à 0,8 seconde » et photographier. Six
//  vignettes suffisent à voir si l'arme se lève bien, si elle se
//  redresse, si le recul part du bon côté.
//
//  C'est le même principe que les captures de scène, appliqué au
//  temps : mesurer et regarder plutôt que supposer.
//
//      Unity.exe -batchmode -quit -projectPath "..." \
//                -executeMethod Planches.EnLigneDeCommande
// ============================================================

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Planches
{
    private const string SCENE = "Assets/Scenes/Partie.unity";
    private const string SORTIE = "Captures";

    private const int VIGNETTES = 6;
    private const int LARGE = 300;
    private const int HAUT = 666;
    private const int COLONNES = 3;

    [MenuItem("BLANKSHOT/Planches d'animation")]
    public static void DepuisLeMenu()
    {
        Toutes();
        AssetDatabase.Refresh();
    }

    public static void EnLigneDeCommande()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        Toutes();
    }

    private static void Toutes()
    {
        var dispo = Object.FindFirstObjectByType<Disposition>();
        if (dispo == null) { Debug.LogError("Aucun Disposition dans la scène."); return; }

        // Le fusil est référencé par VueJeu, pas par Disposition : c'est
        // la vue qui tient les objets du jeu, Disposition ne fait que les
        // placer.
        var vue = Object.FindFirstObjectByType<VueJeu>();
        if (vue == null || vue.fusil == null)
        {
            Debug.LogError("Le fusil n'est pas relié dans VueJeu.");
            return;
        }
        var fusil = vue.fusil;

        dispo.PlacerCamera(Disposition.Vue.Principale);

        Vector3 poitrine = Poitrine(dispo);

        System.Func<bool, bool, bool, Animations.Coup> coup = (parMoi, surSoi, reelle) =>
            new Animations.Coup
            {
                fusil = fusil,
                parLeJoueur = parMoi,
                surSoi = surSoi,
                reelle = reelle,
                poitrineAdverse = poitrine,
                // Les mains DU TIREUR : les miennes ou les siennes.
                mainGauche = parMoi ? dispo.maMainGauche : dispo.mainGauche,
                mainDroite = parMoi ? dispo.maMainDroite : dispo.mainDroite,
            };

        // Les quatre situations, chacune sur sa planche.
        Planche("tir-je-vise-lui", dispo, () => Animations.Tir(coup(true, false, true)));
        Planche("tir-je-me-vise", dispo, () => Animations.Tir(coup(true, true, true)));
        Planche("tir-il-me-vise", dispo, () => Animations.Tir(coup(false, false, true)));
        Planche("tir-il-se-vise", dispo, () => Animations.Tir(coup(false, true, true)));

        // Deux détails, chacun sur son événement. Une seule fenêtre pour
        // les deux les manquait tous les deux : l'éclair dure un dixième
        // de seconde, l'éjection trois — six vignettes ne peuvent pas
        // couvrir les deux échelles à la fois.
        //
        // Le suspense dure 2 s, donc le coup part à 2,40.
        Planche("detail-eclair", dispo,
                () => Animations.Tir(coup(true, false, true)), 2.40f, 2.52f);
        //  Toute la chute, rebonds compris. Fenêtres relevées à la
        //  trace, pas devinées : elle sort à 2,76, touche le bois à
        //  3,28 et s'immobilise à 4,08.
        Planche("detail-douille", dispo,
                () => Animations.Tir(coup(true, false, true)), 2.76f, 4.10f);

        // La douille posée sur le bois, jusqu'à son effacement.
        Planche("douille-au-sol", dispo,
                () => Animations.Tir(coup(true, false, true)), 4.10f, 6.30f);

        // L'écran noir et son fondu : de l'instant du coup jusqu'au
        // retour de l'image.
        //  Le coup part à 2,40 ; le noir tient jusqu'à 4,40 et l'image est
        //  revenue à 5,40. La fenêtre couvre le tout.
        Planche("detail-noir", dispo,
                () => Animations.Tir(coup(true, true, true)), 2.30f, 5.60f);

        // Ce que l'adversaire encaisse.
        System.Func<bool, Animations.Encaisse> encaisse = hyper =>
            new Animations.Encaisse
            {
                tete = dispo.tete,
                buste = dispo.buste,
                chaise = dispo.chaise,
                mainGauche = dispo.mainGauche,
                mainDroite = dispo.mainDroite,
                hypercharge = hyper,
            };

        Planche("encaisse-simple", dispo, () => Animations.Encaisser(encaisse(false)));
        Planche("encaisse-hypercharge", dispo, () => Animations.Encaisser(encaisse(true)));

        // Le soda, des deux côtés de la table.
        System.Func<bool, Animations.Soda> soda = parMoi =>
            new Animations.Soda
            {
                fusil = fusil,
                canette = TrouverSoda(vue, parMoi),
                parLeJoueur = parMoi,
                mainGauche = parMoi ? dispo.maMainGauche : dispo.mainGauche,
                mainDroite = parMoi ? dispo.maMainDroite : dispo.mainDroite,
                tete = dispo.tete,
            };

        Planche("soda-moi", dispo, () => Animations.BoireSoda(soda(true)));
        Planche("soda-lui", dispo, () => Animations.BoireSoda(soda(false)));

        // La loupe : ce que JE vois, et ce qu'on voit quand c'est lui.
        System.Func<bool, bool, Animations.Loupe> loupe = (parMoi, reelle) =>
            new Animations.Loupe
            {
                loupe = TrouverModele(vue, parMoi, "Modele_loupe"),
                fusil = fusil,
                parLeJoueur = parMoi,
                reelle = reelle,
                mainQuiTient = parMoi ? dispo.maMainDroite : dispo.mainDroite,
                poitrineAdverse = poitrine,
                tete = dispo.tete,
            };

        Planche("loupe-moi-reelle", dispo, () => Animations.Regarder(loupe(true, true)));
        Planche("loupe-moi-vide", dispo, () => Animations.Regarder(loupe(true, false)));
        Planche("loupe-lui", dispo, () => Animations.Regarder(loupe(false, true)));

        // La révélation seule, en gros plan sur le temps : la cartouche
        // clignote, et six vignettes réparties sur toute l'animation en
        // attrapent trop peu pour juger.
        Planche("loupe-revelation", dispo,
                () => Animations.Regarder(loupe(true, true)), 1.45f, 3.30f);

        // L'inverseur, des deux côtés.
        System.Func<bool, Animations.Inverseur> inverseur = parMoi =>
            new Animations.Inverseur
            {
                inverseur = TrouverModele(vue, parMoi, "Modele_reverse"),
                parLeJoueur = parMoi,
                mainQuiTient = parMoi ? dispo.maMainDroite : dispo.mainDroite,
                mainQuiTourne = parMoi ? dispo.maMainGauche : dispo.mainGauche,
                poitrineAdverse = poitrine,
            };

        Planche("inverseur-moi", dispo, () => Animations.Inverser(inverseur(true)));
        Planche("inverseur-lui", dispo, () => Animations.Inverser(inverseur(false)));

        //  Le téléphone. La position est FIXE et non tirée au sort :
        //  deux rendus successifs doivent se comparer vignette à
        //  vignette.
        //
        //  Et ce sont un 2 et un 5 exprès. Un afficheur à sept segments
        //  est symétrique : si la gauche et la droite s'inversaient, le
        //  2 deviendrait un 5 — une forme parfaitement valide, donc un
        //  mensonge invisible. Un 8 n'aurait rien prouvé.
        System.Func<bool, bool, bool, int, Animations.Telephone> tel =
            (parMoi, reelle, panne, position) =>
            new Animations.Telephone
            {
                telephone = TrouverModele(vue, parMoi, "Modele_phone"),
                parLeJoueur = parMoi,
                reelle = reelle,
                enPanne = panne,
                position = position,
                mainQuiTient = parMoi ? dispo.maMainDroite : dispo.mainDroite,
                poitrineAdverse = poitrine,
                tete = dispo.tete,
            };

        Planche("telephone-moi-reelle", dispo, () => Animations.Telephoner(tel(true, true, false, 2)));
        Planche("telephone-moi-vide", dispo, () => Animations.Telephoner(tel(true, false, false, 5)));
        Planche("telephone-panne", dispo, () => Animations.Telephoner(tel(true, false, true, 1)));
        Planche("telephone-lui", dispo, () => Animations.Telephoner(tel(false, true, false, 7)));

        //  Les trois écrans, chacun en gros plan sur le temps. Une
        //  planche entière tombe presque toujours sur une phase éteinte
        //  du clignotement : six vignettes réparties sur six secondes
        //  ne prouvent rien d'un signal qui bat quatre fois.
        Planche("telephone-ecran-reelle", dispo,
                () => Animations.Telephoner(tel(true, true, false, 2)), 2.20f, 4.10f);
        Planche("telephone-ecran-vide", dispo,
                () => Animations.Telephoner(tel(true, false, false, 5)), 2.20f, 4.10f);
        Planche("telephone-ecran-panne", dispo,
                () => Animations.Telephoner(tel(true, false, true, 1)), 2.20f, 4.10f);

        // La potion, des deux côtés. La bulle reste allumée à la fin :
        // c'est un état, comme les menottes.
        System.Func<bool, Animations.Potion> potion = parMoi =>
            new Animations.Potion
            {
                fiole = TrouverModele(vue, parMoi, "Modele_shield"),
                parLeJoueur = parMoi,
                mainGauche = parMoi ? dispo.maMainGauche : dispo.mainGauche,
                mainDroite = parMoi ? dispo.maMainDroite : dispo.mainDroite,
                tete = dispo.tete,
            };

        Planche("potion-moi", dispo, () => Animations.BoirePotion(potion(true)));
        Planche("potion-lui", dispo, () => Animations.BoirePotion(potion(false)));

        // L'hypercharge, des deux côtés. Elle se voit de partout : c'est
        // l'arme qui change, pas ce que l'un des deux sait.
        System.Func<bool, Animations.Hypercharge> pile = parMoi =>
            new Animations.Hypercharge
            {
                pile = TrouverModele(vue, parMoi, "Modele_hypercharge"),
                fusil = fusil,
                parLeJoueur = parMoi,
                mainQuiTient = parMoi ? dispo.maMainDroite : dispo.mainDroite,
                mainQuiPorte = parMoi ? dispo.maMainGauche : dispo.mainGauche,
                poitrineAdverse = poitrine,
            };

        Planche("hypercharge-moi", dispo, () => Animations.Hypercharger(pile(true)));
        Planche("hypercharge-lui", dispo, () => Animations.Hypercharger(pile(false)));

        //  Le tir hyperchargé, et son détail sur l'éclair : c'est la
        //  seule chose qui distingue les deux tirs à l'image, donc la
        //  seule à vérifier. Même fenêtre que detail-eclair, pour que
        //  les deux planches se comparent vignette à vignette.
        System.Func<Animations.Coup> coupHyper = () =>
        {
            var c = coup(true, false, true);
            c.hypercharge = true;
            return c;
        };

        Planche("tir-hyper", dispo, () => Animations.Tir(coupHyper()));
        Planche("detail-eclair-hyper", dispo,
                () => Animations.Tir(coupHyper()), 2.40f, 2.52f);

        // Les menottes, sur la victime d'en face.
        System.Func<Animations.Menottes> menottes = () =>
            new Animations.Menottes
            {
                menottes = TrouverModele(vue, true, "Modele_handcuffs"),
                surLeJoueur = false,
                mainGauche = dispo.mainGauche,
                mainDroite = dispo.mainDroite,
                poitrineAdverse = poitrine,
            };

        var gRepos = dispo.mainGauche != null ? dispo.mainGauche.position : Vector3.zero;
        var dRepos = dispo.mainDroite != null ? dispo.mainDroite.position : Vector3.zero;

        Planche("menottes-pose", dispo, () => Animations.Menotter(menottes()));
        Planche("menottes-libere", dispo, () =>
        {
            var m = menottes();
            return Animations.Menotter(m)
                             .Attendre(0.40f)
                             .Puis(Animations.Liberer(m, gRepos, dRepos));
        });
    }

    // ------------------------------------------------------------
    //  Une planche
    // ------------------------------------------------------------
    //  LA SCÈNE EST REMISE À ZÉRO ENTRE CHAQUE VIGNETTE. C'est
    //  indispensable : chaque geste retient d'où il part, donc rejouer
    //  le scénario depuis une scène déjà déplacée empilerait les
    //  mouvements et la planche mentirait.

    // ------------------------------------------------------------
    //  La poitrine du mannequin d'en face
    // ------------------------------------------------------------
    //  Mesurée sur le buste réel plutôt que devinée. C'est elle qu'on
    //  vise, et non la tête : viser la tête faisait pointer le canon
    //  vers le ciel, ce qui ne ressemblait à rien.
    //
    //  Un peu sous le sommet du buste : les épaules sont en haut, la
    //  poitrine juste en dessous.

    // Le premier modèle ALLUMÉ du bon côté. Chaque emplacement porte
    // les sept objets du jeu, six éteints : on cherche celui qu'on voit.
    private static Transform TrouverModele(VueJeu vue, bool duJoueur, string nom)
    {
        var cases = duJoueur ? vue.mesCases : vue.sesCases;
        if (cases == null) return null;

        foreach (var slot in cases)
        {
            if (slot == null) continue;
            var m = slot.Find(nom);
            if (m != null && m.gameObject.activeInHierarchy) return m;
        }
        return null;
    }

    private static Transform TrouverSoda(VueJeu vue, bool duJoueur)
    {
        return TrouverModele(vue, duJoueur, "Modele_soda");
    }

    private static Vector3 Poitrine(Disposition dispo)
    {
        if (dispo.buste == null) return new Vector3(0f, 0.95f, 3f);

        var r = dispo.buste.GetComponent<Renderer>();
        if (r == null) return dispo.buste.position;

        var b = r.bounds;
        return new Vector3(b.center.x, b.max.y - 0.42f, b.center.z);
    }

    //  de / a : la fenêtre de temps à photographier, en secondes.
    //  Laissés à zéro, on couvre toute l'animation.
    //
    //  POURQUOI CETTE FENÊTRE EXISTE
    //  Six vignettes sur trois secondes, c'est une image toutes les
    //  demi-secondes. Un éclair de bouche dure un dixième de seconde :
    //  il passe systématiquement ENTRE deux vignettes et la planche
    //  jure qu'il n'existe pas. Il faut pouvoir resserrer.

    private static void Planche(string nom, Disposition dispo, System.Func<Scenario> recette,
                                float de = 0f, float a = 0f)
    {
        float total = recette().DureeTotale();
        if (total <= 0f) { Debug.LogWarning("Scénario vide : " + nom); return; }

        float debut = Mathf.Clamp(de, 0f, total);
        float fin = a > debut ? Mathf.Min(a, total) : total;

        var planche = new Texture2D(LARGE * COLONNES, HAUT * Mathf.CeilToInt(VIGNETTES / (float)COLONNES),
                                    TextureFormat.RGB24, false);

        for (int i = 0; i < VIGNETTES; i++)
        {
            // Le dernier instant est la fin exacte, pas un cheveu avant.
            float instant = Mathf.Lerp(debut, fin, i / (VIGNETTES - 1f));

            dispo.Appliquer();              // retour au repos
            Rideau.Lever();                 // et l'écran découvert
            recette().PoserA(instant);      // puis on rejoue jusqu'à cet instant

            var vignette = Photographier(dispo);
            if (vignette == null) return;

            // Le rideau noir n'est pas dans la scène — c'est de
            // l'affichage. On l'applique donc à l'image capturée, sinon
            // la planche montrerait un tir sans son écran noir et je
            // corrigerais un défaut qui n'existe pas.
            Assombrir(vignette, Rideau.Noirceur);

            int col = i % COLONNES;
            int lig = i / COLONNES;

            // Les images d'Unity comptent leurs lignes du bas vers le
            // haut. Sans cette inversion, la planche se lirait de la
            // dernière vignette vers la première.
            int y = planche.height - (lig + 1) * HAUT;
            planche.SetPixels(col * LARGE, y, LARGE, HAUT, vignette.GetPixels());

            Object.DestroyImmediate(vignette);
        }

        planche.Apply();
        Rideau.Lever();   // on ne laisse pas l'écran au noir

        // ---- L'animation rend-elle exactement ce qu'elle a emprunté ? ----
        //  Une animation qui repose l'arme à un millimètre près paraît
        //  juste. Répétée vingt-trois fois dans une partie, elle la fait
        //  dériver de deux centimètres et personne ne comprend pourquoi
        //  le fusil finit de travers.
        //
        //  On mesure donc l'écart entre la pose de départ et celle
        //  d'arrivée, plutôt que de faire confiance aux courbes.
        var pivot = Object.FindFirstObjectByType<VueJeu>();
        if (pivot != null && pivot.fusil != null)
        {
            dispo.Appliquer();
            var lieuAvant = pivot.fusil.position;
            var sensAvant = pivot.fusil.rotation;

            recette().PoserA(total);

            float derive = Vector3.Distance(lieuAvant, pivot.fusil.position);
            float tournis = Quaternion.Angle(sensAvant, pivot.fusil.rotation);

            if (derive > 0.001f || tournis > 0.05f)
            {
                Debug.LogError(string.Format(
                    "{0} : le fusil ne revient PAS à sa place — {1:0.####} d'écart, {2:0.###}° de travers.",
                    nom, derive, tournis));
            }
            else
            {
                Debug.Log(nom + " : retour à la pose de départ exact.");
            }
        }

        dispo.Appliquer();                  // on ne laisse pas la scène en plein geste

        var dossier = Path.Combine(Directory.GetCurrentDirectory(), SORTIE);
        Directory.CreateDirectory(dossier);
        var chemin = Path.Combine(dossier, "planche-" + nom + ".png");
        File.WriteAllBytes(chemin, planche.EncodeToPNG());
        Object.DestroyImmediate(planche);

        Debug.Log(string.Format("Planche enregistrée ({0:0.00} s) : {1}", total, chemin));
    }

    private static void Assombrir(Texture2D image, float noirceur)
    {
        if (noirceur <= 0.001f) return;

        float reste = 1f - Mathf.Clamp01(noirceur);
        var points = image.GetPixels();
        for (int i = 0; i < points.Length; i++) points[i] *= reste;

        image.SetPixels(points);
        image.Apply();
    }

    private static Texture2D Photographier(Disposition dispo)
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogError("Aucune caméra principale."); return null; }

        var cible = new RenderTexture(LARGE, HAUT, 24, RenderTextureFormat.ARGB32);
        cible.antiAliasing = 4;

        var ancienneCible = cam.targetTexture;
        var ancienActif = RenderTexture.active;

        cam.targetTexture = cible;
        cam.Render();

        RenderTexture.active = cible;
        var image = new Texture2D(LARGE, HAUT, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, LARGE, HAUT), 0, 0);
        image.Apply();

        cam.targetTexture = ancienneCible;
        RenderTexture.active = ancienActif;

        cible.Release();
        Object.DestroyImmediate(cible);

        return image;
    }
}
