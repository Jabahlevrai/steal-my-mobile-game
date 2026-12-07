// ============================================================
//  LES MODÈLES
// ------------------------------------------------------------
//  Chaque objet du jeu, assemblé à partir des formes de Formes.cs.
//  Aucun fichier importé : tout est fabriqué par le code.
//
//  C'est du dépannage assumé — des assemblages de formes simples,
//  pas des objets sculptés. Le but est qu'on reconnaisse une
//  canette d'une paire de menottes en un coup d'œil, et que les
//  animations puissent commencer.
//
//  RÈGLE DE TAILLE
//  Tous les objets posés sur la table tiennent dans une empreinte
//  d'environ 0,26 sur 0,40, et montent à 0,20 au plus. C'est la
//  place d'un emplacement, calculée pour l'écran du téléphone.
//
//  RÈGLE D'ORIENTATION
//  Vu du dessus, le joueur regarde vers +Z. Un objet allongé se
//  couche donc le long de Z, pas de X.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using Blankshot;

public static class Modeles
{
    // ------------------------------------------------------------
    //  VERSION DES MODÈLES — à incrémenter à chaque changement
    // ------------------------------------------------------------
    //  Les modèles d'objets sont fabriqués UNE FOIS puis enregistrés
    //  dans la scène. Sans ce numéro, modifier une forme ici ne change
    //  rien : la scène garde éternellement l'ancienne, et on cherche
    //  longtemps pourquoi une canette rallongée reste courte.
    //
    //  Changer un modèle ci-dessous ? Monter ce nombre d'un cran.
    public const int Version = 10;

    // ------------------------------------------------------------
    //  Palette
    // ------------------------------------------------------------

    public static readonly Color Laiton = new Color(0.78f, 0.60f, 0.25f);
    public static readonly Color Metal = new Color(0.72f, 0.74f, 0.78f);
    public static readonly Color MetalSombre = new Color(0.35f, 0.37f, 0.40f);
    public static readonly Color Verre = new Color(0.80f, 0.90f, 0.95f);
    public static readonly Color RougeCanette = new Color(0.80f, 0.16f, 0.16f);
    // Le bois du fusil reste plus clair que celui de la table, sans
    // aller jusqu'à l'or : il faut que la crosse se détache du plateau
    // sur lequel l'arme est posée, pas qu'elle brille.
    // Le bois de l'arme se détache de celui de la table par la
    // SATURATION, pas par la clarté. Tiré vers le clair, il virait au
    // beurre et jurait avec le reste du fusil ; tiré vers l'orange, il
    // reste du bois et se lit sur le plateau.
    public static readonly Color BoisClair = new Color(0.84f, 0.47f, 0.19f);
    public static readonly Color BoisFonce = new Color(0.52f, 0.26f, 0.10f);

    // Le bois des OBJETS, séparé de celui de l'arme. Il l'a suivi une
    // fois, le jour où j'ai orangé le fusil : le bouclier est devenu une
    // assiette. Deux pièces qui n'ont aucune raison de changer ensemble
    // ne doivent pas partager leur couleur.
    public static readonly Color BoisTan = new Color(0.78f, 0.56f, 0.28f);
    public static readonly Color Creme = new Color(0.90f, 0.86f, 0.76f);
    public static readonly Color Noir = new Color(0.13f, 0.13f, 0.15f);
    public static readonly Color Jaune = new Color(0.97f, 0.78f, 0.22f);
    public static readonly Color VertEau = new Color(0.42f, 0.78f, 0.68f);
    public static readonly Color Orange = new Color(0.95f, 0.45f, 0.12f);

    // ------------------------------------------------------------
    //  Matières, partagées entre tous les modèles
    // ------------------------------------------------------------

    private static readonly Dictionary<Color, Material> matieres = new Dictionary<Color, Material>();

    private static Material Matiere(Color c, float brillance = 0.15f)
    {
        Material m;
        if (matieres.TryGetValue(c, out m) && m != null) return m;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", brillance);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", brillance);

