# Plan de route — la version 3D

Écrit le 11 août 2026, au moment où les règles tournent dans Unity et où
la partie est jouable en cubes gris.

L'ordre compte plus que le contenu. Il est fait pour qu'à **chaque étape
tu aies un jeu qui marche**, jamais un chantier à moitié démoli.

---

## Où on en est

**Fait.** Les règles, les objets et le bot sont portés en C# et vérifiés
sur 60 000 parties — mêmes chiffres que la version JavaScript. La partie
est jouable à la souris contre le bot.

**Fait aussi.** Plus de cubes gris : chaque élément a un modèle codé —
les sept objets, le fusil à pompe en quinze pièces, le mannequin, le
décor. Rien d'importé, tout fabriqué par `Assets/Scripts/Formes.cs` et
`Modeles.cs`. Ce sont des **dépannages assumés**, à remplacer à
l'étape 4 ; ils existent pour que les animations puissent commencer et
pour qu'on reconnaisse enfin ce qu'on manipule.

**Ce qui reste vrai et ne changera pas :** `Assets/Scripts/Core/`
n'importe jamais Unity. Tout le reste est remplaçable ; ça, non.

---

## Étape 1 — La partie complète, toujours en cubes gris

Rien de joli. On finit ce qui manque au jeu lui-même.

- Le chronomètre de 40 secondes, et le tir forcé quand il tombe à zéro
- Le lancer de dé qui désigne l'ouvreur, montré et non subi
- Le coffre : une vraie ouverture, une carte à la fois
- Le compteur « 2+1 » — les inconnues et les connues séparées
- Un retour visible pour chacun des sept objets

**À apprendre :** les coroutines (`IEnumerator`, `yield return`), qui
servent déjà dans `VueJeu.cs`. C'est le mécanisme qui étale une action
dans le temps au lieu de la faire d'un coup.

**Fin de l'étape :** une partie entière, sans rien qui manque, en cubes.

---

## Étape 2 — Le téléphone, tout de suite

Beaucoup trop de projets découvrent le mobile à la fin. Il faut y aller
maintenant, tant que le jeu est simple.

- Passer la cible de compilation sur Android
- Activer le mode développeur sur le Motorola
- `Build and Run`, et jouer une vraie partie au doigt

**Ce que ça va révéler :** la souris et le doigt n'ont rien à voir. Pas
de survol, pas de clic droit, une précision bien moindre, et une main
qui cache la moitié de l'écran. Des cubes de 34 pixels cliquables à la
souris deviennent inatteignables au pouce.

**Fin de l'étape :** ton jeu tourne sur ton téléphone. Même moche, il
existe.

---

## Étape 3 — L'interface

Remplacer le texte brut (`OnGUI`) par une vraie interface.

- Les deux bannières symétriques : avatar, nom, niveau, cœurs, minuteur
- Le compteur de cartouches, au milieu à gauche
- La fiche d'objet avec UTILISER / ANNULER
- Le choix de la cible

**À apprendre :** le système d'interface d'Unity. Prends **uGUI**
(`Canvas`, `Image`, `Button`) plutôt qu'UI Toolkit : plus ancien, mais
dix fois plus de tutoriels, et parfaitement suffisant.

**Attention :** cale l'interface sur des ancres et des proportions, pas
sur des pixels. Sinon elle se décale sur chaque téléphone.

---

## Étape 4 — Les visuels

C'est ici que ta maquette devient réelle. Dans l'ordre du plus rentable
au moins rentable :

1. **L'éclairage et les matières.** Une table grise bien éclairée est
   déjà plus belle qu'un beau modèle mal éclairé. C'est le poste où
   l'effort rapporte le plus.
2. **La table et le décor.** Formes simples, aucun détail — ta maquette
   montre un mur presque nu et ça marche.
3. **Les sept objets.** Ils sont petits à l'écran : ils ont besoin
   d'une silhouette reconnaissable, pas de détails.
4. **Le mannequin en bois.** Le plus payant, et paradoxalement le plus
   simple : des capsules, des sphères aux articulations, pas de visage.
5. **Le fusil à pompe.**

**Sur qui fait les modèles.** Les faire toi-même dans Blender, c'est un
détour de plusieurs semaines avant de revenir au jeu. Trois options
honnêtes :

- **L'Asset Store d'Unity** et les packs gratuits de Kenney : tu as un
  décor debout en une soirée. C'est ce que je conseille pour commencer.
- **Le mannequin en bois à la main**, parce qu'il est fait de formes
  primitives et que c'est un bon premier exercice de modélisation.
- **Payer un modeleur** une fois que le jeu tourne et que tu sais
  précisément quoi demander — comme pour le son.

---

## Étape 5 — L'animation et la sensation

Le poste qui décidera si le jeu est satisfaisant ou tiède.

- La séquence de tir : visée, suspense, détonation
- L'écran qui tremble, l'éclair très court, la douille éjectée
- Les objets qui bondissent quand on les prend et quand on les joue
- La caméra à la première personne
- **Ta chute au sol après une hypercharge, et le relèvement** — la plus
  difficile de la liste, à garder pour la fin

**À apprendre :** l'Animator, les courbes d'animation, et le
déplacement de caméra. C'est l'étape la plus longue.

---

## Étape 6 — Le son

Décidé : en dernier, avec de vrais fichiers venus d'une banque libre,
choisis à l'oreille. Les vingt et un moments à sonoriser sont déjà
identifiés dans l'ancienne version.

---

## Étape 7 — Le tutoriel

Le plus gros manque du jeu depuis le début. Quatre règles ne sont pas
devinables : les deux états du bouclier, le compteur figé par
l'inverseur, l'arrivée des objets extras au round 3, et l'intérêt réel
de l'inverseur.

À faire quand le jeu est stable, pas avant : un tutoriel écrit sur des
règles qui bougent encore est à refaire.

---

## Étape 8 — Le multijoueur en ligne

La grosse pièce, prévue depuis le premier jour.

`GameLogic.cs` ne dépend d'aucun affichage : il peut tourner tel quel
sur un serveur, qui devient seul juge de la partie. `SetSeed()` permet
même de rejouer une partie pour vérifier qu'un joueur n'a pas triché.

**Le piège à éviter :** ne jamais laisser le téléphone décider du
résultat d'un tir. Le téléphone demande, le serveur tranche.

---

## Ce qui peut tuer le projet

**Vouloir la chute au sol tout de suite.** C'est l'animation la plus
difficile de ta liste et elle ne rend le jeu meilleur que s'il est déjà
bon.

**Refaire les visuels avant que le jeu soit complet.** Chaque heure
passée sur un modèle avant l'étape 4 est une heure à refaire.

**Ne pas tester sur téléphone.** C'est pour ça que l'étape 2 est si tôt.

**Repartir de zéro une quatrième fois.** Le jeu a déjà survécu à un
prototype 3D, trois refontes d'interface et un changement de moteur. Ce
qui l'a sauvé à chaque fois, c'est que les règles étaient rangées à
part. Elles le sont toujours.
