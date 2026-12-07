# BLANKSHOT — règles du jeu et raisons

Ce document décrit le mode **partie rapide**, seul mode existant à ce jour.

Le code dit *ce que* le jeu fait. Ce fichier dit **pourquoi**. Chaque règle
ci-dessous a été choisie contre une alternative, souvent après mesure sur
des dizaines de milliers de parties simulées. Avant de modifier une règle,
lis la raison — elle explique en général ce qui casse si on la retire.

---

## 1. Structure d'une partie

**5 cœurs** par joueur. Une partie dure en moyenne **4,5 rounds / 27 tirs**,
soit environ **4,4 minutes**.

> *Pourquoi 5 :* mesuré contre 3 et 4. À 3 cœurs les parties tombaient sous
> 2 minutes et une seule erreur décidait tout. À 5, chaque cœur vaut 20 % de
> la barre — assez pour qu'un coup compte, pas assez pour qu'un coup tue.

### Objets et cartouches

**Les deux grossissent ensemble en gardant le même rapport.** Ce n'est pas la
richesse en matériel qui augmente au fil de la partie, c'est la **taille du
problème**.

| Round | Objets (par joueur) | Cartouches | Objets par tour |
|---|---|---|---|
| 1 | 1 | 4, **toujours 2-2** | 0,50 |
| 2 | 2 | 4 à 5 | 0,89 |
| 3 | 3 | 6 à 7 | 0,92 |
| 4 | 4 | 8 à 9 | 0,94 |
| 5+ | 5 | 9 à 10 | 1,05 |

*(plafond absolu : 10 cartouches. Aucune marge n'est prévue pour le soda —
une cartouche éjectée raccourcit simplement le round, c'est le prix de
l'objet et non un accident à compenser.)*

> *Chargeurs resserrés (dernier réglage) :* les fourchettes ont été baissées
> d'une cartouche à partir du round 2. Conséquence mesurée : les rounds sont
> plus courts mais **plus nombreux** (4,0 → 4,4), donc la partie s'allonge
> légèrement (~4,2 → ~4,5 min) car le rafraîchissement passe une fois de plus.
> En échange, **l'écart de niveau se voit mieux** : le bot parfait passe de
> 62,2 % à 64,1 % contre un bot faillible — chaque cartouche pèse davantage
> dans un chargeur court, donc l'information vaut plus cher.
>
> *Point de vigilance :* au round 5+ le rapport dépasse 1 objet par tour pour
> la première fois (1,05). C'est le seuil au-delà duquel les tours risquent de
> devenir des enchaînements d'objets plutôt que des décisions de tir. Si les
> parties longues deviennent brouillonnes, c'est le premier chiffre à corriger
> — en repassant le round 5+ à 4 objets plutôt qu'en rallongeant le chargeur.

> *Le bon dénominateur est le TOUR, pas la cartouche.* Un joueur ne tire
> qu'une fois sur deux : avec 8 cartouches il ne joue que 4 fois. Raisonner en
> « cartouches par objet » conduit à donner plus d'objets qu'il n'y a
> d'occasions de les jouer — le joueur les enchaîne alors sans jamais choisir.
> On vise **moins d'un objet par tour** : des tours où l'on ne joue rien,
> d'autres où l'on enchaîne deux effets.

> *Pourquoi le rapport reste constant :* trop d'objets pour peu de cartouches
> rend la partie facile et la ramène à la chance ; trop peu la rend
> incontrôlable et la ramène aussi à la chance. Beaucoup des deux, en
> revanche, ouvre l'arbre des combinaisons — c'est là que la stratégie vit.

> *Sur le soda :* on a essayé de lui donner deux gorgées, puis de lui faire
> renvoyer la cartouche au fond du chargeur plutôt que de l'éjecter (ce qui
> supprimait toute distorsion du rapport). Les deux étaient plus riches sur le
> papier et moins lisibles à la manette. Retour à la mécanique de Buckshot
> Roulette : **une gorgée, la cartouche est éjectée**. Le round raccourci
> n'est plus compensé par une marge dans le tableau : c'est le prix de l'objet.

