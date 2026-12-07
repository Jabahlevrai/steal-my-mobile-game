// ============================================================
//  LE DÉCOR PROVISOIRE
// ------------------------------------------------------------
//  Fabrique les cubes gris : la table, le fusil, l'adversaire et
//  les seize emplacements d'objets.
//
//  Utilisé à deux endroits :
//   - par le menu BLANKSHOT > Construire la scène grise, qui les
//     pose une fois pour toutes DANS la scène (tu peux alors les
//     déplacer et les remplacer à la souris) ;
//   - par VueJeu en filet de sécurité, si la scène est vide.
//
//  Ce fichier entier disparaîtra quand tous les cubes auront été
//  remplacés par de vrais modèles.
// ============================================================

using UnityEngine;

public class Decor
{
    public Transform table;
    public Transform fusil;
    public Transform adversaire;
    public Transform[] mesCases = new Transform[8];
    public Transform[] sesCases = new Transform[8];

    // La pièce. Sans elle, tout flotte dans le noir et on ne peut
    // juger ni les proportions ni la lumière.
    public Transform mur;
    public Transform sol;

    // Le personnage, façon Buckshot Roulette : une tête ronde posée sur
    // un buste, sans cou, sans bras, et deux mains qui flottent.
    // Chaque partie est un bloc rigide — c'est ce qui rendra les
    // animations faisables sans squelette ni cinématique inverse.
    public Transform tete;
    public Transform buste;
    public Transform mainGauche;
    public Transform mainDroite;

    // De quoi meubler le haut de l'image, qui paraissait vide.
    public Transform lampe;
    public Transform cordon;    // le fil qui pend du plafond
    public Transform cadre;
    public Transform etagere;
    public Transform lambris;   // la bande horizontale au bas du mur
    public Transform chaise;    // le dossier visible derrière l'adversaire
}

public static class DecorProvisoire
{
    // Le joueur humain est devant la caméra, l'adversaire en face.
    public const int MOI = 0;

    private static Material Matiere(Color c)
    {
        // Le projet est en URP : le nuanceur classique donnerait du rose.
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        return m;
    }

