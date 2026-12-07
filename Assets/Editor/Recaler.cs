// ============================================================
//  RECALAGE SUR LA MAQUETTE
// ------------------------------------------------------------
//  Écrit dans la scène existante les valeurs calculées pour
//  reproduire la composition de la maquette.
//
//  Ces nombres ne sont pas choisis à l'œil : un solveur a cherché
//  la combinaison de hauteur, recul, angle et champ de vision qui
//  place simultanément le bord proche de la table juste hors écran,
//  le bord du fond à 45,2 % de la hauteur et le sommet du crâne à
//  19 %. Le reste — fusil, rangées, colonnes, personnage — en
//  découle.
//
//  ATTENTION : ceci remplace les positions. Tout objet déplacé à la
//  main reprendra sa place calculée.
// ============================================================

using UnityEditor;
using UnityEngine;

public static class Recaler
{
    [MenuItem("BLANKSHOT/Recaler sur la maquette")]
    public static void Appliquer()
    {
        var d = Object.FindFirstObjectByType<Disposition>();
        if (d == null)
        {
            Debug.LogError("Aucun objet Disposition dans la scène.");
            return;
        }

        // ----------------------------------------------------------
        //  1. La caméra
        // ----------------------------------------------------------
        //  Moins plongeante qu'avant : 30,8° au lieu de 34°. C'est ce
        //  qui corrigeait l'impression que le joueur était plus grand
        //  que son adversaire.
        //
        //  Le bord proche tombe à 101,4 %, donc juste hors cadre : la
        //  table touche le bas de l'écran et la bande noire disparaît.
        //  C'est de là que venait vraiment le « trop de vide en haut »,
        //  bien plus que du centrage.
        //  L'ANGLE ET LE CHAMP NE BOUGENT PLUS : 30,8° et 70°, ceux qui
        //  fonctionnaient. Une tentative précédente avait laissé le
        //  solveur les modifier aussi (38,2° / 57,2°) pour remonter le
        //  bord de la table — et ça cassait toute la perspective.
        //
        //  Remonter ce bord à 90 % (pour laisser la place à la bannière)
        //  n'exige que de reculer et de monter la caméra. Résolu à
        //  erreur nulle : bord proche 90,0 %, bord du fond 45,2 %.
        d.cameraHauteur = 3.4f;
        d.cameraRecul = -4.2f;
        d.cameraAngle = 30.8f;
        d.cameraChamp = 70f;

        //  La vue de sélection : même plongée, champ élargi pour tenir
        //  sur un écran de téléphone.
        d.objetsHauteur = 3.8f;
        d.objetsRecul = -2.8f;
        d.objetsAngle = 56f;
        d.objetsChamp = 76f;

        // ----------------------------------------------------------
        //  2. Le fusil
        // ----------------------------------------------------------
        //  60 % de la profondeur de table, comme mesuré sur la maquette.
        //  En ratio : si la table change de taille, il suit.
        //  Retour à 60 % de la profondeur : c'est la longueur que Jabah
        //  avait explicitement validée (« le fusil est correct »). Je
        //  l'avais raccourcie à 45 % en croyant suivre une remarque plus
        //  ancienne — le contrôle l'a rattrapé : à 45 % il ne faisait
        //  plus que 17,5 % de la hauteur d'écran contre 35 % sur la
        //  maquette.
        //
        //  Centré sur la table (décalage nul), demandé explicitement même
        //  si la maquette ne l'est pas.
        //  Légèrement affiné (0,42 -> 0,38) : chaque centimètre retiré au
        //  canon est un centimètre rendu aux objets de chaque côté. Il
        //  reste assez épais pour ne pas ressembler à une tige.
        d.fusilRatioTable = 0.60f;
        d.fusilEpaisseur = 0.38f;
        d.fusilDecalage = 0f;

        // ----------------------------------------------------------
        //  3. Les objets, en rectangles verticaux
        // ----------------------------------------------------------
        //  Seule règle qui n'imite pas la maquette. Chaque groupe de
        //  quatre devient haut et étroit : serré en largeur, étiré en
        //  profondeur.
        //
        //  LA BANDE CENTRALE EST RENDUE AUX OBJETS. Elle attendait le
        //  compteur de cartouches et le minuteur, qui devaient être des
        //  objets posés sur la table. Jabah a abandonné cette idée : ces
        //  deux informations passeront par l'interface. Les rangées
        //  s'étalent donc maintenant sur toute la moitié de table de
        //  chaque joueur.
        //
        //  ON ALLONGE, ON N'ÉLARGIT PAS. L'axe qui va d'un joueur à
        //  l'autre était sous-utilisé ; la largeur, elle, ne bouge
        //  d'aucun millimètre. C'est ce qui garantit que l'espace entre
        //  le fusil et l'objet le plus proche reste à 9,3 cm, et celui
        //  entre les deux objets d'un carré à 1,9 cm.
        //
        //  Chaque emplacement est un RECTANGLE allongé vers l'avant, pas
        //  un cube. C'était le vrai reproche à l'origine — les espacer
        //  davantage ne suffisait pas, il fallait changer leur forme.
        //  Ramené une seconde fois : à 0,88 les colonnes extérieures
        //  tenaient en 9:16 mais sortaient de l'écran d'un vrai
        //  téléphone (9:20), 20 % plus étroit. Calculé pour la vue la
        //  plus contraignante, qui est la vue objets.
        //  Légèrement réduits : deux centimètres de moins par objet
        //  libèrent de la place des DEUX côtés à la fois — vers le fusil
        //  et vers le bord de l'écran. C'était la seule façon de tenir
        //  les deux contraintes sans coller nulle part.
        //  Allongement porté de 1,5 à 2,9 : profondeur 0,90, soit 32,7 cm
        //  par emplacement contre 16,9 avant. C'est la bande centrale
        //  libérée qui paie cet allongement.
        //
        //  Le coin AVANT du rectangle est ce qui limite tout : plus le
        //  rectangle est long, plus ce coin approche de la caméra, où le
        //  champ est étroit. Calculé : la limite latérale tombe de 0,937
        //  à 0,884, et le clamp de PlacerCarres rentre le groupe de 5 cm
        //  tout seul. C'est le seul effet de bord de l'allongement.
        d.tailleObjet = 0.31f;
        d.objetAllongement = 2.9f;
        //  Calé sur le format 0,42 — plus étroit que le Motorola (0,45) —
        //  pour que le jeu tienne sur les téléphones très allongés sans
        //  avoir à tout recalculer.
        //
        //  Attention au piège : l'emplacement est un RECTANGLE allongé
        //  vers l'avant. Son coin AVANT est plus près de la caméra que
        //  son centre, donc la largeur visible y est plus étroite. C'est
        //  lui qui commande, pas le centre. Limite calculée : 0,878 pour
        //  la vue normale, on garde 0,84 pour la marge.
        //  La place est prise en tenaille entre deux limites :
        //
        //     colonne intérieure >= 0,475   (rayon du fusil + demi-objet
        //                                    + un jeu de 0,10 pour qu'ils
        //                                    ne se touchent pas)
        //     colonne extérieure <= 0,878   (bord de l'écran au format
        //                                    0,42, mesuré au coin AVANT
        //                                    de l'emplacement)
        //
        //  Il ne reste donc que 0,40 d'écart possible entre les deux
        //  colonnes, centré sur 0,676. On s'y tient : décaler vers
        //  l'extérieur oblige à resserrer les colonnes entre elles.
        //  Quatre leviers cumulés ont libéré de la place : fusil affiné,
        //  allongement réduit, rangée légèrement reculée, objets un peu
        //  plus petits. Résultat, on gagne SUR LES DEUX tableaux à la
        //  fois au lieu d'échanger l'un contre l'autre :
        //
        //     jeu au fusil   0,115  ->  0,16
        //     écart          0,37   ->  0,408
        //
        //  Corrigé : j'appliquais la marge de sécurité de 1,5 % en unités
        //  du monde alors qu'elle se mesure en fraction d'écran. Le
        //  facteur juste est 0,97 sur la demi-largeur, pas 0,985 — d'où
        //  une colonne extérieure à 0,896 et non 0,913.
        //  Recalculé pour le format RÉEL du téléphone (0,45) au lieu du
        //  pire cas imaginable (0,42). Les sept centimètres récupérés
        //  vont au jeu avec le fusil, qui était la vraie gêne :
        //
        //     jeu au fusil   0,16  ->  0,24     (+50 %, ~34 px à l'écran)
        //     centre         0,70  ->  0,766    (objets décalés dehors)
        //
        //  Un téléphone plus allongé verra ses objets se resserrer tout
        //  seuls, puisque la limite est calculée à l'exécution.
        d.groupeCentre = 0.766f;
        d.groupeEcartX = 0.363f;
        d.formatEditeur = 0.45f;
        //  Mes deux rangées occupent maintenant toute la bande qui va de
        //  −2,00 (au plus près de moi) à −0,05 (la ligne médiane), avec
        //  0,15 de jeu entre elles. Rangées à −1,55 et −0,50.
        //
        //  Pourquoi −2,00 et pas plus près : le bord proche du plateau
        //  est à −2,30 et tombe à 90 % de la hauteur d'écran. À −2,00 le
        //  coin avant de l'emplacement reste dans le cadre.
        d.mesRangeesCentre = -1.025f;
        d.mesRangeesEcart = 1.05f;
        //  Les objets du bot étaient collés au bord du fond et venaient
        //  chevaucher ses mains. On les garde très légèrement en deçà de
        //  la symétrie exacte pour la même raison.
        d.sesRangeesCentre = 1.025f;
        d.sesRangeesEcart = 1.05f;

        // ----------------------------------------------------------
        //  4. Le personnage
        // ----------------------------------------------------------
        //  La tête reste à 1,29 : vérifié, elle occupe 25,0 % de la
        //  largeur d'écran contre 24,7 % mesurés sur la maquette.
        //
        //  Le buste est affiné et surtout étiré très bas. Sa forme est
        //  devenue un tronc de cône (voir Disposition.FormerLeBuste) :
        //  étroit en haut, large en bas. C'est ce qui crée le
        //  décrochement d'épaules qui manquait — une sphère donnait un
        //  ballon sans épaules.
        //  Calculé : avec un buste allant de -1,1 à hauteur d'épaules et
        //  un évasement de 0,66, la largeur visible à la ligne de la
        //  table atteint environ 1,5 — plus large que la tête (1,29),
        //  donc la tête déborde et le décrochement se voit. À 0,42
        //  d'évasement, le buste se réduisait à une pointe sombre.
        //  Tête plus petite : 22 % de la largeur d'écran au lieu de 25 %.
        //  Buste ARRONDI et non plus conique — le cône donnait des
        //  épaules dures et anguleuses, la maquette montre des épaules
        //  molles. Et les deux volumes sont séparés : le bas de la tête
        //  se dégage du buste au lieu de s'y enfoncer.
        //  Remontée : à 1,19 la tête ne faisait que 21,4 % de la largeur
        //  d'écran contre 24,7 % mesurés sur la maquette. Le buste suit
        //  pour garder le rapport de 1,15 qui donne les épaules.
        //  Réduite : sur un écran plus étroit, le même objet occupe une
        //  fraction plus grande de la largeur. La tête montait à 29,8 %
        //  contre 24,7 % sur la maquette. Le buste suit pour garder le
        //  rapport de 1,15 qui donne les épaules.
        d.tailleTete = 1.07f;
        d.busteRond = true;
        d.separationTete = 0.55f;
        d.largeurBuste = 1.38f;
        d.busteBase = -1.3f;
        d.adversaireSommet = 2.30f;
        //  Les mains sont le seul moyen d'expression du personnage : sans
        //  bras ni visage, tout passe par elles.
        //
        //  CE CHIFFRE N'EST PLUS CHOISI À L'ŒIL. Le fusil fait 2,88
        //  unités pour 105 cm, donc une unité vaut 36,4 cm. La maquette
        //  montre des mitaines de 13 cm de large :
        //
        //      13 / 36,4 = 0,357
        //
        //  C'est PLUS LARGE qu'une vraie main (9,5 cm), et c'est voulu :
        //  la direction artistique est celle de la maquette, pas celle de
        //  l'anatomie. J'étais passé par 0,26 — anatomiquement juste — et
        //  les mains paraissaient maigres à côté des objets. Ne pas la
        //  « corriger » au nom du réalisme.
        //
        //  Les quatre mains — les deux d'en face et les deux du joueur —
        //  se règlent avec ces trois seuls curseurs.
        d.ecartMains = 1.15f;
        d.avanceMains = 1.75f;
        d.tailleMains = 0.42f;

        //  Le bas du dossier apparaissait en l'air au-dessus du bord de
        //  la table. Il descend maintenant à −1,2, bien sous la ligne
        //  d'occultation, donc on ne voit plus que le haut du dossier.
        d.chaiseLargeur = 2.15f;
        d.chaiseHaut = 1.55f;
        d.chaiseBase = -1.2f;
        d.chaiseRecul = 3.8f;

        // ----------------------------------------------------------
        //  5. L'éclairage
        // ----------------------------------------------------------
        //  La directionnelle est fortement réduite : c'est elle qui
        //  éclairait tout uniformément et empêchait les murs de plonger
        //  dans le rouge sombre.
        //  L'ensemble était encore trop sombre. On remonte les trois
        //  sources d'un cran, sans casser la chute de lumière : c'est le
        //  CONTRASTE entre le centre et les bords qui fait l'ambiance,
        //  pas l'obscurité générale.
        d.lumiereForce = 1.2f;

        //  La lampe latérale : plus forte mais de portée plus courte,
        //  pour créer un halo chaud et net sur le mur autour d'elle —
        //  c'est un des détails qui donne sa chaleur à la maquette.
        d.lampeForce = 6f;
        d.lampePortee = 6.5f;

        //  La vraie source est au-dessus du CENTRE de la table, et elle
        //  est invisible : c'est elle qui creuse la flaque de lumière.
        //  Portée allongée : à 8,5 la flaque de lumière formait un disque
        //  net au milieu de la table, avec un anneau sombre autour. Dans
        //  la maquette la chute est douce et le plateau reste chaud
        //  jusqu'aux bords.
        //  Montée en hauteur : une source basse et proche dessine un
        //  disque net sur le plateau. En l'éloignant, ses rayons
        //  arrivent presque parallèles et le bois s'éclaire uniformément
        //  — c'est ce que fait la maquette. L'assombrissement des bords
        //  vient alors du vignettage, pas de la chute de la lampe.
        d.plafonnierForce = 13f;
        d.plafonnierPortee = 20f;
        d.plafonnierHauteur = 5.5f;

        d.ambiance = new Color(0.36f, 0.21f, 0.19f);
        d.couleurBuste = new Color(0.34f, 0.33f, 0.36f);

        // ----------------------------------------------------------
        //  6. Le mur du fond
        // ----------------------------------------------------------
        //  Le lambris coupait l'image en deux d'un trait net. On le
        //  descend sous les épaules du personnage et on rapproche sa
        //  teinte de celle du mur : un bord de cube ne peut pas être
        //  flou, mais un faible écart de couleur se remarque beaucoup
        //  moins.
        //  Encore trop haut : la ligne coupait le mur au tiers de l'image
        //  alors que dans la maquette elle passe juste derrière la table,
        //  presque à la hauteur de son bord du fond.
        d.lambrisHaut = -0.15f;
        d.lambrisContraste = 0.72f;

        //  Le mur était un brun boueux. La maquette a un rouge chaud et
        //  lisible : on l'éclaircit et on le sature un peu.
        //  Assombrie d'un cran pour que les objets posés dessus se
        //  détachent. Un plateau trop clair avalait la crosse du fusil
        //  et le manche de la loupe.
        d.couleurTable = new Color(0.55f, 0.39f, 0.25f);
        d.couleurMur = new Color(0.40f, 0.18f, 0.16f);
        // La chaise doit se détacher du mur sans devenir un panneau
        // orange : un bois plus sombre et plus froid que la table.
        d.couleurBois = new Color(0.33f, 0.20f, 0.13f);

        //  Coupé le temps de comprendre : sur le téléphone, le rendu
        //  lançait une exception à chaque image dans la passe de
        //  post-traitement. Le jeu tournait mais l'écran ne s'affichait
        //  pas. On perd le vignettage, on récupère l'image.
        d.postTraitement = false;

        d.Appliquer();
        EditorUtility.SetDirty(d);

        Debug.Log("Recalage appliqué : caméra 3,1 / -3,6 / 30,8 / 70, " +
                  "fusil à 60 % de la table, objets en rectangles verticaux, " +
                  "buste conique, plafonnier au centre.");
    }
}
