// ============================================================
//  LES ANIMATIONS DU JEU
// ------------------------------------------------------------
//  Chaque animation est une recette : une suite de gestes pris dans
//  le vocabulaire de Gestes.cs. Aucune ne contient de mouvement
//  écrit à la main — si un geste manque, on l'ajoute au vocabulaire
//  plutôt que de le bricoler ici.
//
//  C'est ce qui garde ces recettes lisibles : on doit pouvoir suivre
//  ce qui se passe à l'écran en lisant six lignes.
// ============================================================

using System;
using UnityEngine;

public static class Animations
{
    // ------------------------------------------------------------
    //  LE TIR
    // ------------------------------------------------------------
    //  L'animation la plus vue du jeu : une partie en compte 23 en
    //  moyenne.
    //
    //  DEUX MISES EN SCÈNE, ET C'EST VOULU
    //  Tirer sur l'adversaire, c'est prendre l'arme : un acte. Se
    //  tirer dessus, c'est l'arme qui se lève seule au milieu de la
    //  table et se retourne vers vous : quelque chose qui vous
    //  arrive. L'asymétrie des deux gestes porte ça toute seule — et
    //  au passage, personne ne tient jamais une arme braquée sur
    //  lui-même.
    //
    //  L'ATTENTE DURE PAREIL DANS LES DEUX CAS. Le tremblement ne
    //  sait rien du contenu de la cartouche. Si l'attente était plus
    //  courte d'un dixième sur une balle vide, le joueur connaîtrait
    //  le résultat avant de le voir.

    public const float SUSPENSE = 2.0f;

    // À quelle distance de l'objectif l'arme vient flotter quand elle me
    // vise. C'est le réglage qui décide si le moment est menaçant ou
    // simplement informatif.
    public const float DISTANCE_MENACE = 2.0f;

    // ------------------------------------------------------------
    //  UN COUP DE FEU : qui tire, sur qui, avec quoi
    // ------------------------------------------------------------
    //  Quatre situations, et une seule recette pour les quatre. Écrire
    //  quatre animations séparées aurait garanti qu'elles divergent :
    //  on corrige la durée du suspense dans l'une, on oublie les trois
    //  autres, et le jeu se met à mentir sur le contenu du canon selon
    //  qui tire.
    public class Coup
    {
        public Transform fusil;

        [Tooltip("Vrai si c'est le joueur qui tire, faux si c'est l'adversaire.")]
        public bool parLeJoueur = true;

        [Tooltip("Vrai si le tireur se vise lui-même.")]
        public bool surSoi;

        public bool reelle = true;

        [Tooltip("Vrai si l'arme était hyperchargée : gerbe plus grosse, " +
                 "recul plus violent, et l'embout retombe à l'orange — la " +
                 "charge est consommée à chaque tir, même sur une vide.")]
        public bool hypercharge;

        [Tooltip("Vrai si un bouclier arrête le coup. L'écran ne tombe " +
                 "alors PAS au noir : on n'a rien encaissé, c'est le " +
                 "bouclier qui a pris, et c'est lui qu'on regarde casser.")]
        public bool bloque;

        [Tooltip("Vrai si ce coup m'achève. Le rideau ne se relève alors " +
                 "PAS : la mise en scène de la mort prend le relais sur " +
                 "le même noir, au lieu d'en rallumer un second.")]
        public bool mortel;

        [Tooltip("La poitrine du mannequin d'en face, dans le monde.")]
        public Vector3 poitrineAdverse;

        [Tooltip("Les deux mains DU TIREUR — les miennes ou les siennes.")]
        public Transform mainGauche;
        public Transform mainDroite;
    }

    public static Scenario Tir(Coup coup)
    {
        var fusil = coup.fusil;
        bool reelle = coup.reelle;
        var mainGauche = coup.mainGauche;
        var mainDroite = coup.mainDroite;

        var reposLieu = fusil.position;
        var reposSens = fusil.rotation;

        //  Les places des mains sont relevées MAINTENANT, avant que quoi
        //  que ce soit bouge. Chaque geste ne connaît que l'instant où on
        //  le construit : sans ce relevé, le geste qui repose les mains
        //  les ramènerait à l'endroit où elles tenaient l'arme.
        Vector3 reposGauche = mainGauche != null ? mainGauche.position : Vector3.zero;
        Vector3 reposDroite = mainDroite != null ? mainDroite.position : Vector3.zero;

        //  QUAND L'ARME LÉVITE, PERSONNE NE LA TIENT. C'est tout le sens
        //  de la mise en scène : se tirer dessus n'est pas un geste qu'on
        //  fait, c'est quelque chose qui arrive. Les mains restent posées.
        bool tenue = !coup.surSoi && mainGauche != null && mainDroite != null;

        var oeil = Camera.main;
        var o = oeil != null ? oeil.transform : null;

        // L'avant HORIZONTAL du joueur. La caméra plonge de 31°, donc son
        // « devant » descend vers la table : s'en servir pour placer une
        // arme épaulée l'aurait enfoncée dans le bois.
        Vector3 avant = o != null
            ? Vector3.ProjectOnPlane(o.forward, Vector3.up).normalized
            : Vector3.forward;
        Vector3 cote = o != null ? o.right : Vector3.right;
        Vector3 monOeil = o != null ? o.position : new Vector3(0f, 3.4f, -4.2f);

        Vector3 hauteur;
        Vector3 viseeReelle;

        if (coup.surSoi && coup.parLeJoueur)
        {
            //  ELLE SE PLACE PAR RAPPORT À LA CAMÉRA, pas à la table.
            //  C'est la seule façon de contrôler sa taille à l'écran :
            //  posée en coordonnées de table, elle était à quatre unités
            //  de l'objectif et restait minuscule quoi qu'on fasse.
            //  Décalée vers la gauche parce qu'elle pointe vers la droite,
            //  sinon la bouche du canon sortait du cadre.
            hauteur = monOeil + o.forward * DISTANCE_MENACE - cote * 0.22f;

            //  ET ELLE NE VISE PAS EXACTEMENT L'ŒIL. Pointée pile sur
            //  l'objectif, une arme ne montre que sa bouche : les 105 cm
            //  de canon partent en raccourci et il ne reste qu'un point
            //  orange. Décalée de quelques degrés, on lit toute sa
            //  longueur ET on comprend qu'elle est pour soi.
            viseeReelle = monOeil + cote * 0.42f - o.up * 0.08f;
        }
        else if (coup.surSoi)
        {
            //  L'adversaire se vise : elle lévite devant lui, un peu de
            //  biais pour qu'on en voie la longueur et pas seulement la
            //  crosse.
            //
            //  ET ELLE SE TIENT À DISTANCE. Posée à 1,15 de sa poitrine
            //  alors que la bouche du canon dépasse de 1,4, elle lui
            //  COLLAIT au torse : on ne lisait plus « il se vise » mais
            //  « il vise son cœur », ce qui est beaucoup plus dur à
            //  regarder qu'il ne faut. À 2,25, le canon garde presque un
            //  mètre de distance et le geste redevient une menace, pas
            //  une exécution.
            hauteur = coup.poitrineAdverse + Vector3.up * 0.45f
                      - avant * 2.25f + cote * 0.35f;
            viseeReelle = coup.poitrineAdverse;
        }
        else if (coup.parLeJoueur)
        {
            //  ÉPAULÉE, ET DROITE. Elle était posée haut au-dessus de la
            //  table et visait la tête d'en face : le canon pointait vers
            //  le ciel, ce qui ne ressemble à rien. On la descend à
            //  hauteur de poitrine adverse et on vise la POITRINE : le
            //  canon devient presque horizontal, comme quand on tient
            //  vraiment une arme devant soi.
            //
            //  Placée par rapport au joueur et décalée à droite, elle
            //  occupe le bas du cadre — le cadrage d'une arme en vue
            //  première personne.
            hauteur = monOeil + avant * 2.45f + cote * 0.32f - Vector3.up * 1.85f;
            viseeReelle = coup.poitrineAdverse;
        }
        else
        {
            // L'adversaire m'épaule, bien en avant de lui et sur le côté
            // pour ne pas se confondre avec son buste.
            hauteur = coup.poitrineAdverse - avant * 1.15f + cote * 0.72f
                      + Vector3.up * 0.35f;

            //  IL VISE MA POITRINE, PAS MON ŒIL. Braquée pile sur
            //  l'objectif depuis l'autre bout de la table, l'arme se
            //  réduisait à un point orange : six mètres de raccourci, et
            //  plus rien à voir.
            //
            //  Ma poitrine est sous la caméra et en avant d'elle — je
            //  n'ai pas de corps, mais elle serait là. Viser ce point
            //  suffit à écarter le canon de l'axe de vue de près de
            //  vingt degrés : on lit toute la longueur de l'arme, et
            //  elle reste incontestablement pointée sur moi.
            viseeReelle = monOeil - Vector3.up * 0.55f + avant * 0.35f;
        }

        //  LA VISÉE EST CALCULÉE, PAS ÉCRITE. Avec des angles en dur, le
        //  moindre changement de hauteur faisait viser à côté sans que
        //  rien ne le signale.
        //
        //  Le quart de tour en Z annule celui que le modèle porte en lui :
        //  l'arme se redresse en se levant, couchée sur le flanc au repos,
        //  debout une fois en joue.
        Quaternion enJoue = Quaternion.LookRotation((viseeReelle - hauteur).normalized, Vector3.up)
                            * Quaternion.Euler(0f, 0f, -90f);

        // Le recul repousse l'arme À L'OPPOSÉ de sa cible, quelle qu'elle
        // soit — déduit de la visée et non supposé.
        Vector3 versLArriere = (hauteur - viseeReelle).normalized;

        var s = new Scenario(
            (coup.parLeJoueur ? "je tire " : "il tire ") +
            (coup.surSoi ? "sur moi-même" : "sur l'autre") +
            (reelle ? " — réelle" : " — vide"));

        // Enveloppe un geste des mains qui l'accompagnent. « prise »
        // vaut 0 quand elles sont posées sur la table, 1 quand elles
        // tiennent l'arme.
        Func<Geste, float, float, Geste> mains = (geste, avant, apres) =>
            tenue
                ? Gestes.AvecLesMains(geste, fusil, mainGauche, reposGauche,
                                      mainDroite, reposDroite, avant, apres)
                : geste;

        //  Si l'arme est hyperchargée, elle l'est DÉJÀ quand le tir
        //  commence : l'embout s'allume d'entrée, sans transition. La
        //  charge a été posée un tour plus tôt, ce n'est pas ce qu'on
        //  raconte ici.
        if (coup.hypercharge)
            s.Puis(() => Gestes.Charger(fusil, 1f, 1f, 0.01f));

        // Elles rejoignent l'arme pendant qu'elle se lève…
        s.Puis(() => mains(Gestes.Poser(fusil, hauteur, enJoue, 0.40f, Courbes.Sortie), 0f, 1f));

        // …ne la lâchent plus jusqu'à ce qu'elle soit reposée…
        s.Puis(() => mains(Gestes.Trembler(fusil, 0.014f, SUSPENSE), 1f, 1f));

        //  EST-CE MOI QUI PRENDS LA BALLE ?
        //  Deux cas seulement : je me tire dessus, ou il me tire dessus.
        //  Et il faut que la cartouche soit réelle — sur une vide il ne
        //  se passe rien du tout, c'est justement ce qui rend le noir
        //  sans ambiguïté : s'il tombe, tu as été touché.
        bool jeSuisTouche = reelle && !coup.bloque &&
                            ((coup.parLeJoueur && coup.surSoi) ||
                             (!coup.parLeJoueur && !coup.surSoi));

        // Enveloppe un geste du rideau noir, quand c'est moi qui prends.
        Func<Geste, float, float, float, Geste> rideau = (geste, de, vers, vite) =>
            jeSuisTouche ? Gestes.AvecLeRideau(geste, de, vers, vite) : geste;

        //  L'ARME HYPERCHARGÉE FRAPPE PLUS FORT, ET ÇA DOIT SE VOIR.
        //  Une gerbe moitié plus grosse, un recul deux fois plus long à
        //  revenir. Sans ça, le joueur qui a dépensé un objet ne voit
        //  aucune différence et l'objet paraît sans effet.
        float gerbe = coup.hypercharge ? 1.55f : 1f;
        float contrecoup = coup.hypercharge ? 0.46f : 0.30f;
        float dureeRecul = coup.hypercharge ? 0.42f : 0.30f;

        if (reelle)
        {
            // L'éclair, le contrecoup et la chute au noir sont le MÊME
            // instant. Chacun s'enroule autour du précédent plutôt que
            // de le suivre — sinon on verrait le recul, PUIS l'écran
            // s'éteindre, et le coup perdrait sa brutalité.
            //
            // Le rideau tombe sur le premier cinquième du recul : un
            // coup de massue, pas un fondu.
            s.Puis(() => rideau(mains(
                Gestes.AvecLEclair(
                    Gestes.Recul(fusil, versLArriere, contrecoup, dureeRecul), fusil, gerbe),
                1f, 1f), 0f, 1f, 0.20f));
        }
        else
        {
            // Rien. Juste le temps que le clic se fasse attendre.
            s.Puis(() => mains(new Geste("attente", 0.30f, null), 1f, 1f));
        }

        //  LA CHARGE EST PARTIE. Elle est consommée à chaque tir, réelle
        //  ou vide, et l'embout qui redevient orange est la seule chose
        //  qui le dise au joueur.
        if (coup.hypercharge)
            s.Puis(() => Gestes.Charger(fusil, 1f, 0f, 0.25f));

        // La douille sort pendant que la pompe recule : c'est le recul
        // qui la chasse. Elle est de la couleur de ce qui vient d'être
        // tiré — c'est la seule fois où le joueur voit ce qu'il avait
        // dans le canon.
        //  Le plateau, c'est le Y du fusil au repos : une arme posée sur
        //  la table y touche par en dessous. Mesuré plutôt qu'écrit en
        //  dur, donc juste le jour où la table changera de hauteur.
        float plateau = reposLieu.y;

        const float POMPE = 0.32f, POSE = 0.38f;

        //  Le temps de vol déjà écoulé au début de chacun des gestes qui
        //  suivent. Trois variables distinctes et non une seule qu'on
        //  incrémente : les recettes ne sont jouées que plus tard, et
        //  elles liraient toutes la dernière valeur.
        //  LE NOIR DURE DEUX SECONDES, ET C'EST ICI QUE ÇA SE JOUE.
        //
        //  Il n'y a pas de geste « noir » séparé à la fin : les gestes de
        //  l'arme se déroulent DEDANS. Le compte est donc réparti sur
        //  eux, et c'est exactement ce qui a dérivé — le code annonçait
        //  deux secondes dans trois commentaires et en faisait 4,84,
        //  parce que la chute de la douille a grandi sans que personne
        //  ne refasse l'addition.
        //
        //      recul 0,30 + pompe 0,32 + pose 0,38 = 1,00
        //      + REPOS_NOIR 1,00                   = 2,00  ← fin du noir
        //      puis le fondu, sur REPOS_CLAIR
        //
        //  À deux secondes l'arme est reposée depuis longtemps et la
        //  douille a fini de rebondir : on rouvre les yeux sur une table
        //  en ordre, et on voit la douille — ce qui n'arrivait jamais
        //  avant, elle s'effaçait sous le noir.
        const float REPOS_NOIR = 1.00f;    // fin de l'attente, encore aveugle
        const float REPOS_CLAIR = 1.20f;   // le reste, pendant le fondu
        const float ATTENTE = REPOS_NOIR + REPOS_CLAIR;

        //  Le temps de vol déjà écoulé au début de chacun des gestes qui
        //  suivent. Des variables distinctes et non une seule qu'on
        //  incrémente : les recettes ne sont jouées que plus tard, et
        //  elles liraient toutes la dernière valeur.
        float vol1 = POMPE * (1f - Gestes.RETARD_DOUILLE);
        float vol2 = vol1 + POSE;
        float vol2b = vol2 + REPOS_NOIR;
        float vol3 = vol2 + ATTENTE;

        s.Puis(() => rideau(mains(
            Gestes.AvecLaDouille(Gestes.CoupDePompe(fusil, POMPE), fusil, reelle, plateau),
            1f, 1f), 1f, 1f, 1f));

        // …et retournent à leur place pendant qu'elle finit sa chute.
        s.Puis(() => rideau(Gestes.DouilleAuSol(mains(
            Gestes.Poser(fusil, reposLieu, reposSens, POSE, Courbes.Depassement), 1f, 0f),
            fusil, reelle, 1f, 1f, vol1), 1f, 1f, 1f));

        //  LA DOUILLE RESTE SUR LE BOIS, puis s'efface. Elle disparaissait
        //  à l'instant où elle touchait la table : on n'avait pas le temps
        //  de lire sa couleur, la seule information que le tir laisse
        //  derrière lui.
        s.Puis(() => rideau(Gestes.DouilleAuSol(
            new Geste("la douille repose", REPOS_NOIR, null),
            fusil, reelle, 1f, 1f, vol2), 1f, 1f, 1f));

        //  L'IMAGE REVIENT — SAUF SI JE SUIS MORT.
        //
        //  Le fondu occupe une seconde des 1,20 de ce geste. Quand le
        //  coup m'achève, le rideau RESTE baissé et la mise en scène de
        //  la mort continue sur le même noir : elle en rallumait un
        //  second, et on voyait l'image revenir une demi-seconde avant
        //  de retomber.
        float versLaFin = coup.mortel && jeSuisTouche ? 1f : 0f;

        s.Puis(() => rideau(Gestes.DouilleAuSol(
            new Geste("l'image revient", REPOS_CLAIR, null),
            fusil, reelle, 1f, 1f, vol2b), 1f, versLaFin, 0.83f));

        // Et on la voit s'effacer, en pleine lumière — ou dans le noir.
        s.Puis(() => rideau(Gestes.DouilleAuSol(
            new Geste("elle s'efface", 0.70f, null),
            fusil, reelle, 1f, 0f, vol3), versLaFin, versLaFin, 1f));

        return s;
    }

