// ============================================================
//  LES PIÈCES DES OBJETS
// ------------------------------------------------------------
//  Deux mouchards posés par Modeles, sur le même principe que
//  PompeCoulissante et les pièces du tir : ils retiennent ce qui
//  ne se connaît qu'au moment où l'on construit le modèle.
//
//  Les retrouver depuis le code d'animation obligerait à répéter
//  là-bas des noms de pièces et des couleurs décidés ici, et le
//  jour où je changerais le modèle, l'animation se tromperait
//  sans que rien ne le signale.
// ============================================================

using UnityEngine;

// ------------------------------------------------------------
//  L'ÉTOURDISSEMENT
// ------------------------------------------------------------
//  Un anneau jaune posé à plat au-dessus du crâne, et des étoiles
//  qui tournent autour. Le vocabulaire du dessin animé, choisi
//  exprès : il dit « assommé », jamais « mort ».
//
//  C'est le seul composant du jeu qui s'anime tout seul, dans son
//  Update. Tout le reste passe par des scénarios, parce que tout le
//  reste a un début et une fin — celui-ci, non : il tourne tant que
//  la partie est finie, et c'est justement ce qui le rend lisible.
public class Etourdissement : MonoBehaviour
{
    public float rayon = 0.55f;
    public float vitesse = 95f;

    private Transform[] etoiles;
    private float angle;

    public void Regler(float rayon)
    {
        this.rayon = rayon;
        Ranger();
    }

    private void Ranger()
    {
        if (etoiles == null)
        {
            var trouvees = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in transform)
                if (t.name.StartsWith("Etoile")) trouvees.Add(t);
            etoiles = trouvees.ToArray();
        }
    }

    void Update()
    {
        Ranger();
        if (etoiles == null || etoiles.Length == 0) return;

        angle += vitesse * Time.deltaTime;

        for (int i = 0; i < etoiles.Length; i++)
        {
            float a = (angle + i * (360f / etoiles.Length)) * Mathf.Deg2Rad;

            //  Elles montent et descendent en tournant : sur un cercle
            //  parfaitement plat, les étoiles du fond disparaissent
            //  derrière la tête et on ne voit plus qu'un demi-anneau.
            etoiles[i].localPosition = new Vector3(
                Mathf.Cos(a) * rayon,
                Mathf.Sin(a * 2f) * rayon * 0.16f,
                Mathf.Sin(a) * rayon);

            etoiles[i].localRotation = Quaternion.Euler(0f, -angle * 1.7f, 0f);
        }
    }
}

// ------------------------------------------------------------
//  L'ÉCRAN DU TÉLÉPHONE
// ------------------------------------------------------------
//  Il montre une cartouche, rouge ou blanche, avec le numéro de sa
//  position dessus — ou un point d'interrogation quand il n'y a
//  plus rien à révéler.
//
//  LES DIX MASQUES vivent ici et non dans l'animation. Une
//  animation qui saurait quels segments allumer pour faire un 4
//  saurait déjà trop de choses sur le modèle : le jour où je
//  changerais l'afficheur, elle se tromperait sans rien dire.
public class EcranTelephone : MonoBehaviour
{
    //  Un bit par segment, dans l'ordre a b c d e f g. C'est la table
    //  universelle des afficheurs à sept segments, elle n'a rien
    //  d'inventé et se vérifie d'un coup d'œil.
    private static readonly int[] Masques =
    {
        0x3F, // 0 : a b c d e f
        0x06, // 1 : b c
        0x5B, // 2 : a b d e g
        0x4F, // 3 : a b c d g
        0x66, // 4 : b c f g
        0x6D, // 5 : a c d f g
        0x7D, // 6 : a c d e f g
        0x07, // 7 : a b c
        0x7F, // 8 : tout
        0x6F, // 9 : a b c d f g
    };

    private const string ORDRE = "abcdefg";

    public void Montrer(int position, bool reelle)
    {
        Allumer("Reelle", reelle);
        Allumer("Vide", !reelle);
        Allumer("Commun", true);
        Allumer("Interrogation", false);

        var chiffre = transform.Find("Chiffre");
        if (chiffre == null) return;
        chiffre.gameObject.SetActive(true);

        int masque = Masques[Mathf.Clamp(position, 0, 9)];
        for (int i = 0; i < ORDRE.Length; i++)
        {
            var barre = chiffre.Find(ORDRE[i].ToString());
            if (barre == null) continue;

            bool vive = (masque & (1 << i)) != 0;
            if (barre.gameObject.activeSelf != vive) barre.gameObject.SetActive(vive);
        }
    }

    //  Le téléphone tombe en panne quand il ne reste plus rien à
    //  dévoiler : l'objet est gaspillé. L'écran ne montre alors QUE le
    //  point d'interrogation — pas de cartouche, pas de numéro, sinon
    //  on croirait à une révélation incomplète.
    public void MontrerPanne()
    {
        Allumer("Reelle", false);
        Allumer("Vide", false);
        Allumer("Commun", false);
        Allumer("Chiffre", false);
        Allumer("Interrogation", true);
    }

    public void Eteindre()
    {
        Allumer("Reelle", false);
        Allumer("Vide", false);
        Allumer("Commun", false);
        Allumer("Chiffre", false);
        Allumer("Interrogation", false);
    }

    private void Allumer(string nom, bool oui)
    {
        var groupe = transform.Find(nom);
        if (groupe == null) return;
        if (groupe.gameObject.activeSelf != oui) groupe.gameObject.SetActive(oui);
    }
}

// ------------------------------------------------------------
//  L'EMBOUT DU CANON, QUI S'ALLUME
// ------------------------------------------------------------
//  Une arme hyperchargée se voit à son embout : orange au repos,
//  jaune vif quand le prochain tir fera double dégât.
//
//  CE LANGAGE EXISTAIT DÉJÀ. VueJeu.cs le fait depuis toujours, à
//  partir de l'état de la partie. L'animation ne l'invente pas,
//  elle s'y branche — et c'est volontaire : deux façons de dire la
//  même chose finissent toujours par se contredire.
//
//  Il lui faut SA PROPRE MATIÈRE. Les modèles partagent les leurs
//  pour n'en fabriquer qu'une par couleur ; repeindre l'embout
//  repeindrait toutes les pièces orange de la table.
public class EmboutCharge : MonoBehaviour
{
    public Color repos = new Color(0.95f, 0.45f, 0.12f);
    public Color charge = new Color(1f, 0.92f, 0.35f);

    private Material mienne;
    private float part = -1f;

    // 0 = orange, 1 = jaune vif.
    public void Allumer(float p)
    {
        p = Mathf.Clamp01(p);
        if (part >= 0f && Mathf.Abs(p - part) < 0.002f) return;
        part = p;

        if (mienne == null) Detacher();
        if (mienne == null) return;

        var c = Color.Lerp(repos, charge, p);
        if (mienne.HasProperty("_BaseColor")) mienne.SetColor("_BaseColor", c);
        if (mienne.HasProperty("_Color")) mienne.SetColor("_Color", c);
    }

    public void Eteindre() { Allumer(0f); }

    private void Detacher()
    {
        var r = GetComponent<MeshRenderer>();
        if (r == null || r.sharedMaterial == null) return;

        mienne = new Material(r.sharedMaterial);
        r.sharedMaterial = mienne;
    }
}
