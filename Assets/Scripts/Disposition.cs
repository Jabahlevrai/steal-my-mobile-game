// ============================================================
//  LA DISPOSITION
// ------------------------------------------------------------
//  Place la table, le fusil, l'adversaire, les seize emplacements
//  et la caméra à partir de quelques curseurs.
//
//  POURQUOI CE FICHIER EXISTE
//  Déplacer des objets à la souris dans une vue en perspective est
//  imprécis : on bouge dans un plan qu'on ne voit pas, sans symétrie
//  et sans repère. Or ici tout est géométrique — une ellipse, deux
//  carrés de 2×2, une caméra. Ça se règle bien mieux avec des
//  nombres qu'à la main.
//
//  COMMENT S'EN SERVIR
//  Sélectionne l'objet « Jeu », bouge un curseur dans l'Inspector :
//  la scène se replace immédiatement, même sans appuyer sur Play.
//  Mets la vue Scene et la vue Game côte à côte pour voir l'effet.
//
//  SI TU VEUX PLACER À LA MAIN
//  Décoche « Appliquer automatiquement ». Le script te laisse alors
//  tranquille et tu peux tout déplacer à la souris.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using Blankshot;

[ExecuteAlways]
[RequireComponent(typeof(VueJeu))]
public class Disposition : MonoBehaviour
{
    [Tooltip("Décoche si tu veux placer les objets toi-même à la souris.")]
    public bool appliquerAutomatiquement = true;

    [Tooltip("Les lettres sur les mains : un instrument de controle, pas une " +
             "decoration. Chaque main affiche le code de la pose qu elle croit " +
             "tenir — « MR » au repos. A eteindre avant de livrer quoi que ce soit.")]
    public bool lettresSurLesMains = false;

    [Header("La pièce")]
    public Transform mur;
    public Transform sol;
    [Tooltip("Plus le mur est loin, plus on voit de sol entre lui et la " +
             "table. À 5,5 sa base disparaît derrière la table, comme " +
             "dans la maquette.")]
    [Range(3f, 20f)] public float murRecul = 5.5f;
    [Range(4f, 25f)] public float murHauteur = 14f;

    [Header("Les couleurs")]
    //  C'est ici que se joue l'atmosphère, bien plus que dans les formes.
    //  Une scène grise éclairée à la perfection restera grise.
    public Color couleurTable = new Color(0.78f, 0.53f, 0.28f);
    public Color couleurMur = new Color(0.36f, 0.15f, 0.14f);
    public Color couleurSol = new Color(0.20f, 0.09f, 0.09f);
    public Color couleurTete = new Color(0.86f, 0.85f, 0.82f);
    public Color couleurBuste = new Color(0.28f, 0.28f, 0.30f);
    public Color couleurMains = new Color(0.80f, 0.79f, 0.76f);
    public Color couleurFusil = new Color(0.85f, 0.72f, 0.42f);
    public Color couleurBois = new Color(0.45f, 0.28f, 0.17f);
    [Tooltip("Le cadre et l'étagère : plus clairs que le mur, sinon ils " +
             "s'y fondent et la pièce paraît vide.")]
    public Color couleurDecor = new Color(0.62f, 0.47f, 0.32f);

    [Header("La lumière")]
    public Light lumiere;
    [Range(0.2f, 4f)] public float lumiereForce = 1.9f;

    [Header("Le plafonnier — la lumière qui fait l'ambiance")]
    //  Une source INVISIBLE suspendue au-dessus du centre de la table.
    //  C'est elle qui creuse la flaque de lumière sur le plateau et
    //  laisse les murs plonger dans le rouge sombre. La lampe visible
    //  sur le côté ne suffisait pas : elle éclairait de biais, sans
    //  jamais concentrer la lumière là où se joue la partie.
    public Light plafonnier;
    [Range(0f, 20f)] public float plafonnierForce = 7.5f;
    [Tooltip("Portée courte = chute de lumière rapide = bords sombres.")]
    [Range(2f, 20f)] public float plafonnierPortee = 7.5f;
    [Range(1.5f, 6f)] public float plafonnierHauteur = 3.2f;

    [Header("La lampe qui éclaire vraiment")]
    //  Dans la maquette, la lampe creuse une flaque de lumière chaude au
    //  centre de la table et laisse les bords sombres. C'est elle qui
    //  fait l'ambiance. Sans source ponctuelle, la lampe n'est qu'un
    //  objet jaune décoratif.
    public Light lumiereLampe;
    [Range(0f, 12f)] public float lampeForce = 4.5f;
    [Range(2f, 25f)] public float lampePortee = 11f;
    public Color lampeCouleur = new Color(1f, 0.80f, 0.52f);
    [Tooltip("Inclinaison : 90 = à la verticale, 20 = rasante.")]
    [Range(15f, 90f)] public float lumiereInclinaison = 48f;
    [Tooltip("De quel côté vient la lumière.")]
    [Range(-90f, 90f)] public float lumiereCote = -30f;
    [Tooltip("Lumière d'ambiance : ce qui éclaire les ombres.")]
    public Color ambiance = new Color(0.30f, 0.18f, 0.16f);

    [Header("La table")]
    [Range(3f, 12f)] public float tableLargeur = 6f;
    [Range(2f, 9f)] public float tableProfondeur = 4.6f;
    [Range(0.05f, 0.6f)] public float tableEpaisseur = 0.1f;

    [Header("Le fusil")]
    // Calé sur la maquette : le bout arrive à 51 % de la hauteur d'écran,
    // la crosse à 85 %, et il occupe 13 % de la largeur au milieu.
    [Tooltip("Longueur du fusil en fraction de la profondeur de table. " +
             "0,60 comme dans la maquette. Exprimé en ratio pour qu'il " +
             "suive tout seul si la table change de taille.")]
    [Range(0.25f, 1f)] public float fusilRatioTable = 0.60f;
    [Range(0.8f, 4f)] public float fusilLongueur = 2.45f;
    [Range(0.06f, 0.9f)] public float fusilEpaisseur = 0.425f;
    [Tooltip("Négatif = vers toi, positif = vers l'adversaire.")]
    [Range(-1.5f, 1.5f)] public float fusilDecalage = -0.105f;

    [Header("Les objets posés")]
    //  Les colonnes ont une position FIXE dans le monde. J'avais essayé de
    //  les placer en fraction de la largeur visible : ça gardait les objets
    //  à la même place à l'écran, mais ça écartait la rangée du fond dans
    //  le monde — un éventail qui s'ouvre vers l'arrière, l'inverse de ce
    //  que fait la perspective. C'est ce qui donnait cet effet bancal.
    //
    //  Les valeurs viennent de la maquette : à la rangée la plus proche,
    //  la colonne extérieure tombe à 10 % de la largeur d'écran et
    //  l'intérieure à 30 %.
    //  Chaque carré 2×2 se règle par DEUX valeurs séparées :
    //    - où se trouve son milieu
    //    - à quel point ses quatre objets sont serrés autour de ce milieu
    //
    //  C'est ce qui manquait : avant, resserrer le carré déplaçait aussi
    //  tout le groupe, et il fallait corriger les deux valeurs à la main
    //  sans jamais retomber juste.
    [Tooltip("Distance entre le milieu de la table et le milieu du carré.")]
    [Range(0.3f, 2.5f)] public float groupeCentre = 0.82f;
    [Tooltip("Écart entre les deux colonnes DANS un carré. Baisse pour serrer.")]
    [Range(0.08f, 1.2f)] public float groupeEcartX = 0.34f;

    //  Quatre rangées et non deux : la maquette ne montrait que les objets
    //  d'un seul joueur, mais le jeu doit afficher les seize. Les miens
    //  occupent la moitié proche, ceux du bot la moitié du fond.
    [Range(-2f, 0f)] public float mesRangeesCentre = -0.496f;
    [Tooltip("Écart entre les deux rangées DANS mon carré.")]
    [Range(0.08f, 1.5f)] public float mesRangeesEcart = 0.42f;
    [Range(0f, 2f)] public float sesRangeesCentre = 0.969f;
    [Range(0.08f, 1.5f)] public float sesRangeesEcart = 0.38f;

