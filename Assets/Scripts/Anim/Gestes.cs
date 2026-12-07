// ============================================================
//  LE VOCABULAIRE DES GESTES
// ------------------------------------------------------------
//  Six mouvements de base, et toutes les animations du jeu se
//  composent avec.
//
//  En relisant le plan d'animations, presque tout est fait des mêmes
//  choses : prendre le fusil, le poser, donner un coup de pompe,
//  prendre un objet, le lâcher, le porter au visage. Le soda par
//  exemple, c'est : prendre l'objet, porter au visage, lâcher,
//  prendre le fusil, coup de pompe, poser le fusil.
//
//  Écrits une fois, chaque objet devient une recette de trois
//  lignes. Et le jour où on change la façon de saisir le fusil, on
//  la change à un seul endroit.
//
//  CHAQUE FABRIQUE LIT LA POSITION DE DÉPART AU MOMENT OÙ ON
//  L'APPELLE. C'est pour ça que Scenario garde des recettes et non
//  des gestes : construits d'avance, ils partiraient tous de la
//  position d'origine et les objets sauteraient.
// ============================================================

using System;
using UnityEngine;

public static class Gestes
{
    // ------------------------------------------------------------
    //  Les briques
    // ------------------------------------------------------------

    public static Geste Aller(Transform quoi, Vector3 versOu, float duree,
                              Func<float, float> courbe = null)
    {
        if (quoi == null) return new Geste("aller (rien)", duree, null);

        var depart = quoi.position;
        var c = courbe ?? Courbes.Doux;

        return new Geste("aller", duree, t =>
        {
            if (quoi != null) quoi.position = Vector3.LerpUnclamped(depart, versOu, c(t));
        });
    }

    public static Geste Tourner(Transform quoi, Quaternion versQuoi, float duree,
                                Func<float, float> courbe = null)
    {
        if (quoi == null) return new Geste("tourner (rien)", duree, null);

        var depart = quoi.rotation;
        var c = courbe ?? Courbes.Doux;

        return new Geste("tourner", duree, t =>
        {
            if (quoi != null) quoi.rotation = Quaternion.SlerpUnclamped(depart, versQuoi, c(t));
        });
    }

    // Déplacer et tourner ensemble. C'est presque toujours ce qu'on
    // veut : un objet qui se déplace sans s'orienter a l'air tiré par
    // une ficelle.
    public static Geste Poser(Transform quoi, Vector3 versOu, Quaternion versQuoi,
                              float duree, Func<float, float> courbe = null)
    {
        if (quoi == null) return new Geste("poser (rien)", duree, null);

        var departP = quoi.position;
        var departR = quoi.rotation;
        var c = courbe ?? Courbes.Doux;

        return new Geste("poser", duree, t =>
        {
            if (quoi == null) return;
            float u = c(t);
            quoi.position = Vector3.LerpUnclamped(departP, versOu, u);
            quoi.rotation = Quaternion.SlerpUnclamped(departR, versQuoi, u);
        });
    }

    // ------------------------------------------------------------
    //  PLUSIEURS GESTES EN MÊME TEMPS
    // ------------------------------------------------------------
    //  Le scénario joue les gestes l'un APRÈS l'autre. Mais un corps
    //  qui encaisse un coup ne recule pas la tête, puis le buste, puis
    //  les mains : tout part ensemble. Enchaînés, ces trois mouvements
    //  donneraient une chorégraphie, pas un choc.
    //
    //  Chacun garde sa propre durée : le total est celle du plus long,
    //  et les plus courts se figent une fois finis.

    public static Geste Ensemble(string nom, params Geste[] gestes)
    {
        float duree = 0.0001f;
        foreach (var g in gestes)
            if (g != null) duree = Mathf.Max(duree, g.duree);

        float totale = duree;

        return new Geste(nom, totale, t =>
        {
            foreach (var g in gestes)
            {
                if (g == null) continue;
                g.A(Mathf.Clamp01(t * totale / g.duree));
            }
        });
    }

