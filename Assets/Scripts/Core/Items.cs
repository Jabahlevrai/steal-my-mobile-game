// ============================================================
//  LES SEPT OBJETS
// ------------------------------------------------------------
//  Traduction fidèle de src/items.js.
//  Catalogue volontairement court : chaque objet doit avoir une
//  raison d'exister que les six autres ne couvrent pas.
//
//  Aucune référence à Unity ici : ce fichier doit pouvoir tourner
//  tel quel sur un serveur pour le mode en ligne.
// ============================================================

using System.Collections.Generic;

namespace Blankshot
{
    // Les identifiants sont des chaînes, comme dans la version
    // JavaScript, pour que les deux versions restent comparables.
    // Passer par ces constantes évite les fautes de frappe.
    public static class ItemId
    {
        public const string Loupe = "loupe";
        public const string Soda = "soda";
        public const string Reverse = "reverse";
        public const string Handcuffs = "handcuffs";
        public const string Phone = "phone";
        public const string Shield = "shield";
        public const string Hypercharge = "hypercharge";
    }

    public class ItemDef
    {
        public string Id;
        public string Name;
        public string Desc;

        // Un seul exemplaire par joueur et par round.
        public bool Solo;

        // Cet objet meurt à la fin du round : impossible de le garder
        // indéfiniment en attendant le moment idéal.
        public bool ExpiresAtRoundEnd;

        // Jamais dans le coffre (réservé aux récompenses / effets dérivés).
        // Inutilisés aujourd'hui, gardés pour ne pas refermer la porte.
        public bool BonusOnly;
        public bool Derived;
    }

    public static class Items
    {
        public static readonly Dictionary<string, ItemDef> All = new Dictionary<string, ItemDef>
        {
            {
                ItemId.Loupe, new ItemDef
                {
                    Id = ItemId.Loupe,
                    Name = "Loupe",
                    Desc = "Regarde la cartouche engagée dans le canon.",
                }
            },
            {
                ItemId.Soda, new ItemDef
                {
                    Id = ItemId.Soda,
                    Name = "Soda",
                    Desc = "Éjecte la cartouche sans tirer. Elle montre sa couleur.",
                    Solo = true,
                }
            },
            {
                ItemId.Reverse, new ItemDef
                {
                    Id = ItemId.Reverse,
                    Name = "Inverser",
                    Desc = "Change la nature de la cartouche. Le compteur se fige.",
                    Solo = true,
                }
            },
            {
                ItemId.Handcuffs, new ItemDef
                {
                    Id = ItemId.Handcuffs,
                    Name = "Menottes",
                    Desc = "L'adversaire saute son tour. Une seule paire par tour.",
                }
            },
            {
                ItemId.Phone, new ItemDef
                {
                    Id = ItemId.Phone,
                    Name = "Téléphone",
                    // Le « exige plus de deux cartouches » a disparu avec
                    // la règle : le téléphone se consomme désormais même
                    // s'il n'a rien à révéler, et affiche « ? ». Cette
                    // phrase est le SEUL texte de règle que le jeu montre
                    // au joueur — elle doit rester exacte.
                    Desc = "Révèle une cartouche à venir, au hasard. « ? » s'il en reste deux.",
                }
            },
            {
                ItemId.Shield, new ItemDef
                {
                    Id = ItemId.Shield,
                    Name = "Bouclier",
                    Desc = "Bloque un tir après le tien. L'adversaire le voit.",
                }
            },
            {
                ItemId.Hypercharge, new ItemDef
                {
                    Id = ItemId.Hypercharge,
                    Name = "Hypercharge",
                    Desc = "Le prochain tir réel fait 2 dégâts, jamais mortel.",
                    ExpiresAtRoundEnd = true,
                    Solo = true,
                }
            },
        };

        // L'ordre est fixe : il doit être identique d'une machine à
        // l'autre, sinon deux joueurs en ligne ne tireraient pas le
        // même butin à partir du même hasard.
        public static readonly List<string> AllIds = new List<string>
        {
            ItemId.Loupe,
            ItemId.Soda,
            ItemId.Reverse,
            ItemId.Handcuffs,
            ItemId.Phone,
            ItemId.Shield,
            ItemId.Hypercharge,
        };

        public static ItemDef Get(string id)
        {
            ItemDef def;
            return All.TryGetValue(id, out def) ? def : null;
        }

        public static string NameOf(string id)
        {
            var def = Get(id);
            return def != null ? def.Name : id;
        }
    }
}