    [Tooltip("0,30 fait occuper 11 % de la largeur d'écran au premier plan, " +
             "comme dans la maquette. À 0,42 les objets débordaient.")]
    [Range(0.1f, 0.8f)] public float tailleObjet = 0.30f;
    [Tooltip("Allongement de chaque emplacement vers l'avant. 1 = carré, " +
             "au-dessus = rectangle vertical vu de la caméra.")]
    [Range(1f, 3f)] public float objetAllongement = 1.7f;
    [Tooltip("Montre un objet différent par emplacement dans l'éditeur, " +
             "pour que l'aperçu ressemble à une vraie partie.")]
    public bool apercuColore = true;
    [Tooltip("Grossit les modèles dans leur emplacement. Dessinés avec " +
             "de la marge, ils paraissaient perdus au milieu de leur case.")]
    [Range(0.6f, 2f)] public float echelleModeles = 1.35f;

    [Header("L'adversaire")]
    //  Tête ronde posée sur un buste, sans cou, sans bras, deux mains
    //  qui flottent. Chaque partie est un bloc rigide : c'est ce qui
    //  permettra de l'animer sans squelette.
    public Transform tete;
    public Transform buste;
    public Transform mainGauche;
    public Transform mainDroite;

    [Header("Mes mains")]
    //  Le joueur a les siennes, au bord de la table devant lui, en
    //  miroir exact de celles d'en face. Elles ne servent à rien pour
    //  l'instant — mais ce sont elles qui saisiront le fusil et les
    //  objets quand les animations arriveront, et une main qu'on voit
    //  déjà posée rend le geste crédible.
    public Transform maMainGauche;
    public Transform maMainDroite;

    [Range(1.5f, 6f)] public float adversaireRecul = 3f;
    [Tooltip("Hauteur du sommet du crâne.")]
    [Range(1f, 4f)] public float adversaireSommet = 2.25f;
    [Tooltip("Grosse tête, comme dans la référence. À 1,2 elle faisait " +
             "la même taille que le buste et l'ensemble ressemblait à un " +
             "bonhomme de neige.")]
    [Range(0.6f, 2.6f)] public float tailleTete = 1.7f;
    [Tooltip("Le buste est plus large que haut : au-dessus de la table " +
             "on ne voit qu'un dôme, ce qui lit comme des épaules.")]
    [Range(0.8f, 3.5f)] public float largeurBuste = 2.1f;
    [Tooltip("Coché : buste arrondi (épaules douces), comme la maquette. " +
             "Décoché : tronc de cône aux flancs droits.")]
    public bool busteRond = true;
    [Tooltip("Cône seulement — largeur du haut en fraction du bas.")]
    [Range(0.35f, 1f)] public float busteEvasement = 0.66f;
    [Tooltip("Écart entre le bas de la tête et le haut du buste. " +
             "Au-dessus de 0,5 les deux se séparent visiblement.")]
    [Range(0.2f, 0.8f)] public float separationTete = 0.52f;
    [Tooltip("Hauteur de la base du buste. Elle doit rester SOUS la " +
             "ligne du bord de la table, sinon il a l'air de flotter. " +
             "Calculé : -0,30 est la limite.")]
    [Range(-2f, 1f)] public float busteBase = -0.45f;
    [Range(0.2f, 2f)] public float ecartMains = 1.0f;
    [Range(1f, 2.5f)] public float avanceMains = 1.95f;
    [Tooltip("Une main n'est pas une tête. À 0,55 elles pesaient autant " +
             "que le crâne d'en face et attiraient l'œil au mauvais " +
             "endroit ; de moitié, elles reprennent leur place.")]
    [Range(0.15f, 1f)] public float tailleMains = 0.275f;

    [Header("Le décor du fond")]
    public Transform lampe;
    public Transform cordon;
    public Transform cadre;
    public Transform etagere;
    public Transform lambris;
    public Transform chaise;
    [Tooltip("Hauteur du haut du lambris, la bande sombre au bas du mur.")]
    [Range(-1f, 3f)] public float lambrisHaut = 0.45f;
    [Tooltip("1 = même couleur que le mur, donc invisible. Plus on baisse, " +
             "plus la ligne de séparation devient franche.")]
    [Range(0.3f, 1f)] public float lambrisContraste = 0.75f;
    [Range(2f, 5f)] public float chaiseRecul = 3.75f;
    [Range(0.5f, 3f)] public float chaiseLargeur = 1.7f;
    [Tooltip("Hauteur du HAUT du dossier.")]
    [Range(0.5f, 3.5f)] public float chaiseHaut = 1.55f;
    [Tooltip("Le bas du dossier doit descendre SOUS la ligne du bord de " +
             "la table, sinon on voit son extrémité flotter en l'air.")]
    [Range(-3f, 0f)] public float chaiseBase = -1.2f;
    [Tooltip("Éloigner la lampe du mur évite l'ombre ronde qui s'y colle.")]
    // Positions calculées pour que les trois tiennent entièrement dans
    // le cadre : la lampe à 15 % de la hauteur et 21 % de la largeur,
    // le cadre à 82 %, l'étagère juste en dessous.
    [Range(-5f, 0f)] public float lampeCote = -1.6f;
    [Range(1.5f, 5f)] public float lampeHauteur = 2.4f;
    [Range(2f, 6f)] public float lampeRecul = 4.2f;
    [Range(0.5f, 4f)] public float cadreCote = 2f;
    [Range(1.5f, 5f)] public float etagereCote = 2.4f;

    [Header("La caméra — vue principale")]
    [Range(0.5f, 7f)] public float cameraHauteur = 2.9f;
    [Tooltip("Distance derrière le centre de la table.")]
    [Range(-8f, -0.3f)] public float cameraRecul = -2.6f;
    [Range(5f, 70f)] public float cameraAngle = 34f;
    [Tooltip("Champ de vision VERTICAL. En portrait il doit être large.")]
    [Range(25f, 100f)] public float cameraChamp = 79f;

    [Header("La caméra — vue de sélection d'objet")]
    //  Vue plus plongeante, centrée sur MES emplacements, pour le moment
    //  où le joueur choisit un objet. L'adversaire sort du cadre.
    //
    //  À savoir : elle ne grossit les emplacements que de 13 % en
    //  surface. Les colonnes extérieures sont à 1,13 du centre, ce qui
    //  impose un cadrage large — aucune caméra ne peut à la fois
    //  contenir cette largeur et grossir les objets. Sa vraie utilité
    //  est ailleurs : on voit le DESSUS des objets (donc lesquels c'est),
    //  le basculement annonce le mode « je choisis », et l'adversaire
    //  cesse de distraire.
    [Range(0.5f, 8f)] public float objetsHauteur = 3.8f;
    [Range(-8f, -0.3f)] public float objetsRecul = -2.8f;
    [Range(20f, 80f)] public float objetsAngle = 56f;
    //  Élargi de 70 à 76 : sur un écran de téléphone (9:20), un champ de
    //  70 coupait les colonnes extérieures. C'est la vue la plus serrée
    //  des deux, donc celle qui commande.
    [Range(25f, 100f)] public float objetsChamp = 76f;

    [Tooltip("Le vignettage et le réchauffement d'image. Sur téléphone " +
             "ils faisaient planter le rendu à chaque image — on les " +
             "coupe le temps de trouver pourquoi.")]
    public bool postTraitement = true;

    public enum Vue { Principale, Objets }

    [Tooltip("Quelle vue appliquer dans l'éditeur. En jeu, c'est le code " +
             "qui décidera.")]
    public Vue vueActive = Vue.Principale;

    private VueJeu vue;

    void OnEnable()
    {
        vue = GetComponent<VueJeu>();
        Appliquer();
    }

