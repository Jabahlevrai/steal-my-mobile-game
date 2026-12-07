// ============================================================
//  L'ÉTAT D'UNE PARTIE
// ------------------------------------------------------------
//  Tout ce qu'il faut savoir pour reprendre une partie en cours.
//  Aucune méthode de règle ici : uniquement les données et la
//  copie. Les règles sont dans GameLogic.cs.
//
//  Comme en JavaScript, chaque règle renvoie un NOUVEL état plutôt
//  que de modifier l'ancien. C'est ce qui rend une partie rejouable,
//  vérifiable par un serveur, et facile à annuler.
// ============================================================

using System.Collections.Generic;

namespace Blankshot
{
    // Les chaînes de la version JavaScript deviennent des énumérations :
    // 'toss' -> Phase.Toss, 'roundIntro' -> Phase.RoundIntro, etc.
    public enum Phase
    {
        Toss,
        RoundIntro,
        Looting,
        Playing,
        GameOver,
    }

    public enum Target
    {
        Opponent,
        Self,
    }

    // Le bouclier ne se lève qu'APRÈS ton propre tir, et il ne couvre
    // qu'UN SEUL tir adverse. Il ne protège jamais de tes propres balles.
    public enum ShieldState
    {
        None,
        Pending,
        Active,
    }

    public enum EventType
    {
        None,
        Live,
        Blank,
        Item,
    }

    public class Player
    {
        public string Name;
        public int Lives;
        public List<string> Items = new List<string>();

        public Player Clone()
        {
            return new Player
            {
                Name = Name,
                Lives = Lives,
                Items = new List<string>(Items),
            };
        }
    }

    // Un renseignement du téléphone : « la cartouche numéro At est
    // réelle ou vide ». At est un indice absolu dans le chargeur.
    public struct PhoneNote
    {
        public int At;
        public bool Live;

        public PhoneNote(int at, bool live)
        {
            At = at;
            Live = live;
        }
    }

    // Ce qui reste dans le chargeur.
    public class ShellInfo
    {
        public int Live;
        public int Blank;
        public int Total;

        public ShellInfo Clone()
        {
            return new ShellInfo { Live = Live, Blank = Blank, Total = Total };
        }
    }

    // Le compteur découpé entre ce qu'on ignore et ce qu'on sait.
    public class ShellCounts
    {
        public int Live;
        public int Blank;
        public int KnownLive;
        public int KnownBlank;
    }

    // Une carte tirée du coffre, et si elle a été perdue faute de place.
    public class DrawResult
    {
        public string ItemId;
        public bool Lost;

        public DrawResult Clone()
        {
            return new DrawResult { ItemId = ItemId, Lost = Lost };
        }
    }

    // La file du coffre : une entrée par tour d'ouverture, contenant
    // l'objet du joueur 0 et celui du joueur 1 (l'un des deux peut
    // être null si les mains ne font pas la même taille).
    public class Loot
    {
        public List<string[]> Queue = new List<string[]>();
        public int Index;

        public Loot Clone()
        {
            var q = new List<string[]>(Queue.Count);
            foreach (var pair in Queue)
            {
                q.Add(pair == null ? null : new[] { pair[0], pair[1] });
            }
            return new Loot { Queue = q, Index = Index };
        }
    }

    // De quoi afficher un message après une action.
    public class GameEvent
    {
        public EventType Type;
        public string Text;
        public bool Hyper;
        public string ItemId;
        public int Actor;
        public string Detail;

        public GameEvent Clone()
        {
            return new GameEvent
            {
                Type = Type,
                Text = Text,
                Hyper = Hyper,
                ItemId = ItemId,
                Actor = Actor,
                Detail = Detail,
            };
        }
    }

    public class GameState
    {
        public Player[] Players = new Player[2];

        // À qui de jouer.
        public int Current;

        // true = réelle, false = vide. Index pointe la cartouche en place.
        public List<bool> Shells = new List<bool>();
        public int Index;

        // Compteur figé par un inverseur, ou null.
        public ShellInfo Frozen;

        // Les renseignements du téléphone, par joueur.
        public List<PhoneNote>[] PhoneNotes =
        {
            new List<PhoneNote>(),
            new List<PhoneNote>(),
        };

        public bool PhoneBroken;

        // Qui doit regagner un cœur au début du round.
        public bool[] Refresh = { false, false };

        public ShieldState[] Shield = { ShieldState.None, ShieldState.None };

        // Qui saute son prochain tour (menottes).
        public bool[] Skip = { false, false };

        // Une seule paire de menottes par tour.
        public bool CuffsUsed;

        public bool Hypercharged;
        public Target Target;

        public int Clock;

        // Sert à déclencher l'animation de douille éjectée.
        public int EjectSeq;
        public bool? LastEjectLive;

        public int RoundNo;
        public Phase Phase;

        public Loot Loot;
        public DrawResult[] LastDraw;

        // -1 tant que la partie n'est pas finie.
        public int Winner = -1;

        public GameEvent LastEvent;

        // Ce que la loupe vient de montrer, ou null.
        public bool? Reveal;

        // Ce que le téléphone vient de montrer, ou null.
        public int PhoneRevealPosition;
        public bool PhoneRevealLive;
        public bool HasPhoneReveal;

        public GameState Clone()
        {
            var c = new GameState
            {
                Players = new[] { Players[0].Clone(), Players[1].Clone() },
                Current = Current,
                Shells = new List<bool>(Shells),
                Index = Index,
                Frozen = Frozen == null ? null : Frozen.Clone(),
                PhoneNotes = new[]
                {
                    new List<PhoneNote>(PhoneNotes[0]),
                    new List<PhoneNote>(PhoneNotes[1]),
                },
                PhoneBroken = PhoneBroken,
                Refresh = new[] { Refresh[0], Refresh[1] },
                Shield = new[] { Shield[0], Shield[1] },
                Skip = new[] { Skip[0], Skip[1] },
                CuffsUsed = CuffsUsed,
                Hypercharged = Hypercharged,
                Target = Target,
                Clock = Clock,
                EjectSeq = EjectSeq,
                LastEjectLive = LastEjectLive,
                RoundNo = RoundNo,
                Phase = Phase,
                Loot = Loot == null ? null : Loot.Clone(),
                Winner = Winner,
                LastEvent = LastEvent == null ? null : LastEvent.Clone(),
                Reveal = Reveal,
                PhoneRevealPosition = PhoneRevealPosition,
                PhoneRevealLive = PhoneRevealLive,
                HasPhoneReveal = HasPhoneReveal,
            };

            if (LastDraw != null)
            {
                c.LastDraw = new DrawResult[LastDraw.Length];
                for (int i = 0; i < LastDraw.Length; i++)
                {
                    c.LastDraw[i] = LastDraw[i] == null ? null : LastDraw[i].Clone();
                }
            }

            return c;
        }
    }
}
