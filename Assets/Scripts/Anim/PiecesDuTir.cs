// ============================================================
//  LES PIÈCES DU TIR
// ------------------------------------------------------------
//  Deux mouchards posés par Modeles.Fusil, sur le même principe que
//  PompeCoulissante : ils retiennent les nombres qui ne se
//  connaissent qu'au moment où l'on construit l'arme.
//
//  L'éclair et la douille dépendent tous deux de la taille du fusil.
//  Les recalculer dans l'animation obligerait à retrouver cette
//  taille depuis le code d'animation, et le jour où je changerais
//  les proportions de l'arme, la douille sortirait à côté de sa
//  fenêtre sans que rien ne le signale.
// ============================================================

using UnityEngine;

// L'éclair de bouche : il n'existe que pendant un dixième de seconde.
// Le reste du temps il est éteint, à sa place, prêt.
public class EclairDeBouche : MonoBehaviour
{
    [Tooltip("Taille de l'éclair une fois complètement ouvert.")]
    public float ampleur = 0.3f;

    public void Regler(float ampleur)
    {
        this.ampleur = ampleur;
        Montrer(0f);
    }

    //  ouverture de 0 (éteint) à 1 (plein).
    //
    //  `facteur` multiplie la taille sans rien changer dans le
    //  composant : c'est ainsi qu'un tir hyperchargé fait une gerbe
    //  plus grosse. Passé en argument plutôt qu'écrit dans `ampleur`,
    //  parce qu'une valeur modifiée en pleine animation devrait être
    //  remise après — et ce qui doit se défaire finit par ne pas se
    //  défaire.
    public void Montrer(float ouverture, float facteur = 1f)
    {
        bool vivant = ouverture > 0.001f;
        if (gameObject.activeSelf != vivant) gameObject.SetActive(vivant);
        if (!vivant) return;

        float a = ampleur * facteur;

        // Il s'ouvre plus vite en largeur qu'en longueur : c'est ce qui
        // donne la gerbe plutôt que la boule.
        transform.localScale = new Vector3(
            a * ouverture,
            a * ouverture,
            a * (0.35f + 0.65f * ouverture));
    }
}

// La douille éjectée. Elle vit dans le fusil, éteinte, et ne sort que
// le temps du coup de pompe.
public class DouilleEjectable : MonoBehaviour
{
    [Tooltip("Où elle attend, dans le repère du modèle de fusil.")]
    public Vector3 depart;

    [Tooltip("De combien elle s'écarte de l'arme.")]
    public float portee = 0.5f;

    public void Regler(Vector3 depart, float portee)
    {
        this.depart = depart;
        this.portee = portee;
        transform.localPosition = depart;
        gameObject.SetActive(false);
    }

    // ------------------------------------------------------------
    //  LE VOL : ELLE TOMBE VRAIMENT, ET ELLE REBONDIT
    // ------------------------------------------------------------
    //  Elle suivait avant une courbe toute faite, de 0 à 1, qui se
    //  terminait où elle voulait — c'est-à-dire EN L'AIR. On la figeait
    //  ensuite à cet endroit et ça se voyait : une douille suspendue.
    //
    //  Maintenant elle vole pour de bon : un élan, la pesanteur, et le
    //  plateau qui la renvoie de plus en plus mollement jusqu'à ce
    //  qu'elle s'immobilise.
    //
    //  ET ÇA RESTE UNE FONCTION DU TEMPS. C'est la règle de tout le
    //  projet : on doit pouvoir demander « où es-tu à 0,43 seconde ? »
    //  sans avoir joué les 0,42 précédentes, sinon plus aucune
    //  animation n'est photographiable depuis l'éditeur. Une simulation
    //  qui avance pas à pas l'aurait interdit — d'où le calcul rebond
    //  par rebond, refait entièrement à chaque appel.
    //
    //  EN COORDONNÉES DU MONDE, et c'est nouveau : la trajectoire
    //  d'avant vivait dans le repère du fusil, donc une douille tombée
    //  repartait avec l'arme qu'on repose. Elle est fille du fusil et
    //  le restera ; on lui impose simplement sa place dans le monde.

