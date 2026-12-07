// ============================================================
//  LA VUE
// ------------------------------------------------------------
//  Tout ce qui se voit et tout ce qui se clique. Les règles, elles,
//  sont dans Assets/Scripts/Core/ et ne changent jamais.
//
//  PRINCIPE IMPORTANT
//  Ce script ne FABRIQUE rien : il PILOTE des objets qui existent
//  déjà dans la scène. Tu peux donc les sélectionner, les déplacer,
//  et remplacer chaque cube gris par un vrai modèle importé sans
//  toucher une ligne de code.
//
//  Les cases ci-dessous se remplissent toutes seules quand tu
//  construis la scène depuis le menu BLANKSHOT. Si tu remplaces un
//  objet, fais simplement glisser le nouveau dans la case
//  correspondante de l'Inspector.
//
//  (Filet de sécurité : si les cases sont vides — scène neuve, ou
//  objets supprimés — le script refabrique des cubes gris au
//  démarrage pour que Play marche quand même.)
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Blankshot;

public class VueJeu : MonoBehaviour
{
    // ------------------------------------------------------------
    //  LA DIFFICULTÉ
    // ------------------------------------------------------------
    //  Le bot a deux réglages de faillibilité, et ils étaient tous les
    //  deux à zéro : le joueur affrontait le meilleur adversaire
    //  possible, sans le savoir et sans recours.
    //
    //  Les trois niveaux sont MESURÉS sur 4 000 parties chacun, face à
    //  un joueur bon mais faillible. Ce sont ses chances de gagner :
    //
    //      FACILE     78 %      il oublie souvent ses objets
    //      NORMAL     55 %      un duel serré, l'humain devant d'un cheveu
    //      DIFFICILE  36 %      jeu parfait, aucune erreur
    //
    //  NORMAL par défaut : une partie rapide doit se gagner un peu plus
    //  d'une fois sur deux, sinon on repose le jeu.

    public enum Niveau { Facile, Normal, Difficile }

    [Header("Difficulté")]
    public Niveau niveau = Niveau.Normal;

    // ------------------------------------------------------------
    //  L'ÉCRAN DU TÉLÉPHONE
    // ------------------------------------------------------------
    //  ANDROID PLAFONNE À 30 IMAGES PAR SECONDE TANT QU'ON NE DIT RIEN.
    //  C'est la valeur par défaut d'Unity sur mobile, pour la batterie,
    //  et elle ne s'annonce nulle part : le jeu tournait à la moitié de
    //  sa cadence sans qu'une seule ligne du journal le signale.
    //
    //  Mesuré sur l'appareil : `renderFrameRate 30.000002` alors que la
    //  dalle sait monter à 120. Ce projet ne dessine que des primitives
    //  et une lumière ; 60 est confortable et ne chauffe pas. Monter à
    //  120 est possible, mais ça se décide sur une mesure de chaleur
    //  après vingt minutes de jeu, pas sur une envie.
    [Header("Écran du téléphone")]
    [Range(30, 120)] public int imagesParSeconde = 60;

    [Tooltip("Recul supplémentaire, en pixels, pour dégager les coins " +
             "arrondis de la dalle. Screen.safeArea connaît le trou de " +
             "la caméra et les barres du système, mais pas les arrondis.")]
    [Range(0f, 60f)] public float margeCoins = 22f;

    private void ReglerLeBot()
    {
        switch (niveau)
        {
            case Niveau.Facile:
                Bot.MistakeItems = 0.55; Bot.MistakeAim = 0.45; break;
            case Niveau.Difficile:
                Bot.MistakeItems = 0.00; Bot.MistakeAim = 0.00; break;
            default:
                Bot.MistakeItems = 0.30; Bot.MistakeAim = 0.25; break;
        }
    }

    [Header("Rythme (secondes)")]
    public float delaiBot = 0.9f;
    public float delaiCoffre = 0.35f;
    public float delaiIntro = 0.8f;

    [Header("Objets de la scène — remplace-les par tes modèles")]
    public Transform table;
    public Transform fusil;
    public Transform adversaire;

    [Tooltip("Tes 8 emplacements d'objets, 4 à gauche puis 4 à droite.")]
    public Transform[] mesCases = new Transform[8];

    [Tooltip("Les 8 emplacements de l'adversaire, dans le même ordre.")]
    public Transform[] sesCases = new Transform[8];

    // Le joueur humain est toujours le joueur 0.
    private const int MOI = 0;

    private GameState jeu;

    //  Ce que l'écran montre. Il retarde volontairement sur `jeu` :
    //  voir le commentaire d'OnGUI.
    private GameState affiche;

    //  OCCUPÉ EST UN COMPTEUR, PAS UN DRAPEAU.
    //
    //  Quatre coroutines l'écrivaient, et le dernier qui écrit gagnait :
    //  la libération des menottes rabaissait le drapeau alors qu'un tir
    //  avait encore trois secondes à jouer. À partir de là on pouvait
    //  tirer une deuxième fois par-dessus la première, et l'affichage
    //  reprenait la main sur le fusil en pleine animation adverse.
    //
    //  Un compteur ne peut pas mentir : il faut que TOUS ceux qui ont
    //  pris la main l'aient rendue.
    private int occupations;
    private bool occupe { get { return occupations > 0; } }
    private string message = "";

    //  Combien de temps le message courant doit rester avant d'être
    //  recouvert. Le résultat d'un tir était écrasé par « le bot
    //  réfléchit… » à l'image suivante : le joueur ne lisait jamais ce
    //  que son propre coup avait fait.
    private float messageTenu;

    // ------------------------------------------------------------
    //  LA SÉLECTION EN DEUX TEMPS
    // ------------------------------------------------------------
    //  Un premier clic DÉSIGNE : contour blanc et fiche flottante. Un
    //  second clic sur la même chose AGIT. C'est ce qui remplace la
    //  fiche à boutons UTILISER / ANNULER, et ça vaut aussi pour le
    //  fusil.
    //
    //  Deux temps plutôt qu'un, parce qu'aucun de ces gestes ne se
    //  reprend : un objet utilisé est dépensé, un tir est parti. Sur
    //  téléphone, où l'on vise au pouce, un seul appui serait une
    //  catastrophe.

    private const int RIEN = -1;
    private const int FUSIL = 100;

    private int designe = RIEN;
    private bool modeVisee;

    // À qui était le tour la dernière fois : sert à ne faire réfléchir
    // le bot qu'à l'OUVERTURE de son tour, pas avant chaque geste.
    private int dernierJoueur = -1;

    // Ce qui porte le contour en ce moment, pour pouvoir l'éteindre
    // sans avoir à deviner où il est.
    private Transform contourPose;

    //  Le halo qui cerne l'objet désigné. Voir ContourLumineux.cs : il
    //  dessine la silhouette réelle dans une image à part et n'écrit
    //  rien sur l'objet lui-même.
    private readonly ContourLumineux contour = new ContourLumineux();

    // Couleur de chaque objet, pour les reconnaître d'un coup d'œil.
    // Elle ne sert qu'aux cubes gris : dès que tu mets de vrais
    // modèles, retire l'appel à Teinter() dans Rafraichir().
    public static readonly Dictionary<string, Color> COULEURS = new Dictionary<string, Color>
    {
        { ItemId.Loupe,       new Color(0.91f, 0.84f, 0.69f) },
        { ItemId.Soda,        new Color(0.35f, 0.72f, 0.91f) },
        { ItemId.Reverse,     new Color(0.24f, 0.61f, 0.88f) },
        { ItemId.Handcuffs,   new Color(0.73f, 0.76f, 0.80f) },
        { ItemId.Phone,       new Color(0.35f, 0.38f, 0.41f) },
        { ItemId.Shield,      new Color(0.49f, 0.85f, 0.76f) },
        { ItemId.Hypercharge, new Color(0.96f, 0.77f, 0.26f) },
    };

    // ------------------------------------------------------------
    //  Démarrage
    // ------------------------------------------------------------

    void Start()
    {
        //  D'abord la cadence : sans ces deux lignes, Android rend
        //  30 images par seconde et les animations perdent la moitié de
        //  leur fluidité. `vSyncCount = 0` est indispensable — tant
        //  qu'il vaut autre chose, `targetFrameRate` est ignoré.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = imagesParSeconde;

        FiletDeSecurite();
        Rideau.Lever();

        //  Où les quatre mains se reposent, relevé une fois la table
        //  dressée : les menottes les écartent, et il faut savoir où les
        //  remettre.
        var dispo = GetComponent<Disposition>();
        if (dispo != null)
        {
            reposMains[0] = dispo.maMainGauche != null ? dispo.maMainGauche.position : Vector3.zero;
            reposMains[1] = dispo.maMainDroite != null ? dispo.maMainDroite.position : Vector3.zero;
            reposMains[2] = dispo.mainGauche != null ? dispo.mainGauche.position : Vector3.zero;
            reposMains[3] = dispo.mainDroite != null ? dispo.mainDroite.position : Vector3.zero;
        }

        if (fusil != null) reposFusil = fusil.position;

        titre[0] = UnityEngine.Random.Range(0, TITRES.Length);
        titre[1] = UnityEngine.Random.Range(0, TITRES.Length);

        ReglerLeBot();
        OublierLAffichage();

        jeu = GameLogic.CreateGame();
        affiche = jeu;

        //  LA TABLE EST RANGÉE TOUT DE SUITE, avant la première image.
        //  Rafraichir n'était appelé qu'à la FIN du premier tour de
        //  boucle — c'est-à-dire après les quatre secondes du lancer de
        //  dé. Pendant tout ce temps, les seize emplacements montraient
        //  les objets d'aperçu posés par l'éditeur : la partie s'ouvrait
        //  sur un inventaire imaginaire.
        Rafraichir();

        message = "Le dé désigne le joueur " + (jeu.Current + 1);
        StartCoroutine(Derouler());
    }

    // Si la scène n'a pas été construite, on refabrique le minimum
    // pour que Play ne donne pas un écran noir sans explication.
    private void FiletDeSecurite()
    {
        if (fusil != null) return;

        Debug.LogWarning("VueJeu : aucun objet de scène relié. " +
                         "Des cubes gris temporaires sont fabriqués. " +
                         "Utilise le menu BLANKSHOT > Construire la scène grise " +
                         "pour obtenir des objets manipulables dans l'éditeur.");

        var construits = DecorProvisoire.Fabriquer(transform);
        table = construits.table;
        fusil = construits.fusil;
        adversaire = construits.adversaire;
        mesCases = construits.mesCases;
        sesCases = construits.sesCases;
    }

    // ------------------------------------------------------------
    //  Le déroulement automatique des phases
    // ------------------------------------------------------------

    private IEnumerator Derouler()
    {
        while (true)
        {
            if (jeu.Phase == Phase.Toss)
            {
                occupations++;
                message = "Le sort désigne celui qui ouvre";

                var fleche = Modeles.Fleche(transform, true);
                if (fleche != null) fleche.localScale = Vector3.one * 1.9f;

                //  ÉTIRÉ SUR LA DURÉE EXACTE DE LA ROTATION (2,30 s).
                //  Le cliquetis s'arrête donc pile quand la flèche
                //  s'arrête, et comme le ralentir baisse sa hauteur, il
                //  décélère avec elle sans qu'on ait rien à monter.
                Sons.Etirer("26_sort", 0.66f, 0.90f);

                yield return Jouer(Animations.Sort(fleche, MilieuDeTable(),
                                                   jeu.Current == MOI));
                Modeles.Fleche(transform, false);

                //  LA GRANDE ANNONCE. La flèche donne le suspense, mais
                //  presque dans l'axe de la caméra elle laisse toujours
                //  un doute d'un ou deux degrés : le mot tranche.
                if (jeu.Current == MOI)
                    Annoncer("C'EST VOUS QUI COMMENCEZ", MaCouleur, 1.9f);
                else
                    Annoncer("C'EST L'ADVERSAIRE QUI COMMENCE", SaCouleur, 1.9f);

                yield return new WaitForSeconds(1.9f);

                jeu = GameLogic.DismissToss(jeu);
                occupations = Mathf.Max(0, occupations - 1);
            }
            else if (jeu.PhoneBroken)
            {
                //  L'écran affiche « ? » : le son doit dire l'échec, pas
                //  la révélation. Le fichier n'existe pas encore, donc
                //  ça ne fait rien aujourd'hui — et ça se mettra à
                //  jouer tout seul le jour où il arrivera.
                Sons.Jouer("16_telephone_muet", 0.70f);
                message = "Téléphone cassé — aucune info à dévoiler";
                jeu = GameLogic.ClearPhoneBroken(jeu);
            }
            else if (jeu.Phase == Phase.RoundIntro)
            {
                occupations++;
                message = "ROUND " + jeu.RoundNo;
                Sons.Jouer("25_round", 0.75f);
                yield return new WaitForSeconds(delaiIntro);

                if (jeu.Refresh[0] || jeu.Refresh[1])
                {
                    soigne = jeu.Refresh[MOI] ? MOI : 1;
                    jeu = GameLogic.ApplyRefresh(jeu);
                    message = "Soin de début de round";

                    Sons.Jouer("27_soin", 0.26f);

                    // Les croix vertes montent pendant ce temps-là.
                    soin = 1.6f;
                    while (soin > 0f) { soin -= Time.deltaTime; yield return null; }
                    soin = 0f;
                    soigne = -1;
                }
                jeu = GameLogic.DismissRoundIntro(jeu);
                occupations = Mathf.Max(0, occupations - 1);
            }
            else if (jeu.Phase == Phase.Looting)
            {
                //  ON PREND LA MAIN ET ON LA REND À CHAQUE TOUR DE
                //  BOUCLE, quoi qu'il arrive.
                //
                //  C'est ici que j'ai cassé le jeu. `occupe` était un
                //  drapeau, et cette branche le levait à chaque passage
                //  sans le baisser — sans conséquence, puisque lever
                //  deux fois un drapeau déjà levé ne fait rien. En le
                //  transformant en compteur par simple remplacement de
                //  texte, chaque passage a commencé à AJOUTER une main
                //  qui n'était jamais rendue : au bout de deux objets
                //  distribués, plus aucun clic n'était écouté de la
                //  partie entière.
                //
                //  La leçon vaut d'être écrite : un drapeau se lève sans
                //  compter, un compteur non. Traduire l'un en l'autre à
                //  la main demande de vérifier CHAQUE chemin, pas de
                //  remplacer chaque ligne.
                occupations++;

                if (!GameLogic.LootFinished(jeu))
                {
                    yield return Distribution();
                }
                else
                {
                    if (coffreOuvert)
                    {
                        yield return Jouer(Animations.CoffreSeFerme(coffre));
                        Modeles.Coffre(transform, false);
                        coffreOuvert = false;
                    }

                    //  L'ARME ARRIVE EN DERNIER, une fois le coffre parti.
                    //  Elle tombait avant le butin : le round semblait
                    //  commencer, puis on distribuait — l'ordre du
                    //  cérémonial était à l'envers.
                    if (fusil != null)
                    {
                        message = "L'arme est sur la table";

                        //  Elle tombe d'un peu au-dessus du cadre : le
                        //  bruit arrive donc quand elle touche, pas
                        //  quand elle part.
                        StartCoroutine(SonDans(0.30f, "24_arme_tombe", 1.00f, false));

                        yield return Jouer(Animations.LArmeTombe(fusil, reposFusil,
                                                                 Quaternion.identity));
                    }

                    jeu = GameLogic.StartPlaying(jeu);
                    // Sans ça, « Distribution des objets… » restait
                    // affiché pendant que le jeu attendait le joueur :
                    // on croyait l'application figée alors qu'elle
                    // attendait un clic.
                    message = jeu.Current == MOI
                        ? "À toi de jouer"
                        : "Au bot de jouer";
                }

                occupations = Mathf.Max(0, occupations - 1);
            }
            else if (jeu.Phase == Phase.Playing && jeu.Current != MOI)
            {
                occupations++;

                //  IL RÉFLÉCHIT AVANT D'OUVRIR SON TOUR.
                //  Une à trois secondes, tirées au sort, une seule fois
                //  au début de son tour — et un temps bien plus court
                //  entre deux actions du même tour. Un adversaire qui
                //  répond toujours au même dixième de seconde n'a l'air
                //  de rien décider ; un qui marque une pause avant
                //  chaque geste devient interminable.
                if (dernierJoueur != jeu.Current)
                {
                    dernierJoueur = jeu.Current;
                    if (messageTenu <= 0f) message = "Le bot réfléchit…";
                    yield return new WaitForSeconds(UnityEngine.Random.Range(1.0f, 3.0f));
                }
                else
                {
                    yield return new WaitForSeconds(delaiBot);
                }

                var action = Bot.NextAction(jeu);
                if (action.Type == BotActionType.Item)
                {
                    message = "Le bot utilise " + Items.NameOf(action.ItemId);
                    yield return SequenceObjet(action.Slot, false);
                }
                else
                {
                    yield return SequenceDeTir(action.Target);
                }
                occupations = Mathf.Max(0, occupations - 1);
            }
            else
            {
                //  C'est à moi (ou la partie est finie). On note que la
                //  main a changé, sinon le bot ne réfléchirait qu'à son
                //  tout premier tour : son temps de réflexion se déclenche
                //  sur le CHANGEMENT de joueur.
                if (jeu.Phase == Phase.Playing) dernierJoueur = jeu.Current;

                //  LES MENOTTES SE DÉFONT QUAND LE TOUR SAUTÉ EST PASSÉ.
                //
                //  Elles étaient posées et plus jamais retirées : au bout
                //  de deux ou trois usages, les quatre mains restaient
                //  écartées pour le reste de la partie, et on avait l'air
                //  menottés tous les deux en permanence. L'animation de
                //  libération existait depuis le début et n'était appelée
                //  nulle part.
                //  Et pas pendant autre chose : une libération lancée
                //  au milieu d'un tir pilotait les mêmes mains que
                //  l'encaissement, et rendait la main au joueur trois
                //  secondes trop tôt.
                for (int i = 0; i < 2 && enAnimation == 0; i++)
                {
                    if (!menotte[i] || jeu.Skip[i]) continue;
                    menotte[i] = false;
                    yield return Liberation(i);
                }

                yield return null;
            }

            if (!occupe) affiche = jeu;
            Rafraichir();
            yield return null;
        }
    }

    // ------------------------------------------------------------
    //  Ce qui se voit
    // ------------------------------------------------------------

