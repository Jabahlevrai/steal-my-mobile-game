# Qui fait quoi

Convenu le 11 août 2026. À relire si on ne sait plus qui touche à quoi.

---

## Jabah : la scène

Tout ce qui se voit et se place dans Unity :

- Placer, tourner, mettre à l'échelle les objets
- Importer les modèles et remplacer les cubes gris
- Les matières, les couleurs, l'éclairage
- Régler la caméra
- Ajouter, supprimer, renommer des objets

**Le fichier `Assets/Scenes/Partie.unity` t'appartient.** Je n'y touche pas.

## Claude : le code

Tout ce qui est dans `Assets/Scripts/` et `Assets/Editor/` :

- Les règles (`Scripts/Core/`, qui n'importent jamais Unity)
- Ce qui pilote la scène (`VueJeu.cs`)
- Les outils de développement

---

## Le lien entre les deux

Le code ne cherche **jamais** un objet par son nom pendant la partie. Il
déclare des **cases vides**, visibles dans l'Inspector du « Jeu » :

```
Table          Fusil          Adversaire
Mes Cases  [0..7]
Ses Cases  [0..7]
```

Tu y déposes tes objets. Une fois déposés, **tu peux renommer et
déplacer sans rien casser** : le lien est enregistré dans la scène, pas
dans le nom.

### Pourquoi pas par les noms

Parce qu'un nom change sans prévenir. Si le code cherchait `"Fusil"` et
que tu écrivais `"Fusil pompe"`, tout compilerait, tout se lancerait, et
le fusil ne bougerait plus. L'erreur serait dans un nom, tu la
chercherais dans le code.

### Le bouton qui évite de tout glisser à la main

**`BLANKSHOT > Relier les objets de la scène`** remplit les dix-neuf
cases d'un coup en cherchant ces noms :

```
Table        Fusil        Adversaire
Case_Moi_0 … Case_Moi_7      (4 à gauche, puis 4 à droite)
Case_Adv_0 … Case_Adv_7
```

Si un nom manque, il te le dit. Tu ne découvres pas le problème en
jouant.

Utilise-le une fois après avoir posé tes objets. Ensuite, oublie-le.

---

## L'outil à ne plus utiliser

**`BLANKSHOT > Départ > Reconstruire la scène grise`** efface toute la
scène. Il n'a servi qu'au premier démarrage.

Il est rangé dans un sous-menu et affiche un avertissement, mais la
vraie protection est ailleurs : **la scène est enregistrée dans git**.
Si tu casses quelque chose, on la remet dans l'état de la veille.

> **Et cette protection n'existe que si l'on commite.** Le 17 août, trois
> jours de travail — toutes les animations, tous les modèles, les deux
> shaders et la scène elle-même — n'étaient dans aucun commit. La phrase
> ci-dessus était fausse pendant ce temps-là. Prendre l'habitude de
> commiter à la fin de chaque séance : c'est la seule chose qui rende
> vraie une promesse déjà écrite.

---

## Quand j'ai besoin d'un nouvel objet

Je ne le crée pas dans ta scène. J'ajoute une case dans le code et je te
dis :

> « J'ai ajouté une case `Coffre`. Crée l'objet, place-le, et relance
> Relier les objets. »

Comme ça, c'est toujours toi qui décides où sont les choses.
