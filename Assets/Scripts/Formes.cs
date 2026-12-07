// ============================================================
//  BOÎTE À FORMES
// ------------------------------------------------------------
//  Les quelques primitives qui manquent à Unity pour assembler
//  des objets reconnaissables : l'anneau plat, le dôme, la boîte
//  arrondie, et le cylindre à deux rayons.
//
//  Chaque maillage n'est fabriqué QU'UNE FOIS et partagé par tous
//  les objets qui l'utilisent — il y aura plus de cent petits
//  modèles dans la scène, il ne faut pas cent maillages.
//
//  Ce fichier ne connaît rien au jeu : ce sont des formes, rien
//  d'autre.
//
//  L'ORDRE DES SOMMETS COMPTE
//  Un triangle n'a qu'une face visible, et c'est l'ordre de ses
//  trois sommets qui décide laquelle. Écrit à l'envers, il devient
//  invisible du bon côté : on voit à travers la pièce et on découvre
//  son intérieur — sombre, éclairé au dos, et enfoui sous le plateau.
//  Rien ne signale l'erreur, ni Unity ni la console.
//
//  Toutes les parois de ce fichier étaient dans ce cas. Ne pas juger
//  ça à l'œil : Assets/Editor/ControleFormes.cs le mesure, en se
//  calibrant d'abord sur un maillage d'Unity.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

public static class Formes
{
    // Les maillages déjà fabriqués, rangés par leur description.
    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    private static Mesh Garder(string cle, System.Func<Mesh> fabrique)
    {
        Mesh m;
        if (cache.TryGetValue(cle, out m) && m != null) return m;
        m = fabrique();
        cache[cle] = m;
        return m;
    }

    // ------------------------------------------------------------
    //  Cylindre, cône tronqué, disque
    // ------------------------------------------------------------
    //  Hauteur 1, centré sur l'origine, comme le cylindre d'Unity :
    //  les échelles déjà réglées restent valables.
    //
    //  Rayons égaux -> cylindre droit.
    //  Rayon du haut à zéro -> cône.
    //  Rayons différents -> tronc de cône (la crosse du fusil).

    public static Mesh Cylindre(float rayonHaut, float rayonBas, int cotes = 32)
    {
        string cle = "cyl_" + rayonHaut + "_" + rayonBas + "_" + cotes;
        return Garder(cle, () =>
        {
            var s = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();

            Disque(s, n, t, rayonHaut, 0.5f, cotes, true);
            Disque(s, n, t, rayonBas, -0.5f, cotes, false);
            Tranche(s, n, t, rayonHaut, rayonBas, cotes);

            return Assembler(s, n, t, "Cylindre");
        });
    }

    // ------------------------------------------------------------
    //  Anneau plat
    // ------------------------------------------------------------
    //  Une rondelle : les menottes, la bordure du bouclier, le
    //  cerclage de la loupe, le pontet du fusil.
    //
    //  Diamètre extérieur 1, épaisseur donnée en fraction du rayon.

    public static Mesh Anneau(float epaisseurRelative, float hauteur = 0.25f, int cotes = 32)
    {
        string cle = "ann_" + epaisseurRelative + "_" + hauteur + "_" + cotes;
        return Garder(cle, () =>
        {
            float rExt = 0.5f;
            float rInt = Mathf.Clamp(0.5f - epaisseurRelative * 0.5f, 0.02f, 0.49f);
            float h = hauteur * 0.5f;

            var s = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();

            // Dessus et dessous : deux couronnes.
            Couronne(s, n, t, rInt, rExt, h, cotes, true);
            Couronne(s, n, t, rInt, rExt, -h, cotes, false);

            // Les deux parois, extérieure et intérieure.
            Paroi(s, n, t, rExt, h, cotes, false);
            Paroi(s, n, t, rInt, h, cotes, true);

            return Assembler(s, n, t, "Anneau");
        });
    }

    // ------------------------------------------------------------
    //  Boule
    // ------------------------------------------------------------
    //  Diamètre 1, centrée sur l'origine. Unity en fournit une, mais
    //  elle a trois fois plus de facettes qu'il n'en faut ici, et on
    //  ne peut pas régler sa finesse.
    //
    //  Sert aux articulations du mannequin : épaules, cou, poignets.
    //  C'est ce qui fait lire « pantin de bois » plutôt que « bloc ».

