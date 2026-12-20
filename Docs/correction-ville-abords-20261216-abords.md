# Correction Abords — 2026-12-16 (local, aucun Play)

Suite à la tournée Play du soir (`Docs/transfert-soir-20261216-rapport.md`,
capture `Captures/soir-20261216/11-abords-centre-140632-069.png` relue en
zoom) : chemin de terre orange en plaque à bords zigzag nets, ruisseau
turquoise en dalles rectangulaires, herbe à motif répété en miroir.
Centre dégagé, maîtres bien placés, noms lisibles : intouchés (aucun
placement, ancrage, pack ni décor déplacé).

## Causes mesurées

- **Chemin zigzag** : ruban opaque `OutilsPoseT1.Chemin` avec jitter de
  bord ±25 % et respiration ±36 % à courte période ; les dents du centre
  (demi-largeur max ~4,9 m) dépassaient le ruban de bord fondu (4,8 m)
  et se plantaient nettes dans l'herbe. 4 tronçons Bézier = coudes aux
  joints. **Orange** : texture v7 (teinte moy. h=0,069, s=0,31) × teinte
  chaude `TeinteChemin`, plus splat chemin poids ×2,2 à bord raide
  2,4→4,2 m qui débordait sous le ruban.
- **Ruisseau dalles** : boîtes de 1,55 m en matériau plat sans texture
  (0,10/0,34/0,36, alpha 0,78) — le défilement de `EauAnimeeAubelia`
  n'avait aucune image à faire défiler, d'où turquoise statique en
  rectangles, extrémités coupées nettes en plein champ.
- **Herbe kaléidoscope** : tuile miroir 2×2 (`TextureMiroirOlive`) au
  motif trèfle fort, tuile 22 m, normale 0,35, teinte au vert relevé.

## Correctifs (code = placement/fondu/recoloration seulement)

- **`OutilsPoseT1.RubanContinu`** (nouveau, additif, aucun appel existant
  modifié) : ruban continu le long d'un axe échantillonné, demi-largeur
  par point à variation lente, aucun jitter, U = travers 0..1 (fondu
  alpha dans l'image), V = distance. Option surface plate en travers
  (eau) ou suivi du sol avec enfoncement par rangée (berges).
- **Chemin** : un seul ruban continu sur l'axe en S existant (z 46→-46,
  pas 1,6 m), largeur totale ~7,8 m fondu compris (demi 3,28–4,28 m
  simulé, alpha nul au bord ; clôtures ±5,4 m et piliers ±4,3 m libres),
  texture dérivée beige/gris-brun à alpha fondu érodé par la luminance,
  RGB fondant vers le mélange olive aux bords. Splat chemin adoucie
  (fondu 1,8→5,2 m, poids ×1,15).
- **Ruisseau** : trois rubans continus courbes (x -27→31, pas 1,2 m) —
  berge olive-brune fondue, lit sombre mouillé fondu, eau = image
  existante `eau_riviere_iter7.png` de la rivière T2 (alpha de rive
  dans l'image, centre vert profond) + normale `eau_normal_ripples`
  fontaine, réglages recopiés de `PaletteT2.MateriauEauRiviere`
  (teinte 0,88/0,95/0,91, smoothness 0,42). Surface plate en travers à
  hauteur de terrain lissée sur ±2,4 m, largeur variable inchangée
  (3,0 m au pont), extrémités effilées et enfoncées de 0,4 m sous
  l'herbe. Nom d'objet « Eau du ruisseau… » et matériau `T1_EauRuisseau`
  conservés : `EauAnimeeAubelia` classe toujours en Riviere et fait
  défiler image + normale dans le courant ; aucun collider d'eau comme
  avant, gué et pont inchangés. Pierres de berge plus plates/enfoncées.
  Files de tri : chemin 2997 < berge 2998 < lit 2999 < eau 3000.
- **Herbe** : textures dérivées sans miroir (motif cassé par fondu de
  copies tournées/décalées de la même image, raccord par fondu croisé),
  olive désaturée (moy. h=0,216, s=0,29, v=0,33 ; claire s=0,20),
  tuiles terrain non multiples 13/8/19 m, normale adoucie 0,18/0,15,
  plaques claires splat à deux échelles, teintes locales quasi neutres
  (l'ancienne teinte au vert relevé repoussait vers le lime).
  `PaletteOliveT1.cs` non touchée (lot ville en parallèle) ; la ville
  utilise déjà ses matériaux dédiés `T1_VillePaves*`, donc réécrire
  `T1_CheminTerre`/`T1_TerreBerge`/`T1_EauRuisseau` (GUID conservés)
  ne casse pas ses rues. L'herbe lime aux pieds du mur côté ville
  (porte sud) relève du lot ville ; le côté Abords de la porte est
  couvert par la nouvelle herbe.

## Textures dérivées (recoloration/fondu d'images existantes)

Sous `Assets/Aubelia/PortComplet/Monde/T1/TexturesOlive/` (1024²,
planche de contrôle relue localement : tuile 2×2 sans symétrie,
rubans chemin/ruisseau fondus sur herbe) :

- `herbe_abords_olive_fine_20261216.png` (herbe_bordure + mélange)
- `herbe_abords_claire_olive_20261216.png` (mélange + herbe_bordure)
- `chemin_abords_beige_20261216.png` (terre_battue + v7, splat)
- `chemin_abords_beige_fondu_20261216.png` (idem + alpha fondu érodé)
- `berge_ruisseau_fondu_20261216.png` (mélange olive-brun + alpha)
- `lit_ruisseau_fondu_20261216.png` (terre sombre mouillée + alpha)

## Fichiers modifiés/créés

- `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruireAbordsT1.cs`
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/OutilsPoseT1.cs`
  (ajout `RubanContinu` seulement)
- 6 PNG ci-dessus + ce rapport.

## Vérifications (locales, aucun Play prétendu)

- Équilibres accolades/parenthèses/crochets des 2 fichiers : égaux.
  Aucun compilateur C# dans la VM, Unity absent : compilation et
  verdict visuel à faire au rebuild sur le PC de Dave.
- Simulation géométrique : demi-largeurs chemin 3,28–4,28 m, eau
  3,0 m au pont, bouts effilés (demi eau 0,39 m, enfoncement 0,4 m).
- Références vérifiées sur disque : `eau_riviere_iter7.png`,
  `eau_normal_ripples.png`, 6 textures dérivées. Aucun appel restant à
  `TextureMiroirOlive`/`TextureBordFondu`/`MateriauEauRuisseau` dans
  les Abords. Gobelins verts saturés : hors périmètre (monstres),
  non touchés.
