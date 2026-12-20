# Eau toujours pas là — ruisseau des Abords + vanne T2 (2026-12-17)

Travail local + transfert fichiers SSH/scp seulement. Aucun contrôle
écran/GUI, Unity non ouvert, aucun Play. Sauvegarde de Dave ni lue ni
écrite par ce lot ; aucun flag de quête touché.

## Ce que montre la capture de Dave

La capture (planches, sol sec, « Noé, l'apprenti ») est le **pont de
planches des Abords T1** (poi_pont_riviere 2,-132 ; Noé au pont
5,-131), pas la rivière de la forêt T2. Le ruisseau qui doit passer
sous ce pont d'ouest en est était invisible. La vidéo jointe montre
des animations sur le chemin, sans eau non plus.

## Cause prouvée (scène PC lue en lecture seule)

`T1VilleAbords.unity` : le groupe « Ruisseau sous le pont » existe,
actif, avec berge, lit et « Eau du ruisseau » actifs, renderer d'eau
actif. Ce n'est ni un objet manquant ni une surface sous le lit :

| Ruban | Hauteur (builder) | File matériau | Tri scène PC |
|---|---|---|---|
| Chemin des Abords | terrain + 0,04 | 2997 | **0** |
| Berge fondue ruisseau | terrain + 0,018 | 2998 | **0** |
| Lit terre sombre ruisseau | terrain + 0,03 | 2999 | **0** |
| Eau du ruisseau | terrain lissé + 0,085 | 3000 | **-30** |

Bornes mesh scène PC : eau centre y 1,047 (0,720..1,374), lit centre
y 0,992, berge centre y 0,992, chemin centre y 0,925 — l'eau est
bien **au-dessus** du lit (+0,055 au centre des bornes).

Le bug : `OutilsPoseT1.MeshAuSol` ne posait le tri transparent que
si `renderQueue >= 3000`. Chemin (2997), berge (2998) et lit (2999)
restaient au tri 0, donc dessinés **après** l'eau (-30). Sans
ZWrite, le lit opaque au centre et le chemin recouvraient toute la
surface, quelle que soit sa hauteur. Dave avait raison sur le
résultat (« passe sous la terre » à l'écran), pas sur la géométrie.

## Correctif Abords (runtime, sans menu ni rebuild)

- `EauAnimeeAubelia.ReparerRuisseauAbords()` à l'ouverture de scène
  (et au rescan +0,35 s) : tri imposé chemin **-33** < berge **-32**
  < lit **-31** < eau **-30** (avant ombres/sprites), eau réactivée
  si masquée, surface relevée **+0,015 m** une seule fois
  (0,085 -> **0,10 m** au-dessus du terrain lissé ; lit +0,03,
  chemin +0,04, dessous du tablier du pont +0,10 : l'eau passe
  juste sous les planches, berges contenues par le fondu alpha de
  l'image, demi-largeur 1,75 m au pont contre lit +0,55 et berge
  +1,7). Clone matériau d'eau : file 3000, ZWrite 0, alpha forcé
  >= 0,96 si un asset l'avait éteint.
- Builders alignés pour les prochains rebuilds : seuil de tri
  `renderQueue >= 2900` dans `OutilsPoseT1`, chemin des Abords posé
  au tri -33, eau posée à +0,10 m dans `ConstruireAbordsT1`.

## Forêt T2 : hauteurs vérifiées + état par défaut lisible

Hauteurs (builder + scène PC, inchangées car déjà justes) : surface
ShoreLine transform y **0,32** enfant du groupe « Rivière (eau,
niveau vanne) », lit carvé **-0,95** (profondeur centre 1,27 m),
gué z=-14 lit 0,02 (0,30 m), bassin z>28 lit 0,10 (0,22 m), berges
en pente de 3,1 à 7,6 m de l'axe, tablier pont y 1,30. Détournée :
offset groupe **-1,17** (surface à -0,85, groupe inactif), cascade
masquée, cristal révélé. Ancien double offset (surface à 0,64)
déjà corrigé ce matin, revérifié ici.

Ce qui manquait pour Dave, dont la sauvegarde est détournée : un
état sec compréhensible et une garantie « jamais zéro eau ».

- `VanneRiviereT2.AutoReparer()` toutes les 0,75 s hors manoeuvre,
  sans menu : vanne normale = groupe d'eau actif, offset y reposé
  à 0, cascade active, cristal masqué ; surface ShoreLine reposée
  à y local 0,32 et eau/écume maison à y local 0 si un offset a
  dérivé (sous le lit ou double offset) ; repli eau maison activé
  si ShoreLine absente, masquée, sans mesh, bornes vides, centre
  hors niveau (±0,6 m), alpha quasi nul ou shader non supporté —
  l'écume de rive reste toujours visible. Vanne détournée =
  groupe/cascade masqués, cristal visible, flaques présentes.
- **Flaques résiduelles** quand la vanne est détournée (image et
  matériau d'eau maison existants, posés à plat, tri -29) : bassin
  z=32,7 y 0,17 (lit 0,10), sous le pont z=8 y -0,80 (lit -0,95),
  gué z=-14 y 0,09 (lit 0,02), aval z=-28 y -0,80. Demi-largeur
  <= 2,6 m, dans le lit plat (3,1 m) : berges contenues, lit
  toujours praticable, cristal toujours accessible.
- **Prompt d'état** à l'écluse : « Rivière détournée — refaire
  couler [E] » ou « Détourner la rivière [E] » selon la position
  réelle (`PointInteractionT2`).
- **Toast à l'arrivée en forêt** si la sauvegarde est détournée :
  « La rivière est détournée par la vanne de l'écluse, au nord-est.
  Tourne-la pour la refaire couler. » + toast de résultat à chaque
  bascule (`PontEvenementsT2`). Aucun flag écrit par ces messages,
  `riviere_detournee` (secret_chute) jamais effacé, sauvegarde
  intacte.

## Vérifications hors moteur

Équilibre syntaxique des 6 scripts, appels croisés vérifiés,
simulation tris/hauteurs/positions de flaques (axes z=32,7 -> x
36,48 ; z=8 -> 34,23 ; z=-14 -> 30,94 ; z=-28 -> 29,67). MD5 des
6 fichiers avant transfert identiques local/PC (aucun lot plus
récent écrasé). Unity absent de la VM : compilation et Play NON
prouvés ici, verdict sur le PC de Dave.

## Transfert

Backup PC daté avant écrasement et MD5 local = PC : voir
`Docs/eau-riviere-abords-vanne-20261217-manifeste-md5.txt`
(6 scripts + ce rapport + manifeste).

## Test Dave (en Play, sur son PC)

1. Ouvrir le projet, laisser compiler (0 erreur CS attendue),
   lancer le jeu, charger son personnage.
2. **Abords, pont de Noé (chemin sud)** : le ruisseau doit traverser
   sous les planches d'ouest en est, surface animée visible des
   deux côtés du pont, berges fondues, pas de plaque beige par-
   dessus. Marcher dans l'eau à côté du pont : bottes mouillées,
   ripples de pas.
3. **Forêt T2** : si sa vanne est toujours détournée, toast
   d'arrivée + lit sec avec flaques au bassin, sous le pont et au
   gué, cristal visible. Écluse z=30, plateforme rive ouest :
   prompt « Rivière détournée — refaire couler [E] », E ->
   manoeuvre 3,5 s, surface à 0,32, cascade repart, flaques et
   cristal disparaissent.
4. Gué z=-14 : patauger dans 0,30 m ; pont z=8 : surface continue
   sous le tablier ; re-tourner la vanne : lit sec + flaques,
   puis remettre normale, quitter/recharger : position persistée,
   quête secret_chute toujours terminée.

## Défauts restants nommés

- Ruisseau des Abords : pas de lit carvé dans le terrain (surface
  posée sur le relief lissé, comme avant) ; sur les bosses locales
  la berge peut encore mordre le bord fondu de l'eau — à juger en
  capture zoom au pont. Un vrai carve demanderait un rebuild
  terrain, hors de ce lot fichiers seulement.
- Flaques résiduelles : quads plats à l'image d'eau existante,
  pas de physique d'eau dessus (boue du lit inchangée) ; rendu à
  juger en Play, surtout bassin près du rocher/cristal.
- Toast d'arrivée seulement en forêt ; aux Abords le ruisseau
  reparlé ne dépend d'aucun état, il doit simplement être là.
- Compilation Unity non prouvée (VM sans Unity) : si erreur CS,
  elle sera dans un des 6 fichiers du manifeste, backup daté sur
  le PC pour revenir en arrière.