    // Empreinte de tous les réglages. Sert à ne replacer les objets QUE
    // lorsqu'un curseur a bougé.
    //
    //  Avant, ce script réappliquait la disposition à chaque image de
    //  l'éditeur. Résultat : impossible de déplacer un objet à la main,
    //  il revenait aussitôt à sa place. Le script se battait contre
    //  l'utilisateur. Désormais il ne bouge rien tant qu'on ne touche
    //  pas à un réglage.
    private float empreintePrecedente = float.NaN;

    private float Empreinte()
    {
        float s = 0f;
        s += murRecul * 1.1f + murHauteur * 1.3f;
        s += lumiereForce * 2.3f + lumiereInclinaison * 0.7f + lumiereCote * 0.9f;
        s += ambiance.r * 3.1f + ambiance.g * 3.7f + ambiance.b * 4.1f;
        s += tableLargeur * 1.7f + tableProfondeur * 1.9f + tableEpaisseur * 5.3f;
        s += fusilLongueur * 2.9f + fusilEpaisseur * 6.1f + fusilDecalage * 3.3f;
        s += groupeCentre * 4.3f + groupeEcartX * 4.7f + formatEditeur * 4.9f;
        s += echelleModeles * 5.09f;
        s += mesRangeesCentre * 5.9f + mesRangeesEcart * 6.7f;
        s += sesRangeesCentre * 7.1f + sesRangeesEcart * 7.3f;
        s += tailleObjet * 8.9f;
        s += lampeForce * 3.11f + lampePortee * 3.33f;
        s += plafonnierForce * 3.41f + plafonnierPortee * 3.61f + plafonnierHauteur * 3.83f;
        s += lambrisHaut * 4.01f + lambrisContraste * 4.21f;
        s += fusilRatioTable * 4.43f;
        s += chaiseLargeur * 4.61f + chaiseHaut * 4.79f + chaiseRecul * 4.91f;
        s += chaiseBase * 5.03f + objetAllongement * 5.23f;
        s += couleurTable.r * 11f + couleurTable.g * 13f + couleurTable.b * 17f;
        s += couleurMur.r * 19f + couleurBuste.r * 23f + couleurTete.r * 29f;
        s += couleurDecor.r * 43f + couleurDecor.g * 47f + couleurBois.r * 53f;
        s += lampeCouleur.r * 31f + lampeCouleur.g * 37f + lampeCouleur.b * 41f;
        s += adversaireRecul * 1.3f + adversaireSommet * 2.7f;
        s += tailleTete * 3.9f + largeurBuste * 4.9f + busteBase * 5.1f;
        s += busteEvasement * 5.33f + separationTete * 5.51f;
        s += busteRond ? 5.71f : 0f;
        s += ecartMains * 6.3f + avanceMains * 6.9f + tailleMains * 7.7f;
        s += lampeCote * 1.21f + lampeHauteur * 1.37f + lampeRecul * 1.53f;
        s += cadreCote * 2.11f + etagereCote * 2.31f;
        s += cameraHauteur * 9.1f + cameraRecul * 9.7f
             + cameraAngle * 0.31f + cameraChamp * 0.13f;
        s += objetsHauteur * 10.3f + objetsRecul * 10.9f
             + objetsAngle * 0.37f + objetsChamp * 0.17f;
        s += (int)vueActive * 12.1f;
        return s;
    }

    void Update()
    {
        // En jeu, on ne replace plus rien : les objets bougent alors
        // pour de vraies raisons (le fusil pivote, par exemple).
        if (Application.isPlaying) return;
        if (!appliquerAutomatiquement) return;

        float maintenant = Empreinte();
        if (maintenant == empreintePrecedente) return;   // rien n'a changé

        empreintePrecedente = maintenant;
        Appliquer();
    }