Hors round 1, la composition est **équilibrée à une cartouche près** :
la moitié, la moitié −1, ou la moitié +1.

> *Pourquoi l'équilibre :* c'est la règle la plus importante du jeu.
> Mesuré : avec des réelles toujours minoritaires, 68 % des tirs partaient
> sur soi-même — la décision disparaissait, le joueur exécutait une évidence.
> Avec exactement la moitié, on tombait à 28 % — l'agression devenait le
> réflexe. À une cartouche près, on obtient **36 %**, et le calcul bascule
> réellement d'un tour à l'autre.

> *Pourquoi la fourchette monte :* pour retrouver une montée en tension sans
> perdre l'imprévisibilité. Les premiers rounds sont vifs, les derniers longs.

> *Pourquoi le round 1 est parfaitement équilibré :* la partie s'ouvre sur un
> tirage au dé ; il serait absurde qu'un second hasard donne un avantage
> avant même le premier coup.

### Entre deux rounds

**Les objets se gardent.** Ce qu'on n'a pas utilisé reste en main au round
suivant, dans la limite des 8 places (`MAX_ITEMS`). Seule l'**hypercharge**
meurt en fin de round (`ExpiresAtRoundEnd`) : sans ça, son détenteur attendrait
indéfiniment le moment parfait et le bouclier adverse deviendrait inutile.

> *Historique — et la mesure qui va avec.* C'était l'inverse jusqu'au 17 août :
> tout était balayé, ce qui résolvait le débordement d'inventaire et rendait
> chaque objet « maintenant ou jamais ». Jabah a tranché pour la garde.
>
> **Ce que ça a changé, mesuré sur 5 000 parties :** les objets utilisés sont
> passés de ~10 à **19,5 par partie**, pour 23 tirs — presque un objet par
> coup — et la main atteint régulièrement le plafond de 8. C'est exactement
> l'effet « trousse à outils » que l'ancienne règle évitait. La durée des
> parties, elle, n'a pas bougé.
>
> Le tirage du coffre tient compte de ce qui est déjà en main, sinon les
> règles « jamais trois exemplaires » et « jamais deux solo » seraient
> aveugles.

**Rafraîchissement :** chaque joueur regagne 1 cœur au début du round
(lueur verte, croix qui montent, sursaut de la barre de vie). Celui qui est au
complet ne reçoit rien. Seuil réglable : `REFRESH_BELOW`.

> *Historique :* c'était d'abord un objet Potion de soin lootable, retiré
> parce qu'il allongeait les parties de 20 %. Devenu cadeau de round, puis
> effet automatique.
>
**Il se déclenche à partir du round 3** (`REFRESH_FROM_ROUND`), en même temps
que les objets extras : les deux premiers rounds se jouent sans filet.

> *Le réglage a fait l'aller-retour, et les deux mesures se répondent.* Passé
> au round 4, les parties tombaient de 4,44 à **3,90 rounds** et de 23,2 à
> **18,9 tirs** ; ramené au round 3, elles remontent exactement à **4,44 rounds
> et 23,2 tirs**. C'est donc bien ce seul réglage qui commande la durée d'une
> partie, et il la commande d'un huitième.
>
> L'avantage d'ouvrir suit le même mouvement en sens inverse : **54,4 %** au
> round 3 contre 55,3 % au round 4. Plus les parties sont courtes, plus tirer
> en premier pèse.
>
> *Le choix n'est pas une optimisation, c'est une intention :* raccourcir
> n'était pas le but. Le duel doit pouvoir durer, et deux rounds sans filet
> suffisent à faire payer les erreurs d'ouverture.

> *Coût mesuré :* soigner tout le monde à chaque round dès le début poussait
> les parties de 3,3 à 4,4 minutes et effaçait chaque tir réussi. Le réserver
> au round 3 garde le secours sans annuler le travail du début de partie.
> Seuil de vie réglable : `REFRESH_BELOW`.