    private static GameObject Forme(PrimitiveType type, string nom, Transform parent,
                                    Vector3 pos, Vector3 echelle, Color couleur)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = nom;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = echelle;
        go.GetComponent<Renderer>().sharedMaterial = Matiere(couleur);
        return go;
    }

    public static Decor Fabriquer(Transform parent)
    {
        var d = new Decor();

        // --- La pièce ---
        // Un mur derrière et un sol dessous. Ce sont deux cubes, mais ils
        // font toute la différence : sans eux, le décor n'a ni fond ni
        // repère, et la lumière n'a rien à éclairer.
        d.mur = Forme(PrimitiveType.Cube, "Mur", parent,
                      new Vector3(0, 5f, 8f), new Vector3(40f, 14f, 0.4f),
                      new Color(0.42f, 0.20f, 0.19f)).transform;

        d.sol = Forme(PrimitiveType.Cube, "Sol", parent,
                      new Vector3(0, -1.6f, 2f), new Vector3(40f, 0.4f, 30f),
                      new Color(0.26f, 0.13f, 0.13f)).transform;

        // La table : un cylindre écrasé, allongé vers le joueur.
        d.table = Forme(PrimitiveType.Cylinder, "Table", parent,
                        new Vector3(0, 0, 0), new Vector3(6f, 0.1f, 4.6f),
                        new Color(0.55f, 0.55f, 0.55f)).transform;

        // --- L'adversaire ---
        // Un objet vide qui sert de parent : la tête, le buste et les
        // mains sont ses enfants. Ça permet de le déplacer d'un bloc,
        // et plus tard d'animer chaque partie séparément.
        var advGo = new GameObject("Adversaire");
        advGo.transform.SetParent(parent, false);
        d.adversaire = advGo.transform;

        var corps = new Color(0.45f, 0.45f, 0.48f);

        // Le buste : sa base descend sous la ligne du bord de la table,
        // donc on n'en voit que la partie haute — comme quelqu'un d'assis.
        d.buste = Forme(PrimitiveType.Sphere, "Buste", d.adversaire,
                        new Vector3(0, 0.35f, 3.0f), new Vector3(1.5f, 1.6f, 1.15f),
                        corps).transform;

        // La tête, posée directement sur le buste : pas de cou.
        d.tete = Forme(PrimitiveType.Sphere, "Tete", d.adversaire,
                       new Vector3(0, 1.62f, 3.0f), new Vector3(1.2f, 1.2f, 1.2f),
                       corps).transform;

        // Les mains, détachées du corps, posées sur la table.
        d.mainGauche = Forme(PrimitiveType.Sphere, "MainGauche", d.adversaire,
                             new Vector3(-0.78f, 0.27f, 2.05f), new Vector3(0.34f, 0.26f, 0.4f),
                             corps).transform;
        d.mainDroite = Forme(PrimitiveType.Sphere, "MainDroite", d.adversaire,
                             new Vector3(0.78f, 0.27f, 2.05f), new Vector3(0.34f, 0.26f, 0.4f),
                             corps).transform;

        // --- De quoi meubler le haut de l'image ---
        d.lampe = Forme(PrimitiveType.Sphere, "Lampe", parent,
                        new Vector3(-1.9f, 3.1f, 4.4f), new Vector3(0.9f, 0.5f, 0.9f),
                        new Color(0.95f, 0.78f, 0.42f)).transform;

        d.cadre = Forme(PrimitiveType.Cube, "Cadre", parent,
                        new Vector3(2.3f, 2.6f, 5.25f), new Vector3(0.9f, 0.7f, 0.08f),
                        new Color(0.62f, 0.52f, 0.40f)).transform;

        d.etagere = Forme(PrimitiveType.Cube, "Etagere", parent,
                          new Vector3(3.6f, 1.7f, 5.15f), new Vector3(1.4f, 0.1f, 0.35f),
                          new Color(0.52f, 0.38f, 0.28f)).transform;

        // Le fil de la lampe : sans lui, l'abat-jour a l'air de flotter.
        d.cordon = Forme(PrimitiveType.Cylinder, "Cordon", parent,
                         new Vector3(-1.6f, 4.2f, 4.2f), new Vector3(0.035f, 1.6f, 0.035f),
                         new Color(0.16f, 0.12f, 0.11f)).transform;

        // Le lambris : une bande horizontale sur toute la longueur du bas
        // du mur. C'est ce qui donne une hauteur au mur et l'empêche de
        // ressembler à un fond de couleur.
        d.lambris = Forme(PrimitiveType.Cube, "Lambris", parent,
                          new Vector3(0f, -0.4f, 5.35f), new Vector3(40f, 3.2f, 0.16f),
                          new Color(0.26f, 0.12f, 0.11f)).transform;

        // Le dossier de chaise, derrière l'adversaire.
        d.chaise = Forme(PrimitiveType.Cube, "Chaise", parent,
                         new Vector3(0f, 0.75f, 3.75f), new Vector3(1.7f, 1.9f, 0.14f),
                         new Color(0.45f, 0.28f, 0.17f)).transform;

        // Le fusil, couché en travers de la table, qui pivote vers l'un ou
        // l'autre. Il est volontairement GROS : dans la maquette il occupe
        // un tiers de la hauteur de l'écran, c'est lui qui tient la
        // composition. Un cylindre de 2,2 de long, centré légèrement vers
        // le joueur pour que la crosse arrive au premier plan.
        d.fusil = Forme(PrimitiveType.Cylinder, "Fusil", parent,
                        new Vector3(0, 0.28f, -0.15f), new Vector3(0.26f, 1.1f, 0.26f),
                        new Color(0.85f, 0.78f, 0.55f)).transform;
        d.fusil.rotation = Quaternion.Euler(90, 0, 0);

        // ----------------------------------------------------------
        //  Les seize emplacements, disposés comme dans Buckshot Roulette
        // ----------------------------------------------------------
        //  Deux carrés de 2×2 par joueur : un à gauche du fusil, un à
        //  droite. Les miens sont devant (z négatif), les siens derrière.
        //
        //      [0] [1]                    [4] [5]
        //      [2] [3]        FUSIL       [6] [7]
        //
        //  Les slots 0 à 3 sont le carré gauche, 4 à 7 le carré droit —
        //  c'est le même découpage que dans la version 2D.
        //
        //  Les valeurs ci-dessous tiennent compte de l'ellipse de la
        //  table : plus on s'écarte du centre, moins il y a de place en
        //  profondeur. Si tu élargis la table, tu peux les écarter.

        const float X_INTERIEUR = 1.15f;  // colonne près du fusil
        const float X_EXTERIEUR = 1.95f;  // colonne près du bord
        const float Z_PROCHE = 1.35f;     // rangée près du joueur
        const float Z_LOIN = 0.55f;       // rangée près du fusil
        const float HAUTEUR = 0.22f;      // posé sur le plateau
        const float TAILLE = 0.42f;       // les cubes étaient trop petits

        for (int joueur = 0; joueur < 2; joueur++)
        {
            int signe = joueur == MOI ? -1 : 1;
            string qui = joueur == MOI ? "Moi" : "Adv";

            for (int slot = 0; slot < 8; slot++)
            {
                bool carreGauche = slot < 4;
                int dansLeCarre = slot % 4;

                // Dans chaque carré : 0 et 1 en haut, 2 et 3 en bas.
                bool colonneInterieure = carreGauche
                    ? (dansLeCarre % 2 == 1)   // à gauche, l'intérieur est à droite
                    : (dansLeCarre % 2 == 0);  // à droite, l'intérieur est à gauche

                float x = (carreGauche ? -1f : 1f)
                          * (colonneInterieure ? X_INTERIEUR : X_EXTERIEUR);
                float z = (dansLeCarre < 2 ? Z_LOIN : Z_PROCHE) * signe;

                var c = Forme(PrimitiveType.Cube, "Case_" + qui + "_" + slot, parent,
                              new Vector3(x, HAUTEUR, z),
                              new Vector3(TAILLE, TAILLE * 0.62f, TAILLE),
                              Color.gray);
                c.SetActive(false);

                if (joueur == MOI) d.mesCases[slot] = c.transform;
                else d.sesCases[slot] = c.transform;
            }
        }

        return d;
    }
}