    [ContextMenu("Appliquer maintenant")]
    public void Appliquer()
    {
        if (vue == null) vue = GetComponent<VueJeu>();
        if (vue == null) return;

        // --- La pièce ---
        if (mur != null)
        {
            mur.position = new Vector3(0f, murHauteur * 0.5f - 2f, murRecul);
            mur.localScale = new Vector3(40f, murHauteur, 0.4f);
        }
        if (sol != null)
        {
            sol.position = new Vector3(0f, -1.6f, 2f);
            sol.localScale = new Vector3(40f, 0.4f, 30f);
        }

        // --- La lumière ---
        if (lumiere != null)
        {
            lumiere.intensity = lumiereForce;
            lumiere.transform.rotation = Quaternion.Euler(lumiereInclinaison, lumiereCote, 0f);
        }
        // L'ambiance décide de la couleur des ombres. Laissée par défaut,
        // elle est grise et froide — tout l'inverse de la maquette.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambiance;

        // --- La table ---
        if (vue.table != null)
        {
            vue.table.position = Vector3.zero;
            vue.table.localScale = new Vector3(tableLargeur, tableEpaisseur, tableProfondeur);
            LisserLaTable(vue.table);
        }

        // Le plateau, où tout se pose : MESURÉ, pas supposé. Le maillage
        // de la table fait une unité de haut et il est centré sur zéro,
        // donc son dessus est à la moitié de son épaisseur — pas à son
        // épaisseur. La valeur doublée faisait flotter les objets et
        // enfonçait la moitié basse du fusil dans le bois.
        float dessus = DessusDuPlateau(vue.table);

        // --- Le fusil ---
        if (vue.fusil != null)
        {
            // La longueur suit la table : 60 % de sa profondeur.
            fusilLongueur = tableProfondeur * fusilRatioTable;

            // L'objet Fusil devient une simple ancre, sans forme propre :
            // c'est le modèle assemblé qui porte la géométrie. Il n'est
            // jamais mis à l'échelle — un fusil étiré sur un seul axe
            // donnerait un canon ovale et une crosse écrasée. Il est
            // reconstruit quand ses dimensions changent.
            vue.fusil.position = new Vector3(0f, dessus, fusilDecalage);
            vue.fusil.localScale = Vector3.one;

            // Rotation remise à zéro : l'ancre gardait les 90° de
            // l'époque où elle portait un simple cylindre. Le modèle
            // étant déjà couché le long de Z, ces 90° le redressaient
            // à la verticale.
            vue.fusil.rotation = Quaternion.identity;

            var rendu = vue.fusil.GetComponent<MeshRenderer>();
            if (rendu != null && rendu.enabled) rendu.enabled = false;

            AssurerModeleFusil(vue.fusil);
            AssurerZonesCliquables(vue);

            //  L'embout revient à l'orange. L'hypercharge laisse l'arme
            //  allumée exprès — c'est un état qui dure — mais Appliquer
            //  doit rester une VRAIE remise à zéro, sinon le fusil reste
            //  jaune pour le reste de la séance. C'est exactement le
            //  défaut qui avait laissé la tête de l'adversaire penchée.
            var embout = vue.fusil.GetComponentInChildren<EmboutCharge>(true);
            if (embout != null) embout.Eteindre();
        }

        // --- Les couleurs ---
        Peindre(vue.table, couleurTable);
        // Le fusil n'est plus repeint d'une seule couleur : ses pièces
        // ont chacune la leur — bois, métal, laiton, embout orange.
        Peindre(mur, couleurMur);
        Peindre(sol, couleurSol);

        // Le personnage reste en formes simples : tête, buste et mains
        // d'Unity, peintes. J'avais essayé d'y ajouter du détail —
        // articulations, doigts — et Jabah a tranché : c'était moins
        // bien. La silhouette nue lit mieux à cette distance.
        Peindre(tete, couleurTete);

        // Deux yeux, et rien d'autre. Sans repère sur une sphère lisse,
        // aucun mouvement de tête ne se voit.
        //
        // APPELÉ À CHAQUE FOIS, et pas seulement quand ils manquent :
        // Peindre vient de repasser la tête ET ses enfants en crème, les
        // yeux avec. C'est Modeles.Yeux qui leur rend leur noir.
        Modeles.Yeux(tete);

        //  LE VISAGE DESSINÉ, S'IL EXISTE.
        //
        //  Tant qu'aucune planche n'a été fournie, on garde les deux
        //  points noirs : un crâne parfaitement lisse serait pire que
        //  des yeux sommaires. Dès que le fichier `defaut` arrive, le
        //  plan prend la place et les points s'éteignent.
        var visage = Modeles.Visage(tete);
        bool dessine = VisageAdverse.Disponible();

        if (visage != null) visage.SetActive(dessine);

        var points = tete.Find("Yeux");
        if (points != null) points.gameObject.SetActive(!dessine);

        if (dessine)
        {
            var v = visage.GetComponentInChildren<VisageAdverse>(true);
            if (v != null) v.Montrer(VisageAdverse.DEFAUT);
        }

        Peindre(buste, couleurBuste);
        Peindre(mainGauche, couleurMains);
        Peindre(mainDroite, couleurMains);
        Peindre(maMainGauche, couleurMains);
        Peindre(maMainDroite, couleurMains);

        // Le décor, lui, garde ses modèles assemblés : leurs formes
        // d'origine deviennent des ancres. Elles gardent la position et
        // la taille réglées au curseur — le modèle vient se couler dedans.
        AssurerModeles();
        Peindre(cordon, new Color(0.14f, 0.10f, 0.09f));
        // Le lambris est légèrement plus sombre que le mur. À 0,55 la
        // ligne coupait l'image en deux ; à 0,75 elle donne encore une
        // hauteur au fond sans se remarquer.
        Peindre(lambris, couleurMur * lambrisContraste);

        // --- Le plafonnier : la lumière qui fait tout ---
        if (plafonnier != null)
        {
            plafonnier.type = LightType.Point;
            plafonnier.color = lampeCouleur;
            plafonnier.intensity = plafonnierForce;
            plafonnier.range = plafonnierPortee;
            plafonnier.shadows = LightShadows.Soft;
            plafonnier.shadowStrength = 0.75f;
            // Pile au-dessus du centre de la table.
            plafonnier.transform.position = new Vector3(0f, plafonnierHauteur, 0f);
        }

        // --- La lampe, en vraie source de lumière ---
        if (lumiereLampe != null)
        {
            lumiereLampe.type = LightType.Point;
            lumiereLampe.color = lampeCouleur;
            lumiereLampe.intensity = lampeForce;
            lumiereLampe.range = lampePortee;
            lumiereLampe.shadows = LightShadows.Soft;
            // Juste sous l'abat-jour, pour que la lumière tombe.
            lumiereLampe.transform.position =
                new Vector3(lampeCote, lampeHauteur - 0.35f, lampeRecul);
        }

        // --- Le décor du fond ---
        // La lampe était collée au mur et y projetait une grande ombre
        // ronde qui la faisait ressembler à une soucoupe. On l'avance.
        if (lampe != null)
        {
            lampe.position = new Vector3(lampeCote, lampeHauteur, lampeRecul);
            lampe.localScale = new Vector3(0.7f, 0.4f, 0.7f);
        }
        if (cadre != null)
        {
            cadre.position = new Vector3(cadreCote, 2.5f, murRecul - 0.3f);
            cadre.localScale = new Vector3(0.9f, 0.7f, 0.08f);
        }
        if (etagere != null)
        {
            etagere.position = new Vector3(etagereCote, 1.5f, murRecul - 0.4f);
            etagere.localScale = new Vector3(1.0f, 0.1f, 0.32f);
        }

        // Le fil de la lampe, tendu de l'abat-jour vers le plafond.
        if (cordon != null)
        {
            float hautPlafond = 5.6f;
            float milieu = (lampeHauteur + hautPlafond) * 0.5f;
            cordon.position = new Vector3(lampeCote, milieu, lampeRecul);
            cordon.localScale = new Vector3(0.035f, (hautPlafond - lampeHauteur) * 0.5f, 0.035f);
        }

        // Le lambris court sur toute la longueur du mur. On le place
        // légèrement DEVANT le mur pour éviter que les deux surfaces se
        // disputent le même plan et clignotent.
        if (lambris != null)
        {
            float bas = -3f;
            float hauteur = lambrisHaut - bas;
            lambris.position = new Vector3(0f, bas + hauteur * 0.5f, murRecul - 0.14f);
            lambris.localScale = new Vector3(40f, hauteur, 0.16f);
        }

        // Le dossier de chaise : il doit dépasser derrière les épaules,
        // sinon on ne comprend pas que l'adversaire est assis.
        if (chaise != null)
        {
            float h = Mathf.Max(0.3f, chaiseHaut - chaiseBase);
            chaise.position = new Vector3(0f, chaiseBase + h * 0.5f, chaiseRecul);
            chaise.localScale = new Vector3(chaiseLargeur, h, 0.14f);
            chaise.localRotation = Quaternion.identity;   // l'encaissement la fait basculer
        }

        // --- L'adversaire, en trois blocs plus deux mains ---
        //
        //  La tête est calée sur le sommet, le buste monte jusqu'à elle
        //  et descend sous la ligne de la table. Il n'y a pas de cou :
        //  les deux sphères se touchent, c'est tout.
        if (tete != null)
        {
            float centreTete = adversaireSommet - tailleTete * 0.5f;
            tete.position = new Vector3(0f, centreTete, adversaireRecul);
            tete.localScale = Vector3.one * tailleTete;

            //  ET SON ORIENTATION, sans quoi Appliquer n'est pas une
            //  remise à zéro. Les animations d'encaissement font
            //  basculer la tête ; sans cette ligne elle reste penchée
            //  pour tout le reste de la séance, et l'adversaire regarde
            //  le plafond dans toutes les animations suivantes.
            //
            //  Le défaut ne se voyait presque pas sur une boule lisse —
            //  il a fallu que les yeux montent sur le crâne pour qu'on
            //  s'en aperçoive. C'est exactement ce à quoi ils servent.
            tete.localRotation = Quaternion.identity;

            //  Et sa bulle de bouclier s'éteint. Elle est faite pour
            //  DURER après l'animation qui l'installe — c'est un état —
            //  donc c'est ici, et seulement ici, qu'elle disparaît.
            Modeles.Bulle(tete, false);
            Modeles.Etourdi(tete, false);

            if (buste != null)
            {
                FormerLeBuste(buste);
                buste.localRotation = Quaternion.identity;

                // La tête et le buste sont deux volumes DISTINCTS : au
                // delà de 0,5 de séparation, le bas de la tête se dégage
                // du buste et la silhouette se lit, comme sur la maquette.
                float hautBuste = centreTete - tailleTete * separationTete;
                float hauteur = Mathf.Max(0.4f, hautBuste - busteBase);
                buste.position = new Vector3(0f, busteBase + hauteur * 0.5f, adversaireRecul);
                buste.localScale = new Vector3(largeurBuste, hauteur, largeurBuste * 0.75f);
            }
        }

        // Les quatre mains partagent la même forme et le même écart : ce
        // sont les mêmes mains, vues des deux bouts de la table. Seul le
        // Z change de signe. Écrire le placement une seule fois garantit
        // que régler un curseur les déplace toutes ensemble — sinon la
        // symétrie se perd au premier réglage oublié.
        //  UNE MITAINE, PAS UNE MAIN. 19 cm de long, 13 de large, 9
        //  d'épais — mesuré sur la maquette, et volontairement plus
        //  charnu que le réel (une vraie main fait 9,5 de large et 5
        //  d'épais).
        //
        //  C'est un choix de direction artistique, pas une erreur : la
        //  maquette a des mitaines rondes, et une main anatomiquement
        //  juste paraissait maigre à côté des objets. Ne pas la
        //  « corriger » au nom du réalisme.
        //
        //  La LONGUEUR, elle, reste réaliste. C'est cette main qui devra
        //  empoigner l'avant-bois du fusil : trop courte, aucune prise
        //  ne sera crédible, et ça ne se rattrape pas au moment de
        //  l'animation.
        //
        //      tailleMains = la LARGEUR de la paume
        float avancee = adversaireRecul - (3f - avanceMains);
        //  PARFAITEMENT RONDES. Elles étaient des ovales allongés, une
        //  mitaine vue de dessus. Jabah a tranché pour une seule forme,
        //  la plus simple : une bille. Ce qui compte n'est plus de faire
        //  main, c'est d'avoir la bonne taille à côté d'un objet de
        //  trente centimètres et sur l'avant-bois du fusil.
        var formeMain = Vector3.one * tailleMains;
        float hauteurMain = dessus + tailleMains * 0.5f;

        PoserMain(mainGauche, -ecartMains, hauteurMain, avancee, formeMain);
        PoserMain(mainDroite, ecartMains, hauteurMain, avancee, formeMain);

        // Les miennes sont BIEN plus près de la caméra que celles d'en
        // face. Au même écart en mètres, la perspective les projette
        // beaucoup plus loin sur les côtés et elles sortent du cadre —
        // symétriques dans le monde, coupées à l'écran.
        //
        // On les ramène donc juste à l'intérieur, avec la règle déjà
        // mesurée et vérifiée pour les emplacements. Tant qu'elles
        // tiennent, elles restent à l'écart voulu.
        //
        // Et elles passent DEVANT ma rangée la plus proche : à la place
        // symétrique exacte, elles se posaient sur mes propres objets.
        // Devant, elles bordent l'image sans rien cacher de ce que je
        // dois pouvoir choisir.
        float maRangeeProche = mesRangeesCentre - mesRangeesEcart * 0.5f;
        float monZ = Mathf.Min(-avancee,
                               maRangeeProche - tailleObjet * objetAllongement * 0.5f
                                              - tailleMains * 0.8f);

        // Et elles se rapprochent du MILIEU du bord, dans le vide qui
        // sépare le fusil de ma colonne intérieure. Aux coins, elles
        // longeaient la rangée d'objets et finissaient toujours par en
        // mordre un ; entre les deux tas, il n'y a rien à cacher.
        float colonneInterieure = groupeCentre - groupeEcartX * 0.5f;
        float bordDuFusil = 0.40f;
        float bordDesObjets = colonneInterieure - tailleObjet * 0.5f - tailleMains * 0.5f;

        float monEcart = Mathf.Min(
            Mathf.Max(bordDuFusil, (bordDuFusil + bordDesObjets) * 0.5f),
            LimiteLaterale(monZ));

        PoserMain(maMainGauche, -monEcart, hauteurMain, monZ, formeMain);
        PoserMain(maMainDroite, monEcart, hauteurMain, monZ, formeMain);

        //  LES ETIQUETTES SUIVENT LE PLACEMENT DES MAINS, et jamais
        //  l inverse : posees avant, elles suivraient une main qui n a
        //  pas encore sa place. `Poser` ne fait rien si l etiquette
        //  existe deja — `Appliquer` repasse a chaque coup de curseur.
        if (lettresSurLesMains)
        {
            LettresMains.Poser(mainGauche);
            LettresMains.Poser(mainDroite);
            LettresMains.Poser(maMainGauche);
            LettresMains.Poser(maMainDroite);
        }
        else
        {
            LettresMains.Retirer(mainGauche);
            LettresMains.Retirer(mainDroite);
            LettresMains.Retirer(maMainGauche);
            LettresMains.Retirer(maMainDroite);
        }

        // --- Les seize emplacements, en deux carrés de 2×2 par joueur ---
        PlacerCarres(vue.mesCases,
                     mesRangeesCentre + mesRangeesEcart * 0.5f,
                     mesRangeesCentre - mesRangeesEcart * 0.5f, dessus);
        PlacerCarres(vue.sesCases,
                     sesRangeesCentre + sesRangeesEcart * 0.5f,
                     sesRangeesCentre - sesRangeesEcart * 0.5f, dessus);

        // --- La caméra ---
        PlacerCamera(vueActive);
    }

