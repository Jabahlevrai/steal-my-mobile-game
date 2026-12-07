// ============================================================
//  LES RÈGLES DU JEU
// ------------------------------------------------------------
//  Traduction fidèle de src/gameLogic.js.
//
//  RÈGLE D'OR, la même que dans la version JavaScript :
//  ce fichier ne connaît RIEN à l'affichage. Pas de `using
//  UnityEngine`, jamais. Il ne fait que calculer « voici la partie
//  avant, voici la partie après ».
//
//  C'est ce qui permet de faire tourner exactement les mêmes règles
//  sur un serveur pour le mode en ligne, et de les tester sans
//  lancer le jeu.
//
//  Les commentaires expliquent POURQUOI chaque règle est là. Presque
//  toutes ont été tranchées après mesure sur des dizaines de milliers
//  de parties simulées — voir GAMEPLAY.md.
// ============================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace Blankshot
{
    public class RoundPlanEntry
    {
        public int Items;
        public int Min;
        public int Max;
    }

    public static class GameLogic
    {
        // ------------------------------------------------------------
        //  Constantes de réglage
        // ------------------------------------------------------------

        public const int MAX_LIVES = 5;

        // Seuil du rafraîchissement de début de round : on rend un cœur
        // aux joueurs à ce niveau ou en dessous. À MAX_LIVES, tout le
        // monde en profite — c'est le choix retenu.
        public const int REFRESH_BELOW = MAX_LIVES;

        public const int MAX_ITEMS = 8;

        // On tolère deux exemplaires du même objet, jamais trois.
        // Les objets marqués Solo font exception : un seul, jamais deux.
        private const int MAX_COPIES = 2;

        // Les objets « extras » ne sont pas plus rares que les autres :
        // ils sont simplement absents du coffre tant qu'on n'a pas
        // atteint ce round. Sur les chargeurs courts du début de partie,
        // ils réglaient le duel avant qu'il ait commencé.
        public const int EXTRA_FROM_ROUND = 3;

        //  Le soin arrive en même temps que les objets extras.
        //
        //  Il a valu 3, puis 4, puis 3 de nouveau. Le passage à 4 a
        //  raccourci les parties de 4,44 à 3,90 rounds — mesuré sur
        //  5 000 parties — ce qui était le but. Mais raccourcir n'était
        //  pas la question : Jabah veut que le duel puisse durer, et
        //  trois rounds sans filet suffisent à faire payer les erreurs
        //  du début.
        public const int REFRESH_FROM_ROUND = 3;

        private static readonly string[] EXTRA_ITEMS =
        {
            ItemId.Hypercharge,
            ItemId.Handcuffs,
        };

        // Un compte à rebours par TOUR, remis à zéro à chaque passage de
        // main. Le budget de round était si large qu'il ne se déclenchait
        // jamais : 83 secondes disponibles par décision, mesurées sur
        // 30 000 parties. L'horloge tourne aussi pendant qu'on consulte
        // un objet — réfléchir coûte du temps.
        public const int TURN_SECONDS = 40;

        //  À PARTIR DU ROUND 3, LE TOUR DURE 1 MIN 20.
        //  C'est là que les objets extras entrent en jeu et que les
        //  mains se remplissent : il y a soudain beaucoup plus à
        //  calculer, et quarante secondes ne suffisent plus pour une
        //  décision qui compte.
        public const int TURN_SECONDS_LONG = 80;
        public const int LONG_FROM_ROUND = 3;

        public static int SecondesDuTour(int roundNo)
        {
            return roundNo >= LONG_FROM_ROUND ? TURN_SECONDS_LONG : TURN_SECONDS;
        }
        public const int URGENT_SECONDS = 10;

        // Utiliser un objet rend du temps : réfléchir coûte, mais agir
        // paie. Sans ça, un joueur qui enchaîne trois objets se
        // retrouvait à court de secondes pour la seule décision qui
        // compte vraiment, le tir.
        public const int ITEM_TIME_BONUS = 5;

        // ------------------------------------------------------------
        //  STRUCTURE D'UN ROUND
        // ------------------------------------------------------------
        //  Objets et cartouches grossissent ENSEMBLE. Ce n'est pas la
        //  richesse en matériel qui augmente, c'est la TAILLE du
        //  problème. Au round 1, peu des deux : une stratégie simple
        //  suffit. Au round 5, beaucoup des deux : les combinaisons se
        //  multiplient et il faut réfléchir mieux que l'autre.
        //
        //  Le bon dénominateur n'est pas le nombre de cartouches mais le
        //  nombre de TOURS : un joueur ne tire qu'une fois sur deux.
        //  Avec 8 cartouches il ne joue que 4 fois.
        // ------------------------------------------------------------

        private static readonly RoundPlanEntry[] ROUND_PLAN =
        {
            null,
            new RoundPlanEntry { Items = 1, Min = 4, Max = 4 }, // round 1 : dépouillé, toujours 2-2
            new RoundPlanEntry { Items = 2, Min = 4, Max = 5 },
            new RoundPlanEntry { Items = 3, Min = 6, Max = 7 },
            new RoundPlanEntry { Items = 4, Min = 8, Max = 9 },
            new RoundPlanEntry { Items = 5, Min = 9, Max = 10 }, // et au-delà
        };

        private static readonly int LAST_PLAN = ROUND_PLAN.Length - 1;
        private const int SHELL_CAP = 10;

        public static RoundPlanEntry RoundPlan(int roundNo)
        {
            return ROUND_PLAN[Math.Min(roundNo, LAST_PLAN)];
        }

        private static int ItemsForRound(int roundNo)
        {
            return RoundPlan(roundNo).Items;
        }

        // Tous les objets du catalogue sont lootables aujourd'hui ; le
        // filtre reste en place pour les objets dérivés ou offerts qu'on
        // pourrait réintroduire.
        private static readonly List<string> LOOTABLE = Items.AllIds
            .Where(id => !Items.All[id].BonusOnly && !Items.All[id].Derived)
            .ToList();

        // ------------------------------------------------------------
        //  Hasard
        // ------------------------------------------------------------
        //  Centralisé ici pour qu'un serveur puisse le rendre
        //  reproductible : même graine, même partie.

        private static Random _rand = new Random();

        public static void SetSeed(int seed)
        {
            _rand = new Random(seed);
        }

        private static int RandInt(int min, int max)
        {
            return min + _rand.Next(max - min + 1);
        }

        private static bool CoinFlip()
        {
            return _rand.NextDouble() < 0.5;
        }

        private static List<bool> Shuffle(List<bool> source)
        {
            var a = new List<bool>(source);
            for (int i = a.Count - 1; i > 0; i--)
            {
                int j = RandInt(0, i);
                bool tmp = a[i];
                a[i] = a[j];
                a[j] = tmp;
            }
            return a;
        }

        public static int OpponentOf(int index)
        {
            return index == 0 ? 1 : 0;
        }

        // ------------------------------------------------------------
        //  Composition du chargeur
        // ------------------------------------------------------------
        //  Hors round 1, la composition penche toujours vers l'équilibre :
        //  égalité, ou un écart d'une seule cartouche. Un chargeur
        //  déséquilibré ne produit aucune décision — avec 1 réelle sur 8
        //  on se tire dessus les yeux fermés, avec 7 sur 8 c'est une
        //  pièce qu'on lance. Mesuré : un chargeur penché vers les vides
        //  faisait monter les tirs sur soi à 68 %, ce qui vide la
        //  décision de son sens.
        //
        //  Le round 1 fait exception : il est TOUJOURS parfaitement
        //  équilibré. On ouvre la partie sur une pièce à pile ou face.
        //
        //  Les tailles ne prévoient AUCUNE marge pour le soda : une
        //  cartouche éjectée raccourcit simplement le round, c'est le
        //  prix de l'objet et non un accident à compenser.

        private static void RollShells(int roundNo, out int total, out int live)
        {
            var plan = RoundPlan(roundNo);

            if (roundNo == 1)
            {
                total = plan.Min;
                live = plan.Min / 2;
                return;
            }

            total = Math.Min(RandInt(plan.Min, plan.Max), SHELL_CAP);

            if (total % 2 == 0)
            {
                live = total / 2 + RandInt(-1, 1);
            }
            else
            {
                // La division entière arrondit vers le bas : on choisit
                // au hasard entre l'arrondi bas et l'arrondi haut.
                live = CoinFlip() ? total / 2 : total / 2 + 1;
            }

            live = Math.Max(1, Math.Min(total - 1, live));
        }

        // ------------------------------------------------------------
        //  TIRAGE DES OBJETS
        // ------------------------------------------------------------

        private static int CopiesOf(List<string> list, string id)
        {
            int n = 0;
            foreach (var x in list)
            {
                if (x == id) n++;
            }
            return n;
        }

        // Un objet « solo » ne peut être détenu qu'à un seul exemplaire :
        // il est déjà assez fort comme ça.
        private static bool CanTake(string id, List<string> held)
        {
            int limit = Items.All[id].Solo ? 1 : MAX_COPIES;
            return CopiesOf(held, id) < limit;
        }

        // `forced` est la carte de compensation : elle est placée en
        // PREMIER pour que, si l'inventaire déborde, ce soit un objet
        // ordinaire qui se perde et non celui qui rétablit l'équilibre.
        private static List<string> DrawItems(int count, List<string> inventory, string forced, int roundNo)
        {
            var held = new List<string>(inventory);
            var outItems = new List<string>();

            var pool = LOOTABLE
                .Where(id => !EXTRA_ITEMS.Contains(id) || roundNo >= EXTRA_FROM_ROUND)
                .ToList();

            if (forced != null && pool.Contains(forced) && CanTake(forced, held))
            {
                held.Add(forced);
                outItems.Add(forced);
            }

            while (outItems.Count < count)
            {
                var allowed = pool.Where(id => CanTake(id, held)).ToList();
                if (allowed.Count == 0) break;
                string pick = allowed[RandInt(0, allowed.Count - 1)];
                held.Add(pick);
                outItems.Add(pick);
            }

            return outItems;
        }

        // ------------------------------------------------------------
        //  Création d'une partie
        // ------------------------------------------------------------

        public static GameState CreateGame()
        {
            var game = BuildGame();
            // Le tout premier écran est le lancer de dé.
            game.Phase = Phase.Toss;
            return game;
        }

        public static GameState ResetGame()
        {
            return CreateGame();
        }

        private static GameState BuildGame()
        {
            var state = new GameState
            {
                Players = new[]
                {
                    new Player { Name = "JOUEUR 1", Lives = MAX_LIVES },
                    new Player { Name = "JOUEUR 2", Lives = MAX_LIVES },
                },
                // Qui ouvre la partie est tiré au sort : ouvrir n'est
                // pas neutre — l'ouvreur gagne environ 54,5 % des parties.
                Current = RandInt(0, 1),
                Target = Target.Opponent,
                Clock = SecondesDuTour(1),
                RoundNo = 0,
                Phase = Phase.RoundIntro,
                Winner = -1,
            };

            return StartRound(state);
        }

        // ------------------------------------------------------------
        //  Nouveau round
        // ------------------------------------------------------------

        public static GameState StartRound(GameState state)
        {
            var next = state.Clone();
            next.RoundNo += 1;

            //  LES OBJETS SE GARDENT D'UN ROUND À L'AUTRE.
            //
            //  C'était l'inverse jusqu'ici, et pour une raison mesurée :
            //  autoriser la garde faisait monter la main à 6,8 objets au
            //  round 5, soit 1,4 par tour — plus une décision, une
            //  trousse à outils. Jabah a tranché pour la garde.
            //
            //  À SURVEILLER, du coup : la main est plafonnée à MAX_ITEMS
            //  (8) et le coffre marque déjà « perdu » quand elle déborde,
            //  donc rien ne casse. Mais l'équilibre a changé, et la
            //  vérification sur 60 000 parties décrite dans LISEZ-MOI.md
            //  ne vaut plus pour ce point-là. C'est à refaire avant de
            //  considérer les chiffres comme acquis.
            //
            //  L'hypercharge, elle, meurt bien en fin de round : c'est ce
            //  qui empêche son détenteur d'attendre indéfiniment le
            //  moment parfait, et ce qui donne son sens au bouclier.
            foreach (var p in next.Players)
                p.Items.RemoveAll(id => Items.Get(id) != null && Items.Get(id).ExpiresAtRoundEnd);

            next.Hypercharged = false;

            next.Index = 0;
            next.Frozen = null;

            // Les renseignements du téléphone ne survivent pas au
            // rechargement.
            next.PhoneNotes[0].Clear();
            next.PhoneNotes[1].Clear();
            next.PhoneBroken = false;

            next.Shield[0] = ShieldState.None;
            next.Shield[1] = ShieldState.None;
            next.CuffsUsed = false;

            // --- Le butin, et la règle de réciprocité ---
            // Elle ne concerne QUE l'hypercharge : si un joueur en
            // décroche une, l'autre reçoit forcément de quoi y répondre —
            // une hypercharge à son tour, ou un bouclier. Le bouclier
            // seul ne déclenche rien.
            int me = next.Current;
            int other = OpponentOf(me);
            int count = ItemsForRound(next.RoundNo);
            int rn = next.RoundNo;

            //  ON TIRE EN TENANT COMPTE DE CE QUI EST DÉJÀ EN MAIN.
            //
            //  Ces tirages partaient d'une main vide, ce qui était juste
            //  tant que les mains étaient balayées entre deux rounds.
            //  Maintenant qu'on garde ses objets, une main vide en
            //  argument rendrait aveugles les deux règles du catalogue :
            //  jamais trois exemplaires du même objet, jamais deux
            //  « solo ». On se serait retrouvé avec trois sodas.
            var mainA = new List<string>(next.Players[me].Items);
            var mainB = new List<string>(next.Players[other].Items);

            var drawA = DrawItems(count, mainA, null, rn);
            var drawB = DrawItems(count, mainB, null, rn);

            bool aHas = drawA.Contains(ItemId.Hypercharge);
            bool bHas = drawB.Contains(ItemId.Hypercharge);

            if (aHas && !bHas)
            {
                drawB = DrawItems(count, mainB,
                    CoinFlip() ? ItemId.Hypercharge : ItemId.Shield, rn);
            }
            else if (bHas && !aHas)
            {
                drawA = DrawItems(count, mainA,
                    CoinFlip() ? ItemId.Hypercharge : ItemId.Shield, rn);
            }

            int total, live;
            RollShells(next.RoundNo, out total, out live);

            var shells = new List<bool>(total);
            for (int i = 0; i < total; i++) shells.Add(i < live);
            next.Shells = Shuffle(shells);

            //  Le rafraîchissement : un cœur rendu à qui n'est pas au
            //  maximum. Il n'entre en jeu qu'à partir du round 4 — un
            //  round plus tard que les objets extras, et c'est voulu :
            //  les trois premiers rounds se jouent sans filet, et chaque
            //  cœur perdu au début se paie vraiment.
            if (next.RoundNo >= REFRESH_FROM_ROUND)
            {
                for (int p = 0; p < 2; p++)
                {
                    next.Refresh[p] = next.Players[p].Lives <= REFRESH_BELOW
                                      && next.Players[p].Lives < MAX_LIVES;
                }
            }
            else
            {
                next.Refresh[0] = false;
                next.Refresh[1] = false;
            }

            // La file est rangée par NUMÉRO de joueur, pas par
            // « moi / lui » : c'est ce qui permet à l'affichage de suivre
            // toujours le même joueur, même quand l'adversaire est un bot.
            var byPlayer = new List<string>[2];
            byPlayer[me] = drawA;
            byPlayer[other] = drawB;

            var loot = new Loot();
            int len = Math.Max(byPlayer[0].Count, byPlayer[1].Count);
            for (int i = 0; i < len; i++)
            {
                loot.Queue.Add(new[]
                {
                    i < byPlayer[0].Count ? byPlayer[0][i] : null,
                    i < byPlayer[1].Count ? byPlayer[1][i] : null,
                });
            }
            next.Loot = loot;
            next.LastDraw = null;

            next.Clock = SecondesDuTour(next.RoundNo);
            next.Target = Target.Opponent;
            next.Phase = Phase.RoundIntro;
            next.Reveal = null;
            next.HasPhoneReveal = false;
            next.LastEvent = null;

            return next;
        }

        // Le cœur regagné, appliqué au moment où l'animation le montre —
        // pas avant, sinon il apparaîtrait pendant qu'on regarde ailleurs.
        public static GameState ApplyRefresh(GameState state)
        {
            var next = state.Clone();
            for (int i = 0; i < 2; i++)
            {
                if (next.Refresh[i])
                {
                    next.Players[i].Lives = Math.Min(MAX_LIVES, next.Players[i].Lives + 1);
                }
            }
            next.Refresh[0] = false;
            next.Refresh[1] = false;
            return next;
        }

        public static GameState ClearPhoneBroken(GameState state)
        {
            var next = state.Clone();
            next.PhoneBroken = false;
            return next;
        }

        public static GameState DismissRoundIntro(GameState state)
        {
            var next = state.Clone();
            next.Phase = Phase.Looting;
            return next;
        }

        public static GameState TickClock(GameState state)
        {
            var next = state.Clone();
            next.Clock = Math.Max(0, next.Clock - 1);
            return next;
        }

        // Le dé décide qui ouvre ; ensuite seulement le round commence.
        public static GameState DismissToss(GameState state)
        {
            var next = state.Clone();
            next.Phase = Phase.RoundIntro;
            return next;
        }

        public static GameState DrawLoot(GameState state)
        {
            if (state.Phase != Phase.Looting) return state;

            var next = state.Clone();
            if (next.Loot == null || next.Loot.Index >= next.Loot.Queue.Count) return next;

            var draw = next.Loot.Queue[next.Loot.Index];
            if (draw == null) return next;

            next.LastDraw = new DrawResult[2];
            for (int p = 0; p < 2; p++)
            {
                string id = draw[p];
                if (id == null) continue;

                bool lost = next.Players[p].Items.Count >= MAX_ITEMS;
                if (!lost) next.Players[p].Items.Add(id);
                next.LastDraw[p] = new DrawResult { ItemId = id, Lost = lost };
            }

            next.Loot.Index += 1;
            return next;
        }

        public static bool LootFinished(GameState state)
        {
            return state.Loot != null && state.Loot.Index >= state.Loot.Queue.Count;
        }

        public static GameState StartPlaying(GameState state)
        {
            var next = state.Clone();
            next.Phase = Phase.Playing;
            next.LastDraw = null;
            return next;
        }

        // ------------------------------------------------------------
        //  Informations pour l'affichage
        // ------------------------------------------------------------

        // Le compteur dit toujours la vérité — SAUF juste après un
        // inverseur, où il reste figé sur les valeurs d'avant jusqu'au
        // prochain tir.
        public static ShellInfo RemainingShells(GameState state)
        {
            if (state.Frozen != null) return state.Frozen;
            return TrueRemaining(state);
        }

        private static ShellInfo TrueRemaining(GameState state)
        {
            int live = 0, blank = 0;
            for (int i = state.Index; i < state.Shells.Count; i++)
            {
                if (state.Shells[i]) live++;
                else blank++;
            }
            return new ShellInfo { Live = live, Blank = blank, Total = live + blank };
        }

        public static GameState SetTarget(GameState state, Target target)
        {
            var next = state.Clone();
            next.Target = target;
            return next;
        }

        // ------------------------------------------------------------
        //  Passage de main
        // ------------------------------------------------------------

        private static void PassTurn(GameState next)
        {
            int other = OpponentOf(next.Current);

            if (next.Skip[other])
            {
                // L'adversaire est bloqué : il saute son tour, on rejoue.
                next.Skip[other] = false;
                if (next.LastEvent != null)
                {
                    next.LastEvent.Detail = "Adversaire bloqué — tu rejoues";
                }
            }
            else
            {
                next.Current = other;
                next.CuffsUsed = false;
            }

            next.Target = Target.Opponent;
            next.Reveal = null;
            next.HasPhoneReveal = false;
            next.Clock = SecondesDuTour(next.RoundNo);
        }

        private static GameState AfterShot(GameState next)
        {
            int dead = -1;
            for (int i = 0; i < 2; i++)
            {
                if (next.Players[i].Lives <= 0) { dead = i; break; }
            }

            if (dead != -1)
            {
                next.Phase = Phase.GameOver;
                next.Winner = OpponentOf(dead);
                return next;
            }

            if (next.Index >= next.Shells.Count) return StartRound(next);
            return next;
        }

        // ------------------------------------------------------------
        //  TIRER
        // ------------------------------------------------------------

        public static GameState Fire(GameState state)
        {
            var next = state.Clone();

            int shooter = next.Current;
            int other = OpponentOf(shooter);
            bool isLive = next.Shells[next.Index];
            bool atSelf = next.Target == Target.Self;

            next.Index += 1;
            next.Frozen = null;
            next.EjectSeq += 1;
            next.LastEjectLive = isLive;

            // Les renseignements sur les cartouches déjà sorties n'ont
            // plus d'objet.
            for (int p = 0; p < 2; p++)
            {
                next.PhoneNotes[p] = next.PhoneNotes[p].Where(n => n.At >= next.Index).ToList();
            }

            bool wasHyper = next.Hypercharged;
            next.Hypercharged = false;
            bool keepTurn = false;

            if (isLive)
            {
                int victim = atSelf ? shooter : other;

                // L'hypercharge ne peut jamais achever quelqu'un : à
                // 2 cœurs elle n'en enlève qu'un. C'est une arme contre
                // un adversaire en pleine forme, pas un bouton pour
                // finir un blessé.
                int damage = wasHyper
                    ? Math.Max(1, Math.Min(2, next.Players[victim].Lives - 1))
                    : 1;

                // Le bouclier ne protège que des coups de l'adversaire,
                // et seulement une fois levé (c'est-à-dire après le tir
                // de son porteur).
                if (!atSelf && next.Shield[victim] == ShieldState.Active)
                {
                    next.LastEvent = new GameEvent
                    {
                        Type = EventType.Live,
                        Text = "Réelle — bloquée par le bouclier !",
                        Hyper = wasHyper,
                    };
                }
                else
                {
                    next.Players[victim].Lives -= damage;
                    string s = damage > 1 ? "s" : "";
                    next.LastEvent = new GameEvent
                    {
                        Type = EventType.Live,
                        Text = atSelf
                            ? "Réelle sur toi — tu perds " + damage + " cœur" + s
                            : "Réelle — " + damage + " dégât" + s + " !",
                        Hyper = wasHyper,
                    };
                }
            }
            else
            {
                next.LastEvent = new GameEvent
                {
                    Type = EventType.Blank,
                    Text = atSelf ? "Vide — tu rejoues !" : "Vide…",
                    Hyper = false,
                };
                if (atSelf) keepTurn = true;
            }

            // Le bouclier vit exactement le temps d'un aller-retour :
            // il se lève quand son porteur a tiré, il tombe quand
            // l'adversaire a tiré à son tour — qu'il ait servi ou non.
            if (next.Shield[shooter] == ShieldState.Pending) next.Shield[shooter] = ShieldState.Active;
            if (next.Shield[other] == ShieldState.Active) next.Shield[other] = ShieldState.None;

            if (keepTurn)
            {
                next.Target = Target.Opponent;
                next.Reveal = null;
                next.Clock = SecondesDuTour(next.RoundNo);
            }
            else
            {
                PassTurn(next);
            }

            return AfterShot(next);
        }

        // ------------------------------------------------------------
        //  UTILISER UN OBJET
        // ------------------------------------------------------------

        // Renvoie null si l'objet est utilisable, sinon la raison du
        // refus. Le bot s'en sert aussi : il ne propose jamais un coup
        // que les règles refuseraient, sinon son tour se bloquerait.
        public static string ItemBlockedReason(GameState state, string itemId)
        {
            bool magazineEmpty = state.Index >= state.Shells.Count;

            if (itemId == ItemId.Hypercharge && state.Hypercharged)
                return "Le pistolet est déjà hyperchargé";

            if (itemId == ItemId.Shield && state.Shield[state.Current] != ShieldState.None)
                return "Tu as déjà un bouclier en cours";

            if (itemId == ItemId.Handcuffs && state.CuffsUsed)
                return "Un seul blocage par tour — attends ton prochain tour";

            if (itemId == ItemId.Handcuffs && state.Skip[OpponentOf(state.Current)])
                return "Il saute déjà son prochain tour";

            if ((itemId == ItemId.Soda || itemId == ItemId.Loupe || itemId == ItemId.Reverse) && magazineEmpty)
                return "Le pistolet est vide";

            //  LE TÉLÉPHONE N'EST PLUS BLOQUÉ.
            //
            //  Il exigeait plus de deux cartouches — en dessous, le
            //  renseignement se déduit tout seul, et l'objet n'apprenait
            //  rien. La règle était juste, mais elle enfermait le
            //  joueur : un téléphone inutilisable occupe une place et ne
            //  part jamais, surtout depuis qu'on garde ses objets d'un
            //  round à l'autre.
            //
            //  On le laisse donc se consommer. Il n'a rien à révéler, il
            //  CASSE — c'est déjà ce que fait UseItem, et l'écran
            //  affiche « ? ». Le joueur perd un objet et gagne une
            //  place : c'est à lui d'en décider.

            return null;
        }

        public static GameState UseItem(GameState state, int slotIndex)
        {
            var myItems = state.Players[state.Current].Items;
            if (slotIndex < 0 || slotIndex >= myItems.Count) return state;

            string itemId = myItems[slotIndex];
            if (itemId == null) return state;
            if (ItemBlockedReason(state, itemId) != null) return state;

            var next = state.Clone();
            var me = next.Players[next.Current];

            me.Items.RemoveAt(slotIndex);
            next.Clock += ITEM_TIME_BONUS;

            next.LastEvent = new GameEvent
            {
                Type = EventType.Item,
                ItemId = itemId,
                Actor = next.Current,
                Detail = null,
            };

            if (itemId == ItemId.Loupe)
            {
                next.Reveal = next.Shells[next.Index];
            }

            if (itemId == ItemId.Reverse)
            {
                // On fige le compteur AVANT d'inverser. Sans ça, le voir
                // passer de 2/2 à 3/1 révélerait à tout le monde ce que
                // contenait le canon, et l'objet offrirait une loupe
                // gratuite en plus de son effet.
                var before = TrueRemaining(next);
                next.Shells[next.Index] = !next.Shells[next.Index];
                var after = TrueRemaining(next);

                if (next.Frozen != null)
                {
                    if (after.Live == next.Frozen.Live && after.Blank == next.Frozen.Blank)
                    {
                        next.Frozen = null;
                        next.LastEvent.Detail = "Les deux inversions s'annulent";
                    }
                    else
                    {
                        next.LastEvent.Detail = "Compteur toujours figé";
                    }
                }
                else
                {
                    next.Frozen = before;
                    next.LastEvent.Detail = "Compteur figé jusqu'au prochain tir";
                }

                // Les renseignements portant sur cette cartouche doivent
                // suivre : celui qui inverse SAIT ce qu'elle est devenue,
                // l'adversaire perd son information au lieu d'en garder
                // une fausse.
                int at = next.Index;
                for (int p = 0; p < 2; p++)
                {
                    if (p == next.Current)
                    {
                        var list = next.PhoneNotes[p];
                        for (int i = 0; i < list.Count; i++)
                        {
                            if (list[i].At == at) list[i] = new PhoneNote(at, !list[i].Live);
                        }
                    }
                    else
                    {
                        next.PhoneNotes[p] = next.PhoneNotes[p].Where(n => n.At != at).ToList();
                    }
                }

                next.Reveal = null;
            }

            // Le soda éjecte la cartouche, comme la bière de Buckshot
            // Roulette. Une seule gorgée : on a essayé deux charges et un
            // renvoi au fond du chargeur, c'était plus riche mais
            // nettement plus difficile à lire.
            if (itemId == ItemId.Soda)
            {
                bool ejected = next.Shells[next.Index];
                next.Index += 1;
                next.Frozen = null;
                next.EjectSeq += 1;
                next.LastEjectLive = ejected;

                for (int p = 0; p < 2; p++)
                {
                    next.PhoneNotes[p] = next.PhoneNotes[p].Where(n => n.At >= next.Index).ToList();
                }

                next.Reveal = null;
                next.LastEvent.Detail = ejected ? "Cartouche réelle éjectée" : "Cartouche vide éjectée";

                if (next.Index >= next.Shells.Count) return StartRound(next);
            }

            if (itemId == ItemId.Hypercharge)
            {
                next.Hypercharged = true;
                next.LastEvent.Detail = "Le prochain tir réel fera 2 dégâts";
            }

            if (itemId == ItemId.Shield)
            {
                next.Shield[next.Current] = ShieldState.Pending;
                next.LastEvent.Detail = "Se lève après ton tir, bloque un tir adverse";
            }

            if (itemId == ItemId.Handcuffs)
            {
                next.Skip[OpponentOf(next.Current)] = true;
                next.CuffsUsed = true;
                next.LastEvent.Detail = "L'adversaire saute son prochain tour";
            }

            // Le téléphone tire une cartouche à venir AU HASARD, sans
            // aucun biais — comme le téléphone jetable de Buckshot
            // Roulette. Le joueur ne choisit pas : le laisser choisir
            // menait toujours à la plus proche, donc il n'y avait pas de
            // décision, seulement un clic.
            //
            // S'il ne reste rien à révéler, l'appareil se casse et
            // l'objet est perdu — sanction d'un coup joué sans regarder.
            if (itemId == ItemId.Phone)
            {
                var notes = next.PhoneNotes[next.Current];
                var bag = new List<int>();

                for (int i = next.Index + 1; i < next.Shells.Count; i++)
                {
                    bool alreadyKnown = false;
                    foreach (var n in notes)
                    {
                        if (n.At == i) { alreadyKnown = true; break; }
                    }
                    if (!alreadyKnown) bag.Add(i);
                }

                //  DEUX CARTOUCHES OU MOINS : L'APPAREIL NE DIT RIEN.
                //
                //  Ce n'est pas une prudence, c'est de l'arithmétique.
                //  Le compteur annonce la composition de ce qui reste ;
                //  avec deux cartouches, révéler la seconde révèle aussi
                //  la première par soustraction. L'objet ne donnerait
                //  plus un renseignement, il donnerait la réponse — et
                //  la fin de chargeur, qui est le moment le plus tendu
                //  du jeu, deviendrait le moment où l'on ne parie plus.
                //
                //  Il se consomme quand même et affiche « ? ». Un objet
                //  qui refuse de partir serait pire : le joueur croirait
                //  à une panne du jeu.
                int restantes = next.Shells.Count - next.Index;

                if (restantes <= 2)
                {
                    next.PhoneBroken = true;
                    next.LastEvent.Detail = "Trop peu de cartouches — écran à « ? »";
                }
                else if (bag.Count == 0)
                {
                    next.PhoneBroken = true;
                    next.LastEvent.Detail = "Plus rien à dévoiler — écran à « ? »";
                }
                else
                {
                    int pick = bag[RandInt(0, bag.Count - 1)];
                    notes.Add(new PhoneNote(pick, next.Shells[pick]));
                    notes.Sort((a, b) => a.At.CompareTo(b.At));

                    next.HasPhoneReveal = true;
                    next.PhoneRevealPosition = pick - next.Index;
                    next.PhoneRevealLive = next.Shells[pick];
                }
            }

            return next;
        }

        // ------------------------------------------------------------
        //  Le compteur, découpé entre ce qu'on ignore et ce qu'on sait
        // ------------------------------------------------------------
        //  Sans ce découpage le compteur MENT à celui qui s'est
        //  renseigné : s'il reste 3 réelles et 2 vides mais qu'on sait
        //  qu'une cartouche lointaine est chargée, les chances de celle
        //  en place ne sont pas 3 contre 2 mais 2 contre 2. Le jeu
        //  récompenserait l'ignorance. L'affichage montre donc « 2+1 » :
        //  deux inconnues, plus une connue.

        public static ShellCounts GetShellCounts(GameState state, int who)
        {
            if (state.Frozen != null)
            {
                return new ShellCounts
                {
                    Live = state.Frozen.Live,
                    Blank = state.Frozen.Blank,
                    KnownLive = 0,
                    KnownBlank = 0,
                };
            }

            var notes = state.PhoneNotes[who];
            var counts = new ShellCounts();

            for (int i = state.Index; i < state.Shells.Count; i++)
            {
                bool found = false;
                bool knownLive = false;

                foreach (var n in notes)
                {
                    if (n.At == i) { found = true; knownLive = n.Live; break; }
                }

                if (found)
                {
                    if (knownLive) counts.KnownLive += 1;
                    else counts.KnownBlank += 1;
                }
                else if (state.Shells[i]) counts.Live += 1;
                else counts.Blank += 1;
            }

            return counts;
        }

        public static bool HasIntel(GameState state, int who)
        {
            foreach (var n in state.PhoneNotes[who])
            {
                if (n.At >= state.Index) return true;
            }
            return false;
        }
    }
}
