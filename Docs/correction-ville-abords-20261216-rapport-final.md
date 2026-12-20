# Correction ville minérale/vide + Abords — rapport 2026-12-16

## Demandes traitées

- Ville trop minérale et vide.
- Abords : chemin orange, ruisseau en dalles, herbe lime.
- Dave ensuite : « sol comme avant moins intense, ville maisons
  trop loin rapprocher intermédiaire essentiel ».
- Dave ensuite : il joue à League, ne pas ouvrir Unity,
  transferts seulement et préparation locale. Aucun Unity ouvert
  après cette consigne ; clôture sauvegarde faite par script
  seulement, lecture seule retirée, `.tmp` retiré.

## Lots transférés sur le PC

Tous avec backup daté, sauvegarde en lecture seule pendant QA,
MD5 PC = local, timestamps forcés, placements `Dave*` = 0.

1. **Lot 11 correction ville/Abords** — 14/14 MD5.
   Backup `Backups\correction-ville-abords-20261216-20261216-141624`.
   Cours-jardins ville, chemin Abords continu beige/gris-brun,
   ruisseau rubans continus, herbe olive sans miroir.
   Compilation 0 erreur, rebuild T1, validateurs T1 0 erreur
   (ancrages 53, intégration 0, registre 31 zones 0),
   tournée Play réelle 34/34
   `Captures\tournee-qa-20261216-142137`.
2. **Lot 12 ville intermédiaire** — 17/17 MD5.
   Backup `Backups\ville-intermediaire-20261216-20261216-142948`.
   14 bâtiments essentiels rapprochés : voisins
   19,5/23,7/35,5 m → **16,1/17,4/21,8 m**.
   Forteresse 84×68 → **56×52**, porte sud z=-45, anneau
   corridor pavés demi 2,2 m, radiales/rues/cours réduites,
   sol moins intense. Compilation 0 erreur, rebuild jeu complet
   T1-T5, validateurs T1 0 erreur, T5 OK 34 scènes,
   tournée Play réelle 34/34
   `Captures\tournee-qa-20261216-143658`.
3. **Lot 13 sol doux + ruisseau** — 22/22 MD5, puis
   **lot 14 correctif compilation** 2/2 MD5 (deux guillemets
   manquants dans des `Debug.Log`, corrigés localement).
   Backup `Backups\sol-doux-ruisseau-20261216-20261216-144305`.
   Rues/anneau/cours/allées en terre battue douce + bord pierre
   discret en mélange doux, pierre pleine seulement anneaux de
   place et seuils de porches ; textures dérivées par
   fondu/recoloration d'images existantes, contraste mesuré
   0,168 → 0,047/0,096. Ruisseau : tri transparent corrigé
   (berge -32 < lit -31 < eau -30, le lit couvrait l'eau),
   image eau éclaircie, largeur pont 3,5 m, rochers modèle
   existant au lieu de dalles, herbe variée olive.
   Points QA enseignes recadrés, musée hors toit.
   Compilation finale 0 erreur, rebuild T1 terminé.
   **Tournée Play du lot 13 non faite** : consigne Dave de ne
   pas ouvrir Unity pendant League.

## Preuves visuelles relues

- Avant : `Captures/soir-20261216/planche-soir-ville-essentielle-20261216-1410.jpg`
  (pavés partout, chemin orange zigzag, ruisseau dalles turquoise,
  herbe kaléidoscope).
- Lot 11 : `Captures/correction-ville-abords-20261216/planche-correction-11-ville-abords-20261216-1425.jpg`
  (cours-jardins visibles, chemin beige continu, herbe olive,
  ruisseau encore presque invisible, rues encore très pavées).
- Lot 12 : `Captures/correction-ville-abords-20261216/planche-ville-intermediaire-12-20261216-1443.jpg`
  et `planche-ville-intermediaire-12-tous-points-20261216-1444.jpg`
  (maisons rapprochées intermédiaire, forteresse/porte/cercle
  lisibles, Abords chemin beige et herbe olive ; défauts restants
  ayant motivé le lot 13 : gros pavés contrastés, ruisseau
  invisible/dalles, point musée dans un toit).

Comparaison référence place de Dave : anneaux pavés autour de la
fontaine conservés, place presque sans végétation et espace de
marche dégagé, étals/bancs en bordure ; le lot 13 rapproche les
rues du langage terre/herbe de la référence, pierre aux seuils.

## Sauvegarde et état laissé

MD5 avant = après sur les 5 fichiers, aucun SUPPRIMER :
personnage-1 `19ab41505b2888be27d42554a51754f0` (2704 o),
.bak `f540001c30d3530b8a0f6b3a172f2038`,
t2 `e7f43491449449a9b998ce485f9160d2`,
t2.bak `8efe33dd53973eade990802ce90bdb1a`,
flags `357f99ead559f8c2e3cfd5ef88606702`.
Lecture seule retirée, `.tmp` de Play retiré, flag QA absent.
Unity non rouvert après la consigne League ; dernière scène
rebuildée = T1VilleAbords (lot 13), jeu complet lot 12 en
BuildSettings 34 scènes.

## Reste à prouver quand Dave redonne l'ordinateur

1. Tournée Play QA lot 13 (34 points, enseignes recadrées,
   18-pont ruisseau visible, rues/anneau sol doux).
2. Rebuild jeu complet si la tournée révèle un écart grands
   décors/intérieurs, puis validateurs T1/T5.
3. Verdict visuel de Dave : intensité du sol, espacement
   intermédiaire, eau du ruisseau, herbe des Abords.
4. Récupérer localement les `.meta` générés sur le PC pour les
   nouvelles textures/matériaux des lots 11 et 13.
