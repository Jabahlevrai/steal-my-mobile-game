// ============================================================
//  PARTIE DE TEST
// ------------------------------------------------------------
//  Ajoute un menu "BLANKSHOT" dans la barre du haut d'Unity.
//  Il fait jouer une partie complète, bot contre bot, et
//  raconte tout dans la Console.
//
//  Aucune scène, aucun objet 3D, aucun bouton Play : c'est juste
//  là pour vérifier que les règles tournent bien dans Unity.
//
//  Ce fichier est dans le dossier Editor : il ne partira PAS
//  dans le jeu installé sur ton téléphone. C'est un outil de
//  développement, pas une pièce du jeu.
// ============================================================

using System.Text;
using UnityEditor;
using UnityEngine;
using Blankshot;

public static class PartieDeTest
{
    [MenuItem("BLANKSHOT/Jouer une partie de test")]
    public static void JouerUnePartie()
    {
        var texte = new StringBuilder();
        var s = GameLogic.CreateGame();

        texte.AppendLine("=== NOUVELLE PARTIE ===");
        texte.AppendLine("Le dé désigne : joueur " + (s.Current + 1));

        s = GameLogic.DismissToss(s);

        int garde = 0;
        int roundVu = 0;

        while (s.Phase != Phase.GameOver && garde++ < 4000)
        {
            if (s.PhoneBroken)
            {
                texte.AppendLine("   le téléphone se casse — aucune info à dévoiler");
                s = GameLogic.ClearPhoneBroken(s);
                continue;
            }

            if (s.Phase == Phase.RoundIntro)
            {
                if (s.Refresh[0] || s.Refresh[1])
                {
                    s = GameLogic.ApplyRefresh(s);
                    texte.AppendLine("   soin de début de round");
                    continue;
                }
                s = GameLogic.DismissRoundIntro(s);
                continue;
            }

            if (s.Phase == Phase.Looting)
            {
                if (!GameLogic.LootFinished(s)) { s = GameLogic.DrawLoot(s); continue; }
                s = GameLogic.StartPlaying(s);
                continue;
            }

            if (s.Phase != Phase.Playing) break;

            // En-tête de round, affiché une seule fois.
            if (s.RoundNo != roundVu)
            {
                roundVu = s.RoundNo;
                int reelles = 0;
                foreach (var b in s.Shells) if (b) reelles++;

                texte.AppendLine();
                texte.AppendLine("--- ROUND " + s.RoundNo + " ---");
                texte.AppendLine("Chargeur : " + s.Shells.Count + " cartouches, "
                                 + reelles + " réelles et " + (s.Shells.Count - reelles) + " vides");
                texte.AppendLine("Objets J1 : " + string.Join(", ", s.Players[0].Items));
                texte.AppendLine("Objets J2 : " + string.Join(", ", s.Players[1].Items));
            }

            var action = Bot.NextAction(s);
            string qui = "J" + (s.Current + 1);

            if (action.Type == BotActionType.Item)
            {
                string nom = Items.NameOf(action.ItemId);
                s = GameLogic.UseItem(s, action.Slot);
                string detail = s.LastEvent != null && s.LastEvent.Detail != null
                    ? "  (" + s.LastEvent.Detail + ")"
                    : "";
                texte.AppendLine(qui + " utilise " + nom + detail);
            }
            else
            {
                string cible = action.Target == Target.Self ? "sur lui-même" : "sur l'adversaire";
                s = GameLogic.SetTarget(s, action.Target);
                s = GameLogic.Fire(s);
                string res = s.LastEvent != null ? s.LastEvent.Text : "";
                texte.AppendLine(qui + " TIRE " + cible + "  ->  " + res
                                 + "   [" + s.Players[0].Lives + " vs " + s.Players[1].Lives + "]");
            }
        }

        texte.AppendLine();
        if (s.Phase == Phase.GameOver)
        {
            texte.AppendLine("=== VICTOIRE DU JOUEUR " + (s.Winner + 1)
                             + " en " + s.RoundNo + " rounds ===");
        }
        else
        {
            texte.AppendLine("=== PARTIE INTERROMPUE (sécurité anti-boucle) ===");
        }

        Debug.Log(texte.ToString());
    }
}