    // Applique l'un des deux réglages de caméra. Le jour où les
    // transitions arriveront, c'est cette méthode qu'on interpolera
    // entre les deux vues au lieu d'y sauter d'un coup.
    public void PlacerCamera(Vue quelle)
    {
        var cam = Camera.main;
        if (cam == null) return;

        // Ma bulle de bouclier est accrochée à la caméra : elle s'éteint
        // avec le reste, sinon elle survivrait à toutes les animations
        // suivantes.
        Modeles.Bulle(cam.transform, false);

        float h = quelle == Vue.Objets ? objetsHauteur : cameraHauteur;
        float r = quelle == Vue.Objets ? objetsRecul : cameraRecul;
        float a = quelle == Vue.Objets ? objetsAngle : cameraAngle;
        float c = quelle == Vue.Objets ? objetsChamp : cameraChamp;

        cam.transform.position = new Vector3(0f, h, r);
        cam.transform.rotation = Quaternion.Euler(a, 0f, 0f);
        cam.fieldOfView = c;

        // Le post-traitement se règle ici pour qu'un seul interrupteur
        // suffise à l'éteindre partout, y compris dans la compilation.
        var donnees = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (donnees != null) donnees.renderPostProcessing = postTraitement;
    }

    // ------------------------------------------------------------
    //  Une table vraiment ronde
    // ------------------------------------------------------------
    //  Le cylindre fourni par Unity n'a que vingt côtés. Étiré à six
    //  unités de large, ses facettes deviennent visibles : le bord de
    //  la table ressemble à un polygone et non à un ovale. On lui
    //  fabrique donc une forme à 96 côtés, indiscernable d'une courbe.

    private const int COTES = 96;
    private static Mesh mailleLisse;
    private static Mesh mailleBuste;

    private void LisserLaTable(Transform table)
    {
        var filtre = table.GetComponent<MeshFilter>();
        if (filtre == null) return;
        if (filtre.sharedMesh != null && filtre.sharedMesh.name == "TableLisse") return;

        if (mailleLisse == null) mailleLisse = FabriquerCylindre(COTES, 0.5f, 0.5f, "TableLisse");
        filtre.sharedMesh = mailleLisse;

        // Le collisionneur doit suivre, sinon les clics tombent à côté.
        var col = table.GetComponent<MeshCollider>();
        if (col != null) col.sharedMesh = mailleLisse;
    }

    // ------------------------------------------------------------
    //  Le buste en tronc de cône
    // ------------------------------------------------------------
    //  Une sphère donnait un dôme large et bas : la tête paraissait
    //  posée sur un ballon, sans épaules. Un tronc de cône — étroit en
    //  haut, large en bas — crée le décrochement d'épaules qui manquait,
    //  et c'est exactement la silhouette de la référence.

    private static float evasementFait = -1f;
    private static Mesh mailleSphere;

    private void FormerLeBuste(Transform t)
    {
        var filtre = t.GetComponent<MeshFilter>();
        if (filtre == null) return;

        // Buste arrondi : on remet la sphère d'origine. Le cône aux
        // flancs droits donnait des épaules trop dures et anguleuses ;
        // la maquette montre des épaules molles.
        if (busteRond)
        {
            if (mailleSphere == null)
            {
                var temoin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mailleSphere = temoin.GetComponent<MeshFilter>().sharedMesh;
                DestroyImmediate(temoin);
            }
            if (filtre.sharedMesh != mailleSphere) filtre.sharedMesh = mailleSphere;
            return;
        }

        if (mailleBuste == null || evasementFait != busteEvasement)
        {
            mailleBuste = FabriquerCylindre(48, 0.5f * busteEvasement, 0.5f, "Buste");
            evasementFait = busteEvasement;
            filtre.sharedMesh = mailleBuste;
        }
        else if (filtre.sharedMesh == null || filtre.sharedMesh.name != "Buste")
        {
            filtre.sharedMesh = mailleBuste;
        }

        var col = t.GetComponent<MeshCollider>();
        if (col != null) col.sharedMesh = mailleBuste;
    }