    // ------------------------------------------------------------
    //  Le coup de pompe
    // ------------------------------------------------------------
    //  Le geste qui donne son nom au fusil, et le plus reconnaissable
    //  de l'arme. Un aller-retour sec : on tire vers soi, on repousse.
    //
    //  La course n'est pas écrite ici mais sur l'avant-bois lui-même
    //  (voir PompeCoulissante) — là où la longueur du fusil est connue.

    public static Geste CoupDePompe(Transform fusil, float duree = 0.35f)
    {
        var pompe = fusil == null ? null : fusil.GetComponentInChildren<PompeCoulissante>();
        if (pompe == null) return new Geste("coup de pompe (absente)", duree, null);

        return new Geste("coup de pompe", duree,
            t => pompe.Reculer(Courbes.AllerRetour(t)));
    }

    // ------------------------------------------------------------
    //  Le recul du tir
    // ------------------------------------------------------------
    //  Part d'un coup et revient plus lentement. L'inverse — monter
    //  doucement puis revenir sec — donnerait l'impression que l'arme
    //  est tirée en arrière plutôt que repoussée par la détonation.

    //  « maintien » : la part du temps passée IMMOBILE au point le plus
    //  reculé. À zéro, le mouvement repart aussitôt — c'est ce qu'il
    //  faut pour le recul d'une arme, qui claque. Pour un corps qui
    //  encaisse, il faut au contraire suspendre l'instant : sans cette
    //  pause, la secousse était juste trop rapide pour se voir.

    public static Geste Recul(Transform quoi, Vector3 direction, float distance,
                              float duree = 0.28f, float maintien = 0f)
    {
        if (quoi == null) return new Geste("recul (rien)", duree, null);

        var depart = quoi.position;
        var loin = depart + direction.normalized * distance;

        const float ALLER = 0.30f;
        float pause = Mathf.Clamp(maintien, 0f, 0.6f);
        float retour = 1f - ALLER - pause;

        return new Geste("recul", duree, t =>
        {
            if (quoi == null) return;

            float u = t < ALLER ? Courbes.Entree(t / ALLER)
                    : t < ALLER + pause ? 1f
                    : 1f - Courbes.Sortie((t - ALLER - pause) / retour);

            quoi.position = Vector3.LerpUnclamped(depart, loin, u);
        });
    }

    // ------------------------------------------------------------
    //  LES MAINS QUI TIENNENT L'ARME
    // ------------------------------------------------------------
    //  Ce n'est pas un geste de plus : c'est un geste qui s'ENROULE
    //  autour d'un autre. Il joue le mouvement du fusil, puis replace
    //  les mains dessus, à chaque instant.
    //
    //  POURQUOI PAS SIMPLEMENT LES ACCROCHER AU FUSIL
    //  Accrocher une main à l'arme la ferait suivre toute seule, c'est
    //  vrai — mais ça change la hiérarchie de la scène. Il faudrait la
    //  décrocher à la fin, penser à le faire même si l'animation est
    //  interrompue, et remettre les choses en ordre avant chaque
    //  photographie. Une seule sortie oubliée et la main reste collée
    //  au fusil pour le reste de la partie.
    //
    //  Ici rien n'est modifié durablement : à chaque instant on
    //  RECALCULE où sont les mains. Il n'y a aucun état à défaire, donc
    //  rien à oublier.
    //
    //  prise0 et prise1 : à quel point les mains tiennent l'arme au
    //  début et à la fin du geste. 0 = à leur place sur la table,
    //  1 = sur l'arme. C'est ce qui les fait venir, rester, puis
    //  repartir, sans écrire trois gestes différents.