        matieres[c] = m;
        return m;
    }

    // ------------------------------------------------------------
    //  Une matière QUI NE REÇOIT PAS LA LUMIÈRE
    // ------------------------------------------------------------
    //  Pour l'éclair de bouche. Une flamme ne se laisse pas éclairer :
    //  elle a sa couleur, un point c'est tout. Rendue en matière
    //  ordinaire, elle prenait la pénombre de la pièce et sortait à
    //  66 % de sa clarté — une flamme grisâtre.
    //
    //  J'AI D'ABORD ESSAYÉ L'ÉMISSION, et c'était une fausse piste
    //  coûteuse : le cône sortait MAGENTA à l'écran alors que sa
    //  couleur et son shader étaient corrects — vérifié au diagnostic.
    //  Sans post-traitement pour ramener les valeurs dans les clous, et
    //  il est coupé sur Android, une matière émissive part n'importe où.
    //
    //  Un shader non éclairé donne exactement ce qu'on veut, et ne peut
    //  pas déborder.

    private static readonly Dictionary<Color, Material> vives = new Dictionary<Color, Material>();

    private static Material Vive(Color c)
    {
        Material m;
        if (vives.TryGetValue(c, out m) && m != null) return m;

        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");

        m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);

        vives[c] = m;
        return m;
    }

    // ------------------------------------------------------------
    //  Une matière TRANSPARENTE
    // ------------------------------------------------------------
    //  Pour le verre de la loupe, qu'on doit littéralement traverser
    //  du regard.
    //
    //  Il ne suffit PAS de baisser l'alpha : sans ces six réglages, la
    //  pièce reste parfaitement opaque et on cherche longtemps.

    private static readonly Dictionary<Color, Material> vitres = new Dictionary<Color, Material>();

    public static Material Vitre(Color c, float alpha)
    {
        var cle = new Color(c.r, c.g, c.b, alpha);

        Material m;
        if (vitres.TryGetValue(cle, out m) && m != null) return m;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        m = new Material(sh);

        m.SetOverrideTag("RenderType", "Transparent");
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_SrcBlend"))
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend"))
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cle);
        if (m.HasProperty("_Color")) m.SetColor("_Color", cle);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.85f);

        vitres[cle] = m;
        return m;
    }

    // ------------------------------------------------------------
    //  Une matière QU'AUCUN OBJET NE PEUT CACHER
    // ------------------------------------------------------------
    //  Pour la cartouche que la loupe révèle : elle est vraiment dans
    //  le fusil, donc vraiment derrière son boîtier. Sans ça, la
    //  révélation ne montre rien.
    //
    //  C'est la seule matière du jeu qui a besoin de son propre
    //  fichier — voir Assets/Shaders/Traversant.shader, qui explique
    //  pourquoi aucun réglage ne suffisait.
    //
    //  ordre : deux pièces traversantes qui se superposent se
    //  départagent par ce nombre, et non par la distance. Le halo
    //  passe donc dessous, la cartouche dessus, toujours.

    // ------------------------------------------------------------
    //  RETROUVER UN SHADER MAISON, Y COMPRIS DANS UN BUILD
    // ------------------------------------------------------------
    //  `Shader.Find` trouve tout dans l'éditeur et presque rien dans un
    //  APK : Unity ÉLIMINE à la compilation les shaders qu'aucun
    //  matériau de scène ne référence. Les nôtres sont créés par code,
    //  donc rien ne les référence — ils auraient disparu du téléphone
    //  sans un message d'erreur, et la révélation de la loupe serait
    //  redevenue une cartouche cachée derrière le boîtier.
    //
    //  Tout ce qui est rangé dans `Assets/Resources/` est embarqué quoi
    //  qu'il arrive. C'est pour ça qu'ils y vivent maintenant, et
    //  pourquoi on les charge de là EN PREMIER. `Shader.Find` reste en
    //  secours pour l'éditeur.

    private static Shader Nuanceur(string nom)
    {
        var sh = Resources.Load<Shader>(nom);
        return sh != null ? sh : Shader.Find("Ultrashot/" + nom);
    }

    public static Material Traversante(Color c, float alpha, int ordre = 1)
    {
        var cle = new Color(c.r, c.g, c.b, alpha);

        var sh = Nuanceur("Traversant");
        if (sh == null) return Vitre(c, alpha);   // au pire, du verre

        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cle);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay + ordre;
        return m;
    }

    // ------------------------------------------------------------
    //  POSER UN POCHOIR SUR UN OBJET
    // ------------------------------------------------------------
    //  Le temps de la révélation, les parties PLEINES de l'objet
    //  donné deviennent les seules choses au monde capables de cacher
    //  la cartouche. Sans ça on la voyait à travers le manche de la
    //  loupe, qui est en bois — voir Assets/Shaders/Masque.shader.
    //
    //  Le verre est épargné : c'est par lui qu'on regarde.
    //
    //  On ne touche pas aux matières de l'objet : on lui accroche des
    //  JUMEAUX INVISIBLES, fabriqués une seule fois puis simplement
    //  allumés ou éteints. Modifier les vraies matières obligerait à
    //  défaire le changement ensuite, et une animation qui doit se
    //  défaire finit toujours par ne pas se défaire. En prime, les
    //  matières du jeu sont partagées par couleur : en repeindre une
    //  repeindrait la moitié de la table.

    private static Material matiereMasque;

    public static void Masquer(Transform quoi, bool oui)
    {
        if (quoi == null) return;

        if (matiereMasque == null)
        {
            var sh = Nuanceur("Masque");
            if (sh == null) return;          // pas de pochoir, tant pis
            matiereMasque = new Material(sh);
        }

        foreach (var f in quoi.GetComponentsInChildren<MeshFilter>(true))
        {
            if (Postiche(f.name) || f.name == "Verre") continue;
            if (f.sharedMesh == null) continue;

            var jumeau = f.transform.Find("Pochoir");
            if (jumeau == null)
            {
                if (!oui) continue;          // rien à éteindre

                var go = new GameObject("Pochoir");
                go.transform.SetParent(f.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;

                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = matiereMasque;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                jumeau = go.transform;
            }

            if (jumeau.gameObject.activeSelf != oui) jumeau.gameObject.SetActive(oui);
        }
    }

    // ------------------------------------------------------------
    //  CE QUI RESTE EN PLEINE LUMIÈRE QUAND L'ÉCRAN S'ASSOMBRIT
    // ------------------------------------------------------------
    //  Au moment de viser, tout s'assombrit SAUF l'adversaire et mes
    //  mains. Le voile est un objet de la scène ; ceux qui doivent le
    //  traverser reçoivent des jumeaux en matière traversante, dessinée
    //  par-dessus tout — la même que la cartouche de la loupe.
    //
    //  Des jumeaux plutôt qu'un changement de matière sur l'original :
    //  les matières du jeu sont partagées par couleur, en repeindre une
    //  repeindrait la moitié de la table.

    public static void EnAvant(Transform quoi, bool oui)
    {
        if (quoi == null) return;

        foreach (var f in quoi.GetComponentsInChildren<MeshFilter>(true))
        {
            if (Postiche(f.name)) continue;

            var jumeau = f.transform.Find("Devant");
            if (jumeau == null)
            {
                if (!oui) continue;

                var origine = Dessine(f);
                if (origine == null) continue;

                var teinte = origine.sharedMaterial.HasProperty("_BaseColor")
                           ? origine.sharedMaterial.GetColor("_BaseColor")
                           : origine.sharedMaterial.color;

                jumeau = Poser(f.transform, "Devant", f.sharedMesh, 1f,
                               Traversante(teinte, 1f, 1)).transform;
            }

            if (jumeau.gameObject.activeSelf != oui) jumeau.gameObject.SetActive(oui);
        }
    }

    //  Le voile sombre lui-même : une sphère noire translucide autour de
    //  la caméra, en matière visible des deux côtés puisqu'on est
    //  dedans. C'est la même idée que la bulle du bouclier.

    public static Transform Voile(Transform camera, bool oui)
    {
        if (camera == null) return null;

        var voile = camera.Find("Voile");
        if (voile == null)
        {
            if (!oui) return null;

            var racine = Racine("Voile", camera);
            Piece(racine.transform, "Coque", Formes.Boule(),
                  Vector3.zero, Vector3.one * 6f, Vector3.zero, Color.black);

            voile = racine.transform;
        }

        foreach (var r in voile.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.sharedMaterial = MatiereVoile();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        if (voile.gameObject.activeSelf != oui) voile.gameObject.SetActive(oui);
        return voile;
    }

    private static Material matiereVoile;

    private static Material MatiereVoile()
    {
        if (matiereVoile != null) return matiereVoile;

        var m = new Material(Vitre(new Color(0.02f, 0.02f, 0.04f), 0.62f));
        if (m.HasProperty("_Cull"))
            m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);

        matiereVoile = m;
        return matiereVoile;
    }

    // ------------------------------------------------------------
    //  La fabrique de jumeaux, commune aux trois usages
    // ------------------------------------------------------------

    private static bool Postiche(string nom)
    {
        return nom == "Pochoir" || nom == "Contour" || nom == "Devant";
    }

    //  ON NE DOUBLE QUE CE QUI SE DESSINE VRAIMENT.
    //  Les ancres de la scène — le fusil, la table — gardent le maillage
    //  du cube d'origine avec leur rendu ÉTEINT, et les vrais modèles
    //  sont accrochés dessous. Sans ce test, le contour du fusil
    //  s'accrochait à l'ancre : un grand voile blanc courbe en travers
    //  de la table, à la place d'un liseré.
    private static MeshRenderer Dessine(MeshFilter f)
    {
        if (f == null || f.sharedMesh == null) return null;

        var r = f.GetComponent<MeshRenderer>();
        return r != null && r.enabled && r.sharedMaterial != null ? r : null;
    }

    private static void Jumeaux(Transform quoi, string nom, bool oui,
                                float grossissement, Material matiere)
    {
        if (quoi == null || matiere == null) return;

        foreach (var f in quoi.GetComponentsInChildren<MeshFilter>(true))
        {
            if (Postiche(f.name) || Dessine(f) == null) continue;

            var jumeau = f.transform.Find(nom);
            if (jumeau == null)
            {
                if (!oui) continue;
                jumeau = Poser(f.transform, nom, f.sharedMesh, grossissement, matiere).transform;
            }

            if (jumeau.gameObject.activeSelf != oui) jumeau.gameObject.SetActive(oui);
        }
    }

    private static GameObject Poser(Transform parent, string nom, Mesh maille,
                                    float grossissement, Material matiere)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * grossissement;

        go.AddComponent<MeshFilter>().sharedMesh = maille;

        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = matiere;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;

        return go;
    }

    // Transforme une pièce en flamme : couleur franche, et SURTOUT
    // aucune ombre.
    //
    //  Une flamme qui projette une ombre, ça ne s'écrit jamais dans un
    //  plan et ça casse tout : à sa taille maximale, mon éclair jetait
    //  sur le buste d'en face une grande larme noire, exactement à
    //  l'endroit où l'on regardait. L'image la plus importante du tir
    //  sortait noire au lieu d'être éblouissante.
    private static void Flamme(GameObject piece, Color c)
    {
        var r = piece.GetComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // Une pièce d'un assemblage : un maillage, une place, une couleur.
    private static GameObject Piece(Transform parent, string nom, Mesh maille,
                                    Vector3 pos, Vector3 echelle, Vector3 rotation, Color couleur)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rotation);
        go.transform.localScale = echelle;

        go.AddComponent<MeshFilter>().sharedMesh = maille;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = Matiere(couleur);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

        return go;
    }

    // ------------------------------------------------------------
    //  L'entrée principale
    // ------------------------------------------------------------
    //  Fabrique le modèle d'un objet du jeu sous le parent donné, et
    //  renvoie sa racine. Le nom sert à le retrouver et à le montrer
    //  ou le cacher selon ce que le joueur tient.

    public static GameObject Objet(string itemId, Transform parent)
    {
        var racine = new GameObject("Modele_" + itemId);
        racine.transform.SetParent(parent, false);
        racine.transform.localPosition = Vector3.zero;
        racine.transform.localRotation = Quaternion.identity;
        racine.transform.localScale = Vector3.one;

        var t = racine.transform;

        switch (itemId)
        {
            case ItemId.Loupe: Loupe(t); break;
            case ItemId.Soda: Soda(t); break;
            case ItemId.Reverse: Inverseur(t); break;
            case ItemId.Handcuffs: Menottes(t); break;
            case ItemId.Phone: Telephone(t); break;
            case ItemId.Shield: Potion(t); break;
            case ItemId.Hypercharge: Hypercharge(t); break;
            default: Inconnu(t); break;
        }

        return racine;
    }

    // ------------------------------------------------------------
    //  LOUPE
    // ------------------------------------------------------------
    //  Un cerclage, un verre, un manche. Le verre est légèrement
    //  au-dessus du cerclage pour qu'il accroche la lumière.
    //
    //  ALLONGÉE de 17 à 30 cm : c'est le MANCHE qui gagne tout. La
    //  lentille garde son diamètre — l'élargir l'aurait rapprochée du
    //  fusil, et c'est la largeur qui est bloquée, pas la longueur.

    private static void Loupe(Transform t)
    {
        Piece(t, "Cerclage", Formes.Anneau(0.22f, 0.9f),
              new Vector3(0f, 0.022f, 0.205f),
              new Vector3(0.20f, 0.04f, 0.20f), Vector3.zero, Laiton);

        //  LE VERRE EST VRAIMENT TRANSPARENT : on doit voir la cartouche
        //  à travers. Opaque, il bouchait la loupe — et il fallait poser
        //  la révélation DEVANT lui, ce qui n'était plus « regarder au
        //  travers » mais « coller une image sur le verre ».
        var vitre = Piece(t, "Verre", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.026f, 0.205f),
              new Vector3(0.155f, 0.010f, 0.155f), Vector3.zero, Verre);
        vitre.GetComponent<MeshRenderer>().sharedMaterial = Vitre(Verre, 0.22f);
        vitre.GetComponent<MeshRenderer>().shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        Piece(t, "Manche", Formes.BoiteArrondie(0.45f),
              new Vector3(0f, 0.020f, -0.123f),
              new Vector3(0.045f, 0.038f, 0.365f), Vector3.zero, BoisFonce);

        // La virole entre le manche et le cerclage : sans elle, les deux
        // pièces ont l'air posées l'une à côté de l'autre.
        Piece(t, "Virole", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.022f, 0.075f),
              new Vector3(0.038f, 0.030f, 0.038f), new Vector3(90f, 0f, 0f), Laiton);
    }

    // ------------------------------------------------------------
    //  SODA
    // ------------------------------------------------------------
    //  Une canette debout. Les deux rebords, en haut et en bas, sont
    //  ce qui la distingue d'un simple tube.

    //  Elle est le SEUL objet qui était hors mesure : 8,8 cm de haut
    //  quand une canette en fait 12. Trop trapue, elle passait pour un
    //  pot. Les hauteurs sont montées d'un tiers, le diamètre à peine —
    //  c'est l'élancement qui fait la canette, pas le volume.
    //  LA SEULE EXCEPTION à la règle « on allonge, on n'élargit pas ».
    //  Une canette est ronde : l'allonger n'aurait aucun sens. Elle
    //  grossit donc en DIAMÈTRE, de 6,6 à 11 cm, ce qu'elle peut se
    //  permettre sans rien déplacer — elle flottait dans un emplacement
    //  de 11,3 cm de large. La hauteur, elle, était déjà juste.
    private static void Soda(Transform t)
    {
        Piece(t, "Corps", Formes.Cylindre(0.46f, 0.46f),
              new Vector3(0f, 0.111f, 0f),
              new Vector3(0.224f, 0.196f, 0.224f), Vector3.zero, RougeCanette);

        Piece(t, "RebordHaut", Formes.Cylindre(0.42f, 0.5f),
              new Vector3(0f, 0.217f, 0f),
              new Vector3(0.224f, 0.026f, 0.224f), Vector3.zero, Metal);

        Piece(t, "RebordBas", Formes.Cylindre(0.5f, 0.42f),
              new Vector3(0f, 0.018f, 0f),
              new Vector3(0.224f, 0.026f, 0.224f), Vector3.zero, Metal);

        Piece(t, "Dessus", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.230f, 0f),
              new Vector3(0.188f, 0.008f, 0.188f), Vector3.zero, MetalSombre);

        Piece(t, "Languette", Formes.BoiteArrondie(0.5f),
              new Vector3(0f, 0.236f, 0.022f),
              new Vector3(0.053f, 0.006f, 0.080f), Vector3.zero, Metal);
    }

    // ------------------------------------------------------------
    //  INVERSEUR
    // ------------------------------------------------------------
    //  Un boîtier avec une grosse molette. C'est la molette qui dit
    //  « on retourne quelque chose ».

    private static void Inverseur(Transform t)
    {
        Piece(t, "Boitier", Formes.BoiteArrondie(0.28f),
              new Vector3(0f, 0.035f, 0f),
              new Vector3(0.21f, 0.070f, 0.285f), Vector3.zero, MetalSombre);

        //  LA MOLETTE ET SON REPÈRE SONT SOLIDAIRES, sous un même
        //  pivot. C'est indispensable : la molette est un cylindre
        //  lisse, la faire tourner sur elle-même ne change RIEN à
        //  l'image. Seul le repère montre qu'elle tourne — et voisin
        //  d'elle plutôt qu'attaché, il restait immobile pendant que
        //  l'animation la faisait pivoter dans le vide.
        //
        //  Un pivot vide plutôt qu'un simple parentage : la molette est
        //  très aplatie, et un repère hérité de son échelle serait écrasé
        //  avec elle.
        var bouton = Racine("Bouton", t);

        Piece(bouton.transform, "Molette", Formes.Cylindre(0.42f, 0.5f),
              new Vector3(0f, 0.092f, 0f),
              new Vector3(0.105f, 0.048f, 0.105f), Vector3.zero, Metal);

        Piece(bouton.transform, "Repere", Formes.BoiteArrondie(0.5f),
              new Vector3(0f, 0.117f, 0.048f),
              new Vector3(0.014f, 0.006f, 0.079f), Vector3.zero, Noir);

        Piece(t, "Voyant", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0.072f, 0.071f, -0.100f),
              new Vector3(0.030f, 0.006f, 0.030f), Vector3.zero, VertEau);
    }

    // ------------------------------------------------------------
    //  MENOTTES
    // ------------------------------------------------------------
    //  Deux bracelets et une chaîne. Les anneaux sont volontairement
    //  épais : vus de haut et à cette taille, un anneau fin
    //  disparaîtrait.

    //  ALLONGÉES de 17,9 à 31 cm : les bracelets s'écartent, la chaîne
    //  s'allonge entre eux. Les anneaux gardent leur diamètre — c'est la
    //  chaîne qui prend toute la longueur gagnée, comme sur de vraies
    //  menottes posées à plat.
    private static void Menottes(Transform t)
    {
        Piece(t, "BraceletAvant", Formes.Anneau(0.34f, 0.9f),
              new Vector3(0f, 0.020f, -0.2375f),
              new Vector3(0.155f, 0.042f, 0.155f), Vector3.zero, Metal);

        Piece(t, "BraceletArriere", Formes.Anneau(0.34f, 0.9f),
              new Vector3(0f, 0.020f, 0.2375f),
              new Vector3(0.155f, 0.042f, 0.155f), Vector3.zero, Metal);

        // Cinq maillons plutôt qu'une barre : ça lit comme une chaîne.
        // Trois suffisaient sur 6 cm ; sur 16, ils paraissaient perdus.
        for (int i = -2; i <= 2; i++)
        {
            Piece(t, "Maillon" + (i + 2), Formes.Anneau(0.5f, 0.9f),
                  new Vector3(0f, 0.016f, i * 0.055f),
                  new Vector3(0.040f, 0.030f, 0.040f), Vector3.zero, MetalSombre);
        }
    }

    // ------------------------------------------------------------
    //  TÉLÉPHONE
    // ------------------------------------------------------------

    private static void Telephone(Transform t)
    {
        Piece(t, "Coque", Formes.BoiteArrondie(0.30f),
              new Vector3(0f, 0.014f, 0f),
              new Vector3(0.150f, 0.028f, 0.509f), Vector3.zero, MetalSombre);

        Piece(t, "Ecran", Formes.BoiteArrondie(0.26f),
              new Vector3(0f, 0.030f, 0.014f),
              new Vector3(0.126f, 0.006f, 0.421f), Vector3.zero, new Color(0.16f, 0.20f, 0.26f));

        Piece(t, "Bouton", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.030f, -0.221f),
              new Vector3(0.026f, 0.006f, 0.026f), Vector3.zero, Metal);

        Affichage(t);
    }

    // ------------------------------------------------------------
    //  CE QUE LE TÉLÉPHONE AFFICHE
    // ------------------------------------------------------------
    //  Un pictogramme de cartouche, rouge ou blanche, avec le numéro
    //  de sa position dessus. C'est tout ce que l'objet révèle : où se
    //  trouve une cartouche à venir, et de quelle nature.
    //
    //  IL N'Y A AUCUN TEXTE 3D DANS CE PROJET — ni police, ni
    //  TextMeshPro. Le chiffre est donc un afficheur à sept segments,
    //  fabriqué en barres comme tout le reste du jeu. Ce n'est pas un
    //  pis-aller : sept segments, c'est exactement le vocabulaire d'un
    //  petit écran, et ça se lit de loin mieux qu'une police fine.
    //
    //  ENFANT DE LA RACINE ET NON DE « Ecran ». L'écran a une échelle
    //  très écrasée (0,126 × 0,006 × 0,421) que ses enfants
    //  hériteraient : les chiffres sortiraient étirés dans un sens et
    //  laminés dans l'autre.
    //
    //  Le chiffre se dessine avec +X à droite et +Z en haut. Quand
    //  l'animation redresse le téléphone vers la caméra, elle le fait
    //  tourner autour de son axe X : le haut part vers le haut et la
    //  gauche reste à gauche. Rien n'est donc ni renversé ni en miroir.

    private static void Affichage(Transform parent)
    {
        var racine = Racine("Affichage", parent);
        var t = racine.transform;
        t.localPosition = new Vector3(0f, 0.037f, 0.014f);   // centre de l'écran

        var pale = new Color(0.97f, 0.96f, 0.88f);
        const float EP = 0.005f;   // le relief des traits sur la vitre

        //  LE CHIFFRE EN HAUT, LA CARTOUCHE EN DESSOUS.
        //
        //  Les deux se disputent le même axe si on les superpose : une
        //  cartouche lisible est longue et étroite, elle veut la
        //  hauteur ; un chiffre veut la largeur. Niché sur le corps de
        //  la cartouche, le chiffre perdait un tiers de sa taille.
        //
        //  ET TOUT TIENT DANS LA MOITIÉ HAUTE DE L'ÉCRAN, parce que la
        //  main qui tient le téléphone masque l'autre moitié. Ça ne se
        //  devine pas : au premier rendu, le chiffre était parfaitement
        //  dessiné — et parfaitement derrière une mitaine.

        // --- Le pictogramme : deux corps distincts, un rouge, un blanc ---
        //  Plutôt qu'un seul qu'on repeindrait. Repeindre en pleine
        //  animation est un effet de bord, et les matières sont
        //  partagées par couleur : en repeindre une repeindrait la
        //  moitié de la table. C'est déjà la règle des deux douilles.
        //  Étroit et haut, pas carré. Au premier essai le corps faisait
        //  7 sur 7 et se lisait comme une pastille : c'est la PROPORTION
        //  qui dit « cartouche », pas la couleur.
        var reelle = Racine("Reelle", t);
        Piece(reelle.transform, "Corps", Formes.BoiteArrondie(0.22f),
              new Vector3(0f, 0f, 0.005f),
              new Vector3(0.056f, EP, 0.095f), Vector3.zero,
              new Color(0.85f, 0.18f, 0.15f));

        var vide = Racine("Vide", t);
        Piece(vide.transform, "Corps", Formes.BoiteArrondie(0.22f),
              new Vector3(0f, 0f, 0.005f),
              new Vector3(0.056f, EP, 0.095f), Vector3.zero,
              new Color(0.93f, 0.93f, 0.91f));

        // Le culot ne change pas de couleur : il est commun aux deux.
        var commun = Racine("Commun", t);
        Piece(commun.transform, "Culot", Formes.BoiteArrondie(0.22f),
              new Vector3(0f, 0f, -0.050f),
              new Vector3(0.064f, EP, 0.026f), Vector3.zero, Laiton);

        // --- Les sept segments, dans l'ordre a b c d e f g ---
        //
        //  UN AFFICHEUR EST SYMÉTRIQUE, ET C'EST LE PIÈGE. Si la gauche
        //  et la droite s'inversaient, un « 2 » deviendrait exactement
        //  un « 5 » — une forme parfaitement valide. Le téléphone
        //  mentirait poliment, sans rien casser. C'est pour ça que la
        //  planche de contrôle montre un 2 et un 5, et pas un 8.
        var chiffre = Racine("Chiffre", t);
        chiffre.transform.localPosition = new Vector3(0f, 0f, 0.135f);

        const float A = 0.027f;    // demi-largeur
        const float B = 0.060f;    // demi-hauteur
        const float E = 0.017f;    // épaisseur d'un trait
        float longue = 2f * A - E;
        float haute = B - E;

        Segment(chiffre.transform, "a", new Vector3(0f, 0f, B), true, longue, E, EP, pale);
        Segment(chiffre.transform, "b", new Vector3(A, 0f, B * 0.5f), false, haute, E, EP, pale);
        Segment(chiffre.transform, "c", new Vector3(A, 0f, -B * 0.5f), false, haute, E, EP, pale);
        Segment(chiffre.transform, "d", new Vector3(0f, 0f, -B), true, longue, E, EP, pale);
        Segment(chiffre.transform, "e", new Vector3(-A, 0f, -B * 0.5f), false, haute, E, EP, pale);
        Segment(chiffre.transform, "f", new Vector3(-A, 0f, B * 0.5f), false, haute, E, EP, pale);
        Segment(chiffre.transform, "g", Vector3.zero, true, longue, E, EP, pale);

        // --- Le point d'interrogation de la panne ---
        //  Un groupe À PART, et non un huitième masque de segments : un
        //  point d'interrogation à sept segments ne se lit pas. Cinq
        //  pièces, dont une en diagonale, et il est reconnaissable
        //  aussitôt. Il occupe l'écran seul, en grand.
        //  Remonté lui aussi dans la moitié haute : son point tombait
        //  derrière la main, et un point d'interrogation sans point est
        //  une crosse de parapluie.
        var quoi = Racine("Interrogation", t);
        quoi.transform.localPosition = new Vector3(0f, 0f, 0.055f);

        Piece(quoi.transform, "Crosse", Formes.BoiteArrondie(0.18f),
              new Vector3(0.006f, 0f, 0.115f),
              new Vector3(0.084f, EP, 0.026f), Vector3.zero, pale);

        Piece(quoi.transform, "Montant", Formes.BoiteArrondie(0.18f),
              new Vector3(0.045f, 0f, 0.075f),
              new Vector3(0.026f, EP, 0.080f), Vector3.zero, pale);

        Piece(quoi.transform, "Diagonale", Formes.BoiteArrondie(0.18f),
              new Vector3(0.018f, 0f, 0.012f),
              new Vector3(0.092f, EP, 0.026f), new Vector3(0f, 42f, 0f), pale);

        Piece(quoi.transform, "Tige", Formes.BoiteArrondie(0.18f),
              new Vector3(-0.014f, 0f, -0.046f),
              new Vector3(0.026f, EP, 0.062f), Vector3.zero, pale);

        Piece(quoi.transform, "Point", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(-0.014f, 0f, -0.108f),
              new Vector3(0.030f, EP, 0.030f), Vector3.zero, pale);

        racine.AddComponent<EcranTelephone>().Eteindre();
    }

    //  Une barre de l'afficheur, couchée sur l'écran, vue par son
    //  dessus.
    //
    //  BoiteArrondie arrondit dans le plan XZ — c'est-à-dire dans le
    //  plan que l'on regarde — donc les bouts sont bien adoucis, et
    //  non carrés. Mais l'arrondi est isotrope AVANT l'échelle : à 0,49
    //  une barre allongée devient un grain de riz pointu. À 0,12 on
    //  obtient un rectangle aux coins cassés, l'allure d'un vrai
    //  segment.
    private static void Segment(Transform parent, string nom, Vector3 ou,
                                bool couchee, float longueur, float epaisseur,
                                float hauteur, Color couleur)
    {
        var taille = couchee
            ? new Vector3(longueur, hauteur, epaisseur)
            : new Vector3(epaisseur, hauteur, longueur);

        Piece(parent, nom, Formes.BoiteArrondie(0.12f, 3), ou, taille, Vector3.zero, couleur)
            .SetActive(false);
    }

    // ------------------------------------------------------------
    //  LA POTION — l'objet « bouclier »
    // ------------------------------------------------------------
    //  C'était un écu de bois et de métal ; c'est maintenant une fiole
    //  bleue qu'on boit. L'identifiant du jeu reste `shield` : ce qui
    //  change est la MISE EN SCÈNE, pas la règle. Un objet qu'on porte
    //  à ses lèvres se lit mieux qu'un objet qu'on brandit, et il donne
    //  une bulle plutôt qu'une plaque à tenir devant soi.
    //
    //  Le corps est le liquide, franc et opaque ; seuls le col et le
    //  goulot sont en verre. Une fiole entièrement transparente devient
    //  invisible sur un plateau brun.

    private static readonly Color BleuPotion = new Color(0.20f, 0.45f, 0.92f);

    private static void Potion(Transform t)
    {
        Piece(t, "Corps", Formes.Boule(),
              new Vector3(0f, 0.100f, 0f),
              new Vector3(0.175f, 0.200f, 0.175f), Vector3.zero, BleuPotion);

        // Les épaules de la fiole, qui font la transition vers le col.
        Piece(t, "Epaule", Formes.Cylindre(0.28f, 0.5f),
              new Vector3(0f, 0.185f, 0f),
              new Vector3(0.150f, 0.070f, 0.150f), Vector3.zero, BleuPotion);

        var col = Piece(t, "Col", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.245f, 0f),
              new Vector3(0.062f, 0.075f, 0.062f), Vector3.zero,
              new Color(0.72f, 0.86f, 0.96f));
        col.GetComponent<MeshRenderer>().sharedMaterial =
            Vitre(new Color(0.72f, 0.86f, 0.96f), 0.55f);

        Piece(t, "Bague", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.288f, 0f),
              new Vector3(0.080f, 0.020f, 0.080f), Vector3.zero,
              new Color(0.72f, 0.86f, 0.96f));

        Piece(t, "Bouchon", Formes.Cylindre(0.44f, 0.5f),
              new Vector3(0f, 0.318f, 0f),
              new Vector3(0.062f, 0.050f, 0.062f), Vector3.zero,
              new Color(0.66f, 0.47f, 0.28f));
    }

    // ------------------------------------------------------------
    //  LA BULLE DU BOUCLIER
    // ------------------------------------------------------------
    //  Un ovoïde bleu translucide autour du joueur protégé, comme dans
    //  les vieux jeux. Ce n'est pas un objet de la table : c'est un
    //  ÉTAT, qui apparaît après la potion et reste tant qu'il protège.
    //
    //  Fabriquée à la demande et accrochée au porteur — même principe
    //  que les pochoirs de la loupe. Accrochée, elle suit celui qu'elle
    //  protège sans qu'aucune animation ait à s'en occuper : quand
    //  l'adversaire encaisse un coup et bascule, sa bulle bascule avec
    //  lui.
    //
    //  Aucune ombre : une bulle translucide qui projette une tache
    //  sombre sur la table cesse aussitôt d'être une bulle.

    // ------------------------------------------------------------
    //  LA FLÈCHE DU SORT
    // ------------------------------------------------------------
    //  Elle tourne au milieu de la table et s'arrête sur celui qui
    //  ouvre. Une seule fois par partie.
    //
    //  MONTRÉE ET NON SUBIE : la règle tirait déjà l'ouvreur au sort, et
    //  le joueur l'apprenait par une phrase. Une flèche qui ralentit
    //  fait la même chose, mais on la regarde — et on a le temps
    //  d'espérer.
    //
    //  Couchée à plat, pointe vers +Z. La table est vue de dessus :
    //  c'est le seul sens où elle se lit.

    public static Transform Fleche(Transform parent, bool oui)
    {
        if (parent == null) return null;

        var fleche = parent.Find("FlecheDuSort");
        if (fleche == null)
        {
            if (!oui) return null;

            var racine = Racine("FlecheDuSort", parent);
            var t = racine.transform;

            var or = new Color(0.96f, 0.80f, 0.26f);

            Piece(t, "Hampe", Formes.BoiteArrondie(0.35f, 4),
                  new Vector3(0f, 0f, -0.16f),
                  new Vector3(0.11f, 0.05f, 0.62f), Vector3.zero, or);

            //  La pointe : un cône couché. Deux barres en biais auraient
            //  fait un chevron, pas une pointe — et un chevron ne dit
            //  pas dans quel sens il va.
            Piece(t, "Pointe", Formes.Cylindre(0f, 0.5f),
                  new Vector3(0f, 0f, 0.30f),
                  new Vector3(0.30f, 0.36f, 0.30f),
                  new Vector3(90f, 0f, 0f), or);

            Piece(t, "Talon", Formes.Cylindre(0.5f, 0.5f),
                  new Vector3(0f, 0f, -0.47f),
                  new Vector3(0.17f, 0.05f, 0.17f), Vector3.zero, or);

            fleche = t;
        }

        foreach (var r in fleche.GetComponentsInChildren<MeshRenderer>(true))
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        if (fleche.gameObject.activeSelf != oui) fleche.gameObject.SetActive(oui);
        return fleche;
    }

    // ------------------------------------------------------------
    //  LE COFFRE
    // ------------------------------------------------------------
    //  Il s'ouvre au début de chaque round et les objets en sortent un
    //  par un. Avant, ils apparaissaient sur la table entre deux
    //  images : on ne savait ni ce qu'on avait reçu, ni quand.
    //
    //  Le couvercle est une pièce À PART, pivotant sur son arête
    //  arrière : c'est lui qui fait tout le travail. Un coffre qui
    //  s'ouvre sans couvercle n'est qu'une boîte qui clignote.

    public static Transform Coffre(Transform parent, bool oui)
    {
        if (parent == null) return null;

        var coffre = parent.Find("Coffre");
        if (coffre == null)
        {
            if (!oui) return null;

            var racine = Racine("Coffre", parent);
            var t = racine.transform;

            var bois = new Color(0.42f, 0.26f, 0.15f);
            var ferrure = new Color(0.55f, 0.45f, 0.28f);

            Piece(t, "Caisse", Formes.BoiteArrondie(0.10f, 3),
                  new Vector3(0f, 0.16f, 0f),
                  new Vector3(0.90f, 0.32f, 0.56f), Vector3.zero, bois);

            Piece(t, "Cerclage", Formes.BoiteArrondie(0.10f, 3),
                  new Vector3(0f, 0.16f, 0f),
                  new Vector3(0.94f, 0.09f, 0.60f), Vector3.zero, ferrure);

            //  LE COUVERCLE PIVOTE SUR SON ARÊTE ARRIÈRE, donc son axe
            //  doit s'y trouver : une pièce tourne autour de son propre
            //  point d'ancrage, et centré, le couvercle se serait
            //  enfoncé dans la caisse en s'ouvrant.
            var gond = Racine("Gond", t);
            gond.transform.localPosition = new Vector3(0f, 0.32f, 0.28f);

            Piece(gond.transform, "Couvercle", Formes.BoiteArrondie(0.10f, 3),
                  new Vector3(0f, 0.05f, -0.28f),
                  new Vector3(0.92f, 0.10f, 0.58f), Vector3.zero, bois);

            Piece(gond.transform, "Poignee", Formes.Anneau(0.30f, 1f),
                  new Vector3(0f, 0.10f, -0.56f),
                  new Vector3(0.14f, 0.05f, 0.14f),
                  new Vector3(90f, 0f, 0f), ferrure);

            coffre = t;
        }

        if (coffre.gameObject.activeSelf != oui) coffre.gameObject.SetActive(oui);
        return coffre;
    }

    // ------------------------------------------------------------
    //  LE CERCLE D'ÉTOURDISSEMENT
    // ------------------------------------------------------------
    //  Un anneau jaune au-dessus du crâne et six étoiles qui tournent
    //  autour. Le vocabulaire du dessin animé, choisi exprès : il dit
    //  « assommé » et jamais « mort ».
    //
    //  Une étoile faite de trois barres croisées — six branches. Une
    //  vraie étoile à cinq pointes demanderait un maillage à part, et à
    //  cette taille personne ne compte les branches.

    public static Transform Etourdi(Transform tete, bool oui)
    {
        if (tete == null) return null;

        var cercle = tete.Find("Etourdi");
        if (cercle == null)
        {
            if (!oui) return null;

            var racine = Racine("Etourdi", tete);
            var t = racine.transform;

            //  Posé au-dessus du crâne. La tête est une sphère de rayon
            //  0,5 dans son repère : sa calotte est donc à 0,5.
            t.localPosition = new Vector3(0f, 0.72f, 0f);

            var jaune = new Color(1f, 0.86f, 0.24f);

            Piece(t, "Anneau", Formes.Anneau(0.10f, 1f),
                  Vector3.zero, new Vector3(1.10f, 0.045f, 1.10f), Vector3.zero, jaune);

            for (int i = 0; i < 6; i++)
            {
                var e = Racine("Etoile" + i, t);
                for (int b = 0; b < 3; b++)
                {
                    Piece(e.transform, "branche" + b, Formes.BoiteArrondie(0.35f, 3),
                          Vector3.zero, new Vector3(0.26f, 0.045f, 0.075f),
                          new Vector3(0f, b * 60f, 0f), jaune);
                }
            }

            racine.AddComponent<Etourdissement>().Regler(0.55f);
            cercle = t;
        }

        //  Le jaune est réaffirmé : la peinture du personnage parcourt
        //  toute sa descendance, et ce cercle en fait partie.
        foreach (var r in cercle.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.sharedMaterial = Matiere(new Color(1f, 0.86f, 0.24f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        if (cercle.gameObject.activeSelf != oui) cercle.gameObject.SetActive(oui);
        return cercle;
    }

    private static readonly Color BleuBulle = new Color(0.35f, 0.68f, 1f, 0.15f);

    public static Transform Bulle(Transform porteur, bool oui)
    {
        if (porteur == null) return null;

        var bulle = porteur.Find("Bulle");
        if (bulle == null)
        {
            if (!oui) return null;

            var racine = Racine("Bulle", porteur);
            Piece(racine.transform, "Coque", Formes.Boule(),
                  Vector3.zero, Vector3.one, Vector3.zero,
                  new Color(0.35f, 0.68f, 1f));

            bulle = racine.transform;
        }

        var coque = bulle.Find("Coque");
        if (coque != null)
        {
            coque.localScale = Vector3.one;
            if (!coque.gameObject.activeSelf) coque.gameObject.SetActive(true);
        }

        //  ON LA REPEINT À CHAQUE FOIS, et ce n'est pas une précaution
        //  en l'air. Elle est accrochée à la tête pour la suivre, et
        //  Disposition peint la tête AVEC TOUS SES ENFANTS : au premier
        //  rendu, la bulle est sortie crème et parfaitement opaque —
        //  une grosse boule beige qui avalait l'adversaire.
        //
        //  C'est exactement le piège qui avait effacé les yeux. Deux
        //  fois la même faute : tout ce qu'on accroche au personnage
        //  doit défendre sa propre couleur.
        foreach (var r in bulle.GetComponentsInChildren<MeshRenderer>(true))
        {
            //  UNE MATIÈRE PAR BULLE, et non la matière commune :
            //  le bouclier blanchit quand il encaisse, et une matière
            //  partagée ferait blanchir celle de l'adversaire en même
            //  temps que la mienne.
            if (r.sharedMaterial == null || r.sharedMaterial.name != "BulleAMoi")
                r.sharedMaterial = new Material(MatiereBulle()) { name = "BulleAMoi" };

            //  Et elle retrouve son bleu : le flash du blocage la laisse
            //  blanche s'il est interrompu, et une bulle blanche pour
            //  toujours ne dirait plus rien.
            var m = r.sharedMaterial;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", BleuBulle);
            if (m.HasProperty("_Color")) m.SetColor("_Color", BleuBulle);

            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        if (bulle.gameObject.activeSelf != oui) bulle.gameObject.SetActive(oui);
        return bulle;
    }

    //  LA MATIÈRE DE LA BULLE — la seule du jeu qui se voie des DEUX
    //  CÔTÉS, et c'est pour ça qu'elle ne passe pas par Vitre.
    //
    //  Chez l'adversaire on la regarde du dehors ; chez moi elle
    //  m'entoure, donc la caméra est DEDANS. Une matière ordinaire ne
    //  dessine que les faces tournées vers l'œil : de l'intérieur, il
    //  ne restait rien à voir — au premier rendu, ma bulle était tout
    //  simplement absente. Cull Off règle le cas.
    //
    //  L'opacité est basse (0,15) parce qu'elle se superpose à
    //  elle-même : vue du dehors, on traverse la paroi deux fois.

    private static Material matiereBulle;

    private static Material MatiereBulle()
    {
        if (matiereBulle != null) return matiereBulle;

        var m = new Material(Vitre(new Color(0.35f, 0.68f, 1f), 0.15f));
        if (m.HasProperty("_Cull"))
            m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        m.doubleSidedGI = true;

        matiereBulle = m;
        return matiereBulle;
    }

    // ------------------------------------------------------------
    //  HYPERCHARGE
    // ------------------------------------------------------------
    //  Une pile couchée, avec sa bande lumineuse. C'est le seul objet
    //  qui doit paraître chargé d'énergie.

    private static void Hypercharge(Transform t)
    {
        Piece(t, "Corps", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.055f, 0f),
              new Vector3(0.110f, 0.238f, 0.110f), new Vector3(90f, 0f, 0f), MetalSombre);

        Piece(t, "Bande", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.055f, 0f),
              new Vector3(0.118f, 0.106f, 0.118f), new Vector3(90f, 0f, 0f), Jaune);

        Piece(t, "BorneAvant", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.055f, -0.127f),
              new Vector3(0.086f, 0.025f, 0.086f), new Vector3(90f, 0f, 0f), Laiton);

        Piece(t, "Plot", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.055f, -0.151f),
              new Vector3(0.040f, 0.028f, 0.040f), new Vector3(90f, 0f, 0f), Laiton);

        Piece(t, "BorneArriere", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.055f, 0.127f),
              new Vector3(0.086f, 0.025f, 0.086f), new Vector3(90f, 0f, 0f), Metal);
    }

    // ------------------------------------------------------------
    //  LE FUSIL
    // ------------------------------------------------------------
    //  La pièce la plus visible du jeu : au centre de l'écran en
    //  permanence, et c'est elle qui pivote vers sa cible.
    //
    //  Construit à sa TAILLE RÉELLE, couché le long de Z, canon vers
    //  l'adversaire. Pas de mise à l'échelle ensuite : un fusil étiré
    //  dans un seul axe donnerait un canon ovale et une crosse écrasée.
    //
    //  IL EST COUCHÉ SUR LE FLANC, pas sur le ventre.
    //  Un fusil monté « debout » et vu de dessus ne montre que son
    //  canon : la pompe, le pontet et le galbe de la crosse sont tous
    //  en dessous, donc invisibles. On croit voir un bâton.
    //  Posé sur le côté, c'est la silhouette entière qui s'offre à la
    //  caméra — celle qu'on reconnaît d'un coup d'œil, et celle de la
    //  maquette. La bascule se fait une seule fois, sur la racine du
    //  modèle : tout le reste continue de se construire à l'endroit.
    //
    //  Toutes les proportions sont exprimées en fractions de la
    //  longueur (L) et de l'épaisseur (E), pour que changer l'une ou
    //  l'autre garde l'arme cohérente.

    public static GameObject Fusil(Transform parent, float longueur, float epaisseur)
    {
        var racine = new GameObject("ModeleFusil");
        racine.transform.SetParent(parent, false);
        racine.transform.localPosition = Vector3.zero;
        // Le quart de tour qui couche l'arme sur son flanc droit :
        // fenêtre d'éjection vers le ciel, pontet et pompe vers la
        // droite du joueur, tous les deux enfin visibles.
        racine.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        racine.transform.localScale = Vector3.one;

        var t = racine.transform;
        float L = longueur;
        float E = epaisseur;

        // --- Le boîtier : la pièce de référence ---
        //  Tout se mesure par rapport à lui. C'est le seul gros volume
        //  de l'arme, et c'est le contraste entre lui et le canon qui
        //  fait dire « fusil » plutôt que « bâton ».
        //
        //  RÉPARTITION DES LONGUEURS, prise sur un vrai fusil à pompe :
        //  crosse 27 %, boîtier 22 %, pompe 20 %, canon découvert 33 %.
        //  Les miennes étaient très loin — crosse 36 %, canon 22 % — et
        //  l'arme paraissait ramassée sur l'arrière.
        Piece(t, "Boitier", Formes.BoiteArrondie(0.22f),
              new Vector3(0f, 0f, -0.140f * L),
              new Vector3(0.62f * E, 0.72f * E, 0.22f * L),
              Vector3.zero, Creme);

        Piece(t, "Ejecteur", Formes.BoiteArrondie(0.3f),
              new Vector3(0.30f * E, 0.08f * E, -0.115f * L),
              new Vector3(0.10f * E, 0.30f * E, 0.09f * L),
              Vector3.zero, MetalSombre);

        // --- Le canon ---
        //  Nettement plus fin que le boîtier : c'est ce contraste qui
        //  se lit en premier. Sa hauteur le place À L'INTÉRIEUR du
        //  boîtier là où les deux se croisent — posé plus haut, il
        //  traversait la culasse comme une barre grise.
        Piece(t, "Canon", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.10f * E, 0.205f * L),
              new Vector3(0.26f * E, 0.53f * L, 0.26f * E),
              new Vector3(90f, 0f, 0f), MetalSombre);

        // --- Le tube magasin, sous le canon ---
        //  Deux tubes parallèles : c'est la signature d'un fusil à pompe.
        Piece(t, "Magasin", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, -0.16f * E, 0.160f * L),
              new Vector3(0.22f * E, 0.40f * L, 0.22f * E),
              new Vector3(90f, 0f, 0f), MetalSombre);

        // --- LA POMPE : la seule pièce mobile de l'arme ---
        //  C'est elle qu'on tire vers soi puis qu'on repousse pour
        //  éjecter la douille et engager la cartouche suivante. Le geste
        //  qui donne son nom au fusil, et le plus reconnaissable.
        //
        //  Elle est regroupée sous UN SEUL objet, et pas éparpillée en
        //  quatre morceaux frères comme le reste. Pour l'animer, il
        //  suffira de faire varier le Z de « Pompe » : le corps et ses
        //  rainures suivront ensemble, sans risque de désalignement.
        //
        //  Elle est posée en laissant un ESPACE derrière elle, jusqu'au
        //  boîtier. Collée à lui, elle n'aurait nulle part où reculer et
        //  le geste serait impossible à montrer.
        //
        //      course utile : de 0 à -0,055 x longueur en Z
        //      (soit le recul complet, pompe contre boîtier)
        //  ELLE PEND SOUS LE CANON, elle ne l'entoure pas.
        //  C'était un manchon coaxial, centré sur l'axe du canon : de
        //  n'importe où, on ne voyait qu'un renflement du tube. L'avant-
        //  bois d'un vrai fusil est un bloc plein accroché SOUS l'arme,
        //  celui que la main libre empoigne. C'est cette masse en
        //  dessous, et son décrochement, qui le rendent reconnaissable.
        var pompe = Racine("Pompe", t);
        var reposPompe = new Vector3(0f, -0.17f * E, 0.125f * L);
        pompe.transform.localPosition = reposPompe;
        var p = pompe.transform;

        // La course est inscrite sur la pièce elle-même, ici où la
        // longueur du fusil est connue. L'animation n'aura qu'à la lire.
        pompe.AddComponent<PompeCoulissante>().Regler(reposPompe, -0.055f * L);

        Piece(p, "Corps", Formes.BoiteArrondie(0.40f),
              Vector3.zero,
              new Vector3(0.40f * E, 0.46f * E, 0.20f * L),
              Vector3.zero, BoisClair);

        // Cinq rainures en travers du dessous : la prise. Sans elles,
        // c'est un savon.
        for (int i = 0; i < 5; i++)
        {
            Piece(p, "Rainure" + i, Formes.BoiteArrondie(0.5f),
                  new Vector3(0f, -0.06f * E, (-0.060f + i * 0.030f) * L),
                  new Vector3(0.44f * E, 0.30f * E, 0.011f * L),
                  Vector3.zero, BoisFonce);
        }

        // La tige qui relie la pompe au boîtier. C'est elle qui remplit
        // l'espace laissé derrière la pompe : sans elle, l'avant de
        // l'arme aurait l'air détaché du reste pendant le recul.
        Piece(t, "TigeDePompe", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, -0.30f * E, 0.030f * L),
              new Vector3(0.10f * E, 0.20f * L, 0.10f * E),
              new Vector3(90f, 0f, 0f), MetalSombre);

        // La fenêtre d'éjection : c'est par là que sort la douille, et
        // elle donne à l'animation un point de départ précis. Elle est
        // posée EN SAILLIE sur la plaque d'éjection — enfoncée dedans,
        // elle disparaissait entièrement à l'intérieur, et le flanc
        // n'était qu'un rectangle gris uni.
        //
        // Comme l'arme est couchée sur son flanc droit, cette fenêtre
        // regarde le ciel : c'est le détail le plus lisible de l'arme.
        Piece(t, "FenetreEjection", Formes.BoiteArrondie(0.2f),
              new Vector3(0.355f * E, 0.06f * E, -0.100f * L),
              new Vector3(0.04f * E, 0.20f * E, 0.075f * L),
              Vector3.zero, Noir);

        // --- Le poignet, puis la crosse ---
        //  Deux pièces et non une. Un seul cône du boîtier au talon
        //  donnait une carotte ; c'est l'étranglement entre les deux
        //  qui fait lire une crosse de fusil.
        //  ELLE EST PLATE, comme une vraie : haute et mince, jamais
        //  épaisse. Ronde et large, elle formait un gros boudin au
        //  milieu de l'arme — le défaut que Jabah a pointé. On gagne la
        //  hauteur qu'on retire à l'épaisseur, et la silhouette revient.
        Piece(t, "Poignet", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, -0.09f * E, -0.300f * L),
              new Vector3(0.26f * E, 0.15f * L, 0.36f * E),
              new Vector3(90f, 0f, 0f), BoisClair);

        Piece(t, "Crosse", Formes.Cylindre(0.30f, 0.5f),
              new Vector3(0f, -0.11f * E, -0.420f * L),
              new Vector3(0.28f * E, 0.19f * L, 0.56f * E),
              new Vector3(90f, 0f, 0f), BoisClair);

        Piece(t, "Talon", Formes.Cylindre(0.5f, 0.46f),
              new Vector3(0f, -0.11f * E, -0.530f * L),
              new Vector3(0.30f * E, 0.03f * L, 0.60f * E),
              new Vector3(90f, 0f, 0f), BoisFonce);

        // --- Le pontet et la détente ---
        //  Le pontet reste À PLAT. Tourné de 90°, son échelle s'appliquait
        //  avant la rotation : l'anneau devenait un ovale très allongé,
        //  vu de la tranche — d'où deux fils tendus sous l'arme au lieu
        //  d'une boucle.
        //
        //  Son anneau est DEBOUT dans le plan de l'arme. Comme l'arme
        //  elle-même bascule ensuite d'un quart de tour, il se retrouve
        //  face à la caméra : on voit la boucle. À plat, on n'en aurait
        //  vu que la tranche — deux fils tendus sous le fusil.
        Piece(t, "Pontet", Formes.Anneau(0.34f, 0.55f),
              new Vector3(0f, -0.30f * E, -0.215f * L),
              new Vector3(0.40f * E, 0.10f * E, 0.40f * E),
              new Vector3(0f, 0f, 90f), Laiton);

        Piece(t, "Detente", Formes.BoiteArrondie(0.5f),
              new Vector3(0f, -0.29f * E, -0.215f * L),
              new Vector3(0.07f * E, 0.16f * E, 0.028f * L),
              Vector3.zero, Laiton);

        // --- L'embout orange ---
        //  Le marqueur universel du jouet. C'est lui qui empêche l'arme
        //  d'être lue comme une vraie, et il vaut tous les discours.
        //  Plus large que le canon, sinon il ne se voit pas de dessus.
        //  C'est un ANNEAU et non un disque plein. En disque, il bouchait
        //  l'âme du canon : de face, l'arme braquée sur le joueur n'était
        //  qu'une pastille orange uniforme.
        //  Il porte le mouchard qui l'allume : c'est lui qui dira que
        //  l'arme est hyperchargée.
        var embout = Piece(t, "Embout", Formes.Anneau(0.44f, 1f),
              new Vector3(0f, 0.10f * E, 0.485f * L),
              new Vector3(0.34f * E, 0.030f * L, 0.34f * E),
              new Vector3(90f, 0f, 0f), Orange);

        embout.AddComponent<EmboutCharge>().Eteindre();

        // --- L'âme du canon : le trou ---
        //  Invisible tant que l'arme est posée à plat. Mais quand elle se
        //  lève et vise le joueur, c'est ELLE qu'on regarde : sans elle,
        //  le canon braqué sur vous n'est qu'une pastille orange. Un
        //  cercle noir au milieu, et l'image devient une menace.
        //
        //  Légèrement en retrait pour qu'on lise un creux et non un
        //  disque peint.
        Piece(t, "Ame", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0.10f * E, 0.425f * L),
              new Vector3(0.17f * E, 0.140f * L, 0.17f * E),
              new Vector3(90f, 0f, 0f), new Color(0.05f, 0.05f, 0.06f));

        // --- Le guidon ---
        Piece(t, "Guidon", Formes.BoiteArrondie(0.4f),
              new Vector3(0f, 0.26f * E, 0.430f * L),
              new Vector3(0.07f * E, 0.14f * E, 0.020f * L),
              Vector3.zero, Laiton);

        // --- L'éclair de bouche, éteint ---
        //  Deux cônes emboîtés : une gerbe courte et large, un cœur plus
        //  long et pâle. Un seul cône donne une flamme de briquet.
        //
        //  IL EST GROS. À la moitié de la longueur du canon, il n'était
        //  qu'un reflet sur la bouche : on ne voyait pas qu'un coup était
        //  parti. Une détonation qui n'aveugle pas ne se remarque pas.
        var eclair = Racine("Eclair", t);
        eclair.transform.localPosition = new Vector3(0f, 0.10f * E, 0.505f * L);
        var e2 = eclair.transform;

        //  UN SEUL CÔNE, PAS DEUX. J'en avais mis deux emboîtés — une
        //  gerbe orange et un cœur pâle qui dépassait — et le résultat
        //  était imprévisible : la même flamme sortait orange sous un
        //  angle et NOIRE sous l'autre, sur l'image la plus importante
        //  du tir. Deux surfaces qui occupent le même espace ne se
        //  départagent pas de façon fiable.
        //
        //  Un cône suffit largement à dire « le coup est parti ».
        //  SA COULEUR DÉPASSE LE BLANC : 1,7 de rouge là où le maximum
        //  affichable est 1. C'est volontaire.
        //
        //  La pièce est sombre, et une matière ordinaire n'en rend que
        //  les deux tiers : une flamme peinte en orange franc sortait
        //  brunâtre. J'ai essayé l'émission (elle sortait magenta) puis
        //  un shader non éclairé (elle sortait NOIRE, un trou net dans
        //  l'image, sur cet angle-là seulement). Les deux chemins
        //  d'exception se comportent mal ici.
        //
        //  Une couleur sur-exposée sur la matière ORDINAIRE — celle qui
        //  marche partout ailleurs dans le jeu — donne le même résultat
        //  sans aucun cas particulier : l'éclairage la ramène sous 1 et
        //  elle sort franche.
        var flamme = new Color(1.7f, 1.25f, 0.55f);

        //  LA POINTE N'EST PAS TOUT À FAIT NULLE. À rayon zéro, tous les
        //  sommets du haut se confondent en un seul point : la moitié
        //  des triangles du cône ont une surface nulle. Ils ne
        //  provoquent aucune erreur, et la forme paraît juste — jusqu'à
        //  ce qu'elle sorte NOIRE sous un certain angle et une certaine
        //  taille, sans rien pour l'expliquer.
        //
        //  Deux centièmes de rayon suffisent à ce que chaque triangle
        //  ait une vraie surface, et la pointe reste une pointe.
        Flamme(Piece(e2, "Gerbe", Formes.Cylindre(0.02f, 0.5f),
                     new Vector3(0f, 0f, 0.5f),
                     new Vector3(1.35f, 1f, 1.35f),
                     new Vector3(90f, 0f, 0f), flamme), flamme);

        //  Assez gros pour qu'on ne puisse pas rater le coup, assez
        //  petit pour rester une gerbe de canon. À 1,55 il faisait la
        //  taille du buste d'en face et ressemblait à une flamme de
        //  bougie géante.
        eclair.AddComponent<EclairDeBouche>().Regler(0.95f * E);

        // --- Les deux douilles, éteintes ---
        //  Une rouge et une grise plutôt qu'une seule qu'on repeindrait :
        //  repeindre en pleine animation est un effet de bord, et ces
        //  animations doivent rester de simples fonctions du temps pour
        //  rester photographiables.
        var fenetre = new Vector3(0.36f * E, 0.06f * E, -0.100f * L);

        foreach (var reelle in new[] { true, false })
        {
            var d = Cartouche(t, reelle ? "DouilleReelle" : "DouilleVide", reelle);
            d.AddComponent<DouilleEjectable>().Regler(fenetre, 0.62f * E);
        }

        Poser(racine);
        return racine;
    }

    // Fait reposer l'assemblage sur le plan y = 0 de son ancre.
    //
    // Sans ça, l'arme est construite autour de l'axe du canon : la
    // moitié de son volume passe SOUS le point où on l'accroche, donc
    // sous le plateau. On ne s'en aperçoit pas — le dessous d'un fusil
    // posé à plat ne se voit pas — jusqu'au jour où une pièce basse
    // disparaît sans raison.
    //
    // Mesuré plutôt que calculé : ça reste juste si je change les
    // proportions demain.
    private static void Poser(GameObject assemblage)
    {
        var rendus = assemblage.GetComponentsInChildren<Renderer>();
        if (rendus.Length == 0) return;

        float bas = float.MaxValue;
        foreach (var r in rendus) bas = Mathf.Min(bas, r.bounds.min.y);

        float sol = assemblage.transform.position.y;
        assemblage.transform.localPosition += new Vector3(0f, sol - bas, 0f);
    }

    // ------------------------------------------------------------
    //  LA CARTOUCHE
    // ------------------------------------------------------------
    //  Un culot de laiton et un corps de plastique. Rouge quand elle
    //  est réelle, gris pâle quand elle est vide — c'est le code
    //  couleur de vraies cartouches de chasse, et il n'a pas besoin
    //  d'être expliqué.
    //
    //  Bâtie à sa taille réelle : 6,5 cm de long, 1,85 de diamètre.
    //  Minuscule à l'écran, et c'est normal : elle n'est lisible que
    //  quand une animation la rapproche — la loupe qui en révèle une,
    //  ou celle qui vole hors de l'arme.
    //
    //  Couchée le long de Z, culot vers l'arrière, comme dans le canon.

    public static GameObject Cartouche(Transform parent, string nom, bool reelle)
    {
        var racine = Racine(nom, parent);
        var t = racine.transform;

        const float LONG = 0.179f;   // 6,5 cm
        const float GROS = 0.051f;   // 1,85 cm

        Piece(t, "Corps", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0f, LONG * 0.16f),
              new Vector3(GROS, LONG * 0.68f, GROS),
              new Vector3(90f, 0f, 0f),
              reelle ? new Color(0.78f, 0.14f, 0.13f) : new Color(0.86f, 0.86f, 0.84f));

        // Le culot de laiton : c'est lui qui dit « cartouche » et non
        // « bâtonnet ».
        Piece(t, "Culot", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0f, -LONG * 0.34f),
              new Vector3(GROS * 1.06f, LONG * 0.32f, GROS * 1.06f),
              new Vector3(90f, 0f, 0f), Laiton);

        // Le bourrelet du culot, une bague à peine plus large.
        Piece(t, "Bourrelet", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, 0f, -LONG * 0.47f),
              new Vector3(GROS * 1.18f, LONG * 0.06f, GROS * 1.18f),
              new Vector3(90f, 0f, 0f), Laiton);

        //  L'AURA, éteinte. Elle ne sert qu'à la loupe : la cartouche
        //  s'y révèle à sa vraie place, DANS l'arme, et à sa vraie
        //  taille — six centimètres et demi sur un fusil qui en fait
        //  cent cinq. Minuscule. Sans halo pour dire « ici », on ne la
        //  trouve pas.
        //
        //  UNE BULLE ET NON UN DISQUE. Un disque ne se voit que de
        //  face ; couchée dans le canon, la cartouche pointe vers le
        //  côté de la table et son halo serait vu par la tranche —
        //  un trait. Une bulle se lit sous n'importe quel angle.
        //
        //  Non éclairée : une aura qui prend l'ombre de la pièce n'est
        //  plus une aura.
        var halo = Piece(t, "Aura", Formes.Boule(),
              Vector3.zero,
              new Vector3(GROS * 3.4f, GROS * 3.4f, LONG * 1.45f),
              Vector3.zero,
              reelle ? new Color(1f, 0.35f, 0.30f) : new Color(0.72f, 0.92f, 1f));

        var rh = halo.GetComponent<MeshRenderer>();
        rh.sharedMaterial = Vitre(reelle ? new Color(1f, 0.42f, 0.36f)
                                         : new Color(0.75f, 0.93f, 1f), 0.40f);
        rh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        halo.SetActive(false);

        return racine;
    }

    // ------------------------------------------------------------
    //  LES YEUX
    // ------------------------------------------------------------
    //  Deux ovales noirs sur le devant du crâne, et rien d'autre.
    //
    //  Ils servent d'abord à quelque chose de très concret : sans
    //  repère sur une sphère lisse, un mouvement de tête est
    //  invisible. Elle peut reculer, plonger, pivoter — on ne voit
    //  qu'une boule immobile. Deux points suffisent à rendre chaque
    //  geste lisible.
    //
    //  Posés dans le repère de la tête, ils la suivent partout sans
    //  qu'aucune animation ait à s'en occuper.

    private static readonly Color NoirDeLOeil = new Color(0.09f, 0.08f, 0.10f);

    public static GameObject Yeux(Transform tete)
    {
        if (tete == null) return null;

        //  S'ILS EXISTENT DÉJÀ, ON LES REPEINT — et ce n'est pas une
        //  précaution en l'air. Disposition peint la tête avec TOUS ses
        //  enfants, les yeux compris : ils viraient au crème dès le
        //  deuxième passage et le visage redevenait une boule lisse.
        //
        //  Le défaut était invisible au premier rendu, puisque les yeux
        //  sont créés juste après la peinture. Il n'apparaissait qu'aux
        //  planches suivantes, où l'adversaire regardait sans yeux.
        var deja = tete.Find("Yeux");
        if (deja != null)
        {
            foreach (var r in deja.GetComponentsInChildren<MeshRenderer>(true))
                r.sharedMaterial = Matiere(NoirDeLOeil);
            return deja.gameObject;
        }

        var racine = Racine("Yeux", tete);
        var t = racine.transform;

        // Le crâne est une sphère de rayon 0,5 dans son propre repère,
        // et l'adversaire nous fait face : son devant est vers -Z.
        for (int cote = -1; cote <= 1; cote += 2)
        {
            Piece(t, cote < 0 ? "OeilGauche" : "OeilDroit", Formes.Boule(),
                  new Vector3(cote * 0.155f, 0.055f, -0.435f),
                  new Vector3(0.115f, 0.155f, 0.115f),
                  Vector3.zero, NoirDeLOeil);
        }

        return racine;
    }

    // ------------------------------------------------------------
    //  LE VISAGE DESSINÉ
    // ------------------------------------------------------------
    //  Un plan devant le crâne, qui porte une petite animation
    //  dessinée à la place des deux points. Voir VisageAdverse.cs pour
    //  ce qu'il a le droit de montrer — et surtout pour ce qu'il n'a
    //  pas le droit de montrer.
    //
    //  DÉCOUPÉ AU SEUIL D'OPACITÉ, ET NON TRANSPARENT. Une matière
    //  transparente en URP demande six réglages et se range mal quand
    //  elle croise d'autres transparences — la bulle du bouclier passe
    //  justement devant ce visage. Un découpage franc n'a aucun de ces
    //  problèmes, et un visage de dessin animé a de toute façon des
    //  bords nets.
    //
    //  ÉCLAIRÉ PAR LA SCÈNE et non plat : posé sur un crâne que la
    //  lampe chauffe, un visage sans ombre aurait l'air collé dessus.
    public static GameObject Visage(Transform tete)
    {
        if (tete == null) return null;

        var deja = tete.Find("Visage");
        if (deja != null) return deja.gameObject;

        var racine = Racine("Visage", tete);

        //  Le crâne est une sphère de rayon 0,5 et son devant est vers
        //  -Z. On se pose légèrement DEVANT la surface : à ras, les
        //  coins du plan s'enfonceraient dans la boule.
        var go = new GameObject("Dessin");
        go.transform.SetParent(racine.transform, false);
        go.transform.localPosition = new Vector3(0f, 0.045f, -0.515f);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one * 0.62f;

        go.AddComponent<MeshFilter>().sharedMesh = Plan();

        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = MatiereVisage();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        go.AddComponent<VisageAdverse>();
        return racine;
    }

    private static Mesh planVisage;

    private static Mesh Plan()
    {
        if (planVisage != null) return planVisage;

        planVisage = new Mesh { name = "Plan" };
        planVisage.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f), new Vector3(0.5f,  0.5f, 0f),
        };
        planVisage.uv = new[]
        {
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0f, 1f), new Vector2(1f, 1f),
        };
        //  L'ORDRE DES SOMMETS DÉCIDE DE QUEL CÔTÉ LE PLAN EXISTE.
        //
        //  Avec l'ordre inverse, la normale du maillage pointait vers
        //  -Z ; le demi-tour appliqué au transform — nécessaire pour que
        //  le dessin ne soit pas en miroir — la retournait alors vers le
        //  fond. On voyait le DOS du plan, et un dos n'est pas dessiné.
        //
        //  Le contrôle disait pourtant « on voit sa face » : il mesurait
        //  `transform.forward`, l'orientation de l'objet, et non la
        //  direction de sa normale. Les deux sont ici opposées. Un outil
        //  de vérification qui mesure à côté est pire que pas d'outil.
        planVisage.triangles = new[] { 0, 1, 2, 2, 1, 3 };
        planVisage.RecalculateNormals();
        planVisage.RecalculateBounds();
        return planVisage;
    }

    private static Material MatiereVisage()
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");

        //  UNE MATIÈRE PAR VISAGE, et non partagée : le composant
        //  change sa texture et son décalage à chaque image. Une
        //  matière commune ferait jouer la même expression à tout ce
        //  qui la porterait — et le jour où le joueur aura un visage
        //  lui aussi, les deux seraient collés l'un à l'autre.
        var m = new Material(sh) { name = "Visage" };

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);

        //  Le découpage : tout ce qui est plus transparent que la moitié
        //  n'est pas dessiné du tout.
        if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);
        if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.5f);
        m.EnableKeyword("_ALPHATEST_ON");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;

        return m;
    }

    // ------------------------------------------------------------
    //  LE PERSONNAGE : le reste, rien ici, et c'est voulu
    // ------------------------------------------------------------
    //  L'adversaire garde les formes nues d'Unity — une tête ovale, un
    //  buste, deux mains — simplement peintes par Disposition.
    //
    //  J'avais construit un pantin de bois articulé : crâne en ovale,
    //  mâchoire, cou, épaules en boules, mains à quatre doigts avec le
    //  pouce écarté. Jabah l'a regardé et l'a fait retirer : c'était
    //  moins bien. À cette distance, la silhouette nue est plus lisible
    //  et plus inquiétante que la version détaillée.
    //
    //  Ne pas le refaire sans qu'il le demande.

    // ------------------------------------------------------------
    //  LE DÉCOR
    // ------------------------------------------------------------
    //  Loin derrière, hors de la lumière, et flou dans l'esprit du
    //  joueur. Trois pièces suffisent à chaque objet ; au-delà, on
    //  ajoute des sommets que personne ne verra.

    public static GameObject Chaise(Transform parent, Color couleur)
    {
        var racine = Racine("ModeleChaise", parent);
        var t = racine.transform;

        Piece(t, "Dossier", Formes.BoiteArrondie(0.14f),
              new Vector3(0f, 0.06f, 0f),
              new Vector3(0.84f, 0.86f, 1f), Vector3.zero, couleur);

        // Deux montants qui dépassent : le dossier seul ressemblait à
        // une porte posée derrière l'adversaire.
        Piece(t, "MontantGauche", Formes.BoiteArrondie(0.4f),
              new Vector3(-0.44f, -0.10f, 0f),
              new Vector3(0.12f, 1f, 1.1f), Vector3.zero, couleur);

        Piece(t, "MontantDroit", Formes.BoiteArrondie(0.4f),
              new Vector3(0.44f, -0.10f, 0f),
              new Vector3(0.12f, 1f, 1.1f), Vector3.zero, couleur);

        return racine;
    }

    public static GameObject Lampe(Transform parent, Color couleur)
    {
        var racine = Racine("ModeleLampe", parent);
        var t = racine.transform;

        // L'abat-jour est un dôme RETOURNÉ : ouvert vers le bas, comme
        // une suspension de bistrot.
        Piece(t, "AbatJour", Formes.Dome(),
              new Vector3(0f, 0.18f, 0f),
              new Vector3(1f, 0.9f, 1f), new Vector3(180f, 0f, 0f), couleur);

        Piece(t, "Anneau", Formes.Anneau(0.18f, 0.5f),
              new Vector3(0f, -0.28f, 0f),
              new Vector3(1.02f, 0.16f, 1.02f), Vector3.zero, couleur);

        // Le disque de l'ampoule, encastré sous l'abat-jour. C'est lui
        // qu'on voit briller quand on regarde la lampe de face.
        Piece(t, "Ampoule", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0f, -0.30f, 0f),
              new Vector3(0.62f, 0.10f, 0.62f), Vector3.zero, Color.white);

        return racine;
    }

    public static GameObject Cadre(Transform parent, Color couleur)
    {
        var racine = Racine("ModeleCadre", parent);
        var t = racine.transform;

        Piece(t, "Bordure", Formes.BoiteArrondie(0.06f),
              Vector3.zero, Vector3.one, Vector3.zero, couleur);

        // La toile, un peu en avant et plus sombre : de loin, c'est ce
        // décalage qui fait un tableau plutôt qu'une plaque.
        Piece(t, "Toile", Formes.BoiteArrondie(0.04f),
              new Vector3(0f, 0f, -0.30f),
              new Vector3(0.82f, 0.78f, 0.5f), Vector3.zero,
              new Color(couleur.r * 0.45f, couleur.g * 0.38f, couleur.b * 0.42f));

        return racine;
    }

    public static GameObject Etagere(Transform parent, Color couleur)
    {
        var racine = Racine("ModeleEtagere", parent);
        var t = racine.transform;

        Piece(t, "Planche", Formes.BoiteArrondie(0.05f),
              Vector3.zero, Vector3.one, Vector3.zero, couleur);

        // Une bouteille dessus : un objet reconnaissable au fond du
        // décor pose le lieu bien mieux qu'une planche nue. Rangée au
        // bout LOIN du cadre, sinon elle se superpose au tableau.
        Piece(t, "Bouteille", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0.28f, 2.6f, 0f),
              new Vector3(0.16f, 4.2f, 0.5f), Vector3.zero, VertEau);

        Piece(t, "Goulot", Formes.Cylindre(0.5f, 0.5f),
              new Vector3(0.28f, 5.6f, 0f),
              new Vector3(0.07f, 1.8f, 0.22f), Vector3.zero, VertEau);

        return racine;
    }

    private static GameObject Racine(string nom, Transform parent)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go;
    }

    // Un objet inconnu ne doit pas disparaître silencieusement : un
    // cube bien visible vaut mieux qu'un emplacement vide inexpliqué.
    private static void Inconnu(Transform t)
    {
        Piece(t, "Inconnu", Formes.BoiteArrondie(0.2f),
              new Vector3(0f, 0.06f, 0f),
              new Vector3(0.16f, 0.12f, 0.16f), Vector3.zero, Orange);
    }
}