    //  DES VITESSES ABSOLUES, ET NON DES MULTIPLES DE LA TAILLE DU
    //  FUSIL. C'est ma première version qui avait tort : elle tirait
    //  ses vitesses de `portee`, une distance de quelques centimètres,
    //  ce qui donnait un saut d'un centimètre et demi — invisible.
    //  Une douille éjectée saute d'une dizaine de centimètres, que
    //  l'arme soit grande ou petite. C'est la pesanteur qui fixe
    //  l'échelle, pas le modèle.
    private const float PESANTEUR = 26.95f;   // 9,81 m/s² à notre échelle
    private const float DE_COTE = 0.60f;      // ~22 cm/s
    private const float VERS_LE_HAUT = 4.20f; // de quoi monter ~12 cm
    private const float VERS_L_AVANT = 0.25f;
    private const float REBOND = 0.52f;       // ce qu'il reste de vitesse
    private const float FROTTEMENT = 0.78f;   // ce que le bois lui prend
    private const float ARRETEE = 0.35f;      // sous quoi elle ne repart plus
    private const int   RENONCE = 6;          // au-delà, elle roule à peine

    private Vector3 dep, elan;
    private float plateau;
    private bool lancee;

    //  Relève d'où elle part et avec quel élan. À appeler à l'instant
    //  de l'éjection : c'est la position du fusil À CE MOMENT-LÀ qui
    //  décide de tout le reste.
    public void Ejecter(float hauteurPlateau)
    {
        transform.localPosition = depart;
        dep = transform.position;
        plateau = hauteurPlateau;

        //  L'élan est écrit dans le repère de l'ARME — de côté, vers le
        //  haut, un peu vers l'avant — puis tourné dans le monde. Elle
        //  sort donc par sa fenêtre quelle que soit l'orientation du
        //  fusil, y compris quand il est épaulé.
        var sens = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
        elan = sens * new Vector3(DE_COTE, VERS_LE_HAUT, VERS_L_AVANT);

        lancee = true;
    }

    //  Où elle en est, `secondes` après l'éjection. Négatif : elle est
    //  encore dans l'arme.
    public void Voler(float secondes)
    {
        bool dehors = lancee && secondes > 0f;
        if (gameObject.activeSelf != dehors) gameObject.SetActive(dehors);
        if (!dehors) return;

        float reste = secondes;
        Vector3 lieu = dep, v = elan;
        float immobileDepuis = -1f;

        for (int n = 0; n <= RENONCE; n++)
        {
            // Quand touche-t-elle le bois ? Racine positive de
            //   hauteur + vy·t − ½·g·t² = 0
            float h = Mathf.Max(0f, lieu.y - plateau);
            float choc = (v.y + Mathf.Sqrt(v.y * v.y + 2f * PESANTEUR * h)) / PESANTEUR;

            if (reste < choc)
            {
                lieu += v * reste;
                lieu.y -= 0.5f * PESANTEUR * reste * reste;
                break;
            }

            lieu += v * choc;
            lieu.y = plateau;
            reste -= choc;

            //  Elle repart moins vite, vers le haut, et le bois freine
            //  sa course. Sous un cheveu de vitesse, elle est arrivée.
            float remontee = (PESANTEUR * choc - v.y) * REBOND;
            if (remontee < ARRETEE || n == RENONCE) { immobileDepuis = reste; break; }

            v = new Vector3(v.x * FROTTEMENT, remontee, v.z * FROTTEMENT);
        }

        transform.position = lieu;

        //  Elle tourne sur elle-même et sa toupie s'épuise : une douille
        //  qui sort à plat ressemble à une pièce qu'on pousse. Comme
        //  l'angle est une intégrale qui converge, il n'y a jamais de
        //  saut quand elle s'arrête.
        float tours = (1f - Mathf.Exp(-2.4f * secondes)) / 2.4f;
        var enVol = Quaternion.Euler(360f * tours, 210f * tours, 520f * tours);

        if (immobileDepuis < 0f) { transform.rotation = enVol; return; }

        //  Posée, elle se couche : son corps suit l'axe Z, donc un
        //  simple lacet suffit à la mettre à plat sur le bois.
        var couchee = Quaternion.Euler(0f, 26f + 520f * tours, 0f);
        transform.rotation = Quaternion.Slerp(enVol, couchee,
                                              Mathf.Clamp01(immobileDepuis / 0.20f));
    }