    // ------------------------------------------------------------
    //  LE SODA
    // ------------------------------------------------------------
    //  On prend la canette, on la porte à la bouche, on boit, on la
    //  laisse tomber. Puis on prend le fusil, on éjecte la cartouche
    //  d'un coup de pompe, et on le repose. C'est le geste de Buckshot.
    //
    //  DEUX MISES EN SCÈNE POUR LE MÊME GESTE, et c'est là toute la
    //  difficulté : quand c'est moi qui bois, je n'ai pas de visage —
    //  la caméra EST ma tête. La canette monte donc vers l'objectif.
    //  Quand c'est l'adversaire, elle monte vers son crâne et on le
    //  regarde de l'extérieur.
    //
    //  Le reste — la prise, la bascule, la chute, le coup de pompe —
    //  est rigoureusement identique dans les deux cas.

    public class Soda
    {
        public Transform fusil;
        public Transform canette;

        public bool parLeJoueur = true;

        [Tooltip("Les mains DU BUVEUR.")]
        public Transform mainGauche;
        public Transform mainDroite;

        [Tooltip("La tête du buveur — seulement quand ce n'est pas moi.")]
        public Transform tete;

        [Tooltip("La nature de la cartouche éjectée. La montrer fausse " +
                 "était un choix : ne rien révéler. Mais la règle, elle, " +
                 "annonce déjà « cartouche vide éjectée » en toutes " +
                 "lettres — l'image contredisait le texte.")]
        public bool reelle;
    }

