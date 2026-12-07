// ============================================================
//  LE VISAGE DE L'ADVERSAIRE
// ------------------------------------------------------------
//  Un plan posé devant son crâne, qui joue une petite animation
//  dessinée. Il remplace les deux points noirs.
//
//  POURQUOI CE N'EST PAS DE LA DÉCORATION.
//
//  Ce jeu est un jeu de LECTURE DE L'ADVERSAIRE. Dans le jeu dont il
//  s'inspire, la moitié de la tension vient de regarder l'autre.
//  Jusqu'ici l'adversaire était une sphère crème avec deux points :
//  il n'y avait rien à lire. Le bot sait des choses — il a consulté,
//  il a regardé dans le canon — et on n'apprenait jamais rien en le
//  regardant.
//
//  CE QU'IL MONTRE, ET SURTOUT CE QU'IL NE MONTRE PAS.
//
//  Uniquement des ÉVÉNEMENTS PUBLICS : il encaisse, il est menotté, il
//  boit, il consulte. Le fait qu'il consulte est public ; ce qu'il
//  apprend ne l'est pas. Il prend donc l'air concentré quand il lève
//  sa loupe, puis revient au visage neutre — jamais l'air confiant
//  parce qu'il vient de voir une cartouche réelle.
//
//  Sans cette règle, le visage remplacerait les objets : on lirait sa
//  tête au lieu d'acheter de l'information, et tout le système
//  d'objets perdrait sa raison d'être.
//
//  L'IMAGE EST UNE PLANCHE HORIZONTALE de vignettes CARRÉES. Le
//  nombre d'images s'en déduit — largeur divisée par hauteur — donc
//  aucune convention de nom à retenir et rien qui puisse se
//  désaccorder. `Outils/convertir-visage.py` produit toujours cette
//  forme-là, quel que soit le GIF d'entrée.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

public class VisageAdverse : MonoBehaviour
{
    //  Les GIF tournent le plus souvent autour de douze images par
    //  seconde, et le convertisseur ramène tout à cette cadence : le
    //  jeu n'a donc qu'un seul nombre à connaître.
    public const float CADENCE = 12f;

    private const string DOSSIER = "Visages/";

    //  Le visage par défaut. Tout y revient, et c'est ce qui garantit
    //  qu'une expression ne reste jamais collée.
    public const string DEFAUT = "defaut";

    private MeshRenderer peau;
    private Material matiere;

    private static readonly Dictionary<string, Texture2D> banque =
        new Dictionary<string, Texture2D>();

    private Texture2D planche;
    private int images = 1;
    private float depuis;
    private bool boucle;
    private string joue;

    //  Combien de temps l'expression tient avant de rendre la main au
    //  visage neutre. Zéro pour une expression qui boucle.
    private float reste;

    // ------------------------------------------------------------
    //  RELIÉ À LA DEMANDE, ET NON DANS `Awake`.
    // ------------------------------------------------------------
    //  `Awake` ne tourne PAS hors du mode Play. Le contrôle qui
    //  photographie les expressions depuis l'éditeur trouvait donc un
    //  composant sans matière : le plan était allumé, tourné vers la
    //  caméra, et parfaitement vide. Douze crânes chauves.
    //
    //  Le défaut n'aurait pas existé dans le jeu — là, `Awake` tourne —
    //  ce qui est exactement ce qui le rendait dangereux : l'outil
    //  censé vérifier le visage était le seul à ne pas le voir.
    //
    //  `sharedMaterial` ET NON `material` : `Modeles` fabrique déjà une
    //  matière par visage, donc il n'y a rien à protéger d'un partage.
    //  Demander `material` en fabriquerait une COPIE de plus — inutile
    //  dans le jeu, et une fuite dans l'éditeur, où les copies ne sont
    //  jamais ramassées.
    private void Relier()
    {
        if (matiere != null) return;
        if (peau == null) peau = GetComponent<MeshRenderer>();
        if (peau != null) matiere = peau.sharedMaterial;
    }

    // ------------------------------------------------------------
    //  Montrer une expression.
    // ------------------------------------------------------------
    //  `secondes` à zéro : elle boucle jusqu'à ce qu'on en demande une
    //  autre. Sinon elle joue, puis le visage revient au neutre.
    public void Montrer(string nom, float secondes = 0f)
    {
        Relier();

        var t = Planche(nom);

        //  PAS DE FICHIER, PAS DE CHANGEMENT. Les expressions arrivent
        //  une par une ; demander celle qui n'existe pas encore doit
        //  laisser le visage tel quel, pas l'effacer.
        if (t == null) return;

        planche = t;
        joue = nom;
        images = Mathf.Max(1, t.width / Mathf.Max(1, t.height));
        depuis = 0f;
        reste = secondes;
        boucle = secondes <= 0f;

        if (matiere != null)
        {
            matiere.mainTexture = t;
            matiere.mainTextureScale = new Vector2(1f / images, 1f);
            matiere.mainTextureOffset = Vector2.zero;
        }

        if (peau != null && !peau.enabled) peau.enabled = true;
    }

    public void Neutre()
    {
        if (joue != DEFAUT) Montrer(DEFAUT);
    }

    void Update()
    {
        Relier();
        if (planche == null || matiere == null) return;

        depuis += Time.deltaTime;

        int i = Mathf.FloorToInt(depuis * CADENCE);
        if (boucle) i %= images;
        else i = Mathf.Min(i, images - 1);

        matiere.mainTextureOffset = new Vector2(i / (float)images, 0f);

        //  L'expression rend la main au neutre quand son temps est
        //  passé. Le compte tourne même si la planche est plus courte :
        //  une expression d'une demi-seconde tenue deux secondes reste
        //  sur sa dernière image, ce qui est exactement ce qu'on veut
        //  pour un visage qui « garde » son air.
        if (!boucle)
        {
            reste -= Time.deltaTime;
            if (reste <= 0f) Neutre();
        }
    }

    // ------------------------------------------------------------

    private static Texture2D Planche(string nom)
    {
        if (string.IsNullOrEmpty(nom)) return null;

        Texture2D t;
        if (banque.TryGetValue(nom, out t)) return t;

        //  Retenu même nul : sinon une expression absente relancerait
        //  une recherche disque à chaque fois qu'on la demande.
        t = Resources.Load<Texture2D>(DOSSIER + nom);
        banque[nom] = t;

        if (t == null)
            Debug.Log("Visage pas encore fourni : " + nom + " (le jeu continue)");

        return t;
    }

    //  Y a-t-il au moins le visage neutre ? Tant qu'il manque, on garde
    //  les deux points noirs : un crâne parfaitement lisse serait pire
    //  que des yeux sommaires.
    public static bool Disponible()
    {
        return Planche(DEFAUT) != null;
    }
}