    //  Remet TOUT en ordre, y compris l'échelle. La loupe grossit cette
    //  même douille pour la montrer au joueur : sans cette remise à
    //  zéro, le tir suivant éjecterait une cartouche de vingt
    //  centimètres.
    public void Ranger()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
        Traverser(false);
        Opacite(1f);
        lancee = false;
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
        transform.localPosition = depart;
    }

    // ------------------------------------------------------------
    //  SE VOIR À TRAVERS L'ARME
    // ------------------------------------------------------------
    //  La loupe la révèle SANS LA DÉPLACER : elle reste engagée dans
    //  la chambre, là où elle est vraiment. Elle est donc derrière le
    //  boîtier du fusil, et invisible — à moins de la dessiner
    //  par-dessus tout le reste, ce que fait cette matière.
    //
    //  On garde les deux jeux de matières et on bascule de l'un à
    //  l'autre. Modifier celles d'origine obligerait à défaire le
    //  changement plus tard, et une animation qui doit se défaire
    //  finit toujours par ne pas se défaire.

    private Material[] traversantes;
    private bool auTravers;

    public void Traverser(bool oui)
    {
        if (miennes == null) Detacher();
        if (auTravers == oui) return;

        auTravers = oui;
        for (int i = 0; i < peaux.Length; i++)
        {
            var voulue = oui ? traversantes[i] : miennes[i];
            if (peaux[i] == null || voulue == null) continue;
            peaux[i].sharedMaterial = voulue;
        }
    }

    // ------------------------------------------------------------
    //  L'effacement
    // ------------------------------------------------------------
    //  Chaque pièce reçoit SA PROPRE matière : les modèles partagent
    //  les leurs pour n'en fabriquer qu'une par couleur, et faire
    //  disparaître la douille effacerait aussi les cartouches encore
    //  dans le canon.

    private Material[] miennes;
    private MeshRenderer[] peaux;

    public void Opacite(float part)
    {
        if (miennes == null) Detacher();

        float a = Mathf.Clamp01(part);
        foreach (var m in miennes)
        {
            if (m == null) continue;
            var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            c.a = a;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }
    }

    private void Detacher()
    {
        var rendus = GetComponentsInChildren<MeshRenderer>(true);
        peaux = rendus;
        miennes = new Material[rendus.Length];
        traversantes = new Material[rendus.Length];

        for (int i = 0; i < rendus.Length; i++)
        {
            var origine = rendus[i].sharedMaterial;
            if (origine == null) continue;

            //  Le jumeau traversant, dans sa couleur d'origine. Le halo
            //  passe DESSOUS la cartouche : superposés au même endroit,
            //  ils ne peuvent pas se départager par la distance.
            var teinte = origine.HasProperty("_BaseColor")
                       ? origine.GetColor("_BaseColor") : origine.color;
            bool halo = rendus[i].gameObject.name == "Aura";
            traversantes[i] = Modeles.Traversante(teinte, halo ? 0.40f : 1f,
                                                  halo ? 0 : 1);

            var m = new Material(origine);

            // Le réglage complet d'une matière transparente en URP. Il
            // ne suffit pas de baisser l'alpha : sans ces six lignes, la
            // pièce reste parfaitement opaque et on cherche longtemps.
            m.SetOverrideTag("RenderType", "Transparent");
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_SrcBlend"))
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend"))
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            rendus[i].sharedMaterial = m;
            miennes[i] = m;
        }
    }
}