    public static Scenario BoireSoda(Soda b)
    {
        var s = new Scenario(b.parLeJoueur ? "je bois le soda" : "il boit le soda");

        var main = b.mainDroite != null ? b.mainDroite : b.mainGauche;
        if (b.canette == null || main == null) return s;

        var reposCanette = b.canette.position;
        var reposSensCanette = b.canette.rotation;
        var reposMain = main.position;

        var reposFusil = b.fusil != null ? b.fusil.position : Vector3.zero;
        var reposSensFusil = b.fusil != null ? b.fusil.rotation : Quaternion.identity;
        var reposGauche = b.mainGauche != null ? b.mainGauche.position : Vector3.zero;
        var reposDroite = b.mainDroite != null ? b.mainDroite.position : Vector3.zero;

        var oeil = Camera.main;
        var o = oeil != null ? oeil.transform : null;

        //  OÙ SE PORTE LA CANETTE POUR BOIRE.
        //  Chez moi : juste sous l'objectif, assez près pour occuper le
        //  champ — c'est ce qui remplace le visage que je n'ai pas.
        //  Chez lui : devant le bas de son crâne, là où serait la bouche.
        Vector3 aLaBouche;
        if (b.parLeJoueur && o != null)
            //  CHEZ MOI, ELLE PASSE SOUS LE BORD DE L'IMAGE.
            //  Portée à hauteur du regard, on voyait l'intérieur de la
            //  canette : on la contemplait au lieu de la boire. Un
            //  buveur ne voit jamais l'ouverture de sa propre canette —
            //  elle est contre sa lèvre, hors du champ. On la descend
            //  donc juste sous le cadre : il ne monte que le corps, et
            //  le geste devient évident.
            aLaBouche = o.position + o.forward * 0.60f - o.up * 0.66f;
        else if (b.tete != null)
            //  CHEZ LUI, ELLE VA À LA BOUCHE ET NON À L'ÉPAULE.
            //  Son crâne est une sphère d'un demi-mètre de rayon :
            //  posée à sa surface elle passait derrière, alors je
            //  l'avais écartée sur le côté — et de là elle atterrissait
            //  sur son épaule. Il fallait l'avancer DEVANT le visage,
            //  pas la pousser à côté.
            aLaBouche = b.tete.position + new Vector3(0f, -0.16f, -0.86f);
        else
            aLaBouche = reposCanette + Vector3.up * 0.8f;

        // La canette suit la main, un peu au-dessus d'elle : une main
        // tient par le bas.
        var dansLaMain = Vector3.up * 0.07f;

        Func<Geste, float, float, Geste> tenir = (geste, avant, apres) =>
            Gestes.AvecLObjet(geste, b.canette, reposCanette, main, dansLaMain, avant, apres);

        //  DE QUEL CÔTÉ LA CANETTE S'INCLINE.
        //  Nos deux bouches se font face : la mienne regarde vers le
        //  fond de la table, la sienne vers moi. Une canette qu'on
        //  porte à ses lèvres bascule donc dans des sens OPPOSÉS selon
        //  qui boit. Avec le même angle pour les deux, l'adversaire
        //  penchait la sienne vers moi — il me la tendait au lieu de
        //  la boire.
        //  Et l'angle reste SOUS l'horizontale. À 105° la canette
        //  basculait au-delà du plat : on ne voyait plus que son fond,
        //  un galet pâle, tout le corps rouge caché derrière le crâne.
        //  À 68° elle est franchement inclinée et se lit encore comme
        //  une canette.
        float versLaBouche = b.parLeJoueur ? -68f : 68f;

        // 1. La main va la chercher. La canette ne bouge pas encore.
        s.Puis(() => Gestes.Aller(main, reposCanette + dansLaMain, 0.55f, Courbes.Sortie));

        //  2. Main et canette montent ensemble vers la bouche, sans
        //     hâte — ET LA CANETTE S'INCLINE DÉJÀ EN CHEMIN.
        //
        //     Elle arrivait droite devant l'objectif : on plongeait
        //     dans son ouverture, et on la contemplait au lieu de la
        //     boire. En s'inclinant pendant la montée, elle ne se
        //     présente jamais ouverte — et le geste est plus naturel,
        //     personne ne lève une canette à la verticale avant de
        //     l'incliner d'un coup.
        s.Puis(() => tenir(Gestes.Ensemble("il la porte à la bouche",
                Gestes.Aller(main, aLaBouche - dansLaMain, 0.85f, Courbes.Doux),
                Gestes.Incliner(b.canette, versLaBouche * 0.55f, 0.85f)),
            1f, 1f));

        //  3. ON BOIT, ET ON PREND LE TEMPS. La canette achève de
        //     basculer et RESTE inclinée près de deux secondes. C'est
        //     ce temps d'arrêt qui dit qu'on boit : plus court, on la
        //     salue.
        s.Puis(() => tenir(Gestes.Ensemble("il boit",
                Gestes.Basculer(b.canette, versLaBouche * 0.45f, 1.90f, 0.55f),
                LaTeteSeLeve(b.parLeJoueur, b.tete, 1.90f)),
            1f, 1f));

        // 4. Un souffle, canette encore en main. Un personnage qui
        //    enchaîne aussitôt a l'air pressé.
        s.Puis(() => tenir(new Geste("il savoure", 0.45f, null), 1f, 1f));

        // 5. On la lâche : elle tombe hors cadre. Le sol est sous la
        //    table et invisible — elle disparaît, et la table reste nette.
        s.Puis(() => Gestes.Ensemble("il la lâche",
            Gestes.Aller(b.canette, b.canette.position + Vector3.down * 2.4f,
                         0.70f, Courbes.Entree),
            Gestes.Aller(main, reposMain, 0.65f, Courbes.Doux)));

        // 6. Il prend le fusil et éjecte la cartouche engagée.
        //    C'est la contrepartie du soda : une cartouche de moins.
        if (b.fusil != null)
        {
            var enMain = reposFusil + Vector3.up * 0.42f;

            Func<Geste, float, float, Geste> mains = (geste, avant, apres) =>
                Gestes.AvecLesMains(geste, b.fusil, b.mainGauche, reposGauche,
                                    b.mainDroite, reposDroite, avant, apres);

            s.Puis(() => mains(Gestes.Aller(b.fusil, enMain, 0.55f, Courbes.Sortie), 0f, 1f));

            // Un temps avant d'armer : le geste se prépare, il n'est pas
            // déclenché par un ressort.
            s.Puis(() => mains(new Geste("il assure sa prise", 0.30f, null), 1f, 1f));

            //  La douille éjectée est celle qu'on vient de sauter, ET
            //  DE SA VRAIE COULEUR. Elle sortait toujours rouge, pour
            //  ne rien révéler — sauf que la fiche de l'objet promet
            //  « elle montre sa couleur en sortant » et que la barre de
            //  message annonce déjà « cartouche vide éjectée ». Le jeu
            //  se contredisait, et le mensonge coûtait une douille
            //  fantôme accrochée au fusil (voir TraceDouilles).
            const float POMPE = 0.45f, POSE = 0.55f, ATTENTE = 2.20f;

            float plateau = reposFusil.y;
            float vol1 = POMPE * (1f - Gestes.RETARD_DOUILLE);
            float vol2 = vol1 + POSE;
            float vol3 = vol2 + ATTENTE;

            s.Puis(() => mains(
                //  `b.reelle` ET NON `true`.
                //
                //  Il y a DEUX douilles dans l'arme, une rouge et une
                //  blanche, et chaque geste choisit la sienne par son
                //  nom. Cette ligne éjectait toujours la rouge — pour
                //  cacher au joueur ce que le soda venait de sortir —
                //  tandis que les gestes suivants effaçaient l'autre.
                //
                //  Résultat : sur une cartouche vide, la rouge partait
                //  et PERSONNE ne la rangeait jamais. Elle restait
                //  allumée en plein vol, fille du fusil : elle suivait
                //  l'arme quand on tirait, et le contour de sélection
                //  s'étirait jusqu'à elle, hors du cadre.
                //
                //  La dissimulation ne servait d'ailleurs à rien : la
                //  fiche de l'objet promet « elle montre sa couleur en
                //  sortant », et la barre de message annonce déjà
                //  « cartouche vide éjectée ». Le jeu se contredisait.
                Gestes.AvecLaDouille(Gestes.CoupDePompe(b.fusil, POMPE), b.fusil, b.reelle, plateau),
                1f, 1f));

            s.Puis(() => Gestes.DouilleAuSol(mains(
                Gestes.Poser(b.fusil, reposFusil, reposSensFusil, POSE, Courbes.Depassement),
                1f, 0f), b.fusil, b.reelle, 1f, 1f, vol1));

            // La douille reste sur le bois, puis s'efface.
            s.Puis(() => Gestes.DouilleAuSol(
                new Geste("la douille repose", ATTENTE, null), b.fusil, b.reelle, 1f, 1f, vol2));
            s.Puis(() => Gestes.DouilleAuSol(
                new Geste("elle s'efface", 0.70f, null), b.fusil, b.reelle, 1f, 0f, vol3));
        }

        // 7. La canette retrouve sa place, invisible, hors cadre : sinon
        //    elle resterait sous la table pour le reste de la partie.
        s.Puis(() => Gestes.Poser(b.canette, reposCanette, reposSensCanette, 0.01f));

        return s;
    }

    // ------------------------------------------------------------
    //  LA LOUPE
    // ------------------------------------------------------------
    //  On la porte à l'œil, et la cartouche engagée se révèle : rouge
    //  si elle est réelle, blanche si elle est vide. Elle clignote
    //  deux secondes, puis on lâche la loupe.
    //
    //  LE POINT DÉLICAT N'EST PAS LE GESTE, C'EST L'INFORMATION.
    //  Quand c'est MOI qui regarde, la cartouche apparaît. Quand c'est
    //  l'ADVERSAIRE, on le voit lever la loupe — et rien d'autre. Ce
    //  qu'il apprend ne me regarde pas, c'est toute la valeur de
    //  l'objet.
    //
    //  Montrer la révélation des deux côtés serait la faute la plus
    //  facile à commettre ici, et elle viderait la loupe de son sens.

    public class Loupe
    {
        public Transform loupe;
        public Transform fusil;

        public bool parLeJoueur = true;

        [Tooltip("Ce que la loupe révèle. Ignoré quand c'est l'adversaire " +
                 "qui regarde : on ne le voit pas.")]
        public bool reelle;

        public Transform mainQuiTient;
        public Vector3 poitrineAdverse;

        [Tooltip("La tête d'en face. Sert à porter la loupe à SON œil " +
                 "quand c'est lui qui regarde.")]
        public Transform tete;
    }

    public static Scenario Regarder(Loupe l)
    {
        var s = new Scenario(l.parLeJoueur ? "je regarde à la loupe" : "il regarde à la loupe");
        if (l.loupe == null || l.mainQuiTient == null) return s;

        var repos = l.loupe.position;
        var reposSens = l.loupe.rotation;
        var reposMain = l.mainQuiTient.position;

        var devant = ContreLOeil(l.parLeJoueur, l.tete, l.poitrineAdverse);
        var dansLaMain = Vector3.up * 0.05f;

        Func<Geste, float, float, Geste> tenir = (geste, avant, apres) =>
            Gestes.AvecLObjet(geste, l.loupe, repos, l.mainQuiTient, dansLaMain, avant, apres);

        // 1. La main va la chercher.
        s.Puis(() => Gestes.Aller(l.mainQuiTient, repos + dansLaMain, 0.55f, Courbes.Sortie));

        //  2. Il la lève À L'ŒIL, et elle se redresse en chemin : posée
        //     à plat sur la table, une loupe montre son verre au
        //     plafond ; devant un œil, elle est debout.
        //
        //     Les deux angles sont proches et c'est normal : de part et
        //     d'autre de la table, la loupe doit finir dans le même
        //     plan — debout, verre tourné vers la caméra. Chez lui on
        //     la voit de l'extérieur, posée sur son œil ; chez moi on
        //     regarde au travers.
        s.Puis(() => tenir(Gestes.Ensemble("il la lève",
                Gestes.Aller(l.mainQuiTient, devant - dansLaMain, 0.80f, Courbes.Doux),
                Gestes.Incliner(l.loupe, l.parLeJoueur ? -78f : -72f, 0.80f)),
            1f, 1f));

        // 3. La révélation — pour moi seulement.
        var douille = l.parLeJoueur ? Gestes.Douille(l.fusil, l.reelle) : null;
        if (douille != null)
        {
            s.Puis(() => tenir(Revelation(douille, l.loupe, 2.00f), 1f, 1f));
        }
        else
        {
            // Chez l'adversaire, le même temps s'écoule. Une pause plus
            // courte trahirait qu'il ne s'est rien passé de mon côté.
            s.Puis(() => tenir(new Geste("il regarde", 2.00f, null), 1f, 1f));
        }

        s.Puis(() => tenir(new Geste("il a vu", 0.35f, null), 1f, 1f));

        // 4. Il la lâche.
        s.Puis(() => Gestes.Ensemble("il la lâche",
            Gestes.Aller(l.loupe, l.loupe.position + Vector3.down * 2.4f, 0.70f, Courbes.Entree),
            Gestes.Aller(l.mainQuiTient, reposMain, 0.65f, Courbes.Doux)));

        s.Puis(() => Gestes.Poser(l.loupe, repos, reposSens, 0.01f));

        // La cartouche révélée s'éteint, et la loupe redevient un objet
        // ordinaire qui ne masque plus rien.
        if (douille != null)
            s.Puis(() => new Geste("on range la cartouche", 0.01f, t =>
            {
                douille.Ranger();
                Modeles.Masquer(l.loupe, false);
            }));

        return s;
    }

    //  LA CARTOUCHE SE RÉVÈLE LÀ OÙ ELLE EST : DANS LE FUSIL.
    //
    //  J'ai essayé deux mises en scène avant celle-ci. La première la
    //  posait au-dessus du boîtier — invisible, la loupe portée à
    //  l'œil masque le fusil. La seconde la plaçait tout près de
    //  l'objectif, sur la ligne qui va de mon œil à la chambre : elle
    //  se superposait pile au bon endroit, mais énorme, et ça se
    //  voyait. Ce n'était pas la cartouche du fusil, c'était une
    //  cartouche devant le fusil.
    //
    //  La bonne réponse était de NE RIEN CALCULER. Elle est déjà à sa
    //  place, engagée dans la chambre depuis que l'arme existe. Il n'y
    //  a qu'à l'allumer, et à la dessiner par-dessus le boîtier qui la
    //  cache — voir Assets/Shaders/Traversant.shader.
    //
    //  Elle CLIGNOTE et finit éteinte : une information qui reste à
    //  l'écran devient un élément du décor et s'oublie.

    private static Geste Revelation(DouilleEjectable douille, Transform loupe, float duree)
    {
        var aura = douille.transform.Find("Aura");

        return new Geste("la cartouche se révèle", duree, t =>
        {
            //  La loupe devient la seule chose qui puisse encore la
            //  cacher : son manche est en bois plein, et on voyait la
            //  cartouche au travers. Son verre, lui, laisse passer.
            Modeles.Masquer(loupe, true);

            //  Sa vraie place, sa vraie taille, son vrai sens. Les
            //  trois lignes ne servent qu'à effacer ce qu'une
            //  animation précédente aurait pu laisser traîner.
            douille.transform.localPosition = douille.depart;
            douille.transform.localRotation = Quaternion.identity;
            douille.transform.localScale = Vector3.one;

            douille.Traverser(true);

            bool allume = t < 0.995f && Mathf.Repeat(t * 4f, 1f) < 0.72f;
            if (douille.gameObject.activeSelf != allume)
                douille.gameObject.SetActive(allume);
            if (aura != null && aura.gameObject.activeSelf != allume)
                aura.gameObject.SetActive(allume);
        });
    }

    // ------------------------------------------------------------
    //  L'INVERSEUR
    // ------------------------------------------------------------
    //  On le prend d'une main, on tourne sa molette de l'autre, on le
    //  laisse tomber. C'est le geste de Buckshot.
    //
    //  IL FAUT LES DEUX MAINS, et c'est ce qui le distingue du soda.
    //  Une seule main qui lève un boîtier ne dit rien ; c'est la
    //  SECONDE main venant tourner quelque chose qui raconte qu'on
    //  actionne un mécanisme.