    private void Rafraichir()
    {
        if (jeu == null) return;

        //  LA 3D LIT L'ÉTAT AFFICHÉ, comme l'interface. Elle lisait
        //  l'état réel : l'embout s'allumait et les objets changeaient
        //  de case avant que l'animation ne les montre, pendant que le
        //  compteur, lui, attendait. Deux horloges pour une seule scène.
        var vu = affiche ?? jeu;

        //  ENTRE DEUX ANIMATIONS, TOUT REVIENT À SA PLACE.
        //
        //  Chaque animation relève elle-même la pose de repos au moment
        //  où elle démarre, et l'y remet en finissant. Ça marche — tant
        //  qu'aucune n'est interrompue et qu'aucune ne démarre pendant
        //  qu'une autre range ses affaires. Sinon la pose relevée est
        //  déjà fausse, et l'erreur se REPORTE : après l'hypercharge, le
        //  fusil lévitait au-dessus de la table.
        //
        //  Le repos est donc relevé UNE FOIS au démarrage et réimposé
        //  dès que plus rien ne bouge. C'est le filet qui rattrape toute
        //  la famille de ces défauts d'un coup, au lieu de les corriger
        //  un par un à mesure qu'on les rencontre.
        if (!occupe && !modeVisee && enAnimation == 0)
        {
            if (fusil != null)
            {
                fusil.position = reposFusil;
                fusil.localScale = Vector3.one;
            }

            var dd = GetComponent<Disposition>();
            if (dd != null)
            {
                RemettreLaMain(dd.maMainGauche, reposMains[0], menotte[MOI]);
                RemettreLaMain(dd.maMainDroite, reposMains[1], menotte[MOI]);
                RemettreLaMain(dd.mainGauche, reposMains[2], menotte[1] || etourdi);
                RemettreLaMain(dd.mainDroite, reposMains[3], menotte[1] || etourdi);
            }
        }

        if (fusil != null && !occupe && enAnimation == 0)
        {
            // Le fusil est modélisé couché le long de Z, canon vers
            // l'adversaire. Le retourner vers moi est donc un demi-tour
            // sur place, pas une bascule — sinon il finirait la crosse
            // en l'air.
            bool versMoi = (vu.Target == Target.Self && vu.Current == MOI)
                           || (vu.Target == Target.Opponent && vu.Current != MOI);
            fusil.rotation = Quaternion.Euler(0f, versMoi ? 180f : 0f, 0f);

            // Hyperchargé : l'embout s'allume au lieu de repeindre toute
            // l'arme, qui a maintenant ses propres matières.
            var embout = fusil.Find("ModeleFusil/Embout");
            if (embout != null)
            {
                Teinter(embout, vu.Hypercharged
                    ? new Color(1f, 0.92f, 0.35f)
                    : new Color(0.95f, 0.45f, 0.12f));
            }
        }

        // Les objets posés sur la table : une case allumée par objet tenu.
        AfficherCases(mesCases, vu.Players[MOI].Items);
        AfficherCases(sesCases, vu.Players[1].Items);

        //  L'OBJET EN COURS D'ANIMATION RESTE VISIBLE.
        //
        //  La règle le retire de la main dès qu'on l'utilise, et cet
        //  affichage l'éteint aussitôt — pendant que l'animation, elle,
        //  continuait de le manipuler. On voyait le joueur porter du
        //  vide à sa bouche.
        //
        //  Le défaut ne venait pas de l'ordre des appels : la boucle
        //  principale rafraîchit à chaque image, EN MÊME TEMPS que
        //  l'animation tourne dans sa propre coroutine. Aucun
        //  réagencement n'y aurait suffi, il fallait dire lequel garder.
        for (int i = 0; i < modelesAnimes.Count; i++)
            if (modelesAnimes[i] != null && !modelesAnimes[i].gameObject.activeSelf)
                modelesAnimes[i].gameObject.SetActive(true);

        //  ET LES MENOTTES POSÉES RESTENT VISIBLES jusqu'à la
        //  libération. Elles disparaissaient à l'instant précis où elles
        //  se refermaient : la victime gardait les mains écartées sur
        //  rien pendant tout un tour, et la libération jouait ensuite
        //  sur un objet éteint. C'est le même défaut que l'objet qu'on
        //  utilise, mais il dure un tour au lieu d'une animation.
        for (int i = 0; i < 2; i++)
            if (menottesPosees[i] != null && !menottesPosees[i].gameObject.activeSelf)
                menottesPosees[i].gameObject.SetActive(true);

        //  LA BULLE DE BOUCLIER S'ÉTEINT QUAND LE BOUCLIER EST CONSOMMÉ.
        //
        //  Elle ne s'allume PAS ici : c'est l'animation de la potion qui
        //  la pose, avec sa taille et sa place. Allumée depuis
        //  l'affichage, elle apparaîtrait grosse comme une bille au
        //  milieu du crâne. Ici on ne fait que la retirer.
        var d = GetComponent<Disposition>();
        if (d != null && !occupe && enAnimation == 0)
        {
            if (vu.Shield[1] == ShieldState.None) Modeles.Bulle(d.tete, false);

            var cam = Camera.main;
            if (cam != null && vu.Shield[MOI] == ShieldState.None)
                Modeles.Bulle(cam.transform, false);
        }

        //  L'adversaire n'est PLUS repeint à chaque image.
        //  Teinter parcourt tous ses morceaux — ses yeux et sa bulle
        //  compris — et les repassait en gris soixante fois par seconde.
        //  Il jouait donc sans visage, exactement comme sur les planches
        //  avant que je trouve le même piège dans Peindre. Le bouclier
        //  se lit maintenant à sa bulle et au cercle cyan de sa
        //  bannière, ce qui vaut mieux qu'un mannequin qui change de
        //  couleur.
    }

    private void AfficherCases(Transform[] cases, List<string> mains)
    {
        if (cases == null) return;
        for (int slot = 0; slot < cases.Length; slot++)
        {
            if (cases[slot] == null) continue;

            // L'emplacement reste toujours actif : c'est lui qui porte la
            // zone tactile. C'est le MODÈLE qui apparaît ou disparaît.
            if (!cases[slot].gameObject.activeSelf) cases[slot].gameObject.SetActive(true);

            //  ON NE RÉAFFICHE QUE CE QUI A CHANGÉ.
            //
            //  MontrerModele parcourt les sept modèles de l'emplacement
            //  et les cherche par leur nom : cent douze recherches de
            //  hiérarchie et autant de concaténations de chaînes à
            //  chaque image, pour un résultat identique dans 99 % des
            //  cas. C'était le poste le plus lourd de ce fichier, et sur
            //  téléphone ça compte.
            string tenu = slot < mains.Count ? mains[slot] : null;

            //  ET LA CLÉ DIT AUSSI SI QUELQUE CHOSE EST MAINTENU DE
            //  FORCE dans cet emplacement.
            //
            //  Deux mécanismes gardent un modèle allumé en dehors de ce
            //  cache : l'objet en cours d'animation, et les menottes
            //  posées, qui restent visibles tout un tour. Le cache ne les
            //  voyait pas : quand la contrainte se relâchait, il croyait
            //  l'emplacement déjà correct et n'éteignait jamais le
            //  modèle resté allumé. D'où deux objets dans la même case —
            //  les menottes vues à travers le soda.
            //
            //  Je l'avais corrigé deux fois en pensant à invalider le
            //  cache à la main aux endroits qui relâchent. Il en restait
            //  un troisième, et il en serait resté d'autres. En mettant
            //  la contrainte DANS la clé, le relâchement change la clé
            //  tout seul : il n'y a plus rien à penser.
            bool force = Maintenu(cases[slot]);

            string cle = force ? tenu + " +" : tenu;

            int rang = (cases == mesCases ? 0 : 8) + slot;
            if (montre[rang] == cle) continue;

            montre[rang] = cle;
            Disposition.MontrerModele(cases[slot], tenu);
        }
    }

    // Les matières sont gardées en mémoire : en fabriquer une neuve à
    // chaque rafraîchissement remplissait la mémoire pour rien.
    private readonly Dictionary<Color, Material> matieres = new Dictionary<Color, Material>();

