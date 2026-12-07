// ============================================================
//  CONTRÔLE DES FORMES
// ------------------------------------------------------------
//  Vérifie que les maillages fabriqués par Formes.cs ont leurs
//  faces à l'endroit.
//
//  POURQUOI CE FICHIER EXISTE
//  Une face à l'envers ne provoque aucune erreur. Unity l'accepte,
//  la scène se charge, le contrôle de composition passe. Mais la
//  carte graphique ne la dessine pas : on voit à travers la pièce,
//  et on découvre l'INTÉRIEUR du volume — sombre, éclairé à
//  l'envers, et enfoncé sous le plateau.
//
//  À l'écran ça ressemble exactement à une pièce absente ou mal
//  placée. La crosse du fusil a coûté une longue recherche pour
//  cette seule raison : elle était bien là, bien mesurée, bien
//  colorée, et retournée.
//
//  COMMENT ON SAIT DANS QUEL SENS EST L'ENDROIT
//  On ne le suppose pas. On applique la même formule à un maillage
//  d'Unity, dont les faces sont forcément à l'endroit. Si la formule
//  le déclare correct, elle est bonne, et son verdict sur nos formes
//  vaut quelque chose.
//
//      Unity.exe -batchmode -quit -projectPath "..." \
//                -executeMethod ControleFormes.EnLigneDeCommande
// ============================================================

using System.Text;
using UnityEditor;
using UnityEngine;

public static class ControleFormes
{
    [MenuItem("BLANKSHOT/Contrôler les formes")]
    public static void DepuisLeMenu()
    {
        Verifier();
    }

    public static void EnLigneDeCommande()
    {
        Verifier();
    }

    public static void Verifier()
    {
        var s = new StringBuilder();
        s.AppendLine("=== CONTROLE DES FORMES ===");

        // L'étalon : une sphère d'Unity. Ses faces sont à l'endroit par
        // construction. Si la mesure la déclare retournée, c'est la
        // mesure qui est fausse, pas la sphère.
        var temoin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var mailleTemoin = temoin.GetComponent<MeshFilter>().sharedMesh;
        float partTemoin = PartRetournee(mailleTemoin);
        Object.DestroyImmediate(temoin);

        s.AppendLine(string.Format(
            "étalon (sphère d'Unity) : {0:0.0} % de faces déclarées retournées",
            partTemoin * 100f));

        if (partTemoin > 0.1f)
        {
            s.AppendLine(">>> La mesure elle-même est fausse : elle accuse une forme");
            s.AppendLine("    d'Unity. Ne rien conclure sur nos formes.");
            Debug.LogError(s.ToString());
            return;
        }

        var aTester = new[]
        {
            new { nom = "Cylindre droit",     m = Formes.Cylindre(0.5f, 0.5f) },
            new { nom = "Cône tronqué haut",  m = Formes.Cylindre(0.34f, 0.5f) },
            new { nom = "Cône tronqué bas",   m = Formes.Cylindre(0.5f, 0.34f) },
            new { nom = "Anneau",             m = Formes.Anneau(0.3f, 0.9f) },
            new { nom = "Boule",              m = Formes.Boule() },
            new { nom = "Dôme",               m = Formes.Dome() },
            new { nom = "Boîte arrondie",     m = Formes.BoiteArrondie(0.25f) },
        };

        int fautives = 0;
        foreach (var f in aTester)
        {
            float part = PartRetournee(f.m);
            bool ok = part < 0.02f;
            if (!ok) fautives++;

            s.AppendLine(string.Format("{0} {1,-20} {2,5:0.0} % de faces à l'envers",
                ok ? "  ok  " : " FAUX ", f.nom, part * 100f));
        }

        s.AppendLine();
        s.AppendLine(fautives == 0
            ? ">>> TOUTES LES FORMES SONT A L'ENDROIT."
            : ">>> " + fautives + " forme(s) à retourner.");

        if (fautives == 0) Debug.Log(s.ToString());
        else Debug.LogError(s.ToString());
    }

    // ------------------------------------------------------------
    //  La mesure
    // ------------------------------------------------------------
    //  Pour chaque triangle, on compare deux choses qui devraient
    //  dire la même chose :
    //
    //    - le sens dans lequel il est écrit (l'ordre de ses trois
    //      sommets), qui décide de la face que la carte graphique
    //      dessine ;
    //    - la normale rangée sur ses sommets, qui décide de la
    //      façon dont la lumière l'éclaire.
    //
    //  Quand les deux se contredisent, on obtient une face invisible
    //  du bon côté et visible du mauvais. C'est ce qu'on cherche.
    //
    //  Les triangles dégénérés (surface nulle) sont ignorés : leur
    //  sens n'a pas de signification.

    private static float PartRetournee(Mesh m)
    {
        var sommets = m.vertices;
        var normales = m.normals;
        var triangles = m.triangles;

        if (normales == null || normales.Length != sommets.Length) return 0f;

        int total = 0, contre = 0;

        for (int i = 0; i < triangles.Length; i += 3)
        {
            int ia = triangles[i], ib = triangles[i + 1], ic = triangles[i + 2];

            var a = sommets[ia];
            var croix = Vector3.Cross(sommets[ib] - a, sommets[ic] - a);
            if (croix.sqrMagnitude < 1e-12f) continue;   // triangle plat

            var dite = (normales[ia] + normales[ib] + normales[ic]).normalized;
            if (dite.sqrMagnitude < 0.5f) continue;

            total++;
            if (Vector3.Dot(croix.normalized, dite) < 0f) contre++;
        }

        return total == 0 ? 0f : contre / (float)total;
    }
}
