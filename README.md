# 🎁 Steal my mobile game

**Ultrashot Roulette**: I abandoned this game. It's yours now. Take it,
finish it, ship it.

A turn-based mobile duel **inspired by Buckshot Roulette**. Two players share
one shotgun, and the shells are a mix of live and blank rounds. Each turn,
you shoot your opponent or yourself, and items help you guess what's in the
chamber.

*🇫🇷 Version française plus bas.*

<p align="center">
  <img src="Captures/apercu.png" alt="Game preview" width="300">
</p>

## Project status

**Abandoned prototype.** It's playable from start to finish against a bot,
on PC (Unity Play mode) and on Android. It's no longer being developed. The
code is shared as is, so you can read it, reuse it or learn from it.

## What's inside

- **7 items**: magnifying glass, handcuffs, soda, phone, inverter, potion and
  hypercharge.
- **A bot** that plays fair: it only knows what a human player would know.
- **Game rules kept separate from the display** (`Assets/Scripts/Core/`).
  They don't use Unity, so you can test them without launching the game.
- **Testing tools** (`Assets/Editor/`). One of them, `Endurance`, plays 5,000
  bot-vs-bot games to check that the rules hold up.

The rules and the reasoning behind each one are in
[`Documentation/GAMEPLAY.md`](Documentation/GAMEPLAY.md) (in French).

> **Note:** the code, comments and docs are written in French.

## Running the project

1. Install **Unity 6000.3.21f1** (Unity 6). Add the Android module if you want
   to build for phones.
2. Open this folder from Unity Hub.
3. Open the `Assets/Scenes/Partie.unity` scene and press **Play**.

## What's not included

The **sounds** and the **opponent's faces** aren't in this repository,
because their redistribution rights are unclear. The game runs without them:
it plays silently, and the opponent keeps simple eyes.

To add your own:

- `Assets/Resources/Sons/`: `.wav` files with the names expected by
  `Assets/Scripts/Sons.cs` (for example `01_tir_reel.wav`).
- `Assets/Resources/Visages/`: `.png` files with the names expected by
  `Assets/Scripts/VisageAdverse.cs` (for example `defaut.png`).

## License

The code is under the [MIT](LICENSE) license. This project isn't affiliated
with Buckshot Roulette or its creator.

---

## 🇫🇷 En français

**Ultrashot Roulette** : j'ai abandonné ce jeu. Il est à toi : prends-le,
finis-le, publie-le.

C'est un duel au tour par tour sur téléphone, **inspiré de Buckshot
Roulette**. Deux joueurs, un fusil, des cartouches réelles et à blanc
mélangées : à chaque tour, tu tires sur l'adversaire ou sur toi-même, et des
objets t'aident à deviner ce qui se trouve dans le canon.

- **État** : prototype abandonné, jouable de bout en bout contre un bot sur PC
  et sur Android. Il n'est plus développé.
- **Contenu** : 7 objets, un bot qui ne triche pas, des règles séparées de
  l'affichage (`Assets/Scripts/Core/`) et des outils de contrôle
  (`Assets/Editor/`).
- **Lancer le projet** : installe Unity 6000.3.21f1, ouvre ce dossier depuis
  Unity Hub, puis ouvre `Assets/Scenes/Partie.unity` et appuie sur **Play**.
- **Non inclus** : les sons et les visages de l'adversaire, car leurs droits
  ne sont pas clairs. Le jeu fonctionne sans eux. Pour les remettre, ajoute
  tes propres fichiers dans `Assets/Resources/Sons/` et
  `Assets/Resources/Visages/`.
- **Licence** : MIT. Ce projet n'est pas affilié à Buckshot Roulette ni à son
  créateur.