    public static Geste AvecLesMains(Geste dessous, Transform fusil,
                                     Transform mainGauche, Vector3 reposGauche,
                                     Transform mainDroite, Vector3 reposDroite,
                                     float prise0, float prise1)
    {
        if (fusil == null) return dessous;

        // Les deux points de préhension d'un fusil à pompe : l'avant-bois
        // pour la main libre, le poignet de crosse pour celle qui tient
        // la détente. On les retrouve dans le modèle plutôt que de les
        // écrire — ils suivront si je change les proportions de l'arme.
        var avantBois = Trouver(fusil, "Pompe");
        var poignet = Trouver(fusil, "Poignet");
        if (avantBois == null || poignet == null) return dessous;

        //  LA MAIN SE CENTRE SUR L'AXE DE L'ARME, elle ne se pose pas
        //  dessous. Décalée vers le bas, elle passait DERRIÈRE le canon
        //  et se lisait comme un objet posé au fond, pas comme un poing
        //  refermé. Centrée, le canon la traverse : une moitié devant,
        //  une moitié derrière, et la prise se lit.
        //
        //  Juste ce qu'il faut de décalage pour que la paume soit du bon
        //  côté du bois.
        const float SOUS_LARME = 0.025f;

        return new Geste(dessous.nom + " + les mains", dessous.duree, t =>
        {
            dessous.A(t);

            float prise = Mathf.Lerp(prise0, prise1, Courbes.Doux(t));
            var sous = Vector3.down * SOUS_LARME;

            //  UNE MAIN QUI EMPOIGNE SE MET EN TRAVERS DE L'ARME, pas
            //  dans son axe. Alignée sur le canon, notre main — un ovale
            //  allongé — n'était plus qu'un renflement du fusil, et on
            //  ne la voyait pas. En travers, elle dépasse des deux
            //  côtés : on lit un poing refermé dessus.
            //  ET ELLE SE MET DEBOUT, pas à plat. Sa face mince tournée
            //  vers le haut, elle formait une galette posée en travers —
            //  d'où deux gros œufs de part et d'autre de l'arme. Sa face
            //  mince tournée vers le canon, elle devient une tranche
            //  serrée autour du bois : c'est ce qu'on voit d'un poing.
            var axe = fusil.forward;
            var travers = Vector3.Cross(axe, Vector3.up);
            if (travers.sqrMagnitude < 0.01f) travers = fusil.right;   // arme à la verticale
            var empoigne = Quaternion.LookRotation(travers.normalized, axe);

            Placer(mainGauche, reposGauche, avantBois.position + sous, empoigne, prise);
            Placer(mainDroite, reposDroite, poignet.position + sous, empoigne, prise);
        });
    }

    private static void Placer(Transform main, Vector3 repos, Vector3 surLArme,
                               Quaternion empoigne, float prise)
    {
        if (main == null) return;

        main.position = Vector3.Lerp(repos, surLArme, prise);

        // À plat sur la table quand elle est au repos, refermée en
        // travers de l'arme quand elle la tient. Entre les deux, elle
        // pivote en chemin.
        main.rotation = Quaternion.Slerp(Quaternion.identity, empoigne, prise);
    }

