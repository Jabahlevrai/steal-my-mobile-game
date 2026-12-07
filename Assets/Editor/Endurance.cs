// ============================================================
//  L'ÉPREUVE D'ENDURANCE
// ------------------------------------------------------------
//  Des milliers de parties jouées bout à bout, bot contre bot, sans
//  rien afficher. C'est la seule façon de vérifier des règles :
//  chacune est rare, et il faut beaucoup de parties pour qu'elles se
//  rencontrent toutes.
//
//  Elle ne mesure pas que les statistiques. Elle vérifie surtout des
//  INVARIANTS — des choses qui doivent être vraies à chaque instant —
//  parce qu'une règle qui dérape ne le dit jamais elle-même : elle
//  produit un état absurde qu'on découvre trois semaines plus tard.
// ============================================================

using UnityEngine;
using UnityEditor;
using System.Text;
using System.Collections.Generic;
using Blankshot;

public static class Endurance
{
    [MenuItem("BLANKSHOT/Épreuve d'endurance")]
    public static void DepuisLeMenu() { Courir(3000); }

    public static void EnLigneDeCommande() { Courir(5000); }

    private static void Courir(int combien)
    {
        var texte = new StringBuilder();
        var plaintes = new List<string>();

        int rounds = 0, tirs = 0, surSoi = 0, ouvreurGagne = 0;
        int telCasses = 0, butinPerdu = 0, mainMax = 0;
        long objetsUtilises = 0;

        GameLogic.SetSeed(20260817);

        for (int partie = 0; partie < combien; partie++)
        {
            var jeu = GameLogic.CreateGame();
            int ouvreur = jeu.Current;

            int garde = 0;
            while (jeu.Phase != Phase.GameOver && garde++ < 6000)
            {
                Verifier(jeu, plaintes, partie);

                if (jeu.PhoneBroken) { telCasses++; jeu = GameLogic.ClearPhoneBroken(jeu); }

                if (jeu.Phase == Phase.Toss) { jeu = GameLogic.DismissToss(jeu); }
                else if (jeu.Phase == Phase.RoundIntro)
                {
                    if (jeu.Refresh[0] || jeu.Refresh[1]) jeu = GameLogic.ApplyRefresh(jeu);
                    jeu = GameLogic.DismissRoundIntro(jeu);
                }
                else if (jeu.Phase == Phase.Looting)
                {
                    if (!GameLogic.LootFinished(jeu))
                    {
                        jeu = GameLogic.DrawLoot(jeu);
                        if (jeu.LastDraw != null)
                            foreach (var d in jeu.LastDraw)
                                if (d != null && d.Lost) butinPerdu++;
                    }
                    else jeu = GameLogic.StartPlaying(jeu);
                }
                else
                {
                    var action = Bot.NextAction(jeu);
                    if (action.Type == BotActionType.Item)
                    {
                        var avant = jeu;
                        jeu = GameLogic.UseItem(jeu, action.Slot);

                        //  UN REFUS EST UN DÉFAUT ICI : le bot demande à
                        //  la règle ce qu'il a le droit de faire avant
                        //  d'agir. S'il se fait refuser, l'un des deux
                        //  ment — et la partie tourne en rond.
                        if (ReferenceEquals(avant, jeu))
                            Plainte(plaintes, partie, "objet refusé au bot : " + action.ItemId);
                        else objetsUtilises++;
                    }
                    else
                    {
                        jeu = GameLogic.SetTarget(jeu, action.Target);
                        if (action.Target == Target.Self) surSoi++;
                        jeu = GameLogic.Fire(jeu);
                        tirs++;
                    }
                }

                foreach (var p in jeu.Players) mainMax = Mathf.Max(mainMax, p.Items.Count);
            }

            if (garde >= 6000) Plainte(plaintes, partie, "partie bloquée");

            rounds += jeu.RoundNo;
            if (jeu.Winner == ouvreur) ouvreurGagne++;
        }

        texte.AppendLine("ÉPREUVE D'ENDURANCE — " + combien + " parties");
        texte.AppendLine("  rounds moyens      : " + (rounds / (float)combien).ToString("F2"));
        texte.AppendLine("  tirs moyens        : " + (tirs / (float)combien).ToString("F2"));
        texte.AppendLine("  tirs sur soi       : " + (100f * surSoi / tirs).ToString("F1") + " %");
        texte.AppendLine("  l'ouvreur gagne    : " + (100f * ouvreurGagne / combien).ToString("F1") + " %");
        texte.AppendLine("  objets utilisés    : " + (objetsUtilises / (float)combien).ToString("F2") + " par partie");
        texte.AppendLine("  main la plus pleine : " + mainMax + " objets (plafond " + GameLogic.MAX_ITEMS + ")");
        texte.AppendLine("  téléphones cassés  : " + (telCasses / (float)combien).ToString("F2") + " par partie");
        texte.AppendLine("  butin perdu        : " + (butinPerdu / (float)combien).ToString("F2") + " par partie");
        texte.AppendLine();

        if (plaintes.Count == 0)
        {
            texte.AppendLine("AUCUN DÉFAUT — tous les invariants tiennent.");
            Debug.Log(texte.ToString());
            return;
        }

        texte.AppendLine(plaintes.Count + " DÉFAUT(S) :");
        for (int i = 0; i < Mathf.Min(20, plaintes.Count); i++)
            texte.AppendLine("  " + plaintes[i]);

        //  ELLE ÉCHOUE POUR DE BON.
        //
        //  Elle écrivait « DÉFAUT » dans le journal et se terminait
        //  quand même avec succès. Autrement dit : le jour où une règle
        //  casse un invariant, l'épreuve le dit — et rien ne l'entend.
        //  Un contrôle qu'on peut ignorer n'est pas un contrôle, c'est
        //  une opinion.
        //
        //  Avec un code de sortie non nul, la commande échoue
        //  visiblement, et le jour où ce projet aura une vérification
        //  automatique, elle bloquera toute seule.
        Debug.LogError(texte.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }

    //  Les invariants : ce qui doit être vrai à chaque instant, quoi
    //  qu'il arrive. Chacun a été choisi parce qu'il serait indolore à
    //  violer — c'est-à-dire indétectable autrement.
    private static void Verifier(GameState jeu, List<string> plaintes, int partie)
    {
        for (int i = 0; i < 2; i++)
        {
            if (jeu.Players[i].Lives < 0 || jeu.Players[i].Lives > GameLogic.MAX_LIVES)
                Plainte(plaintes, partie, "vies hors bornes : " + jeu.Players[i].Lives);

            if (jeu.Players[i].Items.Count > GameLogic.MAX_ITEMS)
                Plainte(plaintes, partie, "main trop pleine : " + jeu.Players[i].Items.Count);

            //  Deux exemplaires au plus, un seul pour les objets solo :
            //  c'est la règle que le passage à la garde des objets entre
            //  rounds pouvait faire sauter sans bruit.
            var compte = new Dictionary<string, int>();
            foreach (var id in jeu.Players[i].Items)
            {
                if (!compte.ContainsKey(id)) compte[id] = 0;
                compte[id]++;
            }
            foreach (var kv in compte)
            {
                var def = Items.Get(kv.Key);
                int plafond = def != null && def.Solo ? 1 : 2;
                if (kv.Value > plafond)
                    Plainte(plaintes, partie,
                            kv.Value + " × " + kv.Key + " (plafond " + plafond + ")");
            }

            //  Une note de téléphone qui désigne une cartouche déjà tirée
            //  n'a plus de sens : l'étiquette afficherait un tour négatif.
            foreach (var note in jeu.PhoneNotes[i])
                if (note.At < jeu.Index)
                    Plainte(plaintes, partie, "note périmée : " + note.At + " < " + jeu.Index);
        }

        if (jeu.Index < 0 || jeu.Index > jeu.Shells.Count)
            Plainte(plaintes, partie, "index hors chargeur : " + jeu.Index);

        if (jeu.Clock < 0) Plainte(plaintes, partie, "horloge négative");
    }

    private static void Plainte(List<string> ou, int partie, string quoi)
    {
        if (ou.Count < 200) ou.Add("partie " + partie + " — " + quoi);
    }
}
