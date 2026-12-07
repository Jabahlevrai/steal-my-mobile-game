// ============================================================
//  CONTRÔLE PERMANENT — AUCUNE DOUILLE NE DOIT SURVIVRE
// ------------------------------------------------------------
//  Il y a deux douilles dans l'arme, une rouge et une blanche, et
//  chaque geste choisit la sienne PAR SON NOM. Le soda en éjectait une
//  et en effaçait l'autre : sur une cartouche vide, la rouge restait
//  allumée pour toujours, fille du fusil, le suivant partout.
//
//  Rien dans le code ne pouvait le signaler — c'est une faute qui ne
//  produit ni exception ni avertissement, seulement une douille de
//  trop quelque part hors du cadre.
//
//  Ce contrôle la rend visible : il joue chaque scénario qui éjecte
//  quelque chose, jusqu'au bout ET coupé en plein milieu comme le fait
//  `Achever`, puis compte ce qui reste allumé. La réponse doit être
//  zéro dans tous les cas.
//
//  IL A ÉTÉ VÉRIFIÉ CONTRE LE BUG LUI-MÊME. Sa première version
//  passait sur du code cassé : elle appelait `BoireSoda` sans canette,
//  or ce scénario commence par `if (b.canette == null) return s;` et
//  ne jouait donc rien. Un contrôle qui ne peut pas échouer ne prouve
//  rien, et celui-là annonçait « tout est propre » sur le défaut exact
//  qu'il était censé attraper.
//
//  Avec une vraie canette, il rapporte :
//      FAUTE — soda (vide) : « DouilleReelle » reste allumée
//              à 1,49 unité du fusil, soit 54 cm à notre échelle.
//  et il redevient vert une fois la ligne corrigée.
// ============================================================

using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

public static class TraceDouilles
{
    private const string SCENE = "Assets/Scenes/Partie.unity";

    [MenuItem("BLANKSHOT/Contrôle — les douilles ne survivent pas")]
    public static void DepuisLeMenu() { Courir(); }

    public static void EnLigneDeCommande() { Courir(); }

    private static void Courir()
    {
        if (!Application.isBatchMode)
            EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        else
            EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);

        var dispo = Object.FindFirstObjectByType<Disposition>();
        var vue = Object.FindFirstObjectByType<VueJeu>();
        if (dispo == null || vue == null)
        {
            Echouer("Scène incomplète : Disposition ou VueJeu manquant.");
            return;
        }

        dispo.Appliquer();

        var fusil = vue.fusil;
        if (fusil == null)
        {
            Echouer("Le fusil n'est pas relié dans VueJeu.");
            return;
        }

        var rapport = new StringBuilder();
        rapport.AppendLine("CONTRÔLE DES DOUILLES");
        int fautes = 0;

        //  Les quatre cas qui éjectent quelque chose. `reelle` est ce
        //  que la RÈGLE dit ; ce qui sort doit lui correspondre, et rien
        //  d'autre ne doit rester allumé.
        foreach (bool reelle in new[] { true, false })
        {
            foreach (bool jusquAuBout in new[] { true, false })
            {
                fautes += Essai(dispo, fusil, "tir", reelle, jusquAuBout, rapport,
                                () => Animations.Tir(new Animations.Coup
                                {
                                    fusil = fusil,
                                    parLeJoueur = true,
                                    surSoi = false,
                                    reelle = reelle,
                                    poitrineAdverse = dispo.buste != null
                                        ? dispo.buste.position : Vector3.forward,
                                    mainGauche = dispo.maMainGauche,
                                    mainDroite = dispo.maMainDroite,
                                }));

                //  UNE VRAIE CANETTE, ET C'EST TOUT LE SUJET.
                //
                //  `BoireSoda` commence par `if (b.canette == null)
                //  return s;` — un scénario VIDE. Ma première version
                //  du contrôle passait donc en annonçant « tout est
                //  propre » alors qu'elle ne jouait rien du tout.
                //  Un contrôle qui ne peut pas échouer ne prouve rien.
                fautes += Essai(dispo, fusil, "soda", reelle, jusquAuBout, rapport,
                                () => Animations.BoireSoda(new Animations.Soda
                                {
                                    fusil = fusil,
                                    canette = Canette(dispo),
                                    parLeJoueur = true,
                                    reelle = reelle,
                                    mainGauche = dispo.maMainGauche,
                                    mainDroite = dispo.maMainDroite,
                                    tete = dispo.tete,
                                }));
            }
        }

        rapport.AppendLine();
        if (fautes == 0)
        {
            rapport.AppendLine("AUCUNE DOUILLE SURVIVANTE — les 8 cas sont propres.");
            Debug.Log(rapport.ToString());
            return;
        }

        rapport.AppendLine(fautes + " CAS FAUTIFS.");
        Echouer(rapport.ToString());
    }

    //  Joue un scénario, puis regarde ce qui reste. `jusquAuBout` faux
    //  imite `Achever` : on s'arrête au milieu et on demande mille
    //  secondes d'un coup, exactement ce que fait le jeu quand le
    //  joueur enchaîne sans attendre.
    private static int Essai(Disposition dispo, Transform fusil, string quoi,
                             bool reelle, bool jusquAuBout, StringBuilder rapport,
                             System.Func<Scenario> recette)
    {
        dispo.Appliquer();
        Gestes.RangerLesDouilles(fusil);

        var s = recette();
        if (s == null) return 0;

        if (jusquAuBout)
        {
            //  Par petits pas, comme le jeu le joue réellement.
            for (int i = 0; i < 4000 && !s.Fini; i++) s.Avancer(0.01f);
        }
        else
        {
            //  Un tiers du chemin, puis la coupure franche.
            for (int i = 0; i < 60; i++) s.Avancer(0.01f);
            s.Avancer(1000f);
        }

        //  Ce qui reste allumé, et à quelle distance de l'arme.
        int fautes = 0;
        foreach (var d in fusil.GetComponentsInChildren<DouilleEjectable>(true))
        {
            if (!d.gameObject.activeSelf) continue;

            float ecart = Vector3.Distance(d.transform.position, fusil.position);
            rapport.AppendLine(
                "  FAUTE — " + quoi
                + (reelle ? " (réelle)" : " (vide)")
                + (jusquAuBout ? " joué entier" : " coupé net")
                + " : « " + d.name + " » reste allumée à "
                + ecart.ToString("F2") + " unité(s) du fusil");
            fautes++;
        }
        return fautes;
    }

    //  Une canette jetable, posée près de la main droite. On la
    //  refabrique à chaque essai : le scénario la déplace, et repartir
    //  d'une canette déjà bue fausserait le suivant.
    private static Transform canetteDEssai;

    private static Transform Canette(Disposition dispo)
    {
        if (canetteDEssai != null) Object.DestroyImmediate(canetteDEssai.gameObject);

        var g = Modeles.Objet(Blankshot.ItemId.Soda, null);
        canetteDEssai = g.transform;
        canetteDEssai.position = dispo.maMainDroite != null
            ? dispo.maMainDroite.position + Vector3.right * 0.4f
            : Vector3.zero;
        return canetteDEssai;
    }

    private static void Echouer(string texte)
    {
        Debug.LogError(texte);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