---

## 2. Le tour

À son tour, un joueur peut utiliser autant d'objets qu'il veut, puis il tire.

**Viser et tirer :** premier appui sur le fusil → il se souligne d'un contour
blanc et sa fiche s'affiche → second appui → **l'écran s'assombrit et il n'y a
plus de retour en arrière** → on GLISSE le doigt vers le haut pour tirer sur
l'adversaire, vers le bas pour tirer sur soi → le fusil pivote vers sa cible,
se lève et tremble 2 secondes → le coup part tout seul.

> *Pourquoi un glissé et pas deux boutons :* c'est le geste du pouce, et il
> vaut à l'identique à la souris (cliquer-glisser) et au doigt. Le seuil est en
> fraction d'écran, jamais en pixels — quinze pixels sont un geste sur un
> moniteur et un tremblement sur un téléphone à haute densité.
>
> *Pourquoi deux appuis partout :* aucun de ces gestes ne se reprend. Un objet
> utilisé est dépensé, un tir est parti.

**Le temps par tour dépend du round :** 40 secondes jusqu'au round 2,
**1 min 20 à partir du round 3** (`TURN_SECONDS_LONG`), quand les objets extras
entrent en jeu et qu'il y a soudain beaucoup plus à calculer.

> *Pourquoi cet écart :* le suspense ne vit ni avant l'action ni après, mais
> **entre l'engagement et la révélation**. Avec un simple appui qui résolvait
> le tir instantanément, il n'existait pas.

**Cartouche vide sur soi-même = on rejoue.** C'est le moteur du risque.

**Subtilité émergente :** si la dernière cartouche du chargeur est vide, se la
tirer dessus conserve l'initiative pour le round suivant. Récompense discrète
de ceux qui comptent.

**Horloge :** 40 secondes par tour, remises à zéro à chaque passage de main.
Les 10 dernières clignotent en rouge. À zéro, le coup part sur l'adversaire.
L'horloge tourne pendant la réflexion, y compris fiche d'objet ouverte, mais
**s'arrête pendant la séquence de tir** (c'est de l'animation, pas de la
réflexion).

**Utiliser un objet rend 5 secondes** (`ITEM_TIME_BONUS`).
> Réfléchir coûte, agir paie. Sans ça, un joueur qui enchaîne trois objets
> arrivait à court de secondes pour la seule décision qui compte vraiment :
> le tir.

> *Historique :* c'était d'abord une horloge d'échecs par round
> (30 s/cartouche + 30 s). Mesuré : **83 secondes disponibles par décision** —
> elle ne se déclenchait jamais. Elle était décorative.

---

## 3. Les objets

Sept objets, **un par axe, aucun recouvrement** :

| Objet | Effet | Axe |
|---|---|---|
| **Loupe** | Voir la cartouche en place | information présente |
| **Téléphone** | Révèle une cartouche à venir, **tirée au hasard** | information future |
| **Inverseur** | Retourne la cartouche en place ; **fige le compteur** | manipulation / déni |
| **Soda** | Éjecte la cartouche sans tirer | suppression |
| **Menottes** | L'adversaire saute son tour. Une seule paire par tour | tempo |
| **Bouclier** | Se lève après ton tir, bloque **un** tir adverse | défense |
| **Hypercharge** | Prochain tir réel = 2 dégâts | dégâts |

Tirage à **chances égales**. Le nombre d'objets par round est donné par le
tableau de la section 1.

### Caractéristiques transversales

- **`extra`** — indisponible avant le **round 3**. Sur `hypercharge` et `blocked`.
- **`solo`** — un seul exemplaire par joueur et par round. Sur `hypercharge` et `soda`.
- Sinon : **2 exemplaires maximum**, jamais 3.

### Règle de réciprocité