    // Un cylindre de hauteur 1 dont on choisit les rayons du haut et du
    // bas. Rayons égaux : un cylindre droit, comme celui d'Unity, donc
    // les échelles déjà réglées restent valables.
    private static Mesh FabriquerCylindre(int cotes, float rayonHaut, float rayonBas, string nom)
    {
        var sommets = new List<Vector3>();
        var normales = new List<Vector3>();
        var triangles = new List<int>();

        // Le dessus.
        int centreHaut = sommets.Count;
        sommets.Add(new Vector3(0f, 0.5f, 0f));
        normales.Add(Vector3.up);
        for (int i = 0; i <= cotes; i++)
        {
            float a = i / (float)cotes * Mathf.PI * 2f;
            sommets.Add(new Vector3(Mathf.Cos(a) * rayonHaut, 0.5f, Mathf.Sin(a) * rayonHaut));
            normales.Add(Vector3.up);
        }
        for (int i = 0; i < cotes; i++)
        {
            triangles.Add(centreHaut);
            triangles.Add(centreHaut + i + 2);
            triangles.Add(centreHaut + i + 1);
        }

        // Le dessous.
        int centreBas = sommets.Count;
        sommets.Add(new Vector3(0f, -0.5f, 0f));
        normales.Add(Vector3.down);
        for (int i = 0; i <= cotes; i++)
        {
            float a = i / (float)cotes * Mathf.PI * 2f;
            sommets.Add(new Vector3(Mathf.Cos(a) * rayonBas, -0.5f, Mathf.Sin(a) * rayonBas));
            normales.Add(Vector3.down);
        }
        for (int i = 0; i < cotes; i++)
        {
            triangles.Add(centreBas);
            triangles.Add(centreBas + i + 1);
            triangles.Add(centreBas + i + 2);
        }

        // La tranche. Quand les deux rayons diffèrent, elle est inclinée :
        // la normale doit suivre cette pente, sinon la lumière glisse
        // dessus comme sur un mur droit et le volume disparaît.
        float pente = (rayonBas - rayonHaut);
        var incline = new Vector2(1f, pente).normalized;

        int debutCote = sommets.Count;
        for (int i = 0; i <= cotes; i++)
        {
            float a = i / (float)cotes * Mathf.PI * 2f;
            float cx = Mathf.Cos(a);
            float cz = Mathf.Sin(a);
            var n = new Vector3(cx * incline.x, incline.y, cz * incline.x).normalized;

            sommets.Add(new Vector3(cx * rayonHaut, 0.5f, cz * rayonHaut));
            normales.Add(n);
            sommets.Add(new Vector3(cx * rayonBas, -0.5f, cz * rayonBas));
            normales.Add(n);
        }
        for (int i = 0; i < cotes; i++)
        {
            int a = debutCote + i * 2;
            triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + 2);
            triangles.Add(a + 2); triangles.Add(a + 1); triangles.Add(a + 3);
        }

