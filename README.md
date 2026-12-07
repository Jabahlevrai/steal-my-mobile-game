# 🎁 Steal my mobile game

**Ultrashot Roulette** — j'ai abandonné ce jeu. Il est à toi : prends-le,
finis-le, publie-le.

*I abandoned this game. It's yours: take it, finish it, ship it.*

Un duel au tour par tour sur téléphone, **inspiré de Buckshot Roulette**.
Deux joueurs, un fusil, des cartouches réelles et à blanc mélangées : à chaque
tour, tu tires sur l'adversaire ou sur toi-même, et des objets t'aident à
deviner ce qui se trouve dans le canon.

*A turn-based mobile duel inspired by Buckshot Roulette, made with Unity.
Abandoned prototype, shared as open source for learning.*

<p align="center">
  <img src="Captures/apercu.png" alt="Aperçu du jeu" width="300">
</p>

## État du projet

**Prototype abandonné**, jouable de bout en bout contre un bot sur PC (mode
Play de Unity) et sur Android. Il n'est plus développé. Le code est partagé tel
quel pour qu'on puisse le lire, le reprendre ou s'en inspirer.

## Ce qu'il y a dedans

- **7 objets** : loupe, menottes, soda, téléphone, inverseur, potion et
  hypercharge.
- **Un bot** qui joue sans tricher : il ne connaît que ce qu'un joueur saurait.
- **Les règles séparées de l'affichage** (`Assets/Scripts/Core/`) : elles
  n'utilisent pas Unity, ce qui permet de les tester sans lancer le jeu.
- **Des outils de contrôle** (`Assets/Editor/`), dont `Endurance`, qui fait
  jouer 5 000 parties bot contre bot pour vérifier que les règles tiennent.

Les règles du jeu et la raison de chacune sont expliquées dans
[`Documentation/GAMEPLAY.md`](Documentation/GAMEPLAY.md).

## Lancer le projet

1. Installe **Unity 6000.3.21f1** (Unity 6) avec le module Android si tu veux
   le construire pour téléphone.
2. Ouvre ce dossier depuis Unity Hub.
3. Ouvre la scène `Assets/Scenes/Partie.unity` et appuie sur **Play**.

## Ce qui n'est pas inclus

Les **sons** et les **visages de l'adversaire** ne sont pas dans ce dépôt, car
leurs droits de redistribution ne sont pas clairs. Le jeu fonctionne sans eux :
il se joue en silence, et l'adversaire garde des yeux simples.

Pour les remettre, ajoute tes propres fichiers ici :

- `Assets/Resources/Sons/` : des `.wav` aux noms attendus par
  `Assets/Scripts/Sons.cs` (par exemple `01_tir_reel.wav`).
- `Assets/Resources/Visages/` : des `.png` aux noms attendus par
  `Assets/Scripts/VisageAdverse.cs` (par exemple `defaut.png`).

## Licence

Le code est sous licence [MIT](LICENSE). Ce projet n'est pas affilié à
Buckshot Roulette ni à son créateur.