Si un joueur pioche une **hypercharge**, l'autre reçoit obligatoirement soit
une hypercharge, soit un bouclier (50/50). La carte de compensation **remplace**
un tirage normal, elle ne s'y ajoute pas — sinon le compensé aurait plus
d'objets, ce qui serait une injustice dans l'autre sens. Le bouclier seul ne
déclenche rien.

### Détails qui comptent

**L'hypercharge ne peut jamais achever.** À 2 cœurs elle n'en enlève qu'un.
> C'est une arme d'ouverture, pas un bouton pour finir un blessé — ce qui
> déplace sa décision vers le moment où l'on sait le moins de choses.

**L'hypercharge meurt à la fin du round** (horloge rouge sur l'objet).
> Sans ça, son détenteur pouvait attendre indéfiniment le moment parfait, et
> le bouclier adverse devenait inutile. Les deux se répondent : le porteur du
> bouclier peut forcer l'autre à brûler sa carte ou à la perdre.

**Le bouclier a trois états** : `none` → `pending` (utilisé) → `active`
(après **ton** tir) → consommé par le premier tir adverse, qu'il ait servi ou
non. Il ne protège jamais de tes propres tirs. Visible : cercle bleu cyan
autour de l'avatar quand il est actif.

**L'inverseur fige le compteur.** Le compteur affiché reste sur les valeurs
d'avant jusqu'au prochain tir, encadré en bleu avec le symbole d'inversion.
Deux inverseurs d'affilée s'annulent et le compteur se dégèle.
> Sans le gel, voir le compteur passer de 2-2 à 3-1 révélait à tout le monde
> ce que contenait le canon : l'objet offrait une loupe gratuite en plus de
> son effet. C'est le seul objet dont la vraie valeur est le **déni
> d'information**, pas l'effet visible.

**Le téléphone** révèle une cartouche à venir **tirée totalement au hasard**,
sans aucun biais, comme le téléphone jetable de Buckshot Roulette. Le
renseignement s'affiche en grand au moment de l'usage, puis s'inscrit dans une
**étiquette permanente** sous le compteur, qui décompte les tirs — « dans 2
tirs : CHARGÉE » — et s'encadre de rouge quand la cartouche arrive en place.

> *Il ne bloque plus, mais il se tait.* Il exigeait autrefois plus de deux
> cartouches et refusait de partir ; depuis que les objets se gardent, un
> téléphone inutilisable occupait une place pour toujours. Il se consomme donc
> toujours — et **n'affiche que « ? »** quand il ne reste que deux cartouches
> ou moins.
>
> *Pourquoi ce seuil est de l'arithmétique et non de la prudence :* le compteur
> annonce la composition de ce qui reste. Avec deux cartouches, révéler la
> seconde révèle la première par soustraction. L'objet ne donnerait plus un
> renseignement mais la réponse, et la fin de chargeur — le moment le plus
> tendu du jeu — deviendrait celui où l'on ne parie plus.

> *On a essayé de laisser le joueur choisir* (le chargeur s'ouvrait, on
> désignait une cartouche), puis de biaiser le tirage vers les cartouches
> proches. Les deux ont été abandonnés : le choix optimal était toujours « la
> plus proche », donc il n'y avait pas de décision, juste un clic de plus. Et
> subir un renseignement qu'on n'a pas choisi, puis devoir s'en accommoder,
> demande davantage au joueur.

Si **rien n'est révélable** — deux cartouches ou moins, ou tout déjà connu —
l'écran affiche **« ? »** et l'objet est consommé. L'annonce dit « AUCUNE INFO »
dans les deux cas : ce qui change la décision du joueur, c'est qu'il n'a rien
appris, pas la raison pour laquelle il n'a rien appris. Le détail figure dans
la barre de message.

*Mesuré :* **0,24 téléphone muet par partie** sur 5 000 parties.

---

## 4. Cas dégénérés fermés

Chacun a été trouvé en jouant ou en simulant, et corrigé :

- **Adrénaline sur chargeur pur** — donnait 3 dégâts garantis sans risque.
  *(objet supprimé depuis)*