    public class Inverseur
    {
        public Transform inverseur;

        public bool parLeJoueur = true;

        [Tooltip("La main qui TIENT.")]
        public Transform mainQuiTient;

        [Tooltip("La main qui TOURNE la molette.")]
        public Transform mainQuiTourne;

        [Tooltip("La poitrine de l'adversaire — quand c'est lui qui s'en sert.")]
        public Vector3 poitrineAdverse;
    }

    public static Scenario Inverser(Inverseur i)
    {
        var s = new Scenario(i.parLeJoueur ? "j'inverse" : "il inverse");
        if (i.inverseur == null || i.mainQuiTient == null) return s;

        var repos = i.inverseur.position;
        var reposSens = i.inverseur.rotation;
        var reposTient = i.mainQuiTient.position;
        var reposTourne = i.mainQuiTourne != null ? i.mainQuiTourne.position : Vector3.zero;

        var molette = i.inverseur.Find("Bouton");
        var devant = DevantSoi(i.parLeJoueur, i.poitrineAdverse);
        var dansLaMain = Vector3.up * 0.06f;

        Func<Geste, float, float, Geste> tenir = (geste, avant, apres) =>
            Gestes.AvecLObjet(geste, i.inverseur, repos, i.mainQuiTient,
                              dansLaMain, avant, apres);

        // 1. La main va le chercher.
        s.Puis(() => Gestes.Aller(i.mainQuiTient, repos + dansLaMain, 0.55f, Courbes.Sortie));

        // 2. Il le lève devant lui.
        s.Puis(() => tenir(Gestes.Aller(i.mainQuiTient, devant - dansLaMain, 0.75f, Courbes.Doux),
                           1f, 1f));

        // 3. L'AUTRE main vient sur la molette. C'est elle qui dit qu'on
        //    va actionner quelque chose.
        s.Puis(() => tenir(Gestes.Aller(i.mainQuiTourne, devant + Vector3.up * 0.16f,
                                        0.55f, Courbes.Sortie), 1f, 1f));

        // 4. La molette tourne d'un demi-tour, lentement. Un geste vif
        //    ressemblerait à un bouton qu'on claque ; là on RÈGLE.
        s.Puis(() => tenir(molette == null
                ? new Geste("il tourne", 1.10f, null)
                : Gestes.Visser(molette, 200f, 1.10f), 1f, 1f));

        // 5. Un temps, les deux mains encore dessus.
        s.Puis(() => tenir(new Geste("c'est fait", 0.40f, null), 1f, 1f));

        // 6. La main qui tournait s'en va.
        s.Puis(() => tenir(Gestes.Aller(i.mainQuiTourne, reposTourne, 0.50f, Courbes.Doux),
                           1f, 1f));

        // 7. Il le lâche : il tombe hors cadre.
        s.Puis(() => Gestes.Ensemble("il le lâche",
            Gestes.Aller(i.inverseur, i.inverseur.position + Vector3.down * 2.4f,
                         0.70f, Courbes.Entree),
            Gestes.Aller(i.mainQuiTient, reposTient, 0.65f, Courbes.Doux)));

        // 8. Il retrouve sa place, hors cadre.
        s.Puis(() => Gestes.Poser(i.inverseur, repos, reposSens, 0.01f));

        return s;
    }

    // ------------------------------------------------------------
    //  LE TÉLÉPHONE
    // ------------------------------------------------------------
    //  Il sonne, on le lève, l'écran annonce où se trouve une cartouche
    //  à venir et de quelle nature — puis on le laisse tomber.
    //
    //  MÊME RÈGLE QUE LA LOUPE : quand c'est MOI, l'écran s'allume ;
    //  quand c'est LUI, on le voit consulter son téléphone et rien
    //  d'autre. Mais ici le garde-fou est PLUS FRAGILE. L'information
    //  de la loupe vit dans le fusil ; celle du téléphone vit sur le
    //  téléphone lui-même, qui existe des deux côtés de la table et se
    //  redresse vers la caméra exactement pareil. Rien dans la
    //  géométrie ne protège le secret : c'est le `if (parLeJoueur)`
    //  ci-dessous, et lui seul.
    //
    //  L'ANGLE N'EST PAS CELUI DE LA LOUPE. On regarde AU TRAVERS d'une
    //  loupe, donc elle se dresse presque à la verticale ; un téléphone,
    //  on le LIT. À 78° son écran était vu de si loin en biais qu'il
    //  perdait un sixième de sa hauteur. À 55° il fait face, il attrape
    //  la lumière du plafonnier, et le geste est plus juste — personne
    //  ne colle son téléphone à son œil.

    public class Telephone
    {
        public Transform telephone;

        public bool parLeJoueur = true;

        [Tooltip("La position de la cartouche annoncée, de 1 à 9. " +
                 "1 = celle juste après la chambrée.")]
        public int position = 1;

        [Tooltip("Sa nature. Ignoré quand c'est l'adversaire qui regarde.")]
        public bool reelle;

        [Tooltip("Vrai quand il n'y a plus rien à révéler : l'objet est " +
                 "gaspillé et l'écran n'affiche qu'un point d'interrogation.")]
        public bool enPanne;

        public Transform mainQuiTient;
        public Vector3 poitrineAdverse;
        public Transform tete;
    }

    public static Scenario Telephoner(Telephone p)
    {
        var s = new Scenario(p.parLeJoueur ? "je consulte le téléphone"
                                           : "il consulte son téléphone");
        if (p.telephone == null || p.mainQuiTient == null) return s;

        var repos = p.telephone.position;
        var reposSens = p.telephone.rotation;
        var reposMain = p.mainQuiTient.position;

        var devant = ContreLOeil(p.parLeJoueur, p.tete, p.poitrineAdverse);

        //  ON LE TIENT PAR LE BAS, ET HAUT AU-DESSUS DE LA MAIN.
        //  Avec les cinq centimètres habituels, la mitaine couvrait la
        //  moitié basse de l'écran — le chiffre était dessiné, net, et
        //  parfaitement invisible. C'est le genre de défaut qu'aucun
        //  raisonnement ne trouve et qu'un rendu montre en une seconde.
        var dansLaMain = Vector3.up * 0.14f;

        var ecran = p.telephone.GetComponentInChildren<EcranTelephone>(true);

        Func<Geste, float, float, Geste> tenir = (geste, avant, apres) =>
            Gestes.AvecLObjet(geste, p.telephone, repos, p.mainQuiTient,
                              dansLaMain, avant, apres);

        // 1. La main va le chercher.
        s.Puis(() => Gestes.Aller(p.mainQuiTient, repos + dansLaMain, 0.55f, Courbes.Sortie));

        //  2. Il le lève et le redresse pour le lire. La prise passe de 0
        //     à 1 : le téléphone monte doucement de la table jusqu'à sa
        //     place dans la main, au lieu d'y sauter d'un coup.
        //
        //     LE SIGNE S'INVERSE POUR L'ADVERSAIRE, et c'est là que je
        //     m'étais trompé. J'avais raisonné « il nous fait face, donc
        //     son écran nous fait face aussi ». Faux : le téléphone est
        //     DEVANT son visage, entre ses yeux et la caméra. Pour qu'il
        //     le lise, l'écran doit regarder vers le fond — et nous
        //     voyons le dos de l'appareil.
        //
        //     C'est la même faute que le soda qui se penchait vers moi :
        //     oublier que l'autre est tourné dans l'autre sens.
        s.Puis(() => tenir(Gestes.Ensemble("il le lève",
                Gestes.Aller(p.mainQuiTient, devant - dansLaMain, 0.80f, Courbes.Doux),
                Gestes.Incliner(p.telephone, p.parLeJoueur ? -55f : 55f, 0.80f)),
            0f, 1f));

        //  3. IL VIBRE. C'est un appel qui arrive, pas un objet qu'on
        //     consulte, et deux dixièmes de secousse le disent mieux
        //     qu'une pose.
        //
        //     La secousse porte sur la MAIN et non sur le téléphone :
        //     l'enveloppe `tenir` réimpose sa position à chaque image,
        //     un tremblement de l'objet serait effacé aussitôt.
        s.Puis(() => tenir(Gestes.Trembler(p.mainQuiTient, 0.014f, 0.45f), 1f, 1f));

        // 4. Un temps mort.
        s.Puis(() => tenir(new Geste("il attend", 0.40f, null), 1f, 1f));

        // 5. L'écran s'allume — pour moi seulement.
        if (p.parLeJoueur && ecran != null)
        {
            s.Puis(() => tenir(new Geste("l'écran s'allume", 0.01f, t =>
            {
                if (p.enPanne) ecran.MontrerPanne();
                else ecran.Montrer(p.position, p.reelle);
            }), 1f, 1f));

            //  Il clignote et FINIT ÉTEINT, même si le geste est coupé
            //  net : une information qui reste à l'écran devient un
            //  élément du décor et s'oublie.
            s.Puis(() => tenir(Gestes.Clignoter(ecran.transform, 4, 2.00f), 1f, 1f));
        }
        else
        {
            // Chez l'adversaire, le même temps s'écoule. Une pause plus
            // courte trahirait qu'il ne s'est rien passé de mon côté.
            s.Puis(() => tenir(new Geste("il regarde son écran", 2.01f, null), 1f, 1f));
        }

        s.Puis(() => tenir(new Geste("il a vu", 0.35f, null), 1f, 1f));

        // 6. Il le lâche : il tombe hors cadre.
        s.Puis(() => Gestes.Ensemble("il le lâche",
            Gestes.Aller(p.telephone, p.telephone.position + Vector3.down * 2.4f,
                         0.70f, Courbes.Entree),
            Gestes.Aller(p.mainQuiTient, reposMain, 0.65f, Courbes.Doux)));

        // 7. Il retrouve sa place, hors cadre, écran éteint.
        s.Puis(() => Gestes.Poser(p.telephone, repos, reposSens, 0.01f));

        if (ecran != null)
            s.Puis(() => new Geste("l'écran s'éteint", 0.01f, t => ecran.Eteindre()));

        return s;
    }

    // ------------------------------------------------------------
    //  LA POTION — le bouclier
    // ------------------------------------------------------------
    //  On boit la fiole bleue, et une bulle se referme autour du
    //  buveur. C'était un écu qu'on brandissait ; c'est maintenant un
    //  état qu'on avale.
    //
    //  LE GESTE DE BOIRE EST CELUI DU SODA, aux mêmes réglages : la
    //  fiole s'incline déjà pendant la montée, elle reste basculée
    //  près de deux secondes, et l'angle change de signe selon le
    //  buveur — nos deux bouches se font face, une fiole penchée du
    //  même côté pour les deux serait tendue à l'autre au lieu d'être
    //  bue. Ces trois réglages ont coûté plusieurs essais sur le soda ;
    //  les refaire de zéro ici serait les repayer.
    //
    //  LA BULLE RESTE, comme les menottes restent aux poignets et
    //  l'embout reste allumé : c'est un état, pas un geste. Elle est
    //  accrochée au porteur, donc elle le suit — quand l'adversaire
    //  encaisse un coup et bascule, sa bulle bascule avec lui.

    public class Potion
    {
        public Transform fiole;

        public bool parLeJoueur = true;

        [Tooltip("Les mains DU BUVEUR.")]
        public Transform mainGauche;
        public Transform mainDroite;

        [Tooltip("La tête du buveur — seulement quand ce n'est pas moi.")]
        public Transform tete;
    }