        var m = new Mesh { name = nom };
        m.SetVertices(sommets);
        m.SetNormals(normales);
        m.SetTriangles(triangles, 0);
        m.RecalculateBounds();
        return m;
    }

    // La palette des sept objets, telle que VueJeu l'utilise en jeu.
    private static readonly Color[] PALETTE =
    {
        new Color(0.91f, 0.84f, 0.69f),  // loupe
        new Color(0.35f, 0.72f, 0.91f),  // soda
        new Color(0.96f, 0.77f, 0.26f),  // hypercharge
        new Color(0.73f, 0.76f, 0.80f),  // menottes
        new Color(0.49f, 0.85f, 0.76f),  // bouclier
        new Color(0.35f, 0.38f, 0.41f),  // téléphone
        new Color(0.24f, 0.61f, 0.88f),  // inverseur
    };

    private static Color CouleurApercu(int slot)
    {
        return PALETTE[slot % PALETTE.Length];
    }

    // ------------------------------------------------------------
    //  Peinture
    // ------------------------------------------------------------
    //  Les matières sont gardées en mémoire et partagées : en fabriquer
    //  une neuve à chaque passage remplirait la mémoire de l'éditeur.

    private readonly Dictionary<Color, Material> matieres = new Dictionary<Color, Material>();

    private void Peindre(Transform t, Color c)
    {
        if (t == null) return;

        Material m;
        if (!matieres.TryGetValue(c, out m))
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            // Des matières mates : le brillant par défaut donne un
            // aspect plastique qui tue la chaleur du bois.
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.12f);
            matieres[c] = m;
        }

        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (Rapporte(r.transform, t)) continue;
            r.sharedMaterial = m;
        }
    }

    // ------------------------------------------------------------
    //  CE QUI EST ACCROCHÉ AU PERSONNAGE NE SE REPEINT PAS
    // ------------------------------------------------------------
    //  Peindre parcourt TOUTE la descendance, et ça m'a coûté trois
    //  fois : les yeux de l'adversaire sont partis en crème et il a
    //  joué sans visage pendant des planches entières ; sa bulle de
    //  bouclier est sortie beige et opaque ; et les codes gravés sur
    //  les mains auraient disparu de la même façon.
    //
    //  La règle est donc écrite une bonne fois : tout ce qu'on accroche
    //  à un personnage garde sa propre couleur. Les postiches de rendu
    //  — contours, pochoirs, doublures — sont dans la même liste, pour
    //  la même raison.

    private static readonly string[] PAS_REPEINT =
        { "Yeux", "Visage", "Marque", "Bulle", "Etourdi", "Pochoir", "Contour",
          "Devant", "Halo", "Lettres" };

    private static bool Rapporte(Transform quoi, Transform racine)
    {
        for (var t = quoi; t != null && t != racine; t = t.parent)
        {
            for (int i = 0; i < PAS_REPEINT.Length; i++)
                if (t.name == PAS_REPEINT[i]) return true;
        }
        return false;
    }

    // ------------------------------------------------------------
    //  La limite de largeur, calculée et non devinée
    // ------------------------------------------------------------
    //  Jusqu'à quel écart du centre un emplacement peut-il aller sans
    //  sortir de l'écran ? La réponse dépend de la caméra, du format de
    //  l'écran, de la profondeur de la rangée et de la taille de l'objet.
    //
    //  J'ai refait ce calcul à la main quatre fois de suite en me
    //  trompant à chaque fois de quelques millièmes — une fois en
    //  confondant marge en unités du monde et marge en fraction d'écran.
    //  Il est donc écrit ici une bonne fois, et le placement s'y plie
    //  tout seul.
    //
    //  Deux subtilités qui m'avaient échappé :
    //   - c'est le coin AVANT du rectangle qui compte, plus proche de la
    //     caméra que son centre, donc là où le champ est le plus étroit ;
    //   - la contrainte doit tenir pour les DEUX caméras et sur l'écran
    //     le plus allongé, pas seulement sur le cas confortable.

    [Tooltip("Format d'écran visé dans l'éditeur. En jeu, on utilise le " +
             "format RÉEL du téléphone : chacun profite de toute sa " +
             "largeur au lieu d'être bridé par le pire cas.")]
    [Range(0.35f, 0.6f)] public float formatEditeur = 0.45f;

    private const float MARGE_BORD = 0.025f;   // 2,5 % de chaque côté

    // Le format réellement disponible. C'est ce qui change tout : en
    // dimensionnant pour le pire téléphone imaginable (0,42), je privais
    // tous les autres de 7 % de largeur — pour un gain invisible sur un
    // modèle que Jabah n'a même pas.
    //
    // Comme la limite est calculée et non écrite en dur, un téléphone
    // très allongé verra simplement ses objets se resserrer tout seuls
    // au lieu de les voir sortir de l'écran.
    private float FormatEcran()
    {
        if (Application.isPlaying && Screen.height > 0)
        {
            return (float)Screen.width / Screen.height;
        }
        return formatEditeur;
    }

    private float LimiteLaterale(float zCentreRangee)
    {
        float format = FormatEcran();
        float coinAvant = zCentreRangee - tailleObjet * objetAllongement * 0.5f;
        float limite = float.MaxValue;

        for (int v = 0; v < 2; v++)
        {
            float ch = v == 0 ? cameraHauteur : objetsHauteur;
            float cr = v == 0 ? cameraRecul : objetsRecul;
            float ca = v == 0 ? cameraAngle : objetsAngle;
            float cc = v == 0 ? cameraChamp : objetsChamp;

            float t = ca * Mathf.Deg2Rad;
            float profondeur = (0.24f - ch) * -Mathf.Sin(t) + (coinAvant - cr) * Mathf.Cos(t);
            if (profondeur <= 0.05f) continue;

            float demiLargeur = profondeur * Mathf.Tan(cc * Mathf.Deg2Rad * 0.5f) * format;

            // (1 - 2*marge) parce que la marge se compte de chaque côté
            // de l'écran, en fraction — c'est là que je me trompais.
            float max = demiLargeur * (1f - 2f * MARGE_BORD) - tailleObjet * 0.5f;
            limite = Mathf.Min(limite, max);
        }

        return limite == float.MaxValue ? 10f : limite;
    }

    // Deux carrés de 2×2, un de chaque côté du fusil.
    //
    //      [0] [1]                    [4] [5]     <- rangée du fond
    //      [2] [3]       FUSIL        [6] [7]     <- rangée proche
    //
    private void PlacerCarres(Transform[] cases, float zFond, float zProche, float dessus)
    {
        if (cases == null) return;

        float hauteurObjet = tailleObjet * 0.62f;
        float y = dessus + hauteurObjet * 0.5f;

        for (int slot = 0; slot < cases.Length; slot++)
        {
            if (cases[slot] == null) continue;

            bool carreGauche = slot < 4;
            int dansLeCarre = slot % 4;

            // Dans chaque carré, l'intérieur est le côté qui touche le fusil.
            bool colonneInt = carreGauche
                ? (dansLeCarre % 2 == 1)
                : (dansLeCarre % 2 == 0);

            float z = dansLeCarre < 2 ? zFond : zProche;

            // Le milieu du carré, puis un demi-écart de part et d'autre.
            float centre = groupeCentre;
            float demiEcart = groupeEcartX * 0.5f;

            // Si la colonne extérieure sortait de l'écran, on rapproche
            // TOUT le groupe du centre plutôt que d'écraser son écart :
            // les quatre objets doivent rester un carré, pas devenir un
            // trapèze.
            float limite = LimiteLaterale(z);
            if (centre + demiEcart > limite) centre = limite - demiEcart;

            float distance = centre + (colonneInt ? -1f : 1f) * demiEcart;
            float x = (carreGauche ? -1f : 1f) * distance;

            // L'emplacement lui-même n'est plus mis à l'échelle : il
            // porte maintenant de vrais modèles, et une échelle non
            // uniforme les déformerait. Sa zone tactile est réglée par
            // la TAILLE de son collisionneur, pas par son échelle.
            cases[slot].position = new Vector3(x, y - hauteurObjet * 0.5f, z);
            cases[slot].localScale = Vector3.one;

            PreparerEmplacement(cases[slot], hauteurObjet);

            // Hors jeu, chaque emplacement montre un objet du catalogue
            // pour que l'aperçu ressemble à une vraie partie. En jeu,
            // VueJeu reprend la main et affiche ce que le joueur tient.
            if (!Application.isPlaying)
            {
                MontrerModele(cases[slot], apercuColore ? ObjetApercu(slot) : null);
            }
        }
    }

    // Le dessus du plateau, lu sur la géométrie réelle. Une seule ligne
    // fausse ici décale TOUT ce qui est posé sur la table.
    private static float DessusDuPlateau(Transform table)
    {
        if (table != null)
        {
            var r = table.GetComponent<Renderer>();
            if (r != null) return r.bounds.max.y;
        }
        return 0.05f;
    }

    // ------------------------------------------------------------
    //  Les modèles du mannequin et du décor
    // ------------------------------------------------------------
    //  Chacun remplace une forme brute d'Unity par un petit assemblage.
    //  L'ancre garde sa position, sa taille et sa rotation : seul son
    //  affichage est éteint. Rien de la composition validée ne bouge.
    //
    //  Refaits seulement quand leur couleur change, sinon on
    //  reconstruirait une trentaine de pièces à chaque image.

    private string modelesFaits = "";

    private void AssurerModeles()
    {
        // Le personnage revient aux formes nues. Si des modèles y traînent
        // encore — la scène a été enregistrée avec —, on les enlève et on
        // rallume la forme d'origine.
        Denuder(tete, "ModeleTete");
        Denuder(buste, "ModeleBuste");
        Denuder(mainGauche, "ModeleMain");
        Denuder(mainDroite, "ModeleMain");

        string empreinte = "" + couleurDecor + couleurBois + lampeCouleur;

        bool complet = Porte(chaise, "ModeleChaise") && Porte(lampe, "ModeleLampe")
                    && Porte(cadre, "ModeleCadre") && Porte(etagere, "ModeleEtagere");

        if (complet && modelesFaits == empreinte) return;

        Remplacer(chaise, "ModeleChaise", a => Modeles.Chaise(a, couleurBois));
        Remplacer(lampe, "ModeleLampe", a => Modeles.Lampe(a, lampeCouleur));
        Remplacer(cadre, "ModeleCadre", a => Modeles.Cadre(a, couleurDecor));
        Remplacer(etagere, "ModeleEtagere", a => Modeles.Etagere(a, couleurDecor));

        modelesFaits = empreinte;
    }

    private static void PoserMain(Transform main, float x, float y, float z, Vector3 forme)
    {
        if (main == null) return;
        main.position = new Vector3(x, y, z);
        main.localScale = forme;

        //  L'orientation aussi : les animations font tourner les mains
        //  (les menottes, le soda), et sans remise à zéro elles restent
        //  de travers pour tout ce qui suit.
        main.localRotation = Quaternion.identity;
    }

    private static bool Porte(Transform ancre, string nomModele)
    {
        return ancre == null || ancre.Find(nomModele) != null;
    }

    // Enlève un modèle assemblé et rend sa forme d'origine visible.
    // Sans ça, revenir en arrière laisserait un objet éteint dans la
    // scène et on chercherait longtemps pourquoi il ne s'affiche plus.
    private void Denuder(Transform ancre, string nomModele)
    {
        if (ancre == null) return;

        var modele = ancre.Find(nomModele);
        if (modele != null)
        {
            if (Application.isPlaying) Destroy(modele.gameObject);
            else DestroyImmediate(modele.gameObject);
        }

        var rendu = ancre.GetComponent<MeshRenderer>();
        if (rendu != null && !rendu.enabled) rendu.enabled = true;
    }

    private void Remplacer(Transform ancre, string nomModele,
                           System.Func<Transform, GameObject> fabrique)
    {
        if (ancre == null) return;

        var ancien = ancre.Find(nomModele);
        if (ancien != null)
        {
            if (Application.isPlaying) Destroy(ancien.gameObject);
            else DestroyImmediate(ancien.gameObject);
        }

        // La forme d'origine s'éteint mais reste : c'est elle qui porte
        // la position et l'échelle, et c'est elle que les curseurs de
        // l'inspecteur pilotent.
        var rendu = ancre.GetComponent<MeshRenderer>();
        if (rendu != null && rendu.enabled) rendu.enabled = false;

        fabrique(ancre);
    }

    // ------------------------------------------------------------
    //  LES ZONES CLIQUABLES
    // ------------------------------------------------------------
    //  LE DÉFAUT QUI RENDAIT LE JEU INJOUABLE, ET QU'AUCUN REGARD
    //  N'AURAIT TROUVÉ.
    //
    //  La table portait une CapsuleCollider héritée du cylindre
    //  d'origine. Unity écrase une capsule en SPHÈRE dès que sa hauteur
    //  passe sous deux fois son rayon — et la table est mise à
    //  l'échelle (6 ; 0,1 ; 4,6), donc rayon 3 pour une hauteur 0,2.
    //
    //  Résultat : une sphère invisible de trois unités de rayon,
    //  centrée sur la table, qui contenait les seize emplacements ET le
    //  fusil. Chaque rayon lancé depuis la caméra la touchait EN
    //  PREMIER. Le code de clic était juste, il ne recevait jamais rien.
    //
    //  Une boîte à la place, et tout redevient atteignable. Elle est
    //  refaite ici à chaque Appliquer plutôt que réglée à la main dans
    //  la scène : une valeur posée à la main se reperd.

    private void AssurerZonesCliquables(VueJeu vue)
    {
        //  LA TABLE : une boîte de taille 1, donc exactement le volume
        //  de la table une fois son échelle appliquée.
        if (vue.table != null)
        {
            foreach (var c in vue.table.GetComponents<Collider>())
                if (!(c is BoxCollider) && c.enabled) c.enabled = false;

            var boite = vue.table.GetComponent<BoxCollider>();
            if (boite == null) boite = vue.table.gameObject.AddComponent<BoxCollider>();
            boite.enabled = true;
            boite.center = Vector3.zero;
            boite.size = Vector3.one;
        }

        //  LE FUSIL : sa capsule était dressée à la verticale alors que
        //  l'arme est couchée le long de Z. La zone cliquable ne
        //  correspondait pas à la forme visible.
        if (vue.fusil != null)
        {
            foreach (var c in vue.fusil.GetComponents<Collider>())
                if (!(c is CapsuleCollider) && c.enabled) c.enabled = false;

            var pilule = vue.fusil.GetComponent<CapsuleCollider>();
            if (pilule == null) pilule = vue.fusil.gameObject.AddComponent<CapsuleCollider>();
            pilule.enabled = true;
            pilule.direction = 2;                       // couchée le long de Z
            pilule.radius = fusilEpaisseur * 0.55f;
            pilule.height = fusilLongueur * 1.06f;
            pilule.center = new Vector3(0f, fusilEpaisseur * 0.35f, 0f);
        }
    }

    // ------------------------------------------------------------
    //  Le modèle du fusil
    // ------------------------------------------------------------
    //  Reconstruit seulement quand ses dimensions changent : c'est une
    //  quinzaine de pièces, inutile de les refaire à chaque curseur
    //  qu'on bouge.

    private float fusilFait = -1f;

    private void AssurerModeleFusil(Transform ancre)
    {
        float empreinte = fusilLongueur * 1000f + fusilEpaisseur;
        var existant = ancre.Find("ModeleFusil");

        if (existant != null && Mathf.Approximately(fusilFait, empreinte)) return;

        if (existant != null)
        {
            if (Application.isPlaying) Destroy(existant.gameObject);
            else DestroyImmediate(existant.gameObject);
        }

        Modeles.Fusil(ancre, fusilLongueur, fusilEpaisseur);
        fusilFait = empreinte;
    }

    // ------------------------------------------------------------
    //  Un emplacement : une zone tactile et sept modèles
    // ------------------------------------------------------------
    //  Les sept objets sont fabriqués une fois pour toutes sous chaque
    //  emplacement, et on n'en montre qu'un. C'est plus d'objets dans
    //  la scène, mais aucune création ni destruction pendant la partie —
    //  et à ce niveau de détail, le coût est nul.

    private void PreparerEmplacement(Transform slot, float hauteurObjet)
    {
        // Le cube gris d'origine disparaît, mais son collisionneur reste :
        // c'est lui qui reçoit le doigt.
        var rendu = slot.GetComponent<MeshRenderer>();
        if (rendu != null && rendu.enabled) rendu.enabled = false;

        var boite = slot.GetComponent<BoxCollider>();
        if (boite != null)
        {
            boite.center = new Vector3(0f, hauteurObjet * 0.5f, 0f);
            boite.size = new Vector3(tailleObjet, hauteurObjet,
                                     tailleObjet * objetAllongement);
        }

        // Les modèles vivent dans la scène et n'y sont fabriqués qu'une
        // fois. Si leur code a changé depuis — Modeles.Version a monté —
        // on efface les anciens pour les refaire. Sans ça, corriger une
        // forme dans Modeles.cs ne changerait jamais rien à l'écran.
        string marque = "modeles-v" + Modeles.Version;
        if (slot.Find(marque) == null)
        {
            for (int i = slot.childCount - 1; i >= 0; i--)
            {
                var vieux = slot.GetChild(i).gameObject;
                if (!vieux.name.StartsWith("Modele_") && !vieux.name.StartsWith("modeles-v")) continue;
                if (Application.isPlaying) Destroy(vieux); else DestroyImmediate(vieux);
            }

            var temoin = new GameObject(marque);
            temoin.transform.SetParent(slot, false);
        }

        // Les modèles manquants sont fabriqués ; les autres laissés en place.
        foreach (var id in Items.AllIds)
        {
            var m = slot.Find("Modele_" + id);
            if (m == null) m = Modeles.Objet(id, slot).transform;

            //  ON REMET AUSSI LEUR PLACE À ZÉRO, et pas seulement leur
            //  taille. Une animation qui déplace un objet — la canette
            //  qu'on porte à la bouche, l'inverseur qu'on lève — le
            //  laissait là où elle l'avait mis, POUR TOUJOURS. On
            //  retrouvait l'adversaire menotté trois animations plus
            //  tard, et un inverseur géant en travers de la table.
            //
            //  Appliquer() doit être une vraie remise à zéro : c'est ce
            //  sur quoi comptent les planches et l'outil de test.
            m.localPosition = Vector3.zero;
            m.localRotation = Quaternion.identity;

            // Les modèles suivent la taille de l'emplacement : changer
            // tailleObjet les redimensionne au lieu de les laisser
            // flotter dans une case devenue trop grande.
            float k = echelleModeles * (tailleObjet / 0.31f);
            m.localScale = new Vector3(k, k, k);

            //  ET L'ÉTAT INTERNE, PAS SEULEMENT LA TRANSFORMATION.
            //  Les trois lignes ci-dessus ne touchent que la RACINE du
            //  modèle. Ce qu'une animation a allumé à l'intérieur y
            //  reste : interrompre la révélation du téléphone laissait
            //  son écran affiché pour toujours — dans l'aperçu, dans
            //  toutes les planches suivantes, et sur l'écran de
            //  l'ADVERSAIRE, où c'est une fuite d'information et non un
            //  défaut d'affichage.
            //
            //  Le « true » est indispensable : six modèles sur sept sont
            //  éteints à tout instant, et une recherche ordinaire ne les
            //  verrait pas.
            foreach (var ecran in m.GetComponentsInChildren<EcranTelephone>(true))
                ecran.Eteindre();
        }
    }

    // Montre le modèle demandé et cache les six autres. Passer null les
    // cache tous — c'est le cas d'un emplacement vide.
    public static void MontrerModele(Transform slot, string itemId)
    {
        if (slot == null) return;

        foreach (var id in Items.AllIds)
        {
            var m = slot.Find("Modele_" + id);
            if (m == null) continue;

            bool visible = id == itemId;
            if (m.gameObject.activeSelf != visible) m.gameObject.SetActive(visible);
        }
    }

    // Pour l'aperçu dans l'éditeur : un objet différent par emplacement,
    // pour juger la lisibilité de la table d'un coup d'œil.
    private static string ObjetApercu(int slot)
    {
        return Items.AllIds[slot % Items.AllIds.Count];
    }

    // ------------------------------------------------------------
    //  Un repère visuel dans la vue Scene
    // ------------------------------------------------------------
    //  Dessine le bord de la table et les seize emplacements même
    //  quand les objets sont cachés. Ça évite de placer un objet
    //  dans le vide sans s'en rendre compte.

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.6f);

        float rx = tableLargeur * 0.5f;
        float rz = tableProfondeur * 0.5f;
        Vector3 precedent = new Vector3(rx, tableEpaisseur, 0f);

        for (int i = 1; i <= 64; i++)
        {
            float a = i / 64f * Mathf.PI * 2f;
            var p = new Vector3(Mathf.Cos(a) * rx, tableEpaisseur, Mathf.Sin(a) * rz);
            Gizmos.DrawLine(precedent, p);
            precedent = p;
        }
    }
}