    public static Transform Trouver(Transform racine, string nom)
    {
        if (racine == null) return null;

        foreach (var t in racine.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == nom) return t;
        }
        return null;
    }

    // ------------------------------------------------------------
    //  L'ÉCLAIR DE BOUCHE
    // ------------------------------------------------------------
    //  Il s'ouvre d'un coup et se referme presque aussi vite. C'est ce
    //  qui rend un tir instantané : montée en un cinquième du temps,
    //  extinction sur le reste.
    //
    //  Il s'enroule autour du geste de recul plutôt que de venir après,
    //  parce que la lumière et le contrecoup sont le MÊME instant.

    //  `facteur` grossit la gerbe sans rien changer au fusil : c'est la
    //  signature d'un tir hyperchargé.
    public static Geste AvecLEclair(Geste dessous, Transform fusil, float facteur = 1f)
    {
        var eclair = fusil == null ? null : fusil.GetComponentInChildren<EclairDeBouche>(true);
        if (eclair == null) return dessous;

        return new Geste(dessous.nom + " + éclair", dessous.duree, t =>
        {
            dessous.A(t);

            // On ne l'allume que sur le tout début du geste : le recul
            // dure trois dixièmes, la flamme un seul.
            float part = t / 0.34f;
            eclair.Montrer(part >= 1f ? 0f
                         : part < 0.2f ? part / 0.2f
                         : 1f - (part - 0.2f) / 0.8f, facteur);
        });
    }

    // ------------------------------------------------------------
    //  L'EMBOUT QUI S'ALLUME
    // ------------------------------------------------------------
    //  Orange au repos, jaune vif quand l'arme est hyperchargée. Le
    //  scintillement du début raconte la décharge : une montée lisse
    //  ressemblerait à une lampe qu'on tourne, pas à du courant qui
    //  passe.

    public static Geste Charger(Transform fusil, float de, float vers, float duree)
    {
        var embout = fusil == null ? null : fusil.GetComponentInChildren<EmboutCharge>(true);
        if (embout == null) return new Geste("la charge (pas d'embout)", duree, null);

        return new Geste("l'embout s'allume", duree, t =>
        {
            float montee = Mathf.Lerp(de, vers, Courbes.Sortie(t));

            // Il vacille tant que le courant passe, puis se stabilise.
            float vacille = t < 0.55f && Mathf.Repeat(t * 9f, 1f) < 0.5f ? 0.4f : 1f;
            embout.Allumer(montee * vacille);
        });
    }

    // ------------------------------------------------------------
    //  L'ÉJECTION DE LA DOUILLE
    // ------------------------------------------------------------
    //  Elle sort par la fenêtre du boîtier au moment où la pompe
    //  recule — pas après. C'est le mouvement de la pompe qui l'expulse,
    //  et les montrer l'un après l'autre casserait le lien de cause à
    //  effet.

    public static DouilleEjectable Douille(Transform fusil, bool reelle)
    {
        if (fusil == null) return null;

        foreach (var d in fusil.GetComponentsInChildren<DouilleEjectable>(true))
        {
            if (d.name == (reelle ? "DouilleReelle" : "DouilleVide")) return d;
        }
        return null;
    }

    //  Éteint et rentre TOUTES les douilles de l'arme, quelle que soit
    //  leur couleur. Le seul moyen sûr d'en sortir une proprement.
    public static void RangerLesDouilles(Transform fusil)
    {
        if (fusil == null) return;
        foreach (var d in fusil.GetComponentsInChildren<DouilleEjectable>(true))
            d.Ranger();
    }

    //  Elle part quand la pompe est déjà en train de reculer, pas au
    //  premier instant : c'est le recul qui la chasse.
    public const float RETARD_DOUILLE = 0.18f;   // en part du geste

    public static Geste AvecLaDouille(Geste dessous, Transform fusil, bool reelle,
                                      float hauteurPlateau)
    {
        //  ON RANGE LES DEUX AVANT D'EN SORTIR UNE.
        //
        //  Il y en a deux dans l'arme et chaque geste choisit la sienne
        //  par son nom. Un scénario qui en éjectait une et en effaçait
        //  l'autre laissait la première allumée pour toujours, fille du
        //  fusil, suivant l'arme dans tous ses mouvements. C'est arrivé
        //  au soda, et rien dans le code ne pouvait le signaler.
        //
        //  Ranger les deux ici rend la faute impossible à commettre :
        //  quelle que soit celle qu'un scénario oublie, elle est déjà
        //  éteinte et rentrée avant que la nouvelle ne sorte.
        RangerLesDouilles(fusil);

        var douille = Douille(fusil, reelle);
        if (douille == null) return dessous;

        //  On relève ici d'où elle part : la recette n'est jouée qu'au
        //  moment voulu, et le fusil ne bouge pas pendant un coup de
        //  pompe — seule la pompe coulisse.
        douille.Ejecter(hauteurPlateau);

        float retard = RETARD_DOUILLE * dessous.duree;

        return new Geste(dessous.nom + " + douille", dessous.duree, t =>
        {
            dessous.A(t);
            douille.Voler(t * dessous.duree - retard);
        });
    }

    // ------------------------------------------------------------
    //  LA DOUILLE FINIT SA CHUTE, RESTE, PUIS S'EFFACE
    // ------------------------------------------------------------
    //  Le coup de pompe ne dure que trois dixièmes de seconde : quand
    //  il se termine, elle est encore en l'air. Les gestes qui suivent
    //  continuent donc de faire tourner la même horloge — d'où
    //  `depuis`, le temps de vol déjà écoulé quand ce geste commence.
    //
    //  Sans ce relais, elle se figeait en plein vol.

    public static Geste DouilleAuSol(Geste dessous, Transform fusil, bool reelle,
                                     float opacite0, float opacite1, float depuis)
    {
        var douille = Douille(fusil, reelle);
        if (douille == null) return dessous;

        return new Geste(dessous.nom + " + la douille au sol", dessous.duree, t =>
        {
            dessous.A(t);

            douille.Voler(depuis + t * dessous.duree);

            float opacite = Mathf.Lerp(opacite0, opacite1, t);
            douille.Opacite(opacite);
            if (opacite <= 0.005f) douille.Ranger();
        });
    }

    // ------------------------------------------------------------
    //  LE RIDEAU NOIR
    // ------------------------------------------------------------
    //  Comme les mains et l'éclair, il s'ENROULE autour d'un geste
    //  plutôt que de venir après : l'écran tombe au noir AU MOMENT du
    //  coup, pas une fois le recul terminé.
    //
    //  « rapidite » est la fraction du geste pendant laquelle le
    //  rideau bouge. À 0,2 il tombe sur le premier cinquième et reste
    //  noir ensuite — c'est ce qui fait un coup de massue plutôt qu'un
    //  fondu au noir.

    public static Geste AvecLeRideau(Geste dessous, float de, float vers,
                                     float rapidite = 1f)
    {
        float part = Mathf.Clamp(rapidite, 0.01f, 1f);

        return new Geste(dessous.nom + " + rideau", dessous.duree, t =>
        {
            dessous.A(t);
            Rideau.Noirceur = Mathf.Lerp(de, vers, Courbes.Doux(Mathf.Clamp01(t / part)));
        });
    }

    // ------------------------------------------------------------
    //  LA BASCULE DE TÊTE
    // ------------------------------------------------------------
    //  Elle plonge d'un coup et se relève. C'est ce qui manquait à
    //  l'encaissement : un simple recul en ligne droite ne se lit pas
    //  comme un choc, il se lit comme un glissement. C'est le
    //  BASCULEMENT qui dit qu'on a pris quelque chose.

    // Incline et RESTE incliné, sans revenir. Basculer fait un
    // aller-retour ; celui-ci amène une pièce dans une pose et l'y
    // laisse, pour qu'un geste suivant reparte de là.
    public static Geste Incliner(Transform quoi, float degres, float duree,
                                 Func<float, float> courbe = null)
    {
        if (quoi == null) return new Geste("inclinaison (rien)", duree, null);

        var depart = quoi.rotation;
        var arrivee = Quaternion.AngleAxis(degres, quoi.right) * depart;
        var c = courbe ?? Courbes.Doux;

        return new Geste("inclinaison", duree, t =>
        {
            if (quoi != null) quoi.rotation = Quaternion.SlerpUnclamped(depart, arrivee, c(t));
        });
    }

    // Tourne autour de son propre axe VERTICAL, comme une molette ou
    // un bouchon. Incliner et Basculer travaillent autour de l'axe
    // latéral : ils font pencher, pas pivoter.
    public static Geste Visser(Transform quoi, float degres, float duree,
                               Func<float, float> courbe = null)
    {
        if (quoi == null) return new Geste("molette (rien)", duree, null);

        var depart = quoi.rotation;
        var arrivee = Quaternion.AngleAxis(degres, quoi.up) * depart;
        var c = courbe ?? Courbes.Doux;

        return new Geste("molette", duree, t =>
        {
            if (quoi != null) quoi.rotation = Quaternion.SlerpUnclamped(depart, arrivee, c(t));
        });
    }

    public static Geste Basculer(Transform quoi, float degres, float duree,
                                 float maintien = 0f)
    {
        if (quoi == null) return new Geste("bascule (rien)", duree, null);

        var depart = quoi.rotation;
        var plonge = Quaternion.AngleAxis(degres, quoi.right) * depart;

        const float ALLER = 0.30f;
        float pause = Mathf.Clamp(maintien, 0f, 0.6f);
        float retour = 1f - ALLER - pause;

        return new Geste("bascule", duree, t =>
        {
            if (quoi == null) return;

            // Vite en avant, un temps d'arrêt tête basse, puis on
            // remonte lentement. L'inverse donnerait une tête tirée en
            // arrière plutôt qu'un coup reçu.
            float u = t < ALLER ? Courbes.Entree(t / ALLER)
                    : t < ALLER + pause ? 1f
                    : 1f - Courbes.Sortie((t - ALLER - pause) / retour);

            quoi.rotation = Quaternion.SlerpUnclamped(depart, plonge, u);
        });
    }

    // ------------------------------------------------------------
    //  UN OBJET QUI SUIT LA MAIN
    // ------------------------------------------------------------
    //  Même principe que les mains qui suivent le fusil : le geste
    //  s'enroule autour d'un autre et REPLACE l'objet à chaque
    //  instant, plutôt que de l'accrocher à la main.
    //
    //  On ne touche QUE la position. La rotation reste libre, pour
    //  qu'un autre geste puisse faire basculer la canette pendant
    //  qu'elle est tenue — sans quoi il faudrait tout écrire ici.
    //
    //  prise : 0 l'objet est resté à sa place, 1 il est dans la main.

    public static Geste AvecLObjet(Geste dessous, Transform objet, Vector3 repos,
                                   Transform main, Vector3 decalage,
                                   float prise0, float prise1)
    {
        if (objet == null || main == null) return dessous;

        return new Geste(dessous.nom + " + l'objet", dessous.duree, t =>
        {
            dessous.A(t);

            float prise = Mathf.Lerp(prise0, prise1, Courbes.Doux(t));
            objet.position = Vector3.Lerp(repos, main.position + decalage, prise);
        });
    }

    // ------------------------------------------------------------
    //  CLIGNOTER
    // ------------------------------------------------------------
    //  Apparaître et disparaître un nombre de fois donné, en finissant
    //  ÉTEINT. Sert à révéler une information sans la laisser à
    //  l'écran : ce qui clignote se remarque et ne s'oublie pas, mais
    //  ne devient pas un élément du décor.

    public static Geste Clignoter(Transform quoi, int fois, float duree)
    {
        if (quoi == null) return new Geste("clignotement (rien)", duree, null);

        return new Geste("clignotement", duree, t =>
        {
            if (quoi == null) return;

            // On finit toujours éteint, même si le geste est coupé net.
            bool allume = t < 0.999f && Mathf.Repeat(t * fois, 1f) < 0.62f;
            if (quoi.gameObject.activeSelf != allume) quoi.gameObject.SetActive(allume);
        });
    }

    // ------------------------------------------------------------
    //  Le tremblement d'attente
    // ------------------------------------------------------------
    //  Le suspense avant le tir. Il doit durer EXACTEMENT le même
    //  temps sur une cartouche réelle et sur une vide : si l'attente
    //  est plus longue d'un dixième dans un cas, le joueur apprend le
    //  résultat avant de le voir et toute la tension tombe.
    //
    //  D'où le fait que ce geste ne sache RIEN du contenu de l'arme.

    public static Geste Trembler(Transform quoi, float amplitude, float duree)
    {
        if (quoi == null) return new Geste("trembler (rien)", duree, null);

        var ancre = quoi.position;

        return new Geste("trembler", duree, t =>
        {
            if (quoi == null) return;

            // Deux fréquences qui ne tombent pas juste l'une sur
            // l'autre : un tremblement à une seule fréquence lit comme
            // une vibration de machine, pas comme une main.
            float a = Mathf.Sin(t * 47f) * 0.6f + Mathf.Sin(t * 31f) * 0.4f;
            float b = Mathf.Sin(t * 39f) * 0.6f + Mathf.Sin(t * 23f) * 0.4f;

            // Le tremblement enfle vers la fin : c'est ce qui fait
            // monter l'attente au lieu de la laisser plate.
            float montee = 0.35f + 0.65f * t;

            quoi.position = ancre + new Vector3(a, b, 0f) * amplitude * montee;
        });
    }
}