    public static Scenario BoirePotion(Potion p)
    {
        var s = new Scenario(p.parLeJoueur ? "je bois la potion" : "il boit la potion");

        var main = p.mainDroite != null ? p.mainDroite : p.mainGauche;
        if (p.fiole == null || main == null) return s;

        var repos = p.fiole.position;
        var reposSens = p.fiole.rotation;
        var reposMain = main.position;

        var oeil = Camera.main;
        var o = oeil != null ? oeil.transform : null;

        Vector3 aLaBouche;
        if (p.parLeJoueur && o != null)
            aLaBouche = o.position + o.forward * 0.60f - o.up * 0.66f;
        else if (p.tete != null)
            aLaBouche = p.tete.position + new Vector3(0f, -0.16f, -0.86f);
        else
            aLaBouche = repos + Vector3.up * 0.8f;

        var dansLaMain = Vector3.up * 0.07f;
        float versLaBouche = p.parLeJoueur ? -68f : 68f;

        Func<Geste, float, float, Geste> tenir = (geste, avant, apres) =>
            Gestes.AvecLObjet(geste, p.fiole, repos, main, dansLaMain, avant, apres);

        // 1. La main va la chercher.
        s.Puis(() => Gestes.Aller(main, repos + dansLaMain, 0.55f, Courbes.Sortie));

        // 2. Elle monte à la bouche en s'inclinant déjà.
        s.Puis(() => tenir(Gestes.Ensemble("il la porte à la bouche",
                Gestes.Aller(main, aLaBouche - dansLaMain, 0.85f, Courbes.Doux),
                Gestes.Incliner(p.fiole, versLaBouche * 0.55f, 0.85f)),
            1f, 1f));

        // 3. Il boit, et il prend le temps.
        s.Puis(() => tenir(Gestes.Ensemble("il boit",
                Gestes.Basculer(p.fiole, versLaBouche * 0.45f, 1.70f, 0.50f),
                LaTeteSeLeve(p.parLeJoueur, p.tete, 1.70f)),
            1f, 1f));

        // 4. Un souffle : ça descend.
        s.Puis(() => tenir(new Geste("ça descend", 0.50f, null), 1f, 1f));

        //  5. LA BULLE SE REFERME. Elle dépasse sa taille puis revient —
        //     un bouclier qui grandit tout droit ressemble à un ballon
        //     qu'on gonfle, celui-ci CLAQUE.
        s.Puis(() => tenir(Enveloppe(p, 0.80f), 1f, 1f));

        // 6. Il lâche la fiole : elle tombe hors cadre.
        s.Puis(() => Gestes.Ensemble("il la lâche",
            Gestes.Aller(p.fiole, p.fiole.position + Vector3.down * 2.4f,
                         0.70f, Courbes.Entree),
            Gestes.Aller(main, reposMain, 0.65f, Courbes.Doux)));

        // 7. Elle retrouve sa place, hors cadre.
        s.Puis(() => Gestes.Poser(p.fiole, repos, reposSens, 0.01f));

        return s;
    }

    //  La bulle s'ouvre autour du buveur.
    //
    //  CHEZ MOI, LA CAMÉRA EST FRANCHEMENT DEDANS. J'avais d'abord posé
    //  la bulle juste devant l'objectif, en espérant en voir la
    //  courbure : la caméra s'est retrouvée pile sur sa peau, la face
    //  avant est tombée dans le plan de coupe et la face arrière a été
    //  éliminée. Résultat, aucune bulle du tout.
    //
    //  Elle m'entoure donc pour de bon, et sa matière se voit des deux
    //  côtés. C'est ce que font les vieux jeux en vue subjective : un
    //  voile bleu sur toute l'image.

    private static Geste Enveloppe(Potion p, float duree)
    {
        //  CHEZ MOI, PAS DE BULLE DU TOUT.
        //
        //  Elle m'entourait, donc je la voyais de l'intérieur : un voile
        //  bleu sur toute l'image, en permanence, qui gênait la vue
        //  pendant tout le temps où l'on est protégé. Mon bouclier se
        //  dit maintenant à l'écran — un liseré et des particules autour
        //  du cadre — et c'est la vue, pas l'animation, qui s'en charge.
        //
        //  L'adversaire, lui, garde sa bulle : la sienne ne me gêne pas,
        //  elle m'informe.
        if (p.parLeJoueur) return new Geste("mon bouclier se lève", duree, null);

        if (p.tete == null) return new Geste("le bouclier (pas de porteur)", duree, null);

        var porteur = p.tete;
        var centre = p.tete.position - Vector3.up * 0.55f;
        const float diametre = 2.9f;

        var bulle = Modeles.Bulle(porteur, true);
        if (bulle == null) return new Geste("le bouclier (impossible)", duree, null);

        return new Geste("la bulle se referme", duree, t =>
        {
            float u = Courbes.Depassement(t);

            //  On lui impose sa taille DANS LE MONDE : elle est accrochée
            //  au porteur pour le suivre, et le crâne d'en face est mis
            //  à l'échelle 1,7. Sans cette division, la bulle
            //  hériterait de son agrandissement.
            var echelle = porteur.lossyScale;
            bulle.position = centre;
            bulle.localScale = new Vector3(
                diametre * u / Mathf.Max(0.001f, echelle.x),
                diametre * u * 1.18f / Mathf.Max(0.001f, echelle.y),
                diametre * u / Mathf.Max(0.001f, echelle.z));
        });
    }

    // ------------------------------------------------------------
    //  LE SORT DÉSIGNE L'OUVREUR
    // ------------------------------------------------------------
    //  Une flèche tourne au milieu de la table et ralentit jusqu'à
    //  s'arrêter sur celui qui commence. Une seule fois par partie.
    //
    //  ELLE NE TRICHE PAS, ET C'EST TOUT LE POINT. La règle a déjà tiré
    //  l'ouvreur ; la flèche calcule son angle final pour tomber
    //  dessus. Le hasard est réel, seule la façon de l'annoncer change —
    //  et un joueur qui voit la flèche ralentir a le temps d'espérer.

    public static Scenario Sort(Transform fleche, Vector3 milieu, bool ouvreurEstMoi)
    {
        var s = new Scenario(ouvreurEstMoi ? "le sort me désigne" : "le sort le désigne");
        if (fleche == null) return s;

        //  La flèche pointe vers +Z quand elle est droite, c'est-à-dire
        //  vers l'adversaire. Vers moi, c'est un demi-tour.
        float arrivee = ouvreurEstMoi ? 180f : 0f;

        //  Cinq tours et demi avant de s'arrêter : moins, on ne croit
        //  pas au hasard ; plus, on s'impatiente.
        const float TOURS = 5.5f;
        float depart = arrivee - 360f * TOURS;

        s.Puis(() => new Geste("elle se pose", 0.01f, t =>
        {
            fleche.position = milieu;
            fleche.rotation = Quaternion.Euler(0f, depart, 0f);
        }));

        s.Puis(() => new Geste("elle tourne", 2.30f, t =>
        {
            //  Le ralentissement est TOUT le suspense. Une rotation
            //  linéaire s'arrête net et n'annonce rien ; celle-ci freine
            //  de plus en plus, et les derniers degrés se comptent.
            float u = Courbes.Sortie(t);

            //  ET ELLE SE REDRESSE EN S'ARRÊTANT. À plat, une flèche qui
            //  désigne quelqu'un pointe forcément vers la caméra ou à
            //  l'opposé : on la voit par le bout, et une flèche vue par
            //  le bout n'est plus une flèche. En piquant du nez de
            //  trente degrés, elle montre son profil et redevient
            //  lisible — c'est le geste d'une aiguille qui se pose.
            fleche.rotation = Quaternion.Euler(0f, Mathf.Lerp(depart, arrivee, u), 0f)
                              * Quaternion.Euler(30f * u, 0f, 0f);
        }));

        // Un temps sur la réponse, puis elle s'efface.
        s.Puis(() => new Geste("le verdict", 0.80f, null));
        s.Puis(() =>
        {
            //  Sa taille est relevée ici et non supposée : la vue la
            //  grossit pour qu'elle se lise, et la ramener à 1 en
            //  s'effaçant l'aurait fait sauter avant de disparaître.
            var taille = fleche.localScale;
            return new Geste("elle s'efface", 0.45f, t =>
            {
                fleche.localScale = taille * Mathf.Max(0.001f, 1f - Courbes.Doux(t));
            });
        });

        return s;
    }

    // ------------------------------------------------------------
    //  L'ARME TOMBE SUR LA TABLE
    // ------------------------------------------------------------
    //  Au début de chaque round, le fusil arrive d'en haut et rebondit
    //  une fois. Il apparaissait posé, entre deux images : le round
    //  commençait sans qu'on s'en aperçoive.

    public static Scenario LArmeTombe(Transform fusil, Vector3 repos, Quaternion sens)
    {
        var s = new Scenario("l'arme tombe sur la table");
        if (fusil == null) return s;

        var haut = repos + Vector3.up * 2.1f;

        s.Puis(() => new Geste("elle est en l'air", 0.01f, t =>
        {
            fusil.position = haut;
            fusil.rotation = sens * Quaternion.Euler(0f, 0f, -22f);
        }));

        //  La chute accélère, le rebond décroît. Deux gestes plutôt
        //  qu'une courbe savante : on lit le contact, et c'est lui qui
        //  donne le poids.
        s.Puis(() => new Geste("elle tombe", 0.42f, t =>
        {
            fusil.position = Vector3.Lerp(haut, repos, Courbes.Entree(t));
            fusil.rotation = Quaternion.Slerp(sens * Quaternion.Euler(0f, 0f, -22f),
                                              sens, Courbes.Entree(t));
        }));

        s.Puis(() => Gestes.Recul(fusil, Vector3.up, 0.16f, 0.34f));
        s.Puis(() => Gestes.Poser(fusil, repos, sens, 0.12f));

        return s;
    }

    // ------------------------------------------------------------
    //  LE COFFRE
    // ------------------------------------------------------------
    //  Il s'ouvre, un objet en sort et rejoint sa place, puis le
    //  suivant. Ils apparaissaient tous à la fois, entre deux images :
    //  on ne savait ni ce qu'on avait reçu, ni quand.

    //  Il monte de sous la table et se pose. Il apparaissait d'un coup,
    //  entre deux images : on ne voyait pas arriver le moment du butin.
    public static Scenario CoffreArrive(Transform coffre, float duree = 0.70f)
    {
        var s = new Scenario("le coffre arrive");
        if (coffre == null) return s;

        s.Puis(() =>
        {
            var arrivee = coffre.position;
            var taille = coffre.localScale;
            var depart = arrivee - Vector3.up * 1.10f;

            return new Geste("il monte", duree, t =>
            {
                float u = Courbes.Depassement(t);
                coffre.position = Vector3.Lerp(depart, arrivee, u);
                coffre.localScale = taille * Mathf.Lerp(0.55f, 1f, Courbes.Doux(t));
            });
        });

        return s;
    }

    //  IL S'OUVRE EN TROIS TEMPS, et c'est ce qui le rend satisfaisant.
    //
    //  Un couvercle qui pivote d'un seul mouvement est correct et mou.
    //  Celui-ci se ramasse d'abord — il s'enfonce et se tasse une
    //  fraction de seconde — puis claque en dépassant son angle, puis
    //  revient se poser. C'est l'anticipation, l'impulsion, le
    //  débordement : les trois temps de tout geste qui a du poids.
    public static Scenario CoffreSOuvre(Transform coffre, float duree = 0.85f)
    {
        var s = new Scenario("le coffre s'ouvre");
        var gond = coffre != null ? coffre.Find("Gond") : null;
        if (gond == null) return s;

        // 1. Il se ramasse : le couvercle appuie, la caisse s'écrase.
        s.Puis(() =>
        {
            var taille = coffre.localScale;

            return new Geste("il se ramasse", duree * 0.28f, t =>
            {
                float u = Courbes.Doux(t);

                gond.localRotation = Quaternion.Euler(-9f * u, 0f, 0f);
                coffre.localScale = new Vector3(taille.x * (1f + 0.06f * u),
                                                taille.y * (1f - 0.10f * u),
                                                taille.z * (1f + 0.06f * u));
            });
        });

        // 2. Il claque, et dépasse.
        s.Puis(() =>
        {
            var taille = coffre.localScale;

            return new Geste("il claque", duree * 0.52f, t =>
            {
                float u = Courbes.Depassement(t);

                gond.localRotation = Quaternion.Euler(Mathf.Lerp(-9f, 116f, u), 0f, 0f);
                coffre.localScale = Vector3.Lerp(taille, taille * 1.06f, Mathf.Sin(t * Mathf.PI));
            });
        });

        // 3. Le couvercle retombe sur sa vraie ouverture.
        s.Puis(() => Gestes.Tourner(gond, Quaternion.Euler(104f, 0f, 0f),
                                    duree * 0.20f, Courbes.Doux));

        return s;
    }

