// ============================================================
//  LE BOT
// ------------------------------------------------------------
//  Traduction fidèle de src/bot.js.
//
//  Aucune intelligence artificielle : uniquement des règles et des
//  probabilités. Il ne triche jamais — il ne voit QUE ce qu'un
//  joueur verrait : les compteurs, les objets posés sur la table, et
//  ce que ses propres loupes et téléphones lui ont appris. Il ne lit
//  jamais le contenu réel du chargeur.
//
//  Mesuré : parfait contre parfait, la partie dure 4,4 rounds et
//  23,5 tirs ; parfait contre faillible (0,22 / 0,18), le parfait
//  gagne 64 %.
// ============================================================

using System;
using System.Collections.Generic;

namespace Blankshot
{
    public enum BotActionType
    {
        Fire,
        Item,
    }

    public class BotAction
    {
        public BotActionType Type;
        public Target Target;
        public int Slot;
        public string ItemId;
    }

    public static class Bot
    {
        // 0 = joue toujours au mieux. Monter ces valeurs le rend
        // maladroit, ce qui servira à faire plusieurs niveaux de
        // difficulté.
        public static double MistakeItems = 0.0; // oublie d'utiliser ses objets
        public static double MistakeAim = 0.0;   // se trompe dans son calcul de risque

        private static readonly Random Rand = new Random();

        private static bool Chance(double p)
        {
            return p > 0 && Rand.NextDouble() < p;
        }

        // Ce que le bot sait de la cartouche en place : true, false, ou
        // null s'il l'ignore.
        private static bool? KnownShell(GameState state, int who)
        {
            if (state.Reveal.HasValue && state.Current == who) return state.Reveal.Value;

            foreach (var n in state.PhoneNotes[who])
            {
                if (n.At == state.Index) return n.Live;
            }

            return null;
        }

        private static int SlotOf(GameState state, int who, string itemId)
        {
            return state.Players[who].Items.IndexOf(itemId);
        }

        private static bool Holds(GameState state, int who, string itemId)
        {
            return SlotOf(state, who, itemId) != -1;
        }

        // Le bot ne propose jamais un objet que les règles refuseraient :
        // sinon son tour se bloquerait sur une action sans effet.
        private static bool Usable(GameState state, int who, string itemId)
        {
            return Holds(state, who, itemId) && GameLogic.ItemBlockedReason(state, itemId) == null;
        }

        private static BotAction Use(GameState state, int me, string id)
        {
            return new BotAction
            {
                Type = BotActionType.Item,
                Slot = SlotOf(state, me, id),
                ItemId = id,
            };
        }

        // ------------------------------------------------------------
        //  L'action suivante : un objet, ou le tir.
        //  On l'appelle en boucle jusqu'à ce qu'elle renvoie Fire.
        // ------------------------------------------------------------

        public static BotAction NextAction(GameState state)
        {
            int me = state.Current;
            int foe = GameLogic.OpponentOf(me);
            var rest = GameLogic.RemainingShells(state);
            bool? known = KnownShell(state, me);

            int myLives = state.Players[me].Lives;
            int foeLives = state.Players[foe].Lives;
            bool foeShielded = state.Shield[foe] == ShieldState.Active;
            bool foeHasHyper = Holds(state, foe, ItemId.Hypercharge);

            // Probabilité que la cartouche en place soit réelle. Quand il
            // sait, c'est 0 ou 1 — plus aucune place au hasard.
            double p = known.HasValue
                ? (known.Value ? 1.0 : 0.0)
                : (double)rest.Live / Math.Max(1, rest.Live + rest.Blank);

            // ---- Les objets ----
            if (!Chance(MistakeItems))
            {
                // 1. S'informer avant tout : une décision prise en
                //    connaissance de cause vaut mieux que n'importe quel
                //    effet.
                if (!known.HasValue && Usable(state, me, ItemId.Loupe)) return Use(state, me, ItemId.Loupe);
                if (!known.HasValue && Usable(state, me, ItemId.Phone)) return Use(state, me, ItemId.Phone);

                // 2. Se protéger quand la menace est réelle : une
                //    hypercharge visible en face, ou une vie qui ne tient
                //    plus qu'à un fil.
                if (Usable(state, me, ItemId.Shield) && (foeHasHyper || myLives <= 2))
                    return Use(state, me, ItemId.Shield);

                // 3. L'inverseur sur une vide connue : un tour gratuit
                //    vaut moins qu'un dégât certain. Inutile contre un
                //    bouclier levé.
                if (Usable(state, me, ItemId.Reverse) && known.HasValue && !known.Value && !foeShielded)
                    return Use(state, me, ItemId.Reverse);

                // 4. Le soda pour se débarrasser d'une réelle qu'on ne
                //    peut pas exploiter, ou d'une cartouche qu'on redoute
                //    sans la connaître.
                if (Usable(state, me, ItemId.Soda))
                {
                    bool knownLiveButBlocked = known.HasValue && known.Value && foeShielded;
                    bool unknownAndRisky = !known.HasValue && p >= 0.7;
                    if (knownLiveButBlocked || unknownAndRisky) return Use(state, me, ItemId.Soda);
                }

                // 5. Les menottes : un tour volé est un tir de plus,
                //    toujours bon.
                if (Usable(state, me, ItemId.Handcuffs)) return Use(state, me, ItemId.Handcuffs);

                // 6. L'hypercharge seulement si les 2 dégâts porteront
                //    vraiment : au-dessus de 2 cœurs (sinon elle n'en
                //    enlève qu'un), sans bouclier en face, et avec de
                //    bonnes chances de toucher.
                if (Usable(state, me, ItemId.Hypercharge)
                    && !foeShielded
                    && foeLives > 2
                    && ((known.HasValue && known.Value) || p >= 0.6))
                {
                    return Use(state, me, ItemId.Hypercharge);
                }
            }

            // ---- La cible ----
            Target target;

            if (known.HasValue)
            {
                // Certitude : aucune raison de se tromper.
                target = known.Value ? Target.Opponent : Target.Self;
            }
            else if (myLives == 1)
            {
                // Dernier cœur : on ne joue jamais sa vie sur une inconnue.
                target = Target.Opponent;
            }
            else if (foeLives <= (state.Hypercharged ? 2 : 1) && p >= 0.4)
            {
                // Occasion de conclure : on la tente.
                target = Target.Opponent;
            }
            else
            {
                // Le seuil classique : se tirer dessus n'est rentable que
                // si les vides dominent, car le gain n'est qu'un tour
                // supplémentaire.
                target = rest.Blank > rest.Live ? Target.Self : Target.Opponent;
                if (Chance(MistakeAim))
                {
                    target = target == Target.Self ? Target.Opponent : Target.Self;
                }
            }

            return new BotAction { Type = BotActionType.Fire, Target = target };
        }
    }
}