    private Material MatiereDe(Color c)
    {
        Material m;
        if (!matieres.TryGetValue(c, out m))
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            matieres[c] = m;
        }
        return m;
    }

    private void Teinter(Transform t, Color c)
    {
        var r = t.GetComponent<Renderer>();

        // L'adversaire n'est pas une forme unique mais un assemblage :
        // tête, buste et deux mains. Il n'a donc pas de rendu à lui, il
        // faut teinter chacun de ses morceaux.
        if (r == null)
        {
            foreach (var morceau in t.GetComponentsInChildren<Renderer>())
            {
                morceau.material = MatiereDe(c);
            }
            return;
        }

        r.material = MatiereDe(c);
    }

    // ------------------------------------------------------------
    //  Les clics
    // ------------------------------------------------------------

    private bool AMoiDeJouer()
    {
        return jeu != null && jeu.Phase == Phase.Playing && jeu.Current == MOI && !occupe;
    }

    // ------------------------------------------------------------
    //  L'HORLOGE
    // ------------------------------------------------------------
    //  Quarante secondes par tour, remises à zéro à chaque passage de
    //  main, et cinq secondes rendues par objet utilisé : réfléchir
    //  coûte, agir paie.
    //
    //  Elle ne tourne QUE pendant ma réflexion — pas pendant les
    //  animations, pas pendant le tour du bot. Une horloge qui court
    //  sur du spectacle punit le joueur pour quelque chose qu'il ne
    //  contrôle pas.
    //
    //  Elle existait dans les règles depuis le début et PERSONNE NE
    //  L'APPELAIT : `TickClock` n'avait aucun appelant dans tout le
    //  projet. Le compte à rebours était affiché nulle part et ne
    //  descendait jamais.

    private float seconde;

    private void Horloge()
    {
        if (jeu.Phase != Phase.Playing || occupe || jeu.Current != MOI) { seconde = 0f; return; }

        seconde += Time.deltaTime;
        if (seconde < 1f) return;
        seconde -= 1f;

        jeu = GameLogic.TickClock(jeu);
        if (jeu.Clock > 0) return;

        //  À zéro, LE COUP PART SUR L'ADVERSAIRE. Ne rien décider est
        //  une décision, et c'est celle-là.
        message = "Temps écoulé — le coup part tout seul";
        Tirer(Target.Opponent);
    }

    // ------------------------------------------------------------
    //  LA CADENCE, MESURÉE SUR L'APPAREIL
    // ------------------------------------------------------------
    //  J'ai cherché le nombre d'images par seconde du téléphone par le
    //  câble pendant dix minutes, sans y arriver proprement. Le jeu, lui,
    //  connaît la réponse à chaque image : il suffisait de la lui
    //  demander.
    //
    //  Affiché uniquement dans la version de test. La version de sortie
    //  ne le compte même pas.
    private float cadence;

    //  APRÈS les animations et AVANT que l'interface se dessine.
    //
    //  Le masque est une photographie des positions du moment : pris
    //  dans `Update`, il montrerait l'objet là où il était avant que
    //  l'animation de cette image ne le déplace, et le halo traînerait
    //  d'une image derrière lui — assez pour se voir sur un objet qui
    //  flotte au-dessus du coffre.
    void LateUpdate()
    {
        if (designe != RIEN && contourPose != null)
            contour.Preparer(contourPose, Camera.main);
        else
            contour.Oublier();
    }

    void OnDestroy()
    {
        //  Les images de rendu ne sont pas ramassées toutes seules :
        //  laissées derrière, elles gardent leur mémoire vidéo jusqu'à
        //  la fermeture du jeu.
        contour.Liberer();
    }

    void Update()
    {
        if (Debug.isDebugBuild)
        {
            //  Lissé : la valeur brute saute de 55 à 61 dix fois par
            //  seconde et devient illisible. `unscaledDeltaTime` parce
            //  qu'un ralenti d'animation ne doit pas mentir sur la
            //  vitesse réelle de l'appareil.
            float brut = 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            cadence = cadence <= 0f ? brut : Mathf.Lerp(cadence, brut, 0.05f);
        }

        if (jeu == null) return;

        Horloge();

        if (degat > 0f) degat = Mathf.Max(0f, degat - Time.deltaTime);

        //  LA TRAÎNE DE LA BARRE DE VIE se résorbe ici, une fois par
        //  image, et pas dans le dessin : `OnGUI` est appelé plusieurs
        //  fois par image, la traîne descendrait deux à trois fois plus
        //  vite selon la machine.
        var affichee = affiche ?? jeu;
        for (int j = 0; j < 2; j++)
        {
            float vise = Mathf.Clamp01(affichee.Players[j].Lives / (float)GameLogic.MAX_LIVES);
            if (vieMontree[j] < 0f) { vieMontree[j] = vise; continue; }

            //  Elle DESCEND doucement et REMONTE d'un coup : perdre se
            //  regarde, gagner se constate. Un soin qui se remplirait
            //  lentement ferait douter de ce qu'on a reçu.
            if (vieMontree[j] > vise)
                vieMontree[j] = Mathf.Max(vise, vieMontree[j] - Time.deltaTime * 0.55f);
            else
                vieMontree[j] = vise;
        }
        if (messageTenu > 0f) messageTenu -= Time.deltaTime;

        if (annonceReste > 0f)
        {
            annonceReste -= Time.deltaTime;
            if (annonceReste <= 0f) annonce = null;
        }

        // Ce qui était désigné ne l'est plus dès que la main change.
        if (!AMoiDeJouer() && designe != RIEN && !modeVisee) Designer(RIEN);

        //  LE CLIC QUI RÉCOLTE passe avant tout le reste : pendant le
        //  butin ce n'est pas mon tour, donc AMoiDeJouer est faux et
        //  aucun clic ne serait écouté.
        if (butinEnAttente)
        {
            if (Input.GetMouseButtonDown(0))
            {
                Sons.Jouer("06_confirmation", 0.85f);
                butinEnAttente = false;
            }
            return;
        }

        //  LE DEUXIÈME CLIC PRESSE LE COFFRE.
        //
        //  Le coffre arrive, s'ouvre, l'objet monte, il redescend :
        //  quatre animations qu'on regarde avec plaisir la première
        //  fois et avec impatience la quarantième. Un clic pendant
        //  l'une d'elles la pose à sa fin exacte.
        //
        //  Donc : clic pour ouvrir, clic pour prendre, et un clic de
        //  plus à n'importe quel moment pour que ça aille vite. Celui
        //  qui veut regarder ne clique pas et ne perd rien.
        if (jeu.Phase == Phase.Looting && enAnimation > 0
            && Input.GetMouseButtonDown(0))
        {
            Sons.Jouer("06_confirmation", 0.85f);
            Achever(false);
            return;
        }

        if (modeVisee) { Viser(); return; }

        if (!Input.GetMouseButtonDown(0)) return;
        if (!AMoiDeJouer()) return;

        var cam = Camera.main;
        if (cam == null) return;

        RaycastHit hit;
        if (!Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition), out hit, 100f))
        {
            Designer(RIEN);
            return;
        }

        var touche = hit.collider.transform;

        // Le fusil.
        if (fusil != null && (touche == fusil || touche.IsChildOf(fusil)))
        {
            //  DEUX CLICS, DEUX SONS. Le premier interroge, le second
            //  engage : c'est la seule chose qui distingue les deux
            //  gestes au doigt, l'écran ne rendant rien sous le pouce.
            if (designe == FUSIL) { Sons.Jouer("06_confirmation", 0.85f); EntrerEnVisee(); }
            else { Sons.Varier("05_selection", 0.70f); Designer(FUSIL); }
            return;
        }

        // Une de mes cases d'objet.
        for (int slot = 0; slot < mesCases.Length; slot++)
        {
            var c = mesCases[slot];
            if (c == null) continue;
            if (touche != c && !touche.IsChildOf(c)) continue;

            var mains = jeu.Players[MOI].Items;
            if (slot >= mains.Count) { Designer(RIEN); return; }

            if (designe != slot) { Sons.Varier("05_selection", 0.70f); Designer(slot); return; }

            // Deuxième clic sur le même objet : on l'utilise.
            string id = mains[slot];
            string refus = GameLogic.ItemBlockedReason(jeu, id);

            //  UN REFUS A SON PROPRE SON. Sans lui, un objet qu'on ne
            //  peut pas jouer ne répond rien du tout et le joueur croit
            //  que son doigt n'a pas porté.
            if (refus != null)
            {
                Sons.Jouer("16_telephone_muet", 0.55f);
                message = "Impossible : " + refus;
                return;
            }

            Sons.Jouer("06_confirmation", 0.85f);
            Designer(RIEN);
            message = "Tu utilises " + Items.NameOf(id);
            StartCoroutine(SequenceObjet(slot, true));
            return;
        }

        // Cliqué à côté : on désélectionne.
        Designer(RIEN);
    }

    // ------------------------------------------------------------
    //  Désigner, c'est allumer un contour et une fiche
    // ------------------------------------------------------------

    private void Designer(int quoi)
    {
        if (designe == quoi) return;

        contourPose = null;
        designe = quoi;

        if (quoi == FUSIL) contourPose = fusil;
        else if (quoi >= 0 && quoi < mesCases.Length) contourPose = ModeleTenu(quoi);
    }

    // ------------------------------------------------------------
    //  LA BOÎTE DE L'OBJET, À L'ÉCRAN
    // ------------------------------------------------------------
    //  Le contour est dessiné À L'ÉCRAN et non dans la scène, et ce
    //  n'est pas de la facilité.
    //
    //  J'ai d'abord fait la méthode classique — une copie plus grosse de
    //  l'objet dont on ne dessine que les faces arrière. Elle suppose UN
    //  maillage ; nos objets en ont dix à quinze, et chaque copie
    //  débordait sur ses voisines : le fusil se retrouvait quadrillé de
    //  traits blancs comme un plan technique. Peinte plus tôt pour se
    //  faire recouvrir, elle disparaissait entièrement. J'ai ensuite
    //  essayé un anneau posé sur la table : correct pour une loupe,
    //  absurde pour un fusil de trois unités de long, qui se retrouvait
    //  cerclé d'un anneau large comme le plateau.
    //
    //  Un cadre à l'écran, lui, marche pour tout, ne peut être masqué
    //  par rien, et c'est ce que le joueur appelle « un contour ».

    private bool BoiteEcran(Transform quoi, out Rect ou)
    {
        ou = new Rect();

        var cam = Camera.main;
        if (cam == null || quoi == null) return false;

        bool trouve = false;
        var etendue = new Bounds();
        foreach (var r in quoi.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled) continue;

            //  UNE DOUILLE EN VOL NE FAIT PAS PARTIE DE L'ARME.
            //
            //  Elle reste fille du fusil même une fois éjectée — c'est
            //  voulu, elle n'a nulle part ailleurs où vivre — mais elle
            //  s'en éloigne. Comptée dans l'encombrement, elle étirait
            //  le cadre de sélection jusqu'à elle, parfois hors écran.
            //
            //  Une douille oubliée par un scénario rendait le défaut
            //  spectaculaire ; ce cas-là est corrigé, mais le cadre ne
            //  doit pas non plus s'étirer sur une douille parfaitement
            //  normale en train de rebondir sur la table.
            if (r.GetComponentInParent<DouilleEjectable>() != null) continue;

            if (!trouve) { etendue = r.bounds; trouve = true; }
            else etendue.Encapsulate(r.bounds);
        }
        if (!trouve) return false;

        float x0 = float.MaxValue, y0 = float.MaxValue;
        float x1 = float.MinValue, y1 = float.MinValue;

        for (int i = 0; i < 8; i++)
        {
            var coin = new Vector3(
                (i & 1) == 0 ? etendue.min.x : etendue.max.x,
                (i & 2) == 0 ? etendue.min.y : etendue.max.y,
                (i & 4) == 0 ? etendue.min.z : etendue.max.z);

            var p = cam.WorldToScreenPoint(coin);
            if (p.z <= 0f) continue;

            x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
            y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
        }
        if (x1 <= x0 || y1 <= y0) return false;

        //  L'écran compte ses Y depuis le haut, la caméra depuis le bas.
        //
        //  Et l'interface ne commence plus au coin de la dalle mais au
        //  coin de la zone sûre : il faut retrancher son origine, sinon
        //  le contour se dessine décalé du trou de la caméra — un défaut
        //  qui n'apparaîtrait QUE sur un téléphone à encoche, c'est-à-dire
        //  jamais dans l'éditeur.
        const float marge = 6f;
        var z = Zone;
        ou = new Rect((x0 - z.x) / Echelle - marge,
                      (Screen.height - y1 - z.y) / Echelle - marge,
                      (x1 - x0) / Echelle + marge * 2f,
                      (y1 - y0) / Echelle + marge * 2f);
        return true;
    }

    //  Le contour se pose sur le MODÈLE allumé, pas sur l'emplacement :
    //  l'emplacement est une boîte invisible, l'entourer dessinerait un
    //  rectangle dans le vide.
    private Transform ModeleTenu(int slot)
    {
        if (mesCases[slot] == null) return null;

        var mains = jeu.Players[MOI].Items;
        if (slot >= mains.Count) return null;

        return mesCases[slot].Find("Modele_" + mains[slot]);
    }

    // ------------------------------------------------------------
    //  Le mode visée
    // ------------------------------------------------------------
    //  Tout s'assombrit sauf l'adversaire et mes mains — c'est-à-dire
    //  sauf ce qui est en jeu. Le voile est un objet de la scène ;
    //  l'adversaire et les mains reçoivent des doublures dessinées
    //  par-dessus lui.

    // ------------------------------------------------------------
    //  DÉFILER POUR CHOISIR SA CIBLE
    // ------------------------------------------------------------
    //  C'est un GLISSÉ, pas une molette. Je n'avais mis que la molette
    //  et les flèches : ça ne marchait pas chez Jabah, et de toute
    //  façon ça n'existe pas sur un téléphone — or le geste visé est
    //  justement celui du pouce.
    //
    //  On appuie, on tire vers le haut ou vers le bas, on relâche. À la
    //  souris c'est un cliquer-glisser, au doigt c'est le même geste, et
    //  le même code sert les deux. La molette et les flèches restent, en
    //  raccourci.
    //
    //  Le seuil est en FRACTION DE L'ÉCRAN et non en pixels : quinze
    //  pixels sont un geste sur un moniteur et un tremblement sur un
    //  téléphone à haute densité.

    private float departGlisse = float.NaN;
    private float glisse;

    private void Viser()
    {
        // Les raccourcis clavier et la molette, s'ils répondent.
        float roulette = Input.mouseScrollDelta.y;
        if (roulette > 0.01f || Input.GetKeyDown(KeyCode.UpArrow)
            || Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.W))
        { Tirer(Target.Opponent); return; }

        if (roulette < -0.01f || Input.GetKeyDown(KeyCode.DownArrow)
            || Input.GetKeyDown(KeyCode.S))
        { Tirer(Target.Self); return; }

        // Le glissé.
        if (Input.GetMouseButtonDown(0))
        {
            departGlisse = Input.mousePosition.y;
            glisse = 0f;
            return;
        }

        if (float.IsNaN(departGlisse)) return;

        glisse = (Input.mousePosition.y - departGlisse) / Screen.height;

        if (!Input.GetMouseButton(0))
        {
            const float SEUIL = 0.055f;
            float fait = glisse;

            departGlisse = float.NaN;
            glisse = 0f;

            if (fait > SEUIL) Tirer(Target.Opponent);
            else if (fait < -SEUIL) Tirer(Target.Self);
        }
    }

    private void EntrerEnVisee()
    {
        Designer(RIEN);
        modeVisee = true;
        departGlisse = float.NaN;
        glisse = 0f;

        //  JUSTE LE SOMBRE. Je détachais aussi l'adversaire et mes
        //  mains en les redessinant par-dessus le voile : ça les rendait
        //  plats et sur-éclairés, et ça attirait l'œil sur des mains
        //  posées plutôt que sur la décision à prendre.
        var cam = Camera.main;
        if (cam != null) Modeles.Voile(cam.transform, true);
    }

    private void SortirDeVisee()
    {
        modeVisee = false;

        var cam = Camera.main;
        if (cam != null) Modeles.Voile(cam.transform, false);
    }

    private IEnumerable<Transform> MesMains()
    {
        var d = GetComponent<Disposition>();
        if (d == null) yield break;

        if (d.maMainGauche != null) yield return d.maMainGauche;
        if (d.maMainDroite != null) yield return d.maMainDroite;
    }

    private void Tirer(Target cible)
    {
        SortirDeVisee();
        StartCoroutine(SequenceDeTir(cible));
    }

    // ------------------------------------------------------------
    //  LES ANIMATIONS, BRANCHÉES SUR LA PARTIE
    // ------------------------------------------------------------
    //  Un scénario est une FONCTION DU TEMPS, pas une coroutine : c'est
    //  ce qui permettait de le photographier depuis l'éditeur, la boucle
    //  de jeu arrêtée. Pour le jouer en vrai, il suffit donc de le faire
    //  avancer image par image. Tout le mécanisme tient dans ces six
    //  lignes, et c'est exactement pour ça qu'il a été écrit comme ça.

    //  `jusqua` permet d'arrêter le scénario en cours de route et de
    //  laisser la pose telle quelle : c'est ce qui fige l'adversaire
    //  éliminé au point où son corps est le plus reculé.
    //  LE COMPTEUR D'ANIMATIONS EN COURS.
    //
    //  Le filet de remise au repos se fiait à `occupe`, un drapeau que
    //  cinq endroits écrivent — et il suffit qu'un seul le baisse trop
    //  tôt pour que l'affichage reprenne la main pendant qu'une
    //  animation travaille. C'est ce que Jabah a vu : ses mains et le
    //  fusil qui sautent pendant l'hypercharge adverse.
    //
    //  Ce compteur, lui, ne peut pas mentir : TOUTE animation passe par
    //  `Jouer`, donc il est exact par construction. Un drapeau se
    //  raisonne, un compteur se compte.
    private int enAnimation;

    private IEnumerator Jouer(Scenario s, float jusqua = 0f)
    {
        if (s == null) yield break;

        //  LES LETTRES SUR LES MAINS, annoncees ICI et nulle part
        //  ailleurs. Tous les scenarios passent par cette methode :
        //  une seule couture au lieu de vingt, donc un seul endroit
        //  ou l instrument peut se desynchroniser.
        var dl = GetComponent<Disposition>();
        if (dl != null)
            LettresMains.Annoncer(s.Nom, dl.maMainGauche, dl.maMainDroite,
                                  dl.mainGauche, dl.mainDroite);

        enAnimation++;
        try { yield return Deroule(s, jusqua); }
        finally { enAnimation--; }
    }

    //  CE QUI JOUE ENCORE, POUR POUVOIR LE TERMINER.
    //
    //  Première tentative : accélérer la traîne six fois. C'était deux
    //  défauts au lieu d'un.
    //
    //  Les mains fouettaient — un geste six fois trop rapide ne se lit
    //  pas comme de l'empressement, il se lit comme une panne. ET le
    //  verrou tenait quand même, parce que ce n'est pas la vitesse qui
    //  bloquait : c'est `QueToutSeTaise` au DÉBUT de l'action suivante.
    //  J'avais accéléré la fin de l'ANIMATION sans toucher à la fin de
    //  l'ACTION. Deux choses différentes, et j'avais corrigé la mauvaise.
    //
    //  `Scenario.Avancer` est une fonction du temps : lui demander mille
    //  secondes lui fait parcourir chaque geste restant et poser chacun
    //  à sa fin EXACTE. On TERMINE donc, au lieu d'attendre et au lieu
    //  d'accélérer. Qui regarde voit l'animation entière à sa vitesse
    //  naturelle ; qui enchaîne la coupe net — comme on repose un objet
    //  parce qu'on a déjà décidé du coup suivant.
    private readonly List<Scenario> enVol = new List<Scenario>();

    private IEnumerator Deroule(Scenario s, float jusqua)
    {
        enVol.Add(s);
        try
        {
            float fait = 0f;
            while (!s.Fini)
            {
                float pas = Time.deltaTime;
                if (jusqua > 0f && fait + pas >= jusqua) pas = jusqua - fait;

                s.Avancer(pas);
                fait += pas;

                if (jusqua > 0f && fait >= jusqua) yield break;
                yield return null;
            }
        }
        //  Retiré quoi qu'il arrive : une animation interrompue qui
        //  resterait dans la liste ferait « terminer » un scénario mort
        //  à chaque action, pour toujours.
        finally { enVol.Remove(s); }
    }

    //  Vrai quand l'adversaire est assommé : sa pose et ses mains ne
    //  doivent plus être remises au repos.
    private bool etourdi;

    //  LE TIR.
    //  L'animation est jouée AVANT que la règle soit appliquée : elle
    //  part de la table telle qu'elle est, et elle a besoin de savoir ce
    //  qu'il y a dans le canon. On regarde donc la cartouche en place —
    //  la vue a le droit de savoir ce qu'elle doit montrer. Le jour où
    //  un serveur tranchera, c'est lui qui l'enverra.
    private IEnumerator SequenceDeTir(Target cible)
    {
        occupations++;
        yield return QueToutSeTaise(jeu.Current == MOI);

        bool parMoi = jeu.Current == MOI;
        bool surSoi = cible == Target.Self;

        //  IL SE CONCENTRE AVANT DE TIRER. C'est le seul moment où on
        //  peut le regarder décider, et jusqu'ici il n'y avait rien à
        //  regarder.
        if (!parMoi) Grimace("vise", 2.6f);
        bool reelle = jeu.Index >= 0 && jeu.Index < jeu.Shells.Count && jeu.Shells[jeu.Index];
        bool hyper = jeu.Hypercharged;

        // Qui prend le coup, et son bouclier est-il levé ?
        int victime = surSoi ? jeu.Current : GameLogic.OpponentOf(jeu.Current);
        bool bloque = reelle && jeu.Shield[victime] == ShieldState.Active;
        bool mortel = reelle && !bloque && jeu.Players[victime].Lives <= 1;

        jeu = GameLogic.SetTarget(jeu, cible);

        var d = GetComponent<Disposition>();
        var tir = Animations.Tir(new Animations.Coup
        {
            fusil = fusil,
            parLeJoueur = parMoi,
            surSoi = surSoi,
            reelle = reelle,
            hypercharge = hyper,
            bloque = bloque,
            mortel = mortel && victime == MOI,
            poitrineAdverse = Poitrine(d),
            mainGauche = parMoi ? d.maMainGauche : d.mainGauche,
            mainDroite = parMoi ? d.maMainDroite : d.mainDroite,
        });

        //  LA RÉACTION PART EN MÊME TEMPS QUE LE COUP, PAS APRÈS.
        //
        //  Le scénario de tir ne s'arrête pas à la détonation : il range
        //  encore la douille, la laisse reposer, l'efface. Attendre sa
        //  fin faisait sursauter l'adversaire quatre secondes après le
        //  bang — le lien de cause à effet était perdu.
        //
        //  Les deux tournent donc ensemble, sur des objets différents,
        //  et on attend le plus long des deux. `INSTANT_DU_COUP` est le
        //  suspense (2 s) plus la levée de l'arme (0,4).
        const float INSTANT_DU_COUP = 2.42f;

        //  LE BOUCLIER S'EFFACE QUAND ON SE TIRE DESSUS : il ne protège
        //  jamais de soi-même, et c'est la règle la moins devinable du
        //  jeu. Le voir devenir fantôme au moment où l'arme se retourne
        //  la dit sans un mot.
        var monPorteur = jeu.Current == MOI
            ? (Camera.main != null ? Camera.main.transform : null) : d.tete;
        bool sonBouclier = jeu.Shield[jeu.Current] != ShieldState.None;

        if (surSoi && sonBouclier)
            StartCoroutine(Jouer(new Scenario("le bouclier renonce")
                .Puis(() => Animations.BouclierSEfface(monPorteur, 0.45f, true))));

        var enCours = StartCoroutine(Jouer(tir));

        bool ilPrend = reelle && !bloque && ((parMoi && !surSoi) || (!parMoi && surSoi));

        yield return new WaitForSeconds(INSTANT_DU_COUP);

        //  LE SON DU COUP PART ICI, à l'instant exact où la règle
        //  tranche. Les deux suivants sont décalés sur le scénario :
        //  la pompe recule 0,30 s après la détonation, et la douille
        //  touche le bois environ un demi-tour plus tard.
        //
        //  `Varier` sur la pompe et la douille : ce sont les deux sons
        //  qu'on entend le plus souvent, et rejoués à l'identique
        //  vingt fois ils s'entendent comme un fichier.
        Sons.Jouer(reelle ? "01_tir_reel" : "02_tir_vide", reelle ? 0.99f : 0.47f);
        StartCoroutine(SonDans(0.32f, "03_pompe", 0.38f, true));
        StartCoroutine(SonDans(0.78f, "04_douille", 0.67f, true));

        //  Le bourdonnement d'oreille, seulement quand le coup part
        //  près de MOI : c'est ce qui donne son poids à l'arme, et le
        //  subir pour un tir lointain n'aurait pas de sens.
        if (reelle && parMoi) StartCoroutine(SonDans(0.05f, "31_bourdonnement", 0.55f, false));

        //  LA RÈGLE S'APPLIQUE À L'INSTANT DU COUP, pas à la fin de
        //  l'animation. La barre de vie descendait plusieurs secondes
        //  après la détonation — assez pour qu'on ne fasse plus le lien.
        jeu = GameLogic.Fire(jeu);
        affiche = jeu;

        message = (parMoi ? "Tu tires " : "Le bot tire ")
                  + (surSoi ? "sur lui-même" : "sur l'autre")
                  + (jeu.LastEvent != null && jeu.LastEvent.Text != null
                     ? " — " + jeu.LastEvent.Text : "");
        messageTenu = 2.6f;

        // C'est moi qui prends, et rien ne m'a protégé : l'écran saigne.
        if (reelle && !bloque && victime == MOI) degat = 1f;

        //  TROIS SONS DE DÉGÂT, ET LA DISTINCTION EST DE JABAH.
        //
        //  Encaisser et VOIR encaisser ne sont pas le même événement :
        //  le premier est sourd et intérieur, le second est extérieur
        //  et sec. Et un coup hyperchargé doit s'entendre plus lourd,
        //  sinon la règle des deux dégâts ne se lit que sur la barre.
        if (reelle && !bloque)
        {
            if (hyper) Sons.Jouer("35_degat_hypercharge", 0.17f);
            else if (victime == MOI) Sons.Jouer("07_degat_moi", 0.38f);
            else Sons.Jouer("34_degat_adverse", 0.18f);
        }
        else if (bloque)
        {
            Sons.Jouer("28_bouclier_bloque", 0.33f);
        }

        //  SON VISAGE, ET UNIQUEMENT SUR CE QUI EST PUBLIC.
        //
        //  Un coup encaissé, une balle à blanc dont il réchappe : les
        //  deux se voient de toute façon. Le soulagement est le plus
        //  utile des deux — c'est lui qui fait de l'adversaire quelqu'un
        //  plutôt qu'un compteur de points de vie.
        if (reelle && !bloque && victime != MOI)
            Grimace(hyper ? "etourdi" : "encaisse", 2.6f);
        else if (!reelle && ((parMoi && !surSoi) || (!parMoi && surSoi)))
            StartCoroutine(GrimaceDans(0.35f, "soulage", 2.2f));

        if (bloque)
        {
            //  LE BOUCLIER PREND À SA PLACE : son porteur ne bronche
            //  pas, la coque blanchit d'un coup.
            var porteur = victime == MOI
                ? (Camera.main != null ? Camera.main.transform : null)
                : d.tete;

            yield return Jouer(Animations.BloquerAuBouclier(porteur));
        }
        else if (ilPrend)
        {
            var encaisse = Animations.Encaisser(new Animations.Encaisse
            {
                tete = d.tete,
                buste = d.buste,
                chaise = d.chaise,
                mainGauche = d.mainGauche,
                mainDroite = d.mainDroite,
                hypercharge = hyper,
            });

            //  S'IL EST ÉLIMINÉ, ON ARRÊTE L'ANIMATION EN PLEIN VOL, au
            //  point où son corps est le plus reculé — et il y reste.
            //  C'est un scénario : une fonction du temps qu'on cesse
            //  simplement de faire avancer. Rien à figer, rien à
            //  rejouer, la pose est déjà la bonne.
            if (mortel && victime != MOI)
            {
                yield return Jouer(encaisse, encaisse.DureeTotale() * 0.30f);
                Modeles.Etourdi(d.tete, true);
                etourdi = true;
            }
            else
            {
                yield return Jouer(encaisse);
            }
        }

        //  ON N'ATTEND PLUS LA FIN DU SCÉNARIO DE TIR.
        //
        //  Après la détonation il reste la pompe, l'arme reposée, la
        //  douille qui rebondit puis s'efface : trois secondes qui ne
        //  racontent plus rien et qu'on attendait avant de rendre la
        //  main. C'était l'autre moitié de l'attente — celle du tir,
        //  en plus de celle des objets. Je n'avais corrigé que la
        //  seconde, ce qui explique qu'elle ait paru intacte.
        //
        //  La douille finit de rouler pendant que le tour suivant
        //  commence. Si le joueur enchaîne aussitôt, `Achever` la pose à
        //  son terme : elle est sur la table, exactement où elle serait
        //  tombée.
        //
        //  Deux exceptions, où l'on regarde jusqu'au bout : la partie
        //  finie, parce qu'il n'y a plus rien à enchaîner ; et ma mort,
        //  qui a sa propre mise en scène et ne souffre rien par-dessus.
        //  LE DERNIER VISAGE, ET IL RESTE. Zéro seconde : il tient
        //  jusqu'à la partie suivante au lieu de revenir au neutre. Un
        //  adversaire mort qui reprendrait son air normal annulerait
        //  la fin qu'on vient de jouer.
        if (mortel) Grimace(victime == MOI ? "gagne" : "perd", 0f);

        if (jeu.Phase == Phase.GameOver) yield return enCours;
        if (mortel && victime == MOI) yield return Agonie();

        Rafraichir();
        occupations = Mathf.Max(0, occupations - 1);
    }

    // ------------------------------------------------------------
    //  QUAND JE MEURS
    // ------------------------------------------------------------
    //  Deux secondes de noir, puis « Dommage… » deux secondes de plus,
    //  toujours dans le noir. L'image revient ensuite EN GRIS : la
    //  partie est finie, et le jeu doit cesser d'avoir l'air vivant.

    //  Vrai une fois ma mort jouée : l'écran reste noir jusqu'à la
    //  prochaine partie, et c'est la vue qui peint ce noir.
    private bool finSurNoir;

    private IEnumerator Agonie()
    {
        //  DEUX SECONDES DE PLUS SUR LE MÊME NOIR.
        //
        //  Le tir a déjà baissé le rideau et l'a tenu deux secondes —
        //  c'est le noir de tout coup encaissé. Ma mort ne rallume donc
        //  pas un second écran noir : elle PROLONGE celui-là. Deux plus
        //  deux, et le mot arrive dans un noir qui n'a jamais clignoté.
        Rideau.Noirceur = 1f;
        Rideau.Mot = null;

        Sons.Jouer("08_mort", 0.9f);

        yield return new WaitForSeconds(2f);

        //  Le mot apparaît et s'efface au lieu de surgir : un texte qui
        //  paraît d'un coup sur du noir a l'air d'un message d'erreur.
        Rideau.Mot = "Dommage…";
        Rideau.Voile = 0f;

        float t = 0f;
        while (t < 2f)
        {
            t += Time.deltaTime;
            Rideau.Voile = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((2f - t) / 0.5f);
            yield return null;
        }

        Rideau.Mot = null;
        Rideau.Voile = 1f;

        //  ET L'ÉCRAN RESTE NOIR.
        //
        //  L'image revenait, en gris, et le panneau de défaite se posait
        //  sur une scène éteinte. C'était une fin qui redonne à voir ce
        //  qu'on vient de perdre. Elle s'arrête maintenant sur le noir :
        //  plus de fondu, plus de filtre, plus rien — le message tombe
        //  dans le noir où l'on vient de mourir.
        //
        //  LE RIDEAU EST RENDU, ET LE NOIR REPRIS PAR LA VUE. Le rideau
        //  se dessine APRÈS toute l'interface (ordre d'exécution 1000),
        //  c'est ce qui lui permet de tout cacher — et c'est aussi ce
        //  qui cacherait le panneau de fin. La vue peint donc son propre
        //  noir, et le panneau se pose dessus.
        Rideau.Noirceur = 0f;
        Rideau.Voile = 1f;
        finSurNoir = true;
    }

    // ------------------------------------------------------------
    //  LA DISTRIBUTION, UNE CARTE À LA FOIS
    // ------------------------------------------------------------
    //  Le coffre s'ouvre au premier objet et ne se referme qu'au
    //  dernier. Chaque objet en sort, monte, et retombe sur sa place.
    //
    //  L'ORDRE COMPTE : la règle donne les deux objets d'un coup, mais
    //  on les montre l'un APRÈS l'autre. Distribués ensemble, on ne
    //  savait pas lequel était pour qui.

    private Transform coffre;
    private bool coffreOuvert;
    private Vector3 placeDuCoffre;

    //  Vrai tant qu'un objet attend sur le coffre qu'on le récupère.
    private bool butinEnAttente;

    // ------------------------------------------------------------
    //  DIX SECONDES, PAS PLUS
    // ------------------------------------------------------------
    //  Le coffre attendait un clic SANS AUCUNE LIMITE. Tant que le
    //  joueur ne cliquait pas, la partie restait arrêtée pour toujours
    //  sur un coffre qui tremble — et le jour où deux vrais joueurs
    //  s'affronteront, il suffira que l'un pose son téléphone pour
    //  bloquer l'autre indéfiniment.
    //
    //  Passé le délai, le butin se prend tout seul. On ne perd rien à
    //  l'automatiser : il n'y a aucun choix à faire, seulement un clic
    //  à donner.
    private const float ATTENTE_COFFRE = 10f;

    //  Attend le clic, ou le délai. `poser` est ce qu'il faut rejouer à
    //  chaque image pour que le coffre continue de trembler ou l'objet
    //  de flotter pendant qu'on patiente.
    private IEnumerator AttendreLeClic(System.Action poser)
    {
        float reste = ATTENTE_COFFRE;
        while (butinEnAttente && reste > 0f)
        {
            reste -= Time.deltaTime;
            if (poser != null) poser();
            yield return null;
        }
        butinEnAttente = false;
    }

    private IEnumerator Distribution()
    {
        //  MÊME RÈGLE QUE PARTOUT AILLEURS : rien ne commence tant que
        //  le reste n'est pas terminé. `false` : le coffre arrive tout
        //  seul entre deux rounds, personne ne l'a demandé — donc on
        //  laisse le tir précédent finir sa course.
        //
        //  Elle ne servait à rien tant que le tir attendait sa propre
        //  traîne. Maintenant qu'il rend la main aussitôt, le coffre du
        //  round suivant peut arriver pendant que l'arme se repose — et
        //  `LArmeTombe` relèverait une pose de départ fausse.
        //
        //  MAIS SEULEMENT À L'OUVERTURE. Entre deux objets, attendre est
        //  exactement ce qu'on cherche à supprimer : le précédent DOIT
        //  être encore en vol quand le suivant sort du coffre.
        if (!coffreOuvert) yield return QueToutSeTaise(false);

        if (!coffreOuvert)
        {
            coffre = Modeles.Coffre(transform, true);
            if (coffre != null)
            {
                placeDuCoffre = MilieuDeTable() + Vector3.up * 0.10f;
                coffre.position = placeDuCoffre;
                coffre.rotation = Quaternion.identity;
                coffre.localScale = Vector3.one * 1.15f;
            }

            //  Il tombe d'au-dessus du cadre : le bruit arrive quand
            //  il touche la table, pas quand il part.
            StartCoroutine(SonDans(0.42f, "20_coffre_arrive", 1f, false));

            yield return Jouer(Animations.CoffreArrive(coffre, 0.75f));

            //  ON L'OUVRE SOI-MÊME.
            //
            //  Il s'ouvrait tout seul, et le butin devenait un défilé
            //  qu'on regarde. Un coffre qu'on ouvre d'un clic est le
            //  premier geste du round, et il rend tout ce qui suit à
            //  celui qui joue.
            message = "Clique sur le coffre pour l'ouvrir";
            butinEnAttente = true;

            var attend = Animations.CoffreTremble(coffre, placeDuCoffre, 1f);
            yield return AttendreLeClic(() => attend.A(0.5f));

            if (coffre != null) coffre.rotation = Quaternion.identity;

            Sons.Jouer("21_coffre_ouvre", 0.61f);
            yield return Jouer(Animations.CoffreSOuvre(coffre));
            yield return new WaitForSeconds(0.15f);

            coffreOuvert = true;
        }

        //  On note ce que chacun tenait AVANT : le nouvel objet est
        //  celui qui apparaît au bout de sa main, et c'est la seule
        //  façon de savoir quel emplacement animer.
        int avantMoi = jeu.Players[MOI].Items.Count;
        int avantLui = jeu.Players[1].Items.Count;

        jeu = GameLogic.DrawLoot(jeu);
        affiche = jeu;
        Rafraichir();

        //  LE SIEN APPARAÎT, SANS PLUS. On ne peut pas le récolter à sa
        //  place et regarder son butin sortir d'un coffre n'apprend rien
        //  qu'on ne lise déjà sur sa table. Rafraichir vient de le
        //  poser : il n'y a rien à faire.
        if (jeu.Players[1].Items.Count > avantLui) { }

        //  LE MIEN SE PRÉSENTE SUR LE COFFRE ET ATTEND QU'ON LE PRENNE.
        var mains = jeu.Players[MOI].Items;

        //  Sauf si ma main était pleine : la carte est alors tombée dans
        //  le vide. Le coffre s'ouvrait, rien n'en sortait, et personne
        //  ne disait pourquoi.
        if (mains.Count <= avantMoi)
        {
            if (jeu.LastDraw != null && jeu.LastDraw[MOI] != null && jeu.LastDraw[MOI].Lost)
            {
                message = "Ta main est pleine — l'objet est perdu";
                messageTenu = 2.0f;
                yield return new WaitForSeconds(1.1f);
            }
            yield break;
        }

        int slot = mains.Count - 1;
        if (slot >= mesCases.Length || mesCases[slot] == null) yield break;

        var modele = mesCases[slot].Find("Modele_" + mains[slot]);
        if (modele == null) yield break;

        Maintenir(modele);

        var arrivee = modele.position;
        var sens = modele.rotation;
        var taille = modele.localScale;
        var surLeCoffre = coffre != null ? placeDuCoffre + Vector3.up * 0.50f
                                         : MilieuDeTable();

        Sons.Varier("22_objet_monte", 0.52f);
        yield return Jouer(Animations.ObjetSePresente(modele, surLeCoffre));

        //  L'ATTENTE. Le butin n'est pas un défilé : c'est un objet
        //  qu'on prend. Un clic, n'importe où — sur téléphone on ne vise
        //  pas un objet qui tourne à un mètre.
        message = Items.NameOf(mains[slot]).ToUpperInvariant()
                  + " — clique pour le récupérer";
        butinEnAttente = true;

        var flotte = Animations.ObjetAttend(modele, surLeCoffre, 1f);
        yield return AttendreLeClic(() => flotte.A(0.5f));

        //  ON NE L'ATTEND PAS RENTRER.
        //
        //  C'est tout le changement : l'objet rejoint son emplacement
        //  PENDANT que le suivant sort déjà du coffre. La distribution
        //  devient un enchaînement au lieu d'une file où chacun attend
        //  son tour.
        //
        //  Possible seulement depuis que plusieurs modèles peuvent être
        //  maintenus à la fois : avec un seul emplacement, le suivant
        //  effaçait celui-ci en plein vol et `Rafraichir` le renvoyait
        //  aussitôt dans sa case.
        Sons.Varier("23_objet_range", 0.45f);
        StartCoroutine(Ranger(modele, arrivee, sens, taille));
    }

    //  Un objet regagne sa place, seul, pendant que la suite se joue.
    private IEnumerator Ranger(Transform modele, Vector3 arrivee,
                               Quaternion sens, Vector3 taille)
    {
        yield return Jouer(Animations.ObjetRejointSaPlace(modele, arrivee, sens, taille));
        Relacher(modele);
        Rafraichir();
    }

    //  Le milieu de la table, là où tout ce qui s'adresse aux deux
    //  joueurs se passe. Mesuré sur le fusil au repos plutôt qu'écrit
    //  en dur : c'est lui qui définit le centre du plateau.
    //  AU-DESSUS DU FUSIL, ET NON DESSUS.
    //  Le milieu du plateau est occupé par l'arme, et les seize
    //  emplacements prennent tout le reste : posée là, la flèche
    //  disparaissait sous le fusil et le coffre lui rentrait dedans. Ce
    //  qui s'adresse aux deux joueurs se passe donc EN L'AIR, au-dessus
    //  du centre — c'est le seul endroit libre de la table, et une
    //  cérémonie qui flotte se lit très bien.
    private Vector3 MilieuDeTable()
    {
        return new Vector3(0f, reposFusil.y + 0.95f, reposFusil.z);
    }

    // ------------------------------------------------------------
    //  UN OBJET
    // ------------------------------------------------------------
    //  La règle est appliquée D'ABORD, parce que le téléphone et la
    //  loupe ne savent ce qu'ils révèlent qu'après. Le modèle, lui,
    //  reste affiché tant que Rafraichir n'a pas tourné — c'est ce qui
    //  laisse le temps de l'animer avant qu'il ne disparaisse.

    private IEnumerator SequenceObjet(int slot, bool parMoi)
    {
        occupations++;

        //  `parMoi` : moi qui clique, c'est de l'empressement ; le bot
        //  qui joue, c'est le déroulement normal et rien ne se coupe.
        yield return QueToutSeTaise(parMoi);

        var mains = jeu.Players[parMoi ? MOI : 1].Items;
        string id = slot >= 0 && slot < mains.Count ? mains[slot] : null;
        var cases = parMoi ? mesCases : sesCases;
        var modele = id != null && slot < cases.Length && cases[slot] != null
                   ? cases[slot].Find("Modele_" + id) : null;

        var avant = jeu;
        jeu = GameLogic.UseItem(jeu, slot);

        if (modele != null)
        {
            Maintenir(modele);

            //  L'AFFICHAGE SUIT L'ANIMATION, PAS LA RÈGLE.
            //  La règle éjecte la cartouche à l'instant où le soda est
            //  utilisé ; l'animation met trois secondes à le boire.
            //  L'indicateur descendait donc avant que le joueur ait
            //  porté la canette à sa bouche.
            var scenario = ScenarioObjet(id, parMoi, modele, avant);
            var enCours = StartCoroutine(Jouer(scenario));

            //  Les sons de l'objet, décalés depuis ici. Voir la table
            //  `BruitsDeLObjet` : tous les instants y sont, en un seul
            //  endroit, parce qu'ils bougeront après écoute.
            Bruiter(BruitsDeLObjet(id));

            //  ET SON VISAGE. L'expression tombe au MOMENT DE L'EFFET,
            //  pas au début du geste : il ne prend pas l'air satisfait
            //  d'avoir bu avant d'avoir bu.
            //
            //  Pour la loupe comme pour le téléphone, on montre qu'il
            //  CONSULTE — jamais ce qu'il a appris.
            string mine = null;
            if (!parMoi)
            {
                if (id == ItemId.Loupe || id == ItemId.Phone) mine = "observe";
                else if (id == ItemId.Soda || id == ItemId.Shield) mine = "boit";
                else if (id == ItemId.Hypercharge) mine = "charge";
                else if (id == ItemId.Handcuffs) mine = "protege";   // il me menotte
            }
            else if (id == ItemId.Handcuffs) mine = "menotte";        // je le menotte

            if (mine != null)
                StartCoroutine(GrimaceDans(MomentDeLEffet(id), mine, 2.4f));

            //  Le bouclier levé se garde : il reste protégé tant qu'il
            //  n'a pas encaissé, et son air doit le dire tout du long.
            if (!parMoi && id == ItemId.Shield)
                StartCoroutine(GrimaceDans(MomentDeLEffet(id) + 2.4f, "protege", 0f));

            //  ON N'INTERROGE PAS UN SCÉNARIO EN COURS.
            //
            //  Je demandais sa durée totale pour en prendre une
            //  fraction. Or `DureeTotale` CONSTRUIT tous ses gestes pour
            //  les additionner — et construire un geste a des effets :
            //  celui de la potion allume la bulle. On la voyait donc
            //  apparaître d'un coup, à sa taille de la fois d'avant,
            //  trois secondes avant que l'animation ne la fasse naître.
            //  Elle remet aussi le scénario à zéro, qui repartait de son
            //  premier geste sur des objets déjà déplacés.
            //
            //  Le moment de l'effet est donc écrit en SECONDES.
            yield return new WaitForSeconds(MomentDeLEffet(id));
            affiche = jeu;

            //  ON REND LA MAIN TOUT DE SUITE, LA TRAÎNE SE DÉBROUILLE.
            //
            //  Une animation d'objet a deux moitiés : celle qui montre
            //  l'effet, et la traîne — on lâche l'objet, il tombe hors
            //  cadre, il regagne sa place. La seconde ne raconte plus
            //  rien, et on l'attendait quand même.
            //
            //  Elle continue seule, À SA VITESSE NORMALE, pendant que le
            //  joueur agit déjà. S'il agit avant la fin, `Achever` la
            //  pose d'un coup à son terme exact. Rien ne se marche
            //  dessus : toute séquence commence par là.
            StartCoroutine(Traine(enCours, modele));
        }

        else
        {
            Rafraichir();
        }

        if (parMoi && jeu.LastEvent != null && jeu.LastEvent.Detail != null)
        {
            message = "Tu utilises " + Items.NameOf(id) + " — " + jeu.LastEvent.Detail;
            messageTenu = 2.4f;
        }

        //  LE TÉLÉPHONE S'ANNONCE EN GRAND.
        //
        //  Son renseignement s'écrivait en petit sous le compteur, à
        //  gauche, pendant qu'on regardait l'écran du téléphone au
        //  milieu. Un débutant utilisait l'objet, voyait un chiffre
        //  clignoter, et n'apprenait rien. C'est le seul objet dont
        //  l'effet est une PHRASE et pas un geste.
        if (parMoi && id == ItemId.Phone) AnnoncerLeTelephone();

        occupations = Mathf.Max(0, occupations - 1);
    }

    //  La fin d'une animation, jouée en accéléré pendant que le joueur
    //  fait autre chose.
    private IEnumerator Traine(Coroutine reste, Transform modele)
    {
        yield return reste;

        //  La comparaison compte : si le joueur a déjà lancé une autre
        //  animation, `modeleAnime` désigne SON objet, et l'effacer ici
        //  ferait disparaître un modèle en cours de manipulation.
        Relacher(modele);

        Rafraichir();
    }

    //  Termine sur-le-champ tout ce qui joue encore.
    //
    //  Mille secondes : `Avancer` parcourt alors chaque geste restant et
    //  pose chacun à sa fin. Ce n'est pas un saut vers une pose de repos
    //  devinée — c'est exactement là où l'animation serait arrivée si on
    //  l'avait regardée jusqu'au bout. Les mains, le fusil et l'objet se
    //  retrouvent donc où ils doivent être, sans qu'aucune valeur ne
    //  soit écrite à la main ici.
    //
    //  `rangerLesObjets` doit valoir faux pendant le butin : ranger,
    //  c'est faire disparaître le modèle que rien ne retient — or c'est
    //  précisément celui qui se présente au-dessus du coffre.
    private void Achever(bool rangerLesObjets = true)
    {
        if (enVol.Count == 0) return;

        //  Sur une copie : terminer un scénario fait sortir sa coroutine
        //  de sa boucle, et celle-ci se retire de la liste.
        var copie = enVol.ToArray();
        for (int i = 0; i < copie.Length; i++) copie[i].Avancer(1000f);

        if (rangerLesObjets)
        {
            modelesAnimes.Clear();
            Rafraichir();
        }
    }

    //  Que tout se soit tu avant de commencer.
    //
    //  Une animation relève la pose de repos au moment où elle démarre :
    //  démarrée pendant qu'une autre range ses affaires, elle relève une
    //  pose fausse et l'erreur se reporte.
    //
    //  ELLE N'ATTEND PLUS, ELLE TERMINE. L'ancienne version laissait
    //  jusqu'à deux secondes à la précédente, et c'était là tout le coût
    //  dont Jabah se plaignait : deux secondes de silence avant chaque
    //  action, quelle que soit la vitesse à laquelle jouait la traîne.
    //  `presse` : est-ce le JOUEUR qui demande la suite ?
    //
    //  C'est toute la différence, et je ne l'avais pas vue. Terminer à
    //  chaque fois donnait un jeu qui saute tout seul — l'adversaire
    //  ouvrait son tour et ma douille se téléportait sur la table sans
    //  que j'aie rien demandé. Jabah l'a décrit comme « des animations
    //  coupées en plein milieu », et c'est exactement ça : une coupure
    //  que personne n'a réclamée est un bug, la même coupure sur un
    //  clic est de la réactivité.
    //
    //  L'enchaînement automatique laisse donc finir. Ça ne coûte rien :
    //  le bot réfléchit une à trois secondes avant d'ouvrir son tour,
    //  ce qui couvre largement la traîne.
    private IEnumerator QueToutSeTaise(bool presse)
    {
        if (presse)
        {
            Achever();

            //  Deux images au plus, le temps que les coroutines
            //  constatent leur propre fin et lâchent leurs verrous.
            for (int i = 0; i < 2 && enAnimation > 0; i++) yield return null;
            yield break;
        }

        //  Personne ne presse : on regarde jusqu'au bout, borné, parce
        //  qu'une attente sans fin serait pire que le défaut qu'elle
        //  évite.
        float patience = 2f;
        while (enAnimation > 0 && patience > 0f)
        {
            patience -= Time.deltaTime;
            yield return null;
        }
    }

    //  Ce qui doit rester à l'écran malgré la règle, le temps de son
    //  animation. Voir Rafraichir.
    //  PLUSIEURS À LA FOIS, ET C'EST NOUVEAU.
    //
    //  C'était un seul emplacement, ce qui suffisait tant qu'une seule
    //  animation tournait. Pour que le butin s'enchaîne — un objet qui
    //  rejoint l'inventaire pendant que le suivant sort du coffre — il
    //  en faut deux en même temps, et le second effaçait le premier en
    //  plein vol.
    private readonly List<Transform> modelesAnimes = new List<Transform>();

    private void Maintenir(Transform t)
    {
        if (t != null && !modelesAnimes.Contains(t)) modelesAnimes.Add(t);
    }

    private void Relacher(Transform t)
    {
        if (t != null) modelesAnimes.Remove(t);
    }

    //  Ce qui est affiché dans chacun des seize emplacements, pour ne
    //  refaire le travail que quand ça change. Voir AfficherCases.
    private readonly string[] montre = new string[16];

    //  « Je ne sais pas ce qui est affiché » — et surtout PAS null, qui
    //  veut dire « emplacement vide ». Vide au départ, le cache croyait
    //  que les seize emplacements étaient déjà corrects et n'éteignait
    //  jamais les objets d'aperçu posés par l'éditeur : la partie
    //  s'ouvrait avec un inventaire plein.
    //  Cet emplacement contient-il un modèle qu'autre chose oblige à
    //  rester visible ?
    private bool Maintenu(Transform emplacement)
    {
        for (int i = 0; i < modelesAnimes.Count; i++)
            if (modelesAnimes[i] != null && modelesAnimes[i].parent == emplacement)
                return true;

        for (int i = 0; i < 2; i++)
            if (menottesPosees[i] != null && menottesPosees[i].parent == emplacement)
                return true;

        return false;
    }

    private void OublierLAffichage()
    {
        for (int i = 0; i < montre.Length; i++) montre[i] = "?";
    }

    //  Qui a les mains écartées à l'écran. La règle, elle, ne connaît
    //  que `Skip` — un tour à sauter — et ne dit rien des mains.
    private readonly bool[] menotte = new bool[2];

    //  La paire réellement posée sur chacun : c'est ELLE qu'il faudra
    //  retirer, et il n'y a aucun moyen de la retrouver après coup —
    //  seize emplacements portent chacun un modèle de menottes.
    private readonly Transform[] menottesPosees = new Transform[2];

    //  Le repos de tout ce qui bouge, relevé une fois la table dressée.
    //  C'est le filet qui rattrape les dérives de position : voir
    //  Rafraichir.
    private readonly Vector3[] reposMains = new Vector3[4];
    private Vector3 reposFusil;

    //  Une main menottée garde sa pose : c'est un état, et le rappel au
    //  repos ne doit pas la défaire.
    private static void RemettreLaMain(Transform main, Vector3 repos, bool entravee)
    {
        if (main == null || entravee) return;
        main.position = repos;
        main.localRotation = Quaternion.identity;

        //  L ETIQUETTE REVIENT A « MR » ICI, ET C EST VOLONTAIRE.
        //
        //  La remettre a la fin de `Jouer` aurait ete plus direct et
        //  faux : un `finally` de coroutine ne s execute pas quand
        //  Unity l arrete. Un scenario interrompu aurait laisse la main
        //  affichant « TI » alors qu elle est posee sur la table —
        //  exactement le mensonge que cet instrument doit empecher.
        //
        //  Ici, le code suit ce qui est FAIT : la main vient d etre
        //  reposee, donc elle est au repos. Une main entravee, elle,
        //  sort deux lignes plus haut et garde son « ME » — ce qui est
        //  vrai aussi.
        LettresMains.Dire(main, LettresMains.REPOS);
    }

    private IEnumerator Liberation(int qui)
    {
        occupations++;

        var d = GetComponent<Disposition>();
        var g = qui == MOI ? d.maMainGauche : d.mainGauche;
        var dr = qui == MOI ? d.maMainDroite : d.mainDroite;

        //  Le repos des quatre mains a été relevé au démarrage, une fois
        //  la table dressée. Le recalculer ici obligerait à répéter la
        //  formule de placement, et deux copies d'une formule finissent
        //  toujours par diverger.
        var reposG = reposMains[qui == MOI ? 0 : 2];
        var reposD = reposMains[qui == MOI ? 1 : 3];

        //  LES MENOTTES QU'ON RETIRE SONT CELLES QU'ON A POSÉES.
        //
        //  Je passais `null` ici, et `Liberer` sort aussitôt quand il
        //  n'a pas d'objet : le scénario était VIDE. Les mains ne
        //  revenaient que parce que je les replaçais d'autorité deux
        //  lignes plus bas, et les menottes restaient suspendues en
        //  l'air jusqu'à ce qu'un autre affichage les éteigne. La paire
        //  suivante héritait alors de cette position aberrante — d'où
        //  les menottes invisibles dont l'effet s'appliquait quand même.
        Sons.Jouer("14_menottes_ouvertes", 0.87f);

        yield return Jouer(Animations.Liberer(new Animations.Menottes
        {
            menottes = menottesPosees[qui], surLeJoueur = qui == MOI,
            mainGauche = g, mainDroite = dr,
        }, reposG, reposD));

        //  Et elles retournent à leur emplacement, hors cadre. Sans ça,
        //  le modèle garde la place où on l'a lâché et la fois d'après
        //  l'animation démarre de nulle part.
        var cuffs = menottesPosees[qui];
        if (cuffs != null)
        {
            cuffs.localPosition = Vector3.zero;
            cuffs.localRotation = Quaternion.identity;
            menottesPosees[qui] = null;
        }

        if (g != null) g.position = reposG;
        if (dr != null) dr.position = reposD;

        occupations = Mathf.Max(0, occupations - 1);
    }

    //  À quel moment de son animation chaque objet PRODUIT son effet.
    //  En fraction de la durée totale, relevée sur les scénarios.
    //  À quel moment de son animation chaque objet PRODUIT son effet,
    //  EN SECONDES depuis le début du geste. Relevé sur les scénarios
    //  eux-mêmes, et écrit ici plutôt que calculé : demander sa durée à
    //  un scénario en cours le réveille et le fait repartir.
    // ------------------------------------------------------------
    //  QUAND CHAQUE SON PART
    // ------------------------------------------------------------
    //  Tous les instants du son sont ICI, en une table, et non semés
    //  dans les scénarios. Deux raisons, et la seconde est la vraie :
    //
    //   - après écoute, Jabah dira « la gorgée part trop tôt ». Il faut
    //     que ce soit UNE ligne à bouger, pas une fouille.
    //
    //   - un son posé DANS un geste partirait aussi quand `Achever`
    //     termine un scénario d'un coup : les cinq sons restants se
    //     déclencheraient ensemble. Le défaut serait rare, bruyant, et
    //     très difficile à relier à sa cause.
    //
    //  LES VOLUMES SONT CALCULÉS, PAS CHOISIS.
    //
    //  Les enregistrements viennent d'une dizaine d'auteurs et n'ont
    //  aucune raison de s'accorder : entre le dégât hyperchargé et le
    //  coup de feu, il y avait QUATORZE décibels d'écart à volume égal,
    //  dans le mauvais sens. On mesure donc la sonie perçue de chaque
    //  fichier, on décide de la place qu'il doit tenir, et le volume
    //  s'en déduit.
    //
    //  Le tir réel est la référence : c'est le plus fort qu'on puisse
    //  obtenir sans saturer, donc tout se place EN DESSOUS de lui.
    //
    //      tir réel            -25 dB   (référence)
    //      dégât hyperchargé   -26
    //      dégât encaissé      -28      bouclier bloqué   -29
    //      tir à vide          -30      arme qui tombe    -30
    //      pompe               -31      soin              -30
    //      douille             -35      les petits objets -33/-34
    //
    //  UN SEUL EST AU PLAFOND : l'arme qui tombe. Son enregistrement
    //  est trop discret pour atteindre sa place, il restera 3 dB en
    //  dessous. Un fichier plus fort le corrigerait ; le code ne peut
    //  pas monter au-delà de 1 sans saturer.
    //
    //  Recalculer après chaque nouveau fichier : `Outils/decouper-son.py`
    //  affiche la sonie de ce qu'il vient d'écrire.
    //
    //  Les sons pas encore fournis sont appelés QUAND MÊME — ils ne
    //  produisent rien aujourd'hui et se mettront à jouer tout seuls le
    //  jour où le fichier arrivera.
    private struct Bruit
    {
        public readonly float quand;
        public readonly string nom;
        public readonly float volume;
        public Bruit(float q, string n, float v) { quand = q; nom = n; volume = v; }
    }

    private static Bruit[] BruitsDeLObjet(string id)
    {
        switch (id)
        {
            case ItemId.Soda:
                //  Il ouvre, il boit, puis l'arme éjecte la cartouche.
                return new[]
                {
                    new Bruit(1.40f, "10_canette_ouverture", 0.38f),
                    new Bruit(2.10f, "11_canette_gorgee",    0.60f),
                    new Bruit(4.60f, "03_pompe",             0.38f),
                    new Bruit(5.25f, "04_douille",           0.67f),
                };

            case ItemId.Handcuffs:
                return new[] { new Bruit(1.80f, "13_menottes_fermees", 0.66f) };

            case ItemId.Phone:
                return new[] { new Bruit(0.80f, "15_telephone_info", 0.22f) };

            case ItemId.Shield:
                return new[]
                {
                    new Bruit(2.60f, "17_potion",         0.30f),
                    new Bruit(3.90f, "18_bouclier_leve",  0.80f),
                };

            case ItemId.Loupe:
                return new[] { new Bruit(2.30f, "09_loupe", 0.85f) };

            case ItemId.Reverse:
                return new[] { new Bruit(1.60f, "12_inverseur", 0.85f) };

            case ItemId.Hypercharge:
                return new[] { new Bruit(2.60f, "19_hypercharge", 0.85f) };
        }
        return null;
    }

    //  Un son différé, sans bloquer ce qui l'a lancé.
    // ------------------------------------------------------------
    //  LE VISAGE DE L'ADVERSAIRE
    // ------------------------------------------------------------
    //  Une expression, puis retour au neutre après `secondes`. À zéro,
    //  elle tient — c'est ce qu'on veut pour la fin de partie.
    //
    //  RIEN QUI VIENNE DE CE QU'IL SAIT. Il prend l'air concentré
    //  quand il consulte, jamais l'air satisfait de ce qu'il a vu :
    //  sinon on lirait sa tête au lieu d'acheter de l'information, et
    //  les sept objets perdraient leur raison d'être.
    private VisageAdverse visage;

    private void Grimace(string quoi, float secondes = 2.2f)
    {
        if (visage == null)
        {
            var d = GetComponent<Disposition>();
            if (d != null && d.tete != null)
                visage = d.tete.GetComponentInChildren<VisageAdverse>(true);
        }
        if (visage != null) visage.Montrer(quoi, secondes);
    }

    //  Différée, pour tomber sur le geste et non sur la décision.
    private IEnumerator GrimaceDans(float secondes, string quoi, float tenue)
    {
        if (secondes > 0f) yield return new WaitForSeconds(secondes);
        Grimace(quoi, tenue);
    }

    private IEnumerator SonDans(float secondes, string nom, float volume, bool varier)
    {
        if (secondes > 0f) yield return new WaitForSeconds(secondes);
        if (varier) Sons.Varier(nom, volume);
        else Sons.Jouer(nom, volume);
    }

    private void Bruiter(Bruit[] liste)
    {
        if (liste == null) return;
        for (int i = 0; i < liste.Length; i++)
            StartCoroutine(SonDans(liste[i].quand, liste[i].nom, liste[i].volume, false));
    }

    private static float MomentDeLEffet(string id)
    {
        switch (id)
        {
            case ItemId.Soda: return 4.20f;         // il finit de boire
            case ItemId.Shield: return 4.10f;       // la bulle se referme
            case ItemId.Hypercharge: return 3.15f;  // la pile entre dans le canon
            case ItemId.Handcuffs: return 1.90f;    // elles claquent
            case ItemId.Loupe: return 2.50f;        // la cartouche se révèle
            case ItemId.Phone: return 2.60f;        // l'écran s'allume
            default: return 1.80f;                  // l'inverseur : la molette tourne
        }
    }

    private Scenario ScenarioObjet(string id, bool parMoi, Transform modele, GameState avant)
    {
        var d = GetComponent<Disposition>();
        var gauche = parMoi ? d.maMainGauche : d.mainGauche;
        var droite = parMoi ? d.maMainDroite : d.mainDroite;
        var poitrine = Poitrine(d);

        switch (id)
        {
            case ItemId.Loupe:
                return Animations.Regarder(new Animations.Loupe
                {
                    loupe = modele, fusil = fusil, parLeJoueur = parMoi,
                    reelle = avant.Index < avant.Shells.Count && avant.Shells[avant.Index],
                    mainQuiTient = droite, poitrineAdverse = poitrine, tete = d.tete,
                });

            case ItemId.Soda:
                return Animations.BoireSoda(new Animations.Soda
                {
                    fusil = fusil, canette = modele, parLeJoueur = parMoi,
                    mainGauche = gauche, mainDroite = droite, tete = d.tete,

                    //  La cartouche que le soda vient d'éjecter, telle
                    //  qu'elle est. Elle sortait toujours rouge.
                    reelle = avant.Index < avant.Shells.Count && avant.Shells[avant.Index],
                });

            case ItemId.Reverse:
                return Animations.Inverser(new Animations.Inverseur
                {
                    inverseur = modele, parLeJoueur = parMoi,
                    mainQuiTient = droite, mainQuiTourne = gauche,
                    poitrineAdverse = poitrine,
                });

            case ItemId.Handcuffs:
                //  Les menottes vont TOUJOURS sur l'autre : c'est la
                //  victime qu'on entrave, pas celui qui les pose. On note
                //  qui a les mains écartées, pour savoir plus tard qui
                //  libérer.
                menotte[parMoi ? 1 : MOI] = true;
                menottesPosees[parMoi ? 1 : MOI] = modele;
                return Animations.Menotter(new Animations.Menottes
                {
                    menottes = modele, surLeJoueur = !parMoi,
                    mainGauche = parMoi ? d.mainGauche : d.maMainGauche,
                    mainDroite = parMoi ? d.mainDroite : d.maMainDroite,
                    poitrineAdverse = poitrine,
                });

            case ItemId.Phone:
                return Animations.Telephoner(new Animations.Telephone
                {
                    telephone = modele, parLeJoueur = parMoi,
                    position = jeu.HasPhoneReveal ? jeu.PhoneRevealPosition : 1,
                    reelle = jeu.HasPhoneReveal && jeu.PhoneRevealLive,
                    enPanne = jeu.PhoneBroken,
                    mainQuiTient = droite, poitrineAdverse = poitrine, tete = d.tete,
                });

            case ItemId.Shield:
                return Animations.BoirePotion(new Animations.Potion
                {
                    fiole = modele, parLeJoueur = parMoi,
                    mainGauche = gauche, mainDroite = droite, tete = d.tete,
                });

            case ItemId.Hypercharge:
                return Animations.Hypercharger(new Animations.Hypercharge
                {
                    pile = modele, fusil = fusil, parLeJoueur = parMoi,
                    mainQuiTient = droite, mainQuiPorte = gauche,
                    poitrineAdverse = poitrine,
                });
        }

        return null;
    }

    //  La poitrine d'en face, mesurée sur le buste réel : c'est elle que
    //  le fusil vise, et une hauteur écrite en dur se décalerait au
    //  premier réglage du mannequin.
    private static Vector3 Poitrine(Disposition d)
    {
        if (d == null || d.buste == null) return new Vector3(0f, 1.2f, 3f);
        return d.buste.position + Vector3.up * (d.buste.lossyScale.y * 0.35f);
    }

    // ------------------------------------------------------------
    //  L'INTERFACE
    // ------------------------------------------------------------
    //  Dessinée directement, sans Canvas : le projet n'a ni police ni
    //  image, et tout est fabriqué au code. C'est aussi l'ordre du plan
    //  de route — finir le jeu avant de faire l'interface pour de bon.
    //
    //  ELLE EST CALÉE SUR DES PROPORTIONS, PAS SUR DES PIXELS.
    //  L'ancienne version divisait par la seule largeur : sur un écran
    //  PC 16:9, l'échelle montait à 3,5, la police de 18 devenait 64
    //  pixels réels et les libellés débordaient à droite. En prenant le
    //  plus petit des deux rapports, le dessin garde la même allure sur
    //  un téléphone en portrait et sur une fenêtre PC en paysage.

    private const float LARGEUR_REF = 540f;
    private const float HAUTEUR_REF = 960f;

    // ------------------------------------------------------------
    //  LA ZONE SÛRE — l'écran n'est pas un rectangle
    // ------------------------------------------------------------
    //  Mesuré sur le Motorola de Jabah, et c'est une leçon générale :
    //
    //    - un trou de caméra percé en haut, de 555 à 645 pixels ;
    //    - les quatre coins arrondis d'un rayon de 68 pixels ;
    //    - en bas, la barre de gestes du système.
    //
    //  L'interface se dessinait de (0,0) au coin de la dalle. La
    //  bannière de l'adversaire commençait à 27 pixels du bord : son
    //  coin et sa vignette passaient DERRIÈRE l'arrondi, et le trou de
    //  la caméra tombait dans son bandeau.
    //
    //  On ne corrige pas le cas de CE téléphone : on demande au système
    //  où il est permis de dessiner. `Screen.safeArea` connaît le trou
    //  et les barres ; il ignore en revanche les coins arrondis, d'où
    //  la marge ajoutée. Un écran carré et sans trou rend la zone
    //  entière, et rien ne bouge.
    private Rect zoneCache;
    private int zoneImage = -1;

    private Rect Zone
    {
        get
        {
            //  Relevée une fois par image : `safeArea` est un appel au
            //  système, et `Echelle` la consulte des dizaines de fois
            //  pendant un seul dessin.
            if (zoneImage == Time.frameCount) return zoneCache;
            zoneImage = Time.frameCount;
            zoneCache = CalculerZone();
            return zoneCache;
        }
    }

    private Rect CalculerZone()
    {
        var s = Screen.safeArea;

        //  `safeArea` compte ses Y depuis le BAS, l'interface depuis le
        //  HAUT. Oublier ce renversement mettrait la marge du menton en
        //  haut et celle du trou en bas — c'est-à-dire exactement à
        //  l'envers, et sur beaucoup d'écrans ça se voit à peine.
        float depuisLeHaut = Screen.height - (s.y + s.height);

        var z = new Rect(s.x + margeCoins,
                         depuisLeHaut + margeCoins,
                         s.width - margeCoins * 2f,
                         s.height - margeCoins * 2f);

        //  Un garde-fou : si le système rend une zone absurde, on
        //  reprend la dalle entière. Une interface mal placée reste
        //  jouable ; une interface de trois pixels de large, non.
        if (z.width < 100f || z.height < 100f)
            return new Rect(0f, 0f, Screen.width, Screen.height);

        return z;
    }

    private float Echelle
    {
        get
        {
            var z = Zone;
            return Mathf.Min(z.width / LARGEUR_REF, z.height / HAUTEUR_REF);
        }
    }

    private float LargeurDessin { get { return Zone.width / Echelle; } }
    private float HauteurDessin { get { return Zone.height / Echelle; } }

    // ------------------------------------------------------------
    //  De quoi peindre sans la moindre image
    // ------------------------------------------------------------

    private static Texture2D carre;

    private static Texture2D Carre()
    {
        if (carre != null) return carre;

        carre = new Texture2D(1, 1);
        carre.SetPixel(0, 0, Color.white);
        carre.Apply();
        carre.hideFlags = HideFlags.HideAndDontSave;
        return carre;
    }

    private static void Pave(Rect ou, Color couleur)
    {
        var avant = GUI.color;
        GUI.color = couleur;
        GUI.DrawTexture(ou, Carre());
        GUI.color = avant;
    }

    private static void Cadre(Rect ou, Color couleur, float epaisseur)
    {
        Pave(new Rect(ou.x, ou.y, ou.width, epaisseur), couleur);
        Pave(new Rect(ou.x, ou.yMax - epaisseur, ou.width, epaisseur), couleur);
        Pave(new Rect(ou.x, ou.y, epaisseur, ou.height), couleur);
        Pave(new Rect(ou.xMax - epaisseur, ou.y, epaisseur, ou.height), couleur);
    }

    private GUIStyle style;

    private GUIStyle Texte(int taille, Color couleur, TextAnchor cadrage)
    {
        if (style == null) style = new GUIStyle(GUI.skin.label);
        style.fontSize = taille;
        style.normal.textColor = couleur;
        style.alignment = cadrage;
        style.wordWrap = false;
        return style;
    }

    private void Ecrire(Rect ou, string quoi, int taille, Color couleur,
                        TextAnchor cadrage = TextAnchor.MiddleLeft)
    {
        GUI.Label(ou, quoi, Texte(taille, couleur, cadrage));
    }

    // ------------------------------------------------------------
    //  LES TITRES
    // ------------------------------------------------------------
    //  À la place du niveau chiffré : un titre, dans le code couleur de
    //  Fortnite, que tout joueur reconnaît sans qu'on l'explique. Tiré
    //  au sort pour l'instant — il n'y a aucune progression dans les
    //  règles, et mettre « Niv. 1 » revenait à afficher un chiffre qui
    //  ne veut rien dire.
    //
    //  LES TEINTES ONT ÉTÉ ASSOMBRIES POUR LE FOND CRÈME, et ce n'est
    //  pas une question de goût. Le code de Fortnite est fait pour du
    //  fond NOIR ; posé sur du crème, il devient illisible :
    //
    //      EXPERT    1,27 contre 1      DÉBUTANT  1,82
    //      APPRENTI  1,50               MAÎTRE    2,88
    //
    //  Le seuil de lisibilité d'un petit texte est de 4,5. « EXPERT »
    //  en jaune clair n'était donc pas discret, il était décoratif :
    //  une forme, pas un mot.
    //
    //  Chaque teinte a été assombrie en gardant SON ANGLE DE TEINTE,
    //  jusqu'à atteindre 4,5 tout juste — calculé, pas choisi à l'œil.
    //  Le jaune devient de l'or foncé : c'est le prix du jaune sur du
    //  clair, et tous les jeux le paient.

    private struct Titre
    {
        public string nom;
        public Color couleur;
        public Titre(string n, Color c) { nom = n; couleur = c; }
    }

    private static readonly Titre[] TITRES =
    {
        new Titre("DÉBUTANT", new Color(0.407f, 0.407f, 0.442f)),
        new Titre("APPRENTI", new Color(0.037f, 0.478f, 0.037f)),
        new Titre("VÉTÉRAN",  new Color(0.000f, 0.393f, 0.838f)),
        new Titre("PRO",      new Color(0.577f, 0.133f, 0.962f)),
        new Titre("EXPERT",   new Color(0.510f, 0.397f, 0.000f)),
        new Titre("MAÎTRE",   new Color(0.824f, 0.050f, 0.000f)),
    };

    private readonly int[] titre = new int[2];

    //  L'ENCRE CLAIRE A DISPARU, et c'est le signe que le passage est
    //  complet : il ne reste plus un seul texte posé à même la scène.
    //  Le contour de sélection est devenu un halo, la visée et la
    //  grande annonce ont leurs panneaux. Tout se lit sur du crème.
    //
    //  L'ardoise sert aux filets de couleur qui devaient être clairs
    //  quand le fond était noir : du crème sur du crème ne se voit pas.
    private static readonly Color Ardoise = new Color(0.42f, 0.45f, 0.52f);
    private static readonly Color Fond = new Color(0.08f, 0.07f, 0.09f, 0.72f);

    // ------------------------------------------------------------
    //  LA MATIÈRE DES PANNEAUX
    // ------------------------------------------------------------
    //  Crème, liseré brun, encre brune : relevés sur la maquette de
    //  Jabah. L'ancienne interface était une vitre noire posée sur la
    //  scène ; celle-ci est du carton chaud, de la même famille que le
    //  bois de la table et la lumière de la lampe.
    private static readonly Color Creme = new Color(0.961f, 0.906f, 0.812f);
    private static readonly Color EncreBrune = new Color(0.33f, 0.20f, 0.11f);
    private static readonly Color EncreBrunePale = new Color(0.55f, 0.40f, 0.28f);
    private static readonly Color OmbrePanneau = new Color(0.14f, 0.06f, 0.03f, 0.34f);

    private static Texture2D imgPanneau, imgPilule;
    private static Texture2D imgCartoucheRouge, imgCartoucheGrise;
    private static Texture2D imgBarre, imgAvatar, imgChevron, imgChevronBas;
    private static Texture2D imgVignette, imgInversion;
    private static GUIStyle styleBarre;
    private static GUIStyle stylePanneau, stylePilule;
    private static bool imagesChargees;

    //  Chargées depuis `Resources` et non reliées dans la scène : c'est
    //  la leçon des deux nuanceurs maison. Ce qu'aucun objet de la scène
    //  ne référence est retiré de la version téléphone, en silence, et
    //  l'éditeur ne s'en aperçoit jamais.
    private static Texture2D Image(string nom)
    {
        var t = Resources.Load<Texture2D>("Interface/" + nom);
        if (t == null) Debug.LogWarning("Interface : image introuvable — " + nom);
        return t;
    }

    private static void ChargerLesImages()
    {
        if (imagesChargees) return;
        imagesChargees = true;

        imgPanneau = Image("panneau");
        imgPilule = Image("pilule");
        imgCartoucheRouge = Image("cartouche-rouge");
        imgCartoucheGrise = Image("cartouche-grise");
        imgBarre = Image("barre");
        imgAvatar = Image("avatar");
        imgChevron = Image("chevron");
        imgChevronBas = Image("chevron-bas");
        imgVignette = Image("vignette");
        imgInversion = Image("inversion");

        //  Bord 10 : la barre de vie fait 26 de haut et la pilule de
        //  titre 22 ; le découpage tient dès 20.
        styleBarre = StyleNeuf(imgBarre, 10);

        //  DEUX CONTRAINTES SUR LE BORD DE DÉCOUPE, et j'en avais
        //  oublié une :
        //
        //    1. taille de l'ÉLÉMENT ≥ 2 × bord — sinon les quatre coins
        //       se chevauchent et l'arrondi s'écrase ;
        //    2. taille de la TEXTURE > 2 × bord — sinon la bande du
        //       milieu a une largeur NULLE, les bords s'étirent à
        //       partir de rien, et il ne reste que quatre bouts
        //       d'arrondi flottant dans le vide.
        //
        //  La pilule faisait 68 pixels avec un bord de 34 : exactement
        //  le double. L'indicateur et le minuteur étaient cassés dans le
        //  jeu, et je ne l'ai vu qu'en dessinant l'aperçu.
        //
        //      panneau  texture 72, bord 14  →  tient dès 28 de haut
        //      pilule   texture 80, bord 32  →  tient dès 64
        //      barre    texture 28, bord 10  →  tient dès 20
        stylePanneau = StyleNeuf(imgPanneau, 14);
        stylePilule = StyleNeuf(imgPilule, 32);

    }

    // ------------------------------------------------------------
    //  LE DÉCOUPAGE EN NEUF
    // ------------------------------------------------------------
    //  L'image du panneau est coupée comme une grille de morpion : les
    //  quatre coins ne bougent jamais, les quatre bords s'étirent, le
    //  centre remplit. UNE seule image de 96 pixels fait donc un
    //  panneau de n'importe quelle taille sans jamais déformer ses
    //  arrondis.
    //
    //  C'est la réponse à « et sur les autres téléphones ? » : une
    //  image entière se déformerait, celle-ci s'adapte.
    //
    //  `bord` doit DÉPASSER le rayon de l'arrondi. Coupé plus court, le
    //  découpage tombe dans la courbe et l'étirement l'aplatit — le
    //  panneau garde alors des coins vaguement biseautés au lieu
    //  d'arrondis.
    private static GUIStyle StyleNeuf(Texture2D image, int bord)
    {
        if (image == null) return null;

        var st = new GUIStyle();
        st.normal.background = image;
        st.border = new RectOffset(bord, bord, bord, bord);
        return st;
    }

    //  Un panneau crème à liseré brun, avec son ombre portée.
    private static void Panneau(Rect ou, bool pilule = false)
    {
        ChargerLesImages();
        var st = pilule ? stylePilule : stylePanneau;

        //  DE QUOI SURVIVRE À UNE IMAGE MANQUANTE. Sans ce repli, une
        //  image absente de la version téléphone effacerait purement et
        //  simplement toute l'interface, sans une ligne de journal.
        if (st == null) { Pave(ou, Fond); return; }

        var avant = GUI.color;

        //  L'ombre : le même panneau, décalé et assombri. Un dessin de
        //  plus, et c'est lui qui décolle l'interface de la scène. Elle
        //  reprend la transparence de l'appelant — un panneau à demi
        //  effacé doit voir son ombre s'effacer avec lui, sinon il
        //  flotte sur une tache sombre.
        GUI.color = new Color(OmbrePanneau.r, OmbrePanneau.g, OmbrePanneau.b,
                              OmbrePanneau.a * avant.a);
        GUI.Box(new Rect(ou.x, ou.y + 4f, ou.width, ou.height), GUIContent.none, st);

        //  ON GARDE LA TEINTE DE L'APPELANT, et c'est tout l'intérêt :
        //  c'est elle qui rend le minuteur adverse pâle et le bouton de
        //  difficulté choisi brun. Ma première version la remplaçait par
        //  du blanc — les deux effets disparaissaient sans une erreur ni
        //  un avertissement, et il aurait fallu les chercher à l'œil.
        GUI.color = avant;
        GUI.Box(ou, GUIContent.none, st);

        GUI.color = avant;
    }

    //  UNE FORME ARRONDIE PLEINE, d'une seule couleur. Elle sert aux
    //  barres de vie : un rectangle à bouts carrés au milieu d'une
    //  interface entièrement arrondie se voit tout de suite.
    private static void Arrondi(Rect ou, Color couleur)
    {
        ChargerLesImages();
        if (styleBarre == null) { Pave(ou, couleur); return; }

        var avant = GUI.color;
        GUI.color = couleur;
        GUI.Box(ou, GUIContent.none, styleBarre);
        GUI.color = avant;
    }

    //  Une icône, DANS SA PROPORTION, centrée dans la case donnée. Une
    //  cartouche fait 172 sur 361 : posée telle quelle dans un carré,
    //  elle s'écrase et ne ressemble plus à rien.
    private static void Icone(Rect ou, Texture2D image)
    {
        if (image == null) return;

        float r = Mathf.Min(ou.width / image.width, ou.height / image.height);
        float l = image.width * r, h = image.height * r;

        GUI.DrawTexture(new Rect(ou.center.x - l * 0.5f, ou.center.y - h * 0.5f, l, h),
                        image);
    }
    private static readonly Color Coeur = new Color(0.90f, 0.25f, 0.24f);
    //  LES DEUX CŒURS DESSINÉS NE SONT PLUS CHARGÉS. Jabah leur a
    //  préféré une barre de vie : un cœur se compte, une barre se lit.
    //  Les deux images restent dans `Resources/Interface` — elles sont
    //  réussies et coûtent 220 ko — mais rien ne va plus les chercher,
    //  donc elles ne prennent pas de mémoire en jeu.
    private static readonly Color Cyan = new Color(0.35f, 0.78f, 0.95f);
    private static readonly Color Urgent = new Color(0.95f, 0.32f, 0.28f);
    private static readonly Color MaCouleur = new Color(0.28f, 0.55f, 0.92f);
    private static readonly Color SaCouleur = new Color(0.86f, 0.32f, 0.30f);

    void OnGUI()
    {
        if (jeu == null) return;

        //  L'origine du dessin est le coin de la ZONE SÛRE, pas celui de
        //  la dalle. Unity fait passer `Event.current.mousePosition` par
        //  cette même matrice : les clics suivent tout seuls, il n'y a
        //  rien à corriger ailleurs.
        var zone = Zone;
        GUI.matrix = Matrix4x4.TRS(new Vector3(zone.x, zone.y, 0f), Quaternion.identity,
                                   new Vector3(Echelle, Echelle, 1f));

        float L = LargeurDessin, H = HauteurDessin;

        //  TOUT CE QUI SE LIT VIENT DE `affiche` ET NON DE `jeu`.
        //  La règle va plus vite que l'image : elle éjecte la cartouche
        //  à l'instant où le soda est utilisé, alors que le joueur met
        //  trois secondes à le boire. L'état affiché est celui que
        //  l'animation a fini de montrer.
        var vu = affiche ?? jeu;

        //  MA MORT S'ARRÊTE ICI, SUR DU NOIR.
        //
        //  Ni bannières, ni compteur, ni minuteur : la partie est finie,
        //  et tout ce qui reste à l'écran donnerait l'impression qu'elle
        //  continue. Le noir couvre l'écran ENTIER, hors de la matrice
        //  de zone sûre — bordé, il laisserait une bande claire autour
        //  de l'encoche.
        if (finSurNoir)
        {
            var m = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Pave(new Rect(0, 0, Screen.width, Screen.height), Color.black);
            GUI.matrix = m;

            FinDePartie(L, H);
            return;
        }

        //  LE HALO EN PREMIER : il appartient à la scène, et tout le
        //  reste de l'interface doit pouvoir passer par-dessus.
        //
        //  Et HORS de la matrice de zone sûre : le halo est calculé en
        //  pixels d'écran entiers, pas en unités d'interface. Le laisser
        //  passer par la matrice le décalerait de la hauteur de
        //  l'encoche et l'agrandirait de 2,14 — le contour flotterait à
        //  côté de son objet au lieu de le cerner.
        if (contour.Image != null)
        {
            var matriceUI = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), contour.Image);
            GUI.matrix = matriceUI;
        }

        //  LA DISPOSITION, REVUE AVEC JABAH.
        //
        //   - Les bannières prennent TOUTE la largeur. Serrées à 300
        //     sur 540, elles laissaient un vide à droite et donnaient
        //     l'impression d'une interface posée de travers.
        //   - Le round devient une pastille au centre, en haut : c'est
        //     la seule information qui vaut pour les deux joueurs, et
        //     elle était noyée en petit dans un coin de l'indicateur.
        //   - Le message passe SOUS la bannière adverse, là où il y a
        //     de la place, au lieu de se serrer au-dessus de la mienne.
        //   - L'indicateur devient aussi étroit que le minuteur et lui
        //     fait face d'un bord à l'autre. Il faisait 210 de large
        //     pour deux chiffres, avec du vide à droite.
        Round(new Rect(L * 0.5f - 56, 8, 112, 40), vu);

        Banniere(new Rect(14, 54, L - 28, 62), 1, "BOT", SaCouleur, vu);
        Banniere(new Rect(14, H - 76, L - 28, 62), MOI, "TOI", MaCouleur, vu);

        Compteur(new Rect(14, H * 0.5f - 48, 92, 96), vu);
        Minuteur(new Rect(L - 106, H * 0.5f - 35, 92, 70), vu);

        if (!string.IsNullOrEmpty(message))
        {
            var ou = new Rect(14, 124, L - 28, 34);
            Panneau(ou);
            Ecrire(new Rect(ou.x + 14, ou.y, ou.width - 28, ou.height), message, 16,
                   EncreBrune);
        }

        if (vu.Shield[MOI] != ShieldState.None) MonBouclier(L, H, vu);
        if (designe != RIEN) Fiche(L, H);
        if (modeVisee) Visee(L, H);
        if (!string.IsNullOrEmpty(annonce)) Annonce(L, H);
        if (soin > 0f) Guerison(L, H);
        if (degat > 0f) Douleur(L, H);
        //  LE PANNEAU DE FIN N'APPARAÎT QUE QUAND TOUT S'EST TU.
        //  Il s'affichait dès que la règle déclarait la partie finie —
        //  c'est-à-dire pendant que l'adversaire basculait encore, et
        //  même DERRIÈRE l'écran noir de ma mort : un bouton invisible
        //  mais cliquable, sur lequel on tombait en tapotant.
        if (vu.Phase == Phase.GameOver && enAnimation == 0 && Rideau.Noirceur < 0.01f)
            FinDePartie(L, H);

        //  En tout dernier, donc par-dessus tout le reste : un témoin
        //  qu'on veut lire même pendant un écran noir.
        if (Debug.isDebugBuild) Temoin(L, H);
    }

    // ------------------------------------------------------------
    //  LE TÉMOIN DE MISE AU POINT
    // ------------------------------------------------------------
    //  Deux chiffres, et ils remplacent chacun une demi-heure de câble :
    //  la cadence réelle, et la zone sûre telle que le téléphone la
    //  déclare. Tant qu'on les lit à l'écran, on n'a plus à croire un
    //  raisonnement sur la place du trou de la caméra.
    private void Temoin(float L, float H)
    {
        var z = Zone;
        var ou = new Rect(L - 152f, 4f, 148f, 36f);
        Pave(ou, new Color(0f, 0f, 0f, 0.55f));

        //  Vert si on tient la cadence visée, jaune si on la frôle,
        //  rouge en dessous de 45. Une couleur se lit du coin de l'œil
        //  pendant qu'on joue ; un chiffre, non.
        var couleur = cadence >= imagesParSeconde - 8f ? new Color(0.45f, 0.90f, 0.50f)
                    : cadence >= 45f ? new Color(0.95f, 0.85f, 0.35f)
                    : Urgent;

        Ecrire(new Rect(ou.x + 7f, ou.y + 1f, ou.width - 14f, 19f),
               Mathf.RoundToInt(cadence) + " img/s", 15, couleur);

        Ecrire(new Rect(ou.x + 7f, ou.y + 19f, ou.width - 14f, 15f),
               "sûr " + (int)z.x + "," + (int)z.y + "  " + (int)z.width + "×" + (int)z.height,
               11, new Color(0.76f, 0.76f, 0.80f));
    }

    // ------------------------------------------------------------
    //  MON BOUCLIER, VU DE L'INTÉRIEUR
    // ------------------------------------------------------------
    //  Une bulle autour de moi voulait dire un voile bleu sur toute
    //  l'image, en permanence, pendant tout le temps où l'on est
    //  protégé. Ça gênait la vue au lieu de l'informer.
    //
    //  Mon bouclier se dit donc au bord du cadre : un liseré bleu qui
    //  respire, et des écus qui dérivent lentement le long des bords.
    //  On le sait, on ne le subit pas.
    //
    //  IL VIRE AU GRIS QUAND JE ME TIRE DESSUS : le bouclier ne protège
    //  jamais de soi-même, et c'est la règle la moins devinable du jeu.

    private void MonBouclier(float L, float H, GameState vu)
    {
        bool inutile = modeVisee || (vu.Target == Target.Self && vu.Current == MOI);

        var bleu = new Color(0.32f, 0.72f, 1f);
        var gris = new Color(0.55f, 0.56f, 0.58f);
        var teinte = inutile ? gris : bleu;

        // Le liseré respire : un bord fixe se lit comme un défaut.
        float souffle = 0.55f + 0.45f * Mathf.Sin(Time.time * 1.9f);
        float e = Mathf.Max(3f, Mathf.Min(L, H) * 0.010f);

        for (int i = 0; i < 4; i++)
        {
            float a = (0.30f - i * 0.06f) * (0.55f + 0.45f * souffle);
            float m = i * e;
            Cadre(new Rect(m, m, L - m * 2f, H - m * 2f),
                  new Color(teinte.r, teinte.g, teinte.b, a), e);
        }

        //  Les écus dérivent le long du bord, dans le sens des aiguilles.
        //  Leur position vient d'un seul nombre — la distance parcourue
        //  sur le périmètre — plutôt que de trajectoires tirées au sort :
        //  huit hasards par image feraient scintiller n'importe quoi.
        const int COMBIEN = 8;
        float tour = 2f * (L + H);

        for (int i = 0; i < COMBIEN; i++)
        {
            float d = Mathf.Repeat(Time.time * 42f + i * (tour / COMBIEN), tour);
            Vector2 ou = SurLeBord(d, L, H, Mathf.Min(L, H) * 0.045f);

            float taille = Mathf.Min(L, H) * (0.030f + 0.012f * Mathf.Sin(i * 2.3f));
            float a = 0.35f + 0.30f * Mathf.Sin(Time.time * 1.4f + i);

            Ecu(ou, taille, new Color(teinte.r, teinte.g, teinte.b, a));
        }
    }

    //  Où se trouve un point qui a parcouru `d` le long du cadre,
    //  rentré de `marge` vers l'intérieur.
    private static Vector2 SurLeBord(float d, float L, float H, float marge)
    {
        float l = L - marge * 2f, h = H - marge * 2f;

        if (d < l) return new Vector2(marge + d, marge);
        d -= l;
        if (d < h) return new Vector2(L - marge, marge + d);
        d -= h;
        if (d < l) return new Vector2(L - marge - d, H - marge);
        d -= l;
        return new Vector2(marge, H - marge - d);
    }

    //  L'écu : une texture calculée une fois, pas un empilement de
    //  rectangles. Un bouclier est fait de courbes, et des aplats
    //  carrés ne l'auraient jamais dit.
    private static Texture2D ecu;

    private static Texture2D Ecu()
    {
        if (ecu != null) return ecu;

        const int N = 48;
        ecu = new Texture2D(N, N, TextureFormat.RGBA32, false);
        ecu.hideFlags = HideFlags.HideAndDontSave;

        for (int py = 0; py < N; py++)
        {
            // y va de 0 en haut à 1 en bas.
            float y = 1f - py / (float)(N - 1);

            for (int px = 0; px < N; px++)
            {
                float x = (px / (float)(N - 1)) * 2f - 1f;

                // Le haut est droit, le bas se resserre en pointe.
                float demi = y < 0.45f
                    ? 1f
                    : 1f - Mathf.Pow((y - 0.45f) / 0.55f, 1.5f);

                // Les épaules arrondies.
                if (y < 0.10f) demi *= Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((0.10f - y) / 0.10f, 2f)));

                bool dedans = Mathf.Abs(x) <= demi * 0.94f;
                bool bord = dedans && Mathf.Abs(x) > demi * 0.62f;

                float a = dedans ? (bord ? 1f : 0.45f) : 0f;
                ecu.SetPixel(px, py, new Color(1f, 1f, 1f, a));
            }
        }

        ecu.Apply();
        return ecu;
    }

    private static void Ecu(Vector2 ou, float taille, Color couleur)
    {
        var avant = GUI.color;
        GUI.color = couleur;
        GUI.DrawTexture(new Rect(ou.x - taille * 0.5f, ou.y - taille * 0.5f, taille, taille),
                        Ecu());
        GUI.color = avant;
    }

    // ------------------------------------------------------------
    //  LA GRANDE ANNONCE
    // ------------------------------------------------------------
    //  Un bandeau plein cadre pour les deux ou trois moments qui
    //  décident : qui ouvre la partie, et rien d'autre pour l'instant.
    //  Le bandeau de messages du bas sert au récit courant ; celui-ci
    //  arrête tout.

    private string annonce;
    private Color annonceCouleur;
    private float annonceReste;
    private float annonceDuree = 1f;

    //  Une seule porte d'entrée : le bandeau connaît sa propre durée,
    //  sinon son fondu se calcule sur une valeur qui n'est pas la
    //  sienne et il entre ou sort de travers.
    private void Annoncer(string quoi, Color couleur, float duree)
    {
        annonce = quoi;
        annonceCouleur = couleur;
        annonceDuree = duree;
        annonceReste = duree;
    }

    private void AnnoncerLeTelephone()
    {
        if (jeu.PhoneBroken)
        {
            //  Deux raisons possibles, un seul effet pour le joueur :
            //  il n'a rien appris. Le détail du pourquoi est dans la
            //  barre de message ; la grande annonce, elle, doit dire la
            //  seule chose qui change sa décision.
            Annoncer("AUCUNE INFO — L'ÉCRAN AFFICHE « ? »",
                     new Color(0.62f, 0.60f, 0.58f), 2.4f);
        }
        else if (jeu.HasPhoneReveal)
        {
            Annoncer("DANS " + jeu.PhoneRevealPosition + " TIR"
                     + (jeu.PhoneRevealPosition > 1 ? "S" : "") + " : "
                     + (jeu.PhoneRevealLive ? "CHARGÉE" : "VIDE"),
                     //  L'ARDOISE ET NON LE CRÈME. Le filet de couleur
                     //  se pose maintenant SUR un panneau crème : du
                     //  crème sur du crème, personne ne l'aurait vu.
                     jeu.PhoneRevealLive ? Coeur : Ardoise, 2.4f);
        }
    }

    private void Annonce(float L, float H)
    {
        //  Il entre et sort en glissant : apparu d'un coup, un bandeau
        //  plein cadre ressemble à une erreur d'affichage.
        float t = 1f - Mathf.Clamp01(annonceReste / Mathf.Max(0.01f, annonceDuree));
        float entre = Mathf.Clamp01(t / 0.18f);
        float sort = 1f - Mathf.Clamp01((t - 0.82f) / 0.18f);
        float ouvert = Mathf.Min(entre, sort);

        //  EN CRÈME AUSSI. Le bandeau noir tranchait franchement, et
        //  c'était son intérêt — mais il faisait de l'annonce un
        //  élément d'un autre jeu. La couleur du moment est portée par
        //  le texte, qui est ce qu'on lit.
        //
        //  Il garde son ouverture en glissant : le panneau grandit
        //  depuis rien. Sous 46 de haut le découpage en neuf n'a plus
        //  de place pour ses coins, donc en dessous on ne dessine rien
        //  — c'est un vingtième de seconde, personne ne le voit.
        float h = 96f * ouvert;
        var ou = new Rect(28, H * 0.36f - h * 0.5f, L - 56, h);

        if (h >= 46f)
        {
            var avantA = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, ouvert);
            Panneau(ou);
            GUI.color = avantA;
        }

        if (ouvert > 0.4f)
        {
            //  Un filet de la couleur du moment sous le texte : rouge
            //  pour l'adversaire, bleu pour moi, gris pour un téléphone
            //  muet. C'est ce qui reste du bandeau coloré.
            Pave(new Rect(ou.x + 40, ou.yMax - 22, ou.width - 80, 3f),
                 new Color(annonceCouleur.r, annonceCouleur.g, annonceCouleur.b, ouvert));

            Ecrire(new Rect(ou.x, ou.y, ou.width, ou.height - 16),
                   annonce, 24,
                   new Color(EncreBrune.r, EncreBrune.g, EncreBrune.b, ouvert),
                   TextAnchor.MiddleCenter);
        }
    }

    // ------------------------------------------------------------
    //  LA DOULEUR
    // ------------------------------------------------------------
    //  Quand c'est MOI qui prends la balle, l'écran saigne : une lueur
    //  rouge éclate sur les bords et s'éteint en une demi-seconde.
    //
    //  Sur les bords et pas au milieu : le centre est ce qu'on regarde,
    //  et le masquer à l'instant du coup cache justement ce qui vient
    //  d'arriver. La vision périphérique, elle, se prend tout.

    private float degat;

    private void Douleur(float L, float H)
    {
        // Éclate d'un coup, s'éteint doucement.
        float force = Mathf.Clamp01(degat / 0.55f);
        force *= force;

        ChargerLesImages();

        //  UN DÉGRADÉ NE SE PEINT PAS AVEC DES APLATS.
        //
        //  J'empilais dix cadres de plus en plus transparents : de loin
        //  ça faisait un dégradé, de près dix rectangles emboîtés, et
        //  Jabah l'a vu tout de suite. Un vrai dégradé demande une
        //  image, et une image de 256 pixels suffit — elle s'étire sur
        //  n'importe quel écran sans que rien ne se voie.
        //
        //  Elle est TRANSPARENTE AU CENTRE sur presque la moitié de
        //  l'écran : on doit continuer à voir pendant qu'on encaisse,
        //  sinon l'effet punit deux fois.
        if (imgVignette == null) { Pave(new Rect(0, 0, L, H),
             new Color(0.92f, 0.10f, 0.08f, force * 0.22f)); return; }

        //  Hors de la matrice d'interface : la douleur prend l'écran
        //  ENTIER, encoche comprise. Bornée à la zone sûre, elle
        //  laisserait une bande claire en haut.
        var matriceUI = GUI.matrix;
        var avantD = GUI.color;

        GUI.matrix = Matrix4x4.identity;
        GUI.color = new Color(0.94f, 0.11f, 0.07f, force * 0.90f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), imgVignette);

        GUI.color = avantD;
        GUI.matrix = matriceUI;
    }

    // ------------------------------------------------------------
    //  LE DEUIL
    // ------------------------------------------------------------
    //  Quand je suis mort, l'image revient sans couleur.
    //
    //  HONNÊTEMENT : ce n'est pas un vrai noir et blanc. Le désaturer
    //  pour de bon demanderait le post-traitement, qui est coupé dans ce
    //  projet depuis qu'il faisait planter Android. Un voile gris posé
    //  par-dessus éteint les couleurs sans les supprimer — ça se lit
    //  comme « c'est fini », et ça ne coûte rien. Si le vrai filtre te
    //  manque, il tient en une ligne le jour où le post-traitement
    //  revient.

    // ------------------------------------------------------------
    //  LE SOIN DE DÉBUT DE ROUND
    // ------------------------------------------------------------
    //  Des croix vertes qui volent et une lueur, en 2D par-dessus tout.
    //  Le cœur regagné se voit dans la bannière ; ce qui manquait, c'est
    //  l'INSTANT où on le gagne — sans lui, la barre changeait pendant
    //  qu'on regardait ailleurs.

    private float soin;
    private int soigne = -1;

    private void Guerison(float L, float H)
    {
        // Le compte à rebours descend de 1 à 0 : t monte de 0 à 1.
        float t = 1f - Mathf.Clamp01(soin / 1.6f);

        // La lueur, forte au début, qui s'éteint.
        float lueur = Mathf.Clamp01(1f - t) * 0.30f;
        Pave(new Rect(0, 0, L, H), new Color(0.30f, 0.95f, 0.45f, lueur * 0.5f));

        var vert = new Color(0.32f, 0.95f, 0.48f);

        //  Douze croix qui montent en s'écartant. Leurs trajectoires sont
        //  tirées d'une simple fonction de leur numéro : douze nombres au
        //  hasard tirés à chaque image feraient scintiller n'importe quoi.
        for (int i = 0; i < 12; i++)
        {
            float grain = (i * 37 % 100) / 100f;
            float retard = grain * 0.35f;
            float u = Mathf.Clamp01((t - retard) / (1f - retard));
            if (u <= 0f) continue;

            float x = L * (0.12f + grain * 0.76f) + Mathf.Sin(u * 6f + i) * 26f;
            float y = H * 0.72f - u * H * 0.55f;

            float taille = 12f + grain * 14f;
            float a = Mathf.Sin(u * Mathf.PI) * 0.95f;

            Croix(new Vector2(x, y), taille, new Color(vert.r, vert.g, vert.b, a));
        }

        // Et le mot, au milieu, tant que ça monte.
        if (t < 0.85f)
        {
            Ecrire(new Rect(0, H * 0.34f, L, 40),
                   "+1 VIE", 30, new Color(vert.r, vert.g, vert.b, 1f - t),
                   TextAnchor.MiddleCenter);
        }
    }

    private void Croix(Vector2 ou, float taille, Color couleur)
    {
        float e = Mathf.Max(2f, taille * 0.30f);
        Pave(new Rect(ou.x - taille * 0.5f, ou.y - e * 0.5f, taille, e), couleur);
        Pave(new Rect(ou.x - e * 0.5f, ou.y - taille * 0.5f, e, taille), couleur);
    }

    // ------------------------------------------------------------
    //  La bannière d'un joueur
    // ------------------------------------------------------------
    //  Pastille, nom, niveau, cœurs, et le minuteur pour celui dont
    //  c'est le tour. Le niveau est FACTICE : il n'y a aucune
    //  progression dans les règles. Il est là pour montrer la place
    //  qu'il prendra, et il devra disparaître ou devenir vrai.

    // ------------------------------------------------------------
    //  LA BANNIÈRE D'UN JOUEUR
    // ------------------------------------------------------------
    //  Refaite après un « je les trouve assez moches » de Jabah, et il
    //  avait raison. Ce que j'ai retenu en cherchant comment les jeux
    //  mobiles s'y prennent :
    //
    //   - UNE BARRE DE VIE DOIT SE LIRE EN UN TIERS DE SECONDE. C'est
    //     donc elle l'élément principal, pas le nom : elle prend plus
    //     de la moitié de la largeur et toute la hauteur utile.
    //
    //   - UN ÉTAT CRITIQUE NE DOIT JAMAIS REPOSER SUR LA COULEUR SEULE.
    //     Un joueur sur deux distingue mal le rouge du vert ; et sur un
    //     téléphone en plein soleil, personne ne les distingue. Au
    //     dernier cœur, la barre BAT en plus de changer de teinte.
    //
    //   - PEU D'ÉLÉMENTS, GROS. L'ancienne empilait vignette carrée,
    //     nom, titre coloré et cinq segments dans un bandeau étroit.
    //
    //  Et une chose qui ne s'apprend qu'en jouant : LA TRAÎNE. Quand on
    //  perd un cœur, la barre ne saute pas — le morceau perdu reste une
    //  demi-seconde en clair puis se résorbe. C'est ce détail qui fait
    //  qu'on VOIT le coup au lieu de constater le résultat.

    //  La valeur affichée court après la vraie. Une par joueur.
    private readonly float[] vieMontree = { -1f, -1f };

    private void Banniere(Rect ou, int joueur, string nom, Color couleur, GameState vu)
    {
        Panneau(ou);
        ChargerLesImages();

        // ---- l'avatar, rond ----
        float d = ou.height - 14;
        var rond = new Rect(ou.x + 7, ou.y + 7, d, d);

        if (imgAvatar != null)
        {
            //  L'anneau est brun dans l'image, l'intérieur blanc : en
            //  teintant, on colore l'intérieur ET l'anneau. On dessine
            //  donc deux fois — l'anneau en brun, puis l'intérieur
            //  légèrement rentré dans la couleur du joueur.
            var avantA = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(rond, imgAvatar);
            GUI.color = couleur;
            GUI.DrawTexture(new Rect(rond.x + 5, rond.y + 5, rond.width - 10, rond.height - 10),
                            imgAvatar);
            GUI.color = avantA;
        }
        else Pave(rond, couleur);

        //  Cerclé de cyan quand son bouclier est levé — le signe prévu
        //  par les règles, qui doit se lire sans texte.
        if (vu.Shield[joueur] == ShieldState.Active && imgAvatar != null)
        {
            var avantB = GUI.color;
            GUI.color = Cyan;
            GUI.DrawTexture(new Rect(rond.x - 3, rond.y - 3, rond.width + 6, rond.height + 6),
                            imgAvatar);
            GUI.color = avantB;
            GUI.color = Color.white;
            GUI.DrawTexture(rond, imgAvatar);
            GUI.color = couleur;
            GUI.DrawTexture(new Rect(rond.x + 5, rond.y + 5, rond.width - 10, rond.height - 10),
                            imgAvatar);
            GUI.color = avantB;
        }

        // ---- le nom, et le titre en petite pilule ----
        float x = rond.xMax + 12;
        Ecrire(new Rect(x, ou.y + 7, 150, 20), nom, 17, EncreBrune);

        var t = TITRES[titre[joueur]];
        var pastilleTitre = new Rect(x, ou.y + 30, 96, 22);
        Arrondi(pastilleTitre, new Color(t.couleur.r, t.couleur.g, t.couleur.b, 0.18f));
        Ecrire(pastilleTitre, t.nom, 11, t.couleur, TextAnchor.MiddleCenter);

        // ---- la barre de vie, l'élément principal ----
        float xBarre = x + 108;
        var barre = new Rect(xBarre, ou.y + 18, ou.xMax - 14 - xBarre, 26);

        if (vu.Skip[joueur])
        {
            //  Menotté : on rogne la barre pour laisser la place, plutôt
            //  que d'écrire par-dessus.
            var men = new Rect(barre.xMax - 76, barre.y, 76, barre.height);
            Arrondi(men, new Color(Cyan.r, Cyan.g, Cyan.b, 0.22f));
            Ecrire(men, "MENOTTÉ", 11, Cyan, TextAnchor.MiddleCenter);
            barre.width -= 82;
        }

        BarreDeVie(barre, joueur, vu.Players[joueur].Lives);
    }

    // ------------------------------------------------------------
    //  LA BARRE DE VIE
    // ------------------------------------------------------------
    private void BarreDeVie(Rect ou, int joueur, int vies)
    {
        float plein = Mathf.Clamp01(vies / (float)GameLogic.MAX_LIVES);

        //  La première image, on se cale : sinon la barre part de zéro
        //  et se remplit toute seule au lancement, ce qui ressemble à un
        //  gain de vies qui n'a pas eu lieu.
        if (vieMontree[joueur] < 0f) vieMontree[joueur] = plein;

        // ---- le creux ----
        Arrondi(ou, new Color(0.42f, 0.29f, 0.19f, 0.55f));

        const float MARGE = 3f;
        var dedans = new Rect(ou.x + MARGE, ou.y + MARGE,
                              ou.width - MARGE * 2f, ou.height - MARGE * 2f);

        // ---- la traîne : ce qu'on VIENT de perdre, en clair ----
        if (vieMontree[joueur] > plein + 0.001f)
            Arrondi(new Rect(dedans.x, dedans.y, dedans.width * vieMontree[joueur], dedans.height),
                    new Color(0.98f, 0.85f, 0.70f, 0.75f));

        // ---- la vie restante ----
        bool critique = vies == 1;

        //  AU DERNIER CŒUR, ELLE BAT. La couleur seule ne suffit pas :
        //  un joueur sur douze confond le rouge et le vert, et personne
        //  ne les distingue sur un téléphone en plein soleil. Un
        //  battement se voit dans tous les cas.
        float battement = critique ? 0.72f + 0.28f * Mathf.Abs(Mathf.Sin(Time.time * 4.2f)) : 1f;
        var teinte = critique ? new Color(0.98f, 0.36f, 0.24f) : Coeur;

        if (plein > 0.001f)
            Arrondi(new Rect(dedans.x, dedans.y, dedans.width * plein, dedans.height),
                    new Color(teinte.r * battement, teinte.g * battement,
                              teinte.b * battement, 1f));

        // ---- les séparations, pour COMPTER sans lire ----
        //  Une barre continue dit « il en reste un peu » ; les traits
        //  disent « il en reste deux ». Sur cinq cœurs, la différence
        //  décide d'un tir.
        float pas = dedans.width / GameLogic.MAX_LIVES;
        for (int i = 1; i < GameLogic.MAX_LIVES; i++)
            Pave(new Rect(dedans.x + i * pas - 1f, dedans.y, 2f, dedans.height),
                 new Color(0.35f, 0.22f, 0.13f, 0.45f));
    }

    // ------------------------------------------------------------
    //  LE NUMÉRO DU ROUND
    // ------------------------------------------------------------
    //  En pastille, au centre, en haut. Il s'écrivait en petit gris dans
    //  un coin de l'indicateur — c'est pourtant la seule information de
    //  l'écran qui vaille pour les DEUX joueurs.
    private void Round(Rect ou, GameState vu)
    {
        Panneau(ou);
        Ecrire(ou, "ROUND " + vu.RoundNo, 16, EncreBrune, TextAnchor.MiddleCenter);
    }

    // ------------------------------------------------------------
    //  LE MINUTEUR
    // ------------------------------------------------------------
    //  Au milieu à droite, en face du compteur de cartouches : les deux
    //  chiffres qui décident se répondent d'un bord à l'autre.
    //
    //  BLANC quand c'est à moi, GRIS TRANSPARENT quand c'est à lui. Le
    //  temps de l'autre n'est pas mon problème — mais le voir couler
    //  reste utile, alors il s'efface au lieu de disparaître.

    private void Minuteur(Rect ou, GameState vu)
    {
        if (vu.Phase != Phase.Playing) return;

        bool aMoi = vu.Current == MOI;
        bool presse = aMoi && vu.Clock <= GameLogic.URGENT_SECONDS;

        //  Les dix dernières secondes clignotent en rouge. Le battement
        //  est calculé sur l'horloge du jeu et non sur un compteur à
        //  part : deux horloges finissent toujours par se désaccorder.
        bool visible = !presse || Mathf.Repeat(Time.time * 2.2f, 1f) < 0.62f;

        //  EN PILULE, pas en rectangle : c'est le seul élément qui
        //  n'affiche qu'un nombre, et l'arrondi complet le distingue
        //  des panneaux qui portent de l'information.
        //
        //  Le temps de l'autre s'efface au lieu de disparaître : il
        //  reste utile à surveiller, il n'est pas mon problème.
        var avantGris = GUI.color;
        if (!aMoi) GUI.color = new Color(1f, 1f, 1f, 0.45f);
        Panneau(ou, true);
        GUI.color = avantGris;

        var teinte = presse ? Urgent
                   : aMoi ? EncreBrune
                   : new Color(EncreBrune.r, EncreBrune.g, EncreBrune.b, 0.45f);

        Ecrire(new Rect(ou.x, ou.y + 4, ou.width, 18),
               aMoi ? "À TOI" : "À LUI", 12,
               new Color(EncreBrunePale.r, EncreBrunePale.g, EncreBrunePale.b,
                         aMoi ? 0.95f : 0.40f),
               TextAnchor.MiddleCenter);

        if (visible)
            Ecrire(new Rect(ou.x, ou.y + 20, ou.width, 40),
                   vu.Clock.ToString(), 30, teinte, TextAnchor.MiddleCenter);
    }

    // ------------------------------------------------------------
    //  Le compteur de cartouches, et ce que le joueur sait
    // ------------------------------------------------------------

    private void Compteur(Rect ou, GameState vu)
    {
        var compte = GameLogic.GetShellCounts(vu, MOI);

        //  EN PILULE, ÉTROIT, EN FACE DU MINUTEUR. Il faisait 210 de
        //  large pour porter deux chiffres, avec du vide à droite —
        //  l'élément le plus gros de l'écran pour l'information la plus
        //  courte. Le numéro du round, qui occupait sa première ligne,
        //  est parti au centre en haut.
        //  LE CONTOUR DU GEL SUIT LA FORME DU PANNEAU.
        //
        //  C'était un `Cadre` — quatre traits droits, donc un rectangle
        //  à coins vifs autour d'une pilule à coins ronds. On dessine
        //  maintenant la MÊME pilule, un peu plus grande, en cyan, et
        //  par-dessous : le contour ne peut plus avoir une autre forme
        //  que ce qu'il entoure.
        if (vu.Frozen != null)
        {
            var avantG = GUI.color;
            GUI.color = Cyan;
            Panneau(new Rect(ou.x - 3f, ou.y - 3f, ou.width + 6f, ou.height + 6f), true);
            GUI.color = avantG;
        }

        Panneau(ou, true);

        //  DES CHIFFRES, PAS DES PHRASES.
        //  « 3 réelles / 1 vides » se lit comme du texte ; « 3 » en rouge
        //  et « 1 » en blanc se lit d'un coup d'œil. Et ce qu'on SAIT
        //  déjà s'écrit à côté du chiffre, sous la forme « 1 + 1 » : le
        //  premier nombre est ce qui reste inconnu, le second ce que la
        //  loupe ou le téléphone ont révélé. C'était écrit en petit
        //  au-dessous, on ne faisait pas le lien.
        //  LA COULEUR EST PASSÉE DU CHIFFRE À L'ICÔNE. Un « 3 » rouge
        //  et un « 1 » blanc demandaient de connaître le code ; une
        //  cartouche rouge et une cartouche grise ne demandent rien.
        //  Les deux nombres peuvent donc s'écrire de la même encre.
        ChargerLesImages();
        Chiffre(new Rect(ou.x + 10, ou.y + 10, ou.width - 20, 36),
                compte.Live, compte.KnownLive, imgCartoucheRouge, Coeur);
        Chiffre(new Rect(ou.x + 10, ou.y + 50, ou.width - 20, 36),
                compte.Blank, compte.KnownBlank, imgCartoucheGrise, EncreBrune);

        //  Le logo d'inversion, plutôt que le mot « figé » : c'est le
        //  même symbole que sur l'objet, et il n'a pas besoin d'être lu.
        if (vu.Frozen != null)
        {
            //  Deux flèches courbes qui se suivent en rond : le symbole
            //  d'échange que tout le monde lit. Le précédent était fait
            //  de quatre traits droits assemblés à la main et ne
            //  ressemblait à rien de connu.
            var avantI = GUI.color;
            GUI.color = Cyan;
            Icone(new Rect(ou.xMax - 26, ou.y + 5, 20, 20), imgInversion);
            GUI.color = avantI;
        }

        //  LES ÉTIQUETTES DU TÉLÉPHONE, sous le compteur.
        //
        //  Lues dans MES notes et non dans `HasPhoneReveal` : ces champs
        //  sont remplis par la règle pour QUI QUE CE SOIT, donc le
        //  renseignement du bot s'affichait chez moi. Et la position se
        //  recalcule à chaque image, puisque les notes gardent l'indice
        //  absolu : l'étiquette décompte donc vraiment les tirs, jusqu'à
        //  « dans 0 tir » — l'annonce reste jusqu'à ce que le coup parte.
        int lignes = 0;
        var notes = vu.PhoneNotes[MOI];
        for (int i = 0; i < notes.Count; i++)
        {
            int dans = notes[i].At - vu.Index;
            if (dans < 0) continue;

            //  LARGEUR PROPRE, ET NON CELLE DU COMPTEUR. Elles la
            //  reprenaient ; le compteur est passé de 210 à 92, et
            //  « dans 2 tirs : CHARGÉE » n'y tient plus. Elles ne
            //  descendent que de lui, elles ne lui ressemblent pas.
            var etiquette = new Rect(ou.x, ou.yMax + 8 + lignes * 34, 216, 30);
            bool maintenant = dans == 0;

            Panneau(etiquette);
            if (maintenant) Cadre(etiquette, Urgent, 2f);

            Ecrire(new Rect(etiquette.x + 10, etiquette.y, etiquette.width - 20, 30),
                   "dans " + dans + " tir" + (dans > 1 ? "s" : "") + " : "
                   + (notes[i].Live ? "CHARGÉE" : "VIDE"),
                   14, maintenant ? Urgent : EncreBrune);
            lignes++;
        }

        if (vu.Reveal.HasValue && vu.Current == MOI)
        {
            var loupe = new Rect(ou.x, ou.yMax + 8 + lignes * 34, 216, 30);
            Panneau(loupe);
            Ecrire(new Rect(loupe.x + 10, loupe.y, loupe.width - 20, 30),
                   "LOUPE : " + (vu.Reveal.Value ? "CHARGÉE" : "VIDE"),
                   14, vu.Reveal.Value ? Coeur : EncreBrune);
        }
    }

    //  « 2 » seul, ou « 1 + 1 » quand une des cartouches est connue.
    //
    //  LE PREMIER NOMBRE EST DÉJÀ CELUI DES INCONNUES, et j'en
    //  retranchais les connues une seconde fois. Sur un chargeur de deux
    //  réelles dont le téléphone en révélait une, l'affichage tombait à
    //  « 0 + 1 » : une cartouche avait disparu du compte. Pire, ça
    //  faisait mentir la déduction — on croyait la chambrée forcément
    //  réelle alors qu'une vide s'y cachait encore.
    private void Chiffre(Rect ou, int inconnues, int connues,
                         Texture2D image, Color secours)
    {
        string quoi = connues > 0
            ? inconnues + " + " + connues
            : inconnues.ToString();

        if (image == null)
        {
            //  Sans image, on retombe sur l'ancien code couleur : le
            //  chiffre lui-même reprend la couleur de la cartouche.
            Ecrire(ou, quoi, 26, secours);
            return;
        }

        //  « 2+1 » sans espaces : la pilule ne fait plus que 92 de
        //  large, et « 2 + 1 » y débordait. Le signe suffit à dire que
        //  le second nombre s'ajoute au premier.
        quoi = quoi.Replace(" + ", "+");

        float d = ou.height;
        Icone(new Rect(ou.x, ou.y, d * 0.52f, d), image);
        Ecrire(new Rect(ou.x + d * 0.60f, ou.y, ou.width - d * 0.60f, ou.height),
               quoi, 22, EncreBrune);
    }

    //  Deux flèches tête-bêche : le symbole de l'inverseur.
    private void Inversion(Rect ou, Color couleur)
    {
        float e = Mathf.Max(2f, ou.height * 0.16f);
        float demi = ou.height * 0.5f;

        Pave(new Rect(ou.x, ou.y + demi * 0.45f, ou.width, e), couleur);
        Pave(new Rect(ou.x, ou.y + demi * 1.25f, ou.width, e), couleur);
        Pave(new Rect(ou.x, ou.y + demi * 0.45f, e, demi * 0.55f), couleur);
        Pave(new Rect(ou.xMax - e, ou.y + demi * 0.8f, e, demi * 0.5f), couleur);
    }

    // ------------------------------------------------------------
    //  La fiche flottante de ce qui est désigné
    // ------------------------------------------------------------
    //  Premier clic : on lit. Deuxième clic : on agit. La fiche dit les
    //  deux — le nom, l'effet, et ce que fait le clic suivant.

    private void Fiche(float L, float H)
    {
        string titre, detail;

        if (designe == FUSIL)
        {
            titre = "FUSIL À POMPE";
            detail = "Clique encore pour choisir ta cible.";
        }
        else
        {
            var mains = jeu.Players[MOI].Items;
            if (designe >= mains.Count) { Designer(RIEN); return; }

            var def = Items.Get(mains[designe]);
            if (def == null) { Designer(RIEN); return; }

            titre = def.Name.ToUpperInvariant();
            string refus = GameLogic.ItemBlockedReason(jeu, def.Id);
            detail = def.Desc + (refus != null
                ? "\nImpossible : " + refus
                : "\nClique encore pour l'utiliser.");
        }

        //  LE CONTOUR BLANC, puis la fiche juste au-dessus. Elle suit
        //  l'objet sans jamais sortir du cadre : ancrée au centre de
        //  l'écran, elle recouvrait ce qu'elle décrit.
        //  LE RECTANGLE A DISPARU : c'est le halo qui montre l'objet.
        //  La boîte ne sert plus qu'à SAVOIR OÙ accrocher la fiche —
        //  il faut bien un repère pour poser l'étiquette au-dessus.
        Rect boite;
        bool vue = BoiteEcran(contourPose, out boite);

        //  Agrandie : les descriptions ont été raccourcies, mais la
        //  fiche était trop juste même pour les courtes — le dernier
        //  mot sortait du cadre.
        float l = 288f, h = 96f;
        float cx = vue ? boite.center.x : L * 0.5f;
        float cy = vue ? boite.y : H * 0.5f;

        float x = Mathf.Clamp(cx - l * 0.5f, 8f, L - l - 8f);
        float y = Mathf.Clamp(cy - h - 10f, 8f, H - h - 8f);

        var ou = new Rect(x, y, l, h);
        Panneau(ou);

        Ecrire(new Rect(ou.x + 12, ou.y + 6, l - 24, 22), titre, 17, EncreBrune);

        var petit = Texte(13, EncreBrunePale, TextAnchor.UpperLeft);
        petit.wordWrap = true;
        GUI.Label(new Rect(ou.x + 14, ou.y + 32, l - 28, h - 42), detail, petit);
    }


    // ------------------------------------------------------------
    //  Le mode visée
    // ------------------------------------------------------------
    //  Deux consignes, et aucun retour en arrière : c'est la règle du
    //  jeu, le suspense vit entre l'engagement et la révélation.

    private void Visee(float L, float H)
    {
        //  Le glissé s'annonce en direct : la consigne visée s'éclaire
        //  dès qu'on tire dans son sens. Sans ce retour, on ne sait pas
        //  si le geste est pris avant de l'avoir relâché.
        const float SEUIL = 0.055f;
        bool versLui = glisse > SEUIL;
        bool versMoi = glisse < -SEUIL;

        //  DEUX GRANDES FLÈCHES, ET DEUX MOTS.
        //
        //  C'étaient deux phrases de quarante-cinq signes, dans des
        //  pilules qui traversaient l'écran. Or ce moment est le plus
        //  tendu du jeu : on ne LIT pas une phrase en visant, on
        //  reconnaît une direction.
        //
        //  Une flèche se comprend sans être lue, dans n'importe quelle
        //  langue, et un mot suffit à dire QUI. Le reste — que c'est un
        //  glissé, qu'il y a aussi la molette — se dit une fois en bas,
        //  en petit, pour la première partie seulement.
        ChargerLesImages();

        var haut = new Rect(L * 0.5f - 92, H * 0.20f, 184, 128);
        var bas = new Rect(L * 0.5f - 92, H * 0.60f, 184, 128);

        Cible(haut, "L'ADVERSAIRE", SaCouleur, versLui, false);
        Cible(bas, "VOUS-MÊME", MaCouleur, versMoi, true);

        //  Le geste se MONTRE avant de s'écrire.
        FlechesQuiDefilent(L, H, haut.yMax - 10f, false);
        FlechesQuiDefilent(L, H, bas.y + 10f, true);

        Ecrire(new Rect(0, H * 0.78f, L, 24),
               "glisse le doigt vers ta cible", 13,
               new Color(0.90f, 0.86f, 0.80f, 0.85f), TextAnchor.MiddleCenter);
    }

    // ------------------------------------------------------------
    //  LE GESTE SE MONTRE, IL NE S'ÉCRIT PAS
    // ------------------------------------------------------------
    //  Deux grandes cartes immobiles ressemblent à des boutons sur
    //  lesquels on appuie. Or il faut GLISSER, et un joueur qui tapote
    //  une carte ne comprend pas pourquoi rien ne part.
    //
    //  Des flèches qui montent du milieu vers leur carte disent le
    //  geste sans un mot — c'est la façon dont toutes les applications
    //  enseignent un glissé, et elle ne demande aucune lecture.
    //
    //  ELLES S'ÉTEIGNENT AVANT D'ARRIVER, et c'est le fondu qui fait le
    //  retour au milieu. Sans lui, on les verrait sauter en arrière et
    //  le procédé deviendrait visible.
    private void FlechesQuiDefilent(float L, float H, float versY, bool versLeBas)
    {
        ChargerLesImages();

        var img = versLeBas ? imgChevronBas : imgChevron;
        if (img == null) return;

        const float PERIODE = 1.7f;
        const int COMBIEN = 2;
        const float LARGE = 72f, HAUT = 44f;

        float milieu = H * 0.5f;
        var avant = GUI.color;

        for (int i = 0; i < COMBIEN; i++)
        {
            //  Décalées d'une demi-période : il y en a toujours une en
            //  route. Une seule flèche laisserait un temps mort où
            //  l'écran ne dit plus rien.
            float t = Mathf.Repeat(Time.time / PERIODE + i / (float)COMBIEN, 1f);

            float y = Mathf.Lerp(milieu, versY, Courbes.Doux(t));
            float a = Mathf.Sin(t * Mathf.PI) * 0.50f;

            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(L * 0.5f - LARGE * 0.5f, y - HAUT * 0.5f, LARGE, HAUT),
                            img, ScaleMode.ScaleToFit);
        }

        GUI.color = avant;
    }

    //  UNE DES DEUX CIBLES. `retourne` met la flèche tête en bas —
    //  l'image ne sert qu'une fois et se retourne au dessin, plutôt que
    //  d'exister en deux exemplaires qui pourraient diverger.
    private void Cible(Rect ou, string qui, Color couleur, bool vise, bool retourne)
    {
        //  La pilule ne s'allume QUE quand le geste est pris. Allumée en
        //  permanence, elle dirait « c'est par là » au lieu de dire
        //  « c'est parti » — et c'est la seconde information qui compte.
        var avant = GUI.color;
        GUI.color = vise ? couleur : new Color(1f, 1f, 1f, 0.55f);
        Panneau(new Rect(ou.x, ou.y, ou.width, ou.height), true);
        GUI.color = avant;

        float d = ou.width * 0.52f;
        var fleche = new Rect(ou.center.x - d * 0.5f, ou.y + 14f, d, d * 0.62f);

        var avantF = GUI.color;
        GUI.color = vise ? Creme : EncreBrune;

        //  DEUX IMAGES, PAS UNE ROTATION.
        //
        //  Je retournais la flèche du haut avec `RotateAroundPivot` en
        //  me disant qu'un seul fichier valait mieux que deux qui
        //  pourraient diverger. Résultat : la flèche du bas n'était pas
        //  dessinée du tout. Les deux fichiers sortent du même tracé,
        //  donc ils ne peuvent pas diverger — et il n'y a plus rien qui
        //  puisse rater à l'exécution.
        var img = retourne ? imgChevronBas : imgChevron;
        if (img != null) GUI.DrawTexture(fleche, img, ScaleMode.ScaleToFit);

        GUI.color = avantF;

        Ecrire(new Rect(ou.x, ou.yMax - 52f, ou.width, 30f), qui, 20,
               vise ? Creme : EncreBrune, TextAnchor.MiddleCenter);

        Ecrire(new Rect(ou.x, ou.yMax - 26f, ou.width, 20f),
               vise ? "— LÂCHE POUR TIRER —" : "", 11,
               vise ? Creme : EncreBrune, TextAnchor.MiddleCenter);
    }

    // ------------------------------------------------------------
    //  La fin de partie
    // ------------------------------------------------------------

    private void FinDePartie(float L, float H)
    {
        var ou = new Rect(L * 0.5f - 170, H * 0.5f - 110, 340, 220);
        Panneau(ou);

        Ecrire(new Rect(ou.x, ou.y + 24, ou.width, 34),
               jeu.Winner == MOI ? "TU AS GAGNÉ" : "LE BOT A GAGNÉ", 26,
               jeu.Winner == MOI ? Cyan : Urgent, TextAnchor.MiddleCenter);

        Ecrire(new Rect(ou.x, ou.y + 62, ou.width, 24),
               "en " + jeu.RoundNo + " rounds", 15,
               EncreBrunePale, TextAnchor.MiddleCenter);

        //  LE CHOIX DU NIVEAU, ICI ET NULLE PART AILLEURS : c'est le
        //  seul moment où le joueur sait ce que le bot vaut, et le seul
        //  où changer d'avis ne coûte rien.
        Ecrire(new Rect(ou.x, ou.y + 88, ou.width, 18), "DIFFICULTÉ", 12,
               EncreBrunePale, TextAnchor.MiddleCenter);

        string[] noms = { "FACILE", "NORMAL", "DIFFICILE" };
        float l = (ou.width - 40) / 3f;

        for (int i = 0; i < 3; i++)
        {
            var choix = new Rect(ou.x + 20 + i * l, ou.y + 108, l - 6, 30);
            bool actif = (int)niveau == i;

            //  LE CHOISI SE REMPLIT DE BRUN, LES AUTRES RESTENT CRÈME.
            //  Des boutons gris sombre sur un panneau crème avaient
            //  l'air de trous découpés dedans. Teinter la même pilule
            //  suffit : la matière reste la même, seule l'intensité
            //  dit lequel est actif.
            var avantChoix = GUI.color;
            if (actif) GUI.color = new Color(0.60f, 0.40f, 0.24f);
            Panneau(choix, true);
            GUI.color = avantChoix;

            Ecrire(choix, noms[i], 13, actif ? Creme : EncreBrune,
                   TextAnchor.MiddleCenter);

            if (Clique(choix)) { niveau = (Niveau)i; ReglerLeBot(); }
        }

        var bouton = new Rect(ou.x + 60, ou.yMax - 54, 220, 42);

        var avantBouton = GUI.color;
        GUI.color = new Color(0.52f, 0.34f, 0.20f);
        Panneau(bouton, true);
        GUI.color = avantBouton;

        Ecrire(bouton, "REJOUER", 18, Creme, TextAnchor.MiddleCenter);

        if (Clique(bouton)) Rejouer();
    }

    //  `EventType` tout court est ambigu : les règles ont le leur.
    private static bool Clique(Rect ou)
    {
        if (Event.current.type != UnityEngine.EventType.MouseDown) return false;
        if (!ou.Contains(Event.current.mousePosition)) return false;

        Event.current.Use();
        return true;
    }

    private void Rejouer()
    {
        StopAllCoroutines();
        SortirDeVisee();
        Designer(RIEN);

        //  Le rideau et la table sont remis d'aplomb : une partie
        //  relancée pendant un écran noir repartait dans le noir, et une
        //  animation coupée en plein vol laissait ses objets où ils
        //  étaient.
        //  TOUT CE QUI SURVIT À UNE PARTIE DOIT ÊTRE NOMMÉ ICI.
        //  `StopAllCoroutines` arrête les séquences mais ne défait rien
        //  de ce qu'elles avaient posé — et un drapeau resté levé après
        //  la mort d'une coroutine ne se rabaisse plus jamais.
        //
        //  `butinEnAttente` est le pire du lot : laissé à vrai, il fait
        //  sortir Update avant tout le reste, et plus AUCUN clic n'est
        //  écouté de la partie entière.
        Rideau.Lever();

        etourdi = false;
        finSurNoir = false;
        coffreOuvert = false;
        butinEnAttente = false;
        modelesAnimes.Clear();
        annonce = null;
        soin = 0f;
        degat = 0f;

        enAnimation = 0;
        occupations = 0;

        //  ET LA LISTE DES SCÉNARIOS EN VOL.
        //
        //  `Deroule` s'en retire dans un `finally`, mais Unity
        //  N'EXÉCUTE PAS les `finally` d'une coroutine qu'on arrête :
        //  elle est simplement lâchée. Sans cette ligne, une partie
        //  relancée garderait les scénarios morts de la précédente, et
        //  `Achever` les « terminerait » à chaque action — en
        //  déplaçant des objets d'une partie qui n'existe plus.
        enVol.Clear();
        dernierJoueur = -1;
        messageTenu = 0f;

        menottesPosees[0] = null;
        menottesPosees[1] = null;
        menotte[0] = false;
        menotte[1] = false;

        titre[0] = UnityEngine.Random.Range(0, TITRES.Length);
        titre[1] = UnityEngine.Random.Range(0, TITRES.Length);

        Modeles.Coffre(transform, false);
        Modeles.Fleche(transform, false);

        var d = GetComponent<Disposition>();
        if (d != null) d.Appliquer();

        ReglerLeBot();
        OublierLAffichage();

        jeu = GameLogic.CreateGame();
        affiche = jeu;
        message = "Le dé désigne le joueur " + (jeu.Current + 1);
        StartCoroutine(Derouler());
    }
}