    //  Il frémit tant qu'on ne l'a pas ouvert : un coffre parfaitement
    //  immobile n'a pas l'air d'attendre un clic.
    public static Geste CoffreTremble(Transform coffre, Vector3 ou, float duree)
    {
        if (coffre == null) return new Geste("le coffre attend (rien)", duree, null);

        return new Geste("le coffre attend", duree, t =>
        {
            float battement = Mathf.Sin(Time.time * 3.4f);

            coffre.position = ou + Vector3.up * (battement * 0.035f);
            coffre.rotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.7f) * 3.5f, 0f);
        });
    }

    public static Scenario CoffreSeFerme(Transform coffre, float duree = 0.45f)
    {
        var s = new Scenario("le coffre se referme");
        var gond = coffre != null ? coffre.Find("Gond") : null;
        if (gond == null) return s;

        s.Puis(() => Gestes.Tourner(gond, Quaternion.identity, duree, Courbes.Entree));
        s.Puis(() =>
        {
            var taille = coffre.localScale;
            return new Geste("il disparaît", 0.35f, t =>
                coffre.localScale = taille * Mathf.Max(0.001f, 1f - Courbes.Doux(t)));
        });

        return s;
    }

    //  UN OBJET SE PRÉSENTE SUR LE COFFRE.
    //  Il en sort, monte, et RESTE là : c'est au joueur de le prendre.
    //  Il rejoignait sa place tout seul, et on ne savait pas ce qu'on
    //  venait de recevoir — le butin passait pendant qu'on regardait
    //  ailleurs.
    public static Scenario ObjetSePresente(Transform modele, Vector3 ou, float duree = 0.70f)
    {
        var s = new Scenario("un objet se présente");
        if (modele == null) return s;

        var taille = modele.localScale;
        var depart = ou - Vector3.up * 0.55f;

        s.Puis(() => new Geste("il sort du coffre", duree, t =>
        {
            float u = Courbes.Depassement(t);

            modele.position = Vector3.Lerp(depart, ou, u);
            modele.localScale = taille * Mathf.Lerp(0.25f, 1.35f, Courbes.Doux(t));
        }));

        return s;
    }

    //  ET IL TOURNE SUR LUI-MÊME EN ATTENDANT.
    //  Un objet parfaitement immobile ressemble à un décor ; celui-ci
    //  doit avoir l'air d'attendre qu'on le prenne.
    public static Geste ObjetAttend(Transform modele, Vector3 ou, float duree)
    {
        if (modele == null) return new Geste("il attend (rien)", duree, null);

        var taille = modele.localScale;

        return new Geste("il attend qu'on le prenne", duree, t =>
        {
            modele.position = ou + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.045f);
            modele.rotation = Quaternion.Euler(0f, Time.time * 55f, 0f);
            modele.localScale = taille;
        });
    }

    //  Il rejoint son emplacement quand on l'a pris.
    public static Scenario ObjetRejointSaPlace(Transform modele, Vector3 arrivee,
                                               Quaternion sens, Vector3 taille,
                                               float duree = 0.50f)
    {
        var s = new Scenario("il rejoint sa place");
        if (modele == null) return s;

        s.Puis(() =>
        {
            var depart = modele.position;
            var sensDepart = modele.rotation;
            var tailleDepart = modele.localScale;

            return new Geste("il file à sa place", duree, t =>
            {
                float u = Courbes.Entree(t);

                var plat = Vector3.Lerp(depart, arrivee, u);
                plat.y += Mathf.Sin(u * Mathf.PI) * 0.22f;

                modele.position = plat;
                modele.rotation = Quaternion.Slerp(sensDepart, sens, u);
                modele.localScale = Vector3.Lerp(tailleDepart, taille, u);
            });
        });

        s.Puis(() => new Geste("il se pose", 0.01f, t =>
        {
            modele.position = arrivee;
            modele.rotation = sens;
            modele.localScale = taille;
        }));

        return s;
    }

    // ------------------------------------------------------------
    //  LE BOUCLIER QUI ENCAISSE
    // ------------------------------------------------------------
    //  Un tir arrêté par un bouclier ne fait pas encaisser son porteur :
    //  il ne bronche pas, l'écran ne tombe pas au noir. La coque BLANCHIT
    //  d'un coup et retrouve son bleu presque aussitôt.
    //
    //  J'avais d'abord fait voler la coque en éclats. C'était joli et ça
    //  disait la mauvaise chose : un bouclier qui explose a l'air d'avoir
    //  cédé. Un éclair blanc dit qu'il a TENU.

    //  LE BOUCLIER NE PROTÈGE PAS DE SOI-MÊME.
    //
    //  Quand son porteur se tire dessus, la coque devient presque
    //  invisible : elle est là, mais elle ne compte pas. C'est une règle
    //  qu'aucun joueur ne devine — la voir s'effacer au moment où l'on
    //  retourne l'arme contre soi la dit sans un mot.

    public static Geste BouclierSEfface(Transform porteur, float duree, bool efface)
    {
        var bulle = porteur != null ? porteur.Find("Bulle") : null;
        var coque = bulle != null ? bulle.Find("Coque") : null;
        var rendu = coque != null ? coque.GetComponent<MeshRenderer>() : null;
        if (rendu == null) return new Geste("le bouclier (rien)", duree, null);

        var plein = new Color(0.35f, 0.68f, 1f, 0.15f);
        var fantome = new Color(0.35f, 0.68f, 1f, 0.03f);

        var de = efface ? plein : fantome;
        var vers = efface ? fantome : plein;

        return new Geste(efface ? "le bouclier s'efface" : "le bouclier revient",
                         duree, t => Teinte(rendu, Color.Lerp(de, vers, Courbes.Doux(t))));
    }

    public static Scenario BloquerAuBouclier(Transform porteur)
    {
        var s = new Scenario("le bouclier encaisse");
        if (porteur == null) return s;

        var bulle = porteur.Find("Bulle");
        var coque = bulle != null ? bulle.Find("Coque") : null;
        var rendu = coque != null ? coque.GetComponent<MeshRenderer>() : null;
        if (rendu == null || rendu.sharedMaterial == null) return s;

        var bleu = rendu.sharedMaterial.HasProperty("_BaseColor")
                 ? rendu.sharedMaterial.GetColor("_BaseColor")
                 : rendu.sharedMaterial.color;

        //  Le blanc est plus OPAQUE que le bleu : à la même transparence,
        //  un blanc translucide sur un décor clair ne se voit pas.
        var blanc = new Color(1f, 1f, 1f, Mathf.Min(0.92f, bleu.a * 3.2f));

        s.Puis(() => new Geste("il blanchit", 0.08f, t => Teinte(rendu, blanc)));
        s.Puis(() => new Geste("il retrouve son bleu", 0.40f,
                               t => Teinte(rendu, Color.Lerp(blanc, bleu, Courbes.Sortie(t)))));
        s.Puis(() => new Geste("il reste bleu", 0.01f, t => Teinte(rendu, bleu)));

        return s;
    }

    private static void Teinte(MeshRenderer r, Color c)
    {
        var m = r.sharedMaterial;
        if (m == null) return;

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    // ------------------------------------------------------------
    //  L'HYPERCHARGE
    // ------------------------------------------------------------
    //  ON CHARGE PAR LE CANON. Une main dresse le fusil, l'autre laisse
    //  tomber la pile dans la bouche : elle disparaît dedans, l'arme
    //  encaisse la charge, l'embout s'allume, et le fusil est reposé.
    //
    //  Ma première version collait la pile contre le boîtier. C'était
    //  lisible et ce n'était pas le geste : on ne branche pas une arme,
    //  on la charge.
    //
    //  L'EMBOUT RESTE ALLUMÉ À LA FIN, comme les menottes restent aux
    //  poignets. C'est un ÉTAT et non un geste, et ce qu'une animation
    //  installe pour durer ne se défait pas en sortant. C'est
    //  Disposition.Appliquer qui l'éteindra, avec le reste.
    //
    //  ET TOUT LE MONDE LE VOIT, des deux côtés de la table. Contrairement
    //  à la loupe et au téléphone, l'hypercharge n'est un secret pour
    //  personne : ce qui change, c'est l'ARME, pas ce que l'un des deux
    //  sait. Cacher la version adverse serait ici un contresens.

    public class Hypercharge
    {
        public Transform pile;
        public Transform fusil;

        public bool parLeJoueur = true;

        [Tooltip("La main qui manipule la pile.")]
        public Transform mainQuiTient;

        [Tooltip("L'AUTRE main : celle qui dresse le fusil et le tient " +
                 "par le poignet pendant qu'on le charge.")]
        public Transform mainQuiPorte;

        public Vector3 poitrineAdverse;
    }

    public static Scenario Hypercharger(Hypercharge h)
    {
        var s = new Scenario(h.parLeJoueur ? "j'hypercharge l'arme" : "il hypercharge l'arme");
        if (h.pile == null || h.mainQuiTient == null || h.fusil == null) return s;

        var repos = h.pile.position;
        var reposSens = h.pile.rotation;
        var reposTaille = h.pile.localScale;
        var reposMain = h.mainQuiTient.position;
        var reposPorte = h.mainQuiPorte != null ? h.mainQuiPorte.position : Vector3.zero;

        var reposFusil = h.fusil.position;
        var reposSensFusil = h.fusil.rotation;

        var dansLaMain = Vector3.up * 0.06f;

        //  L'ARME DEBOUT, CANON VERS LE HAUT.
        //  Le quart de tour en Z annule celui que le modèle porte en lui
        //  — c'est la même construction que pour épauler. Et le second
        //  vecteur doit être HORIZONTAL : LookRotation(haut, haut) est
        //  dégénéré et rend une rotation invalide.
        var oeil = Camera.main;
        var avantPlat = oeil != null
            ? Vector3.ProjectOnPlane(oeil.transform.forward, Vector3.up).normalized
            : Vector3.forward;

        var debout = Quaternion.LookRotation(Vector3.up, avantPlat)
                     * Quaternion.Euler(0f, 0f, -90f);

        //  OÙ LA POIGNÉE SE TROUVE : CONTRE LE VENTRE, arme dressée
        //  devant soi.
        //
        //  Chez moi, mon ventre est sous le bord de l'image : la poignée
        //  est donc calée bas et près de l'objectif, la crosse sortant
        //  du cadre par le bas — c'est ce qui donne l'impression de la
        //  tenir contre soi — mais la bouche du canon reste dans le
        //  champ, puisque c'est là que la pile entre.
        //
        //  Chez lui, c'est simple : contre son buste, où tout se voit.
        Vector3 prise;
        if (h.parLeJoueur && oeil != null)
        {
            prise = oeil.transform.position + avantPlat * 1.55f - Vector3.up * 2.55f;
        }
        else
        {
            prise = h.poitrineAdverse + new Vector3(0.12f, -0.18f, -0.60f);
        }

        //  L'ANCRE SE DÉDUIT DE LA POIGNÉE, et non l'inverse. Posé par sa
        //  position d'ancre, le fusil pivoterait autour de son milieu et
        //  la poignée finirait ailleurs qu'où la main la tient.
        var poignet = Gestes.Trouver(h.fusil, "Poignet");
        var ecart = poignet != null
            ? Quaternion.Inverse(reposSensFusil) * (poignet.position - reposFusil)
            : Vector3.zero;
        var ancreDebout = prise - debout * ecart;

        Func<Geste, float, float, Geste> tenirPile = (geste, avant, apres) =>
            Gestes.AvecLObjet(geste, h.pile, repos, h.mainQuiTient, dansLaMain, avant, apres);

        //  UNE SEULE MAIN SUR L'ARME. AvecLesMains ne teste jamais la
        //  nullité des mains : passer null pour celle de l'avant-bois
        //  laisse le poignet tenu, et rien d'autre. C'est exactement ce
        //  qu'il faut ici, l'autre main étant occupée.
        Func<Geste, float, float, Geste> porter = (geste, avant, apres) =>
            Gestes.AvecLesMains(geste, h.fusil, null, Vector3.zero,
                                h.mainQuiPorte, reposPorte, avant, apres);

        // 1. Une main va chercher la pile.
        s.Puis(() => Gestes.Aller(h.mainQuiTient, repos + dansLaMain, 0.55f, Courbes.Sortie));

        // 2. L'autre prend le fusil et le dresse, canon vers le haut.
        s.Puis(() => tenirPile(porter(
            Gestes.Poser(h.fusil, ancreDebout, debout, 0.80f, Courbes.Sortie), 0f, 1f),
            1f, 1f));

        //  3. La pile monte devant la bouche, DANS L'AXE DU CANON et non
        //     à la verticale : l'arme penche, une approche par le haut la
        //     ferait arriver de biais. Le point est relevé sur le FUSIL —
        //     l'arme vient d'être déplacée, une position fixe la
        //     manquerait.
        //
        //     Et elle SE PRÉSENTE culot en avant. Posée à plat sur la
        //     table, elle arrivait vue par le bout et ressemblait à une
        //     pièce de monnaie qu'on aurait mise dans une fente.
        s.Puis(() =>
        {
            var axe = AxeDuCanon(h.fusil);
            return tenirPile(porter(Gestes.Ensemble("il la présente au canon",
                Gestes.Aller(h.mainQuiTient, Bouche(h.fusil) + axe * 0.22f - dansLaMain,
                             0.70f, Courbes.Doux),
                Gestes.Tourner(h.pile, Quaternion.LookRotation(-axe, avantPlat), 0.70f)),
                1f, 1f), 1f, 1f);
        });

        // 4. Un temps d'arrêt : ce qui suit est une décision.
        s.Puis(() => tenirPile(porter(new Geste("il vise le canon", 0.35f, null), 1f, 1f),
                               1f, 1f));

        //  5. ELLE TOMBE DANS LE CANON, et la main se retire pendant ce
        //     temps. Laissée en place, la mitaine flottait au-dessus de
        //     la bouche et masquait précisément ce qu'on venait montrer.
        s.Puis(() => porter(Gestes.Ensemble("elle tombe dans le canon",
            Chute(h.pile, h.fusil, 0.55f),
            Gestes.Aller(h.mainQuiTient, reposMain, 0.55f, Courbes.Doux)), 1f, 1f));

        //  6. L'arme encaisse la charge et son embout s'allume. Les deux
        //     au même instant, sinon on perd le lien de cause à effet.
        s.Puis(() => porter(Gestes.Ensemble("la charge",
            Gestes.Recul(h.fusil, Vector3.down, 0.055f, 0.60f, 0.20f),
            Gestes.Charger(h.fusil, 0f, 1f, 0.60f)), 1f, 1f));

        // 7. Il repose le fusil, et les mains reviennent.
        s.Puis(() => Gestes.Ensemble("il repose l'arme",
            porter(Gestes.Poser(h.fusil, reposFusil, reposSensFusil, 0.70f, Courbes.Doux),
                   1f, 0f),
            Gestes.Aller(h.mainQuiTient, reposMain, 0.65f, Courbes.Doux)));

        //  8. La pile retrouve sa place ET SA TAILLE. La chute l'a réduite
        //     à rien ; sans cette ligne elle resterait invisible sur la
        //     table jusqu'à la prochaine remise à zéro.
        s.Puis(() => new Geste("la pile est rangée", 0.01f, t =>
        {
            h.pile.position = repos;
            h.pile.rotation = reposSens;
            h.pile.localScale = reposTaille;
        }));

        return s;
    }

    // La bouche du canon, dans le monde.
    private static Vector3 Bouche(Transform fusil)
    {
        var embout = Gestes.Trouver(fusil, "Embout");
        return embout != null ? embout.position : fusil.position + Vector3.up;
    }

    //  L'axe du canon, du boîtier vers la bouche. Mesuré sur DEUX pièces
    //  réelles plutôt que déduit de l'orientation de l'ancre : le modèle
    //  porte un quart de tour interne, et raisonner dessus est le plus
    //  sûr moyen de se tromper de sens.
    private static Vector3 AxeDuCanon(Transform fusil)
    {
        var boitier = Gestes.Trouver(fusil, "Boitier");
        var embout = Gestes.Trouver(fusil, "Embout");
        if (boitier == null || embout == null) return Vector3.up;

        return (embout.position - boitier.position).normalized;
    }

    //  LA PILE TOMBE DANS LE CANON.
    //  Elle descend en ACCÉLÉRANT — c'est une chute, pas une pose — et
    //  se réduit à rien sur le dernier tiers. Ce rétrécissement n'est
    //  pas un effet : la pile est plus large que l'âme du canon, la
    //  faire seulement descendre la laisserait dépasser sur les côtés.
    //
    //  RÉTRÉCIR PLUTÔT QU'ÉTEINDRE. Appliquer() remet la taille des
    //  modèles à chaque remise à zéro, alors que rien ne garantit qu'un
    //  objet désactivé soit rallumé. C'est le même raisonnement que pour
    //  les objets qu'on lâche hors cadre au lieu de les effacer.

    private static Geste Chute(Transform pile, Transform fusil, float duree)
    {
        var depart = pile.position;
        var taille = pile.localScale;
        var fin = Bouche(fusil) - AxeDuCanon(fusil) * 0.22f;

        return new Geste("la pile tombe dans le canon", duree, t =>
        {
            float u = Courbes.Entree(t);
            pile.position = Vector3.Lerp(depart, fin, u);

            float avale = Mathf.InverseLerp(0.66f, 1f, u);
            pile.localScale = taille * Mathf.Max(0.001f, 1f - avale);
        });
    }

    // ------------------------------------------------------------
    //  ON LÈVE LA TÊTE POUR BOIRE
    // ------------------------------------------------------------
    //  Un buveur ne garde pas le menton droit : il bascule la tête en
    //  arrière et le récipient suit. Sans ça, la canette montait toute
    //  seule vers un visage immobile — elle avait l'air de flotter
    //  devant lui plutôt que d'être bue.
    //
    //  CHEZ MOI, C'EST LA CAMÉRA QUI SE LÈVE, puisque je n'ai pas de
    //  tête. C'est exactement le même mouvement vu de l'intérieur, et
    //  c'est la seule fois du jeu où la caméra bouge.
    //
    //  Basculer et non Incliner : le mouvement doit REVENIR. Une tête
    //  laissée en arrière resterait à regarder le plafond pour tout le
    //  reste de la partie.

    private static Geste LaTeteSeLeve(bool parLeJoueur, Transform tete, float duree)
    {
        //  SEUL LE JOUEUR POV LÈVE LA TÊTE, et c'est la caméra qui le
        //  fait, puisqu'il n'a pas de corps. C'est la seule fois du jeu
        //  où elle bouge, et de l'intérieur c'est exactement le geste de
        //  quelqu'un qui boit.
        //
        //  L'ADVERSAIRE, LUI, NE BOUGE PLUS. Je lui faisais basculer la
        //  tête en arrière : plus juste anatomiquement, plus lisible
        //  sans. Vu de face et de loin, un crâne qui pivote ressemble à
        //  une glissade, et la canette qui le suit à un raté de
        //  synchronisation. Il boit sans bouger, et le geste se lit.
        if (!parLeJoueur) return new Geste("il boit", duree, null);

        var oeil = Camera.main;
        if (oeil == null) return new Geste("la tête (rien)", duree, null);

        return Gestes.Basculer(oeil.transform, -11f, duree, 0.45f);
    }

    // ------------------------------------------------------------
    //  OÙ L'ON PRÉSENTE UN OBJET QU'ON MANIPULE
    // ------------------------------------------------------------
    //  Chez moi, en bas du cadre et près de l'objectif : je n'ai pas
    //  de corps, c'est la seule façon de dire « je le tiens ».
    //  Chez lui, devant sa poitrine, où on le voit de l'extérieur.

    private static Vector3 DevantSoi(bool parLeJoueur, Vector3 poitrineAdverse)
    {
        if (!parLeJoueur) return poitrineAdverse + new Vector3(0.18f, 0.26f, -0.72f);

        var oeil = Camera.main;
        if (oeil == null) return poitrineAdverse;

        var o = oeil.transform;
        var avant = Vector3.ProjectOnPlane(o.forward, Vector3.up).normalized;
        return o.position + avant * 1.45f - Vector3.up * 1.42f;
    }

    // ------------------------------------------------------------
    //  OÙ L'ON PORTE UNE LOUPE
    // ------------------------------------------------------------
    //  Une loupe ne se tient pas comme une canette : elle se colle à
    //  l'œil. Devant sa poitrine, on voyait un homme tenir un disque
    //  au niveau du ventre — le geste ne racontait rien.
    //
    //  Mesuré sur SA TÊTE plutôt qu'écrit en dur : le rayon du crâne
    //  suit son échelle, donc « dix centimètres devant l'œil » reste
    //  dix centimètres le jour où je changerai sa taille.
    //
    //  Décalée sur le côté, sinon elle se plante au milieu du front.
    //  Il nous fait face, donc son devant est vers -Z.

    private static Vector3 ContreLOeil(bool parLeJoueur, Transform tete,
                                       Vector3 poitrineAdverse)
    {
        if (parLeJoueur || tete == null)
            return DevantSoi(parLeJoueur, poitrineAdverse);

        float rayon = tete.lossyScale.x * 0.5f;
        //  ABAISSÉE DE SEIZE CENTIMÈTRES. Elle passait au-dessus de son
        //  œil, et pour une raison qui ne se devine pas : `AvecLObjet`
        //  place l'ORIGINE de l'objet, or la loupe a son origine au bout
        //  du manche et sa lentille bien plus haut. Viser l'œil avec le
        //  point d'accroche revient à mettre le verre au-dessus du front.
        return tete.position + new Vector3(0.14f, -0.16f, -(rayon + 0.10f));
    }

    // ------------------------------------------------------------
    //  LES MENOTTES
    // ------------------------------------------------------------
    //  Elles traversent la table toutes seules et se plantent devant
    //  leur victime, qui vient y poser ses mains. Personne ne les
    //  attache : ce sont des poignées invisibles.
    //
    //  POURQUOI ELLES LÉVITENT, ET POURQUOI C'EST ASSUMÉ
    //  Nos personnages n'ont pas de bras. Un objet qui se déplace seul
    //  jure avec le reste du jeu, où tout passe par les mains — mais
    //  c'est la seule solution propre, et le jeu a déjà ce langage :
    //  le fusil lévite aussi quand il vise son porteur.
    //
    //  La règle est cohérente : CE QUI T'ARRIVE bouge tout seul, CE QUE
    //  TU DÉCIDES passe par tes mains.
    //
    //  D'où la mise en scène : un temps d'arrêt, puis un claquement
    //  sec. Une pause avant le geste le rend intentionnel ; sans elle,
    //  ça ressemble à une animation qui manque.

    public class Menottes
    {
        public Transform menottes;

        [Tooltip("Vrai si c'est le joueur qu'on menotte.")]
        public bool surLeJoueur;

        [Tooltip("Les mains de CELUI QU'ON MENOTTE.")]
        public Transform mainGauche;
        public Transform mainDroite;

        [Tooltip("La poitrine de l'adversaire — quand c'est lui la victime.")]
        public Vector3 poitrineAdverse;
    }

    public static Scenario Menotter(Menottes m)
    {
        var s = new Scenario(m.surLeJoueur ? "on me menotte" : "il est menotté");
        if (m.menottes == null) return s;

        var repos = m.menottes.position;
        var reposSens = m.menottes.rotation;
        var reposG = m.mainGauche != null ? m.mainGauche.position : Vector3.zero;
        var reposD = m.mainDroite != null ? m.mainDroite.position : Vector3.zero;

        var suspendues = OuFlottentLesMenottes(m);

        //  COMME AUTOUR DE DEUX POIGNETS INVISIBLES : les deux bracelets
        //  côte à côte à l'horizontale, leurs anneaux tournés vers le
        //  joueur, la chaîne tendue entre eux.
        //
        //  Je les avais dressées à la verticale, l'une au-dessus de
        //  l'autre : ça ne ressemblait à rien qu'on puisse enfiler.
        //
        //  Le modèle a ses anneaux séparés le long de Z, axes vers le
        //  haut. Cette rotation amène la séparation sur X et les axes
        //  sur Z — c'est exactement la pose de deux mains attachées.
        var deFace = Quaternion.Euler(0f, 90f, 90f);

        // 1. Un temps d'arrêt AVANT de partir. C'est lui qui rend le
        //    déplacement intentionnel plutôt que mécanique.
        s.Attendre(0.35f);

        // 2. Elles traversent, très vite, et s'arrêtent net.
        s.Puis(() => Gestes.Poser(m.menottes, suspendues, deFace, 0.26f, Courbes.Entree));

        // 3. Un battement : elles flottent, personne n'a encore bougé.
        s.Attendre(0.45f);

        // 4. Les mains viennent s'y placer, comme aimantées. Elles ne
        //    sont pas attachées : elles se rendent.
        s.Puis(() => Gestes.Ensemble("il tend les mains",
            Gestes.Aller(m.mainGauche, suspendues + Cote(m, -1f), 0.55f, Courbes.Sortie),
            Gestes.Aller(m.mainDroite, suspendues + Cote(m, 1f), 0.55f, Courbes.Sortie)));

        return s;
    }

    //  LA LIBÉRATION. Les menottes lâchent et tombent hors cadre, les
    //  mains reprennent leur place. Rien de spectaculaire : c'est un
    //  soulagement, pas un événement.
    public static Scenario Liberer(Menottes m, Vector3 mainGaucheRepos, Vector3 mainDroiteRepos)
    {
        var s = new Scenario(m.surLeJoueur ? "on me libère" : "il est libéré");
        if (m.menottes == null) return s;

        s.Puis(() => Gestes.Ensemble("elles lâchent",
            Gestes.Aller(m.menottes, m.menottes.position + Vector3.down * 2.4f,
                         0.55f, Courbes.Entree),
            Gestes.Aller(m.mainGauche, mainGaucheRepos, 0.65f, Courbes.Doux),
            Gestes.Aller(m.mainDroite, mainDroiteRepos, 0.65f, Courbes.Doux)));

        return s;
    }

    // Où les menottes s'immobilisent : devant la poitrine de la victime.
    private static Vector3 OuFlottentLesMenottes(Menottes m)
    {
        if (!m.surLeJoueur)
            return m.poitrineAdverse + new Vector3(0f, 0.12f, -0.62f);

        // Chez moi, devant la caméra : je n'ai pas de poitrine, mais
        // mes mains sont sur la table et c'est là que ça se passe.
        var oeil = Camera.main;
        if (oeil == null) return m.menottes.position + Vector3.up * 0.5f;

        //  POSÉES JUSTE AU-DESSUS DE MES MAINS, dont la place a été
        //  MESURÉE et non devinée : elles sont à 1,91 devant l'objectif
        //  et 3,17 en dessous. Les menottes flottaient à 2,30 devant et
        //  1,72 en dessous — trop loin ET un mètre trop haut. Elles
        //  planaient au milieu de la table : on menottait le plateau.
        var o = oeil.transform;
        var avant = Vector3.ProjectOnPlane(o.forward, Vector3.up).normalized;
        return o.position + avant * 1.86f - Vector3.up * 2.84f;
    }

    // De quel côté chaque main se place, de part et d'autre des anneaux.
    private static Vector3 Cote(Menottes m, float signe)
    {
        return new Vector3(signe * 0.30f, -0.06f, 0f);
    }

    // ------------------------------------------------------------
    //  ENCAISSER LE COUP — côté adversaire
    // ------------------------------------------------------------
    //  Deux réactions, et la différence entre les deux doit être
    //  immédiate : une cartouche ordinaire fait broncher, une
    //  hypercharge met par terre.
    //
    //  LA CHUTE NE SE VOIT PAS, ET C'EST VOULU.
    //  Il bascule en arrière et DISPARAÎT sous la ligne de la table.
    //  On ne le voit ni tomber ni gésir : on voit le vide, puis on le
    //  voit se redresser d'un coup. C'est plus brutal que de regarder
    //  un torse pivoter — et ça évite de découvrir que notre mannequin
    //  n'a pas de bas : le buste est coupé net sous le plateau, comme
    //  la chaise.
    //
    //  La chaise part avec lui, collée à son dos. C'est du langage de
    //  dessin animé, ça se lit sans explication.

    public class Encaisse
    {
        public Transform tete;
        public Transform buste;
        public Transform chaise;
        public Transform mainGauche;
        public Transform mainDroite;

        [Tooltip("Vrai si le coup était hyperchargé : il tombe au lieu de broncher.")]
        public bool hypercharge;

        [Tooltip("De combien il faut descendre pour passer sous la ligne de table.")]
        public float profondeurDeChute = 2.75f;
    }

    public static Scenario Encaisser(Encaisse e)
    {
        var s = new Scenario(e.hypercharge ? "il encaisse une hypercharge"
                                           : "il encaisse un coup");

        // Vers le fond et vers le bas : le coup vient de face.
        var choc = new Vector3(0f, -0.30f, 1f).normalized;

        if (!e.hypercharge)
        {
            //  Tout part ENSEMBLE. Enchaînés, ces trois reculs
            //  donneraient une chorégraphie ; simultanés, ils donnent
            //  un choc.
            //
            //  La tête recule plus que le buste, et les mains plus que
            //  la tête : c'est ce qui fait une secousse plutôt qu'un
            //  bloc qui glisse.
            //
            //  IL FALLAIT EXAGÉRER BEAUCOUP PLUS QUE PRÉVU. J'ai doublé
            //  les amplitudes une première fois sans que ça se voie
            //  davantage. La raison n'était pas la taille du mouvement
            //  mais sa NATURE : un recul en ligne droite se lit comme un
            //  glissement, pas comme un choc.
            //
            //  Ce qui manquait, c'est la BASCULE — la tête qui plonge
            //  d'un coup et se relève. Avec elle, et deux yeux pour la
            //  suivre, l'encaissement devient évident.
            //  ET IL RESTE EN ARRIÈRE UN INSTANT. Le geste était juste,
            //  mais il allait et revenait d'un trait : trop rapide pour
            //  qu'on ait le temps de le lire. Un tiers du temps passé
            //  IMMOBILE au point le plus reculé, et le coup se voit —
            //  c'est le silence après le choc, pas le choc, qui le rend
            //  perceptible.
            s.Puis(() => Gestes.Ensemble("secousse",
                Gestes.Recul(e.tete, choc, 1.05f, 0.62f, 0.35f),
                Gestes.Basculer(e.tete, 34f, 0.62f, 0.35f),
                Gestes.Recul(e.buste, choc, 0.42f, 0.62f, 0.35f),
                Gestes.Recul(e.mainGauche, choc, 0.60f, 0.55f, 0.30f),
                Gestes.Recul(e.mainDroite, choc, 0.60f, 0.55f, 0.30f)));
            return s;
        }

        // --- L'hypercharge ---
        var chute = new Vector3(0f, -e.profondeurDeChute, 0.55f);
        var glisse = new Vector3(0f, 0f, 0.45f);

        //  1. LE SURSAUT. Avant de partir en arrière, il ENCAISSE :
        //  un coup sec, brutal, sans aucun temps d'arrêt. Sans lui, il
        //  se laissait tomber — on ne comprenait pas qu'il avait pris
        //  quelque chose, seulement qu'il basculait.
        s.Puis(() => Gestes.Ensemble("sursaut",
            Gestes.Recul(e.tete, choc, 0.85f, 0.16f),
            Gestes.Basculer(e.tete, 42f, 0.16f),
            Gestes.Recul(e.buste, choc, 0.38f, 0.16f)));

        //  2. La chute, dans la foulée.
        s.Puis(() => Gestes.Ensemble("il bascule",
            Deplacer(e.tete, chute, 0.26f, Courbes.Entree),
            Deplacer(e.buste, chute, 0.26f, Courbes.Entree),
            Deplacer(e.chaise, chute, 0.26f, Courbes.Entree),
            // Les mains restent sur la table : elles glissent seulement
            // vers lui. Les faire tomber aussi les enverrait à travers
            // le plateau.
            Deplacer(e.mainGauche, glisse, 0.22f, Courbes.Entree),
            Deplacer(e.mainDroite, glisse, 0.22f, Courbes.Entree)));

        //  3. Une seconde de vide. C'est elle qui fait le poids du coup.
        s.Attendre(1.0f);

        //  4. IL SE RELÈVE PÉNIBLEMENT, en trois fois, avec deux
        //  hésitations. D'un seul mouvement, il se relevait comme un
        //  ressort — ce qui annulait tout le poids qu'on venait de lui
        //  donner. Trois poussées entrecoupées de deux temps morts, et
        //  ça coûte à nouveau quelque chose de se remettre debout.
        //
        //  La dernière porte le dépassement : c'est le sursaut d'un
        //  corps qui retrouve son aplomb d'un coup.
        Releve(s, e, chute, glisse, 0.50f, 0.26f, Courbes.Sortie);
        s.Attendre(0.20f);
        Releve(s, e, chute, glisse, 0.22f, 0.20f, Courbes.Sortie);
        s.Attendre(0.14f);
        Releve(s, e, chute, glisse, 0.28f, 0.28f, Courbes.Depassement);

        return s;
    }

    // Une poussée du relèvement : une fraction du chemin du retour,
    // pour tout le personnage à la fois.
    private static void Releve(Scenario s, Encaisse e, Vector3 chute, Vector3 glisse,
                               float part, float duree, Func<float, float> courbe)
    {
        s.Puis(() => Gestes.Ensemble("il se relève",
            Deplacer(e.tete, -chute * part, duree, courbe),
            Deplacer(e.buste, -chute * part, duree, courbe),
            Deplacer(e.chaise, -chute * part, duree, courbe),
            Deplacer(e.mainGauche, -glisse * part, duree, courbe),
            Deplacer(e.mainDroite, -glisse * part, duree, courbe)));
    }

    // Un déplacement RELATIF : « de tant, à partir d'où tu es ». Les
    // positions absolues obligeraient chaque appelant à connaître la
    // place au repos de chaque morceau du mannequin.
    private static Geste Deplacer(Transform quoi, Vector3 de, float duree,
                                  Func<float, float> courbe)
    {
        if (quoi == null) return new Geste("rien", duree, null);
        return Gestes.Aller(quoi, quoi.position + de, duree, courbe);
    }

    // Le demi-tour entre deux tours. Le canon désigne toujours celui
    // qui ne joue pas : c'est un indicateur de tour qui ne coûte
    // aucune interface.
    //
    //  ATTENTION : une cartouche vide sur soi-même fait REJOUER. Dans
    //  ce cas le fusil ne pivote pas, puisque le tour ne change pas.
    //  C'est la seule exception, et c'est là qu'un bug se cachera.
    public static Scenario ChangerDeMain(Transform fusil, float duree = 0.45f)
    {
        var s = new Scenario("le fusil change de main");
        s.Puis(() => Gestes.Tourner(fusil,
                     fusil.rotation * Quaternion.Euler(0f, 180f, 0f),
                     duree, Courbes.Doux));
        return s;
    }
}