- **Menottes en chaîne** — permettaient d'enchaîner les tirs indéfiniment.
  → un seul par tour, réarmé seulement quand la main change vraiment.
- **Inverseur = loupe gratuite** → gel du compteur.
- **Hypercharge en début de partie** → objet extra, round 3+.
- **Hypercharge comme bouton de finition** → plafonnée à 2 cœurs.
- **Téléphone en fin de chargeur** → deux cartouches ou moins : l'écran
  affiche « ? ». La seconde révélerait la première par soustraction.
- **Second téléphone inutile** → tout est déjà connu : écran à « ? ».
- **Coffre jamais cliqué** → la partie restait arrêtée pour toujours.
  → dix secondes d'attente, puis le butin se prend tout seul.

---

## 5. Le bot (`src/bot.js`)

Sans IA : règles et probabilités. **Il ne triche pas** — il ne lit jamais le
contenu réel du chargeur, seulement les compteurs affichés, les objets
visibles, et ce que ses propres loupes et téléphones lui ont appris.
Symétriquement, ses révélations sont masquées au joueur.

Ordre de décision : s'informer → se protéger si menace visible ou vie basse →
éjecter une cartouche redoutée → bloquer → hypercharger si le coup peut porter
→ viser.

**Il joue au mieux par défaut.** Ses raffinements :

- il ne se tire jamais dessus sur une inconnue **à son dernier cœur** ;
- il ne gaspille pas l'hypercharge sur un adversaire à **2 cœurs ou moins**
  (elle n'en enlèverait qu'un) ni contre un bouclier levé ;
- sur une **vide connue**, il préfère l'inverseur et un dégât certain plutôt
  qu'un tour gratuit ;
- il ne lève son bouclier que face à une hypercharge visible ou à vie basse.

**Difficulté réglable** dans `BOT` — à `0`, il joue au mieux :
```js
mistakeItems: 0   // oublie d'utiliser ses objets
mistakeAim:   0   // se trompe dans son calcul de risque
```
Contre une version à `0,22 / 0,18`, le bot parfait gagne **61,6 %**.

`VS_BOT` dans `App.js` bascule entre bot et passe-toi-le-téléphone.

---

## 6. Chiffres de référence

Mesurés par simulation (voir CLAUDE.md pour la méthode) :

Bot parfait contre bot parfait, 30 000 parties :

```
durée               4,4 rounds · 23,5 tirs · ~4,5 min
décisions           33 % des tirs sur soi-même
équité              celui qui ouvre gagne 54,5 %
```

Contre un bot faillible (22 % d'oublis d'objets, 18 % d'erreurs de visée),
le bot parfait gagne **64,1 %** — c'est la mesure de « est-ce que jouer mieux
sert à quelque chose ».

Le chiffre à surveiller est **le pourcentage de tirs sur soi** : c'est lui qui
dit si la décision centrale est vivante. En dessous de 25 % ou au-dessus de
60 %, elle devient un réflexe et le jeu meurt. À 30 % contre des joueurs
parfaits, elle tient — un humain, moins prudent, montera plus haut.

---

## 7. Faiblesses connues, non corrigées

1. **Rien n'explique les règles.** Le bouclier à deux états, le compteur figé,
   les objets extras, la nécessité de consulter : rien n'est devinable.
   **C'est la plus grosse faiblesse du jeu.**
2. **Aucun son.** Toute la séquence de suspense se joue en silence.
3. **Celui qui ouvre gagne 54,4 %.** Le plus gros déséquilibre restant.
   Il bouge avec la durée des parties : à soin retardé au round 4, elles
   raccourcissent et il monte à 55,3 %. Piste jamais retenue : un objet
   supplémentaire au round 1 pour le second.
4. **Loupe et menottes n'ont aucune décision de timing** — on les joue
   toujours immédiatement.
5. **L'inverseur est le plus difficile à comprendre** pour un nouveau joueur :
   sa vraie valeur est de brouiller le compteur, pas de retourner une
   cartouche.
