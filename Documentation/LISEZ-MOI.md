# Les règles de BLANKSHOT, portées en C#

Ce dossier contient **uniquement les règles du jeu**, traduites depuis
`src/gameLogic.js`, `src/items.js` et `src/bot.js`.

Aucun de ces fichiers n'importe Unity. C'est volontaire et c'est la règle
la plus importante du projet : les règles ne doivent jamais dépendre de
l'affichage. C'est ce qui permet de les tester sans lancer le jeu, et de
les faire tourner un jour sur un serveur pour le mode en ligne.

## Les quatre fichiers

| Fichier | Rôle |
|---|---|
| `Items.cs` | Le catalogue des sept objets |
| `GameState.cs` | Tout ce qui décrit une partie en cours, et sa copie |
| `GameLogic.cs` | Les règles : créer, tirer, utiliser un objet, changer de round |
| `Bot.cs` | L'adversaire, sans IA et sans triche |

## Comment les mettre dans Unity

1. Crée ton projet Unity (modèle **3D**, pas 2D).
2. Dans le dossier `Assets` du projet, crée un dossier `Scripts`, puis
   un dossier `Core` dedans.
3. Copie les quatre `.cs` dans `Assets/Scripts/Core/`.

C'est tout. Unity les compilera tout seul. Ils ne s'attachent à aucun
objet de la scène — ce ne sont pas des `MonoBehaviour`, ce sont des
règles qu'on appelle.

## Comment s'en servir

```csharp
using Blankshot;

var game = GameLogic.CreateGame();   // phase Toss
game = GameLogic.DismissToss(game);  // phase RoundIntro

// Le round s'ouvre : soin éventuel, puis le coffre
if (game.Refresh[0] || game.Refresh[1]) game = GameLogic.ApplyRefresh(game);
game = GameLogic.DismissRoundIntro(game);          // phase Looting

while (!GameLogic.LootFinished(game)) game = GameLogic.DrawLoot(game);
game = GameLogic.StartPlaying(game);               // phase Playing

// Un tour
game = GameLogic.UseItem(game, 0);                 // utiliser l'objet du slot 0
game = GameLogic.SetTarget(game, Target.Opponent);
game = GameLogic.Fire(game);
```

**Chaque appel renvoie un NOUVEL état.** L'ancien n'est jamais modifié.
C'est ce qui rend une partie rejouable et vérifiable par un serveur.

## L'enchaînement des phases

```
Toss  →  RoundIntro  →  Looting  →  Playing  →  GameOver
                ↑                        │
                └────────────────────────┘
                  (chargeur vide → nouveau round)
```

## Vérifié

Le portage a été contrôlé sur **60 000 parties simulées**, comparées à la
version JavaScript. Les résultats coïncident :

```
                        JavaScript      C#
rounds                     4,4          4,4
tirs                      23,6         23,6
tirs sur soi               33 %         33 %
ouvreur gagne            54,5 %       54,2 %
le parfait bat le faillible  64,4 %   63,8 %
0 partie bloquée
```

Si tu modifies une règle, refais tourner ce test avant de la garder
(outil `Endurance` dans `Assets/Editor/`). La raison de chaque règle est
dans `GAMEPLAY.md`.

## Hasard reproductible

`GameLogic.SetSeed(1234)` fixe le hasard : même graine, même partie.
Indispensable le jour où un serveur devra rejouer une partie pour
vérifier qu'un joueur n'a pas triché.