    public static Mesh Boule(int meridiens = 20, int paralleles = 12)
    {
        string cle = "boule_" + meridiens + "_" + paralleles;
        return Garder(cle, () =>
        {
            var s = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();

            for (int p = 0; p <= paralleles; p++)
            {
                // De -90° (pôle bas) à +90° (pôle haut).
                float phi = (p / (float)paralleles - 0.5f) * Mathf.PI;
                float y = Mathf.Sin(phi) * 0.5f;
                float r = Mathf.Cos(phi) * 0.5f;

                for (int m = 0; m <= meridiens; m++)
                {
                    float a = (m / (float)meridiens) * Mathf.PI * 2f;
                    var pos = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                    s.Add(pos);
                    n.Add(pos.normalized);
                }
            }

            int parRangee = meridiens + 1;
            for (int p = 0; p < paralleles; p++)
            {
                for (int m = 0; m < meridiens; m++)
                {
                    int a = p * parRangee + m;
                    int b = a + parRangee;
                    t.Add(a); t.Add(b); t.Add(a + 1);
                    t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
            }

            return Assembler(s, n, t, "Boule");
        });
    }

    // ------------------------------------------------------------
    //  Dôme
    // ------------------------------------------------------------
    //  Une demi-sphère aplatissable : le bouclier, l'abat-jour.
    //  Diamètre 1, posée sur le plan y = 0, hauteur 0,5.

    public static Mesh Dome(int meridiens = 24, int paralleles = 8)
    {
        string cle = "dome_" + meridiens + "_" + paralleles;
        return Garder(cle, () =>
        {
            var s = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();

            for (int p = 0; p <= paralleles; p++)
            {
                float phi = (p / (float)paralleles) * Mathf.PI * 0.5f;
                float y = Mathf.Sin(phi) * 0.5f;
                float r = Mathf.Cos(phi) * 0.5f;

                for (int m = 0; m <= meridiens; m++)
                {
                    float a = (m / (float)meridiens) * Mathf.PI * 2f;
                    var pos = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                    s.Add(pos);
                    n.Add(pos.normalized);
                }
            }

            int parRangee = meridiens + 1;
            for (int p = 0; p < paralleles; p++)
            {
                for (int m = 0; m < meridiens; m++)
                {
                    int a = p * parRangee + m;
                    int b = a + parRangee;
                    t.Add(a); t.Add(b); t.Add(a + 1);
                    t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
            }

            // Le disque du dessous, pour que le dôme ne soit pas creux
            // vu de biais.
            Disque(s, n, t, 0.5f, 0f, meridiens, false);

            return Assembler(s, n, t, "Dome");
        });
    }

    // ------------------------------------------------------------
    //  Boîte arrondie
    // ------------------------------------------------------------
    //  Un cube dont les arêtes verticales sont adoucies : le
    //  téléphone, le boîtier du fusil, les mains. Sans cet
    //  arrondi, tout ressemble à des caisses.
    //
    //  Construite comme un prisme à coins arrondis : on suit un
    //  contour arrondi et on l'extrude.

    public static Mesh BoiteArrondie(float arrondi = 0.25f, int parCoin = 4)
    {
        string cle = "boite_" + arrondi + "_" + parCoin;
        return Garder(cle, () =>
        {
            float r = Mathf.Clamp(arrondi, 0.01f, 0.49f);
            float d = 0.5f - r;   // distance du centre au coin de l'arrondi

            // Contour dans le plan XZ.
            var contour = new List<Vector2>();
            var coins = new[]
            {
                new Vector2( d,  d), new Vector2(-d,  d),
                new Vector2(-d, -d), new Vector2( d, -d),
            };
            float[] departs = { 0f, 90f, 180f, 270f };

            for (int c = 0; c < 4; c++)
            {
                for (int i = 0; i <= parCoin; i++)
                {
                    float a = (departs[c] + i / (float)parCoin * 90f) * Mathf.Deg2Rad;
                    contour.Add(coins[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            }

            var s = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();

            // Les parois.
            int debut = s.Count;
            for (int i = 0; i < contour.Count; i++)
            {
                var p = contour[i];
                var normale = new Vector3(p.x, 0f, p.y).normalized;
                s.Add(new Vector3(p.x, 0.5f, p.y)); n.Add(normale);
                s.Add(new Vector3(p.x, -0.5f, p.y)); n.Add(normale);
            }
            for (int i = 0; i < contour.Count; i++)
            {
                int a = debut + i * 2;
                int b = debut + ((i + 1) % contour.Count) * 2;
                t.Add(a); t.Add(b); t.Add(a + 1);
                t.Add(b); t.Add(b + 1); t.Add(a + 1);
            }

            // Le dessus et le dessous.
            Couvercle(s, n, t, contour, 0.5f, true);
            Couvercle(s, n, t, contour, -0.5f, false);

            return Assembler(s, n, t, "BoiteArrondie");
        });
    }

    // ------------------------------------------------------------
    //  Détails de fabrication
    // ------------------------------------------------------------

    private static void Disque(List<Vector3> s, List<Vector3> n, List<int> t,
                               float rayon, float y, int cotes, bool versLeHaut)
    {
        int centre = s.Count;
        var normale = versLeHaut ? Vector3.up : Vector3.down;

        s.Add(new Vector3(0f, y, 0f));
        n.Add(normale);

        for (int i = 0; i <= cotes; i++)
        {
            float a = i / (float)cotes * Mathf.PI * 2f;
            s.Add(new Vector3(Mathf.Cos(a) * rayon, y, Mathf.Sin(a) * rayon));
            n.Add(normale);
        }

        for (int i = 0; i < cotes; i++)
        {
            if (versLeHaut)
            {
                t.Add(centre); t.Add(centre + i + 2); t.Add(centre + i + 1);
            }
            else
            {
                t.Add(centre); t.Add(centre + i + 1); t.Add(centre + i + 2);
            }
        }
    }

    private static void Tranche(List<Vector3> s, List<Vector3> n, List<int> t,
                                float rHaut, float rBas, int cotes)
    {
        // La normale suit la pente : sans ça, un cône reçoit la lumière
        // comme un mur droit et son volume disparaît.
        var pente = new Vector2(1f, rBas - rHaut).normalized;

        int debut = s.Count;
        for (int i = 0; i <= cotes; i++)
        {
            float a = i / (float)cotes * Mathf.PI * 2f;
            float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
            var normale = new Vector3(cx * pente.x, pente.y, cz * pente.x).normalized;

            s.Add(new Vector3(cx * rHaut, 0.5f, cz * rHaut)); n.Add(normale);
            s.Add(new Vector3(cx * rBas, -0.5f, cz * rBas)); n.Add(normale);
        }
        for (int i = 0; i < cotes; i++)
        {
            int a = debut + i * 2;
            t.Add(a); t.Add(a + 2); t.Add(a + 1);
            t.Add(a + 2); t.Add(a + 3); t.Add(a + 1);
        }
    }

    private static void Couronne(List<Vector3> s, List<Vector3> n, List<int> t,
                                 float rInt, float rExt, float y, int cotes, bool versLeHaut)
    {
        int debut = s.Count;
        var normale = versLeHaut ? Vector3.up : Vector3.down;

        for (int i = 0; i <= cotes; i++)
        {
            float a = i / (float)cotes * Mathf.PI * 2f;
            float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
            s.Add(new Vector3(cx * rInt, y, cz * rInt)); n.Add(normale);
            s.Add(new Vector3(cx * rExt, y, cz * rExt)); n.Add(normale);
        }
        for (int i = 0; i < cotes; i++)
        {
            int a = debut + i * 2;
            if (versLeHaut)
            {
                t.Add(a); t.Add(a + 2); t.Add(a + 1);
                t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
            }
            else
            {
                t.Add(a); t.Add(a + 1); t.Add(a + 2);
                t.Add(a + 2); t.Add(a + 1); t.Add(a + 3);
            }
        }
    }

    private static void Paroi(List<Vector3> s, List<Vector3> n, List<int> t,
                              float rayon, float h, int cotes, bool versLInterieur)
    {
        int debut = s.Count;
        for (int i = 0; i <= cotes; i++)
        {
            float a = i / (float)cotes * Mathf.PI * 2f;
            float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
            var normale = new Vector3(cx, 0f, cz) * (versLInterieur ? -1f : 1f);

            s.Add(new Vector3(cx * rayon, h, cz * rayon)); n.Add(normale);
            s.Add(new Vector3(cx * rayon, -h, cz * rayon)); n.Add(normale);
        }
        for (int i = 0; i < cotes; i++)
        {
            int a = debut + i * 2;
            if (versLInterieur)
            {
                t.Add(a); t.Add(a + 1); t.Add(a + 2);
                t.Add(a + 2); t.Add(a + 1); t.Add(a + 3);
            }
            else
            {
                t.Add(a); t.Add(a + 2); t.Add(a + 1);
                t.Add(a + 2); t.Add(a + 3); t.Add(a + 1);
            }
        }
    }

    private static void Couvercle(List<Vector3> s, List<Vector3> n, List<int> t,
                                  List<Vector2> contour, float y, bool versLeHaut)
    {
        int centre = s.Count;
        var normale = versLeHaut ? Vector3.up : Vector3.down;

        s.Add(new Vector3(0f, y, 0f));
        n.Add(normale);

        foreach (var p in contour)
        {
            s.Add(new Vector3(p.x, y, p.y));
            n.Add(normale);
        }

        for (int i = 0; i < contour.Count; i++)
        {
            int a = centre + 1 + i;
            int b = centre + 1 + ((i + 1) % contour.Count);
            if (versLeHaut) { t.Add(centre); t.Add(b); t.Add(a); }
            else { t.Add(centre); t.Add(a); t.Add(b); }
        }
    }

    private static Mesh Assembler(List<Vector3> s, List<Vector3> n, List<int> t, string nom)
    {
        var m = new Mesh { name = nom };
        m.SetVertices(s);
        m.SetNormals(n);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }
}
