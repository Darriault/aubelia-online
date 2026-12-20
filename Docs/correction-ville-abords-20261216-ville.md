# Correction ville trop minérale/vide — 2026-12-16 (local seulement)

Partie **ville** seulement. Aucun accès PC/SSH, aucun Play prétendu,
Abords et scripts de transfert non touchés, placements `Dave*`
intacts (les builders modifiés ne touchent aucun objet existant,
ils régénèrent leurs propres racines au rebuild).

## Constat (tournée Play 2026-12-16 14 h 05, planche soir relue)

Pavés partout jusqu'aux murs, tuile répétée alignée, coutures de
plaques au sol, vide minéral entre les 14 bâtiments essentiels,
banc isolé au milieu de l'expanse de la rue en anneau, étal vide.
Cause principale identifiée dans le code : `ConstruirePremierPlanSolT1`
posait **une seule nappe elliptique en mélange pavés/terre** (tuile
6,8 m) sous toute l'enceinte, et rues/cours/allées réutilisaient la
même tuile 6,8 m alignée en UV monde — d'où uniformité + répétition
+ coutures de disques opaques superposés.

Comparaison référence place de Dave
(`workspace/user/media_library/image/image-0e9780d7.png`) : anneaux
pavés serrés autour de la fontaine, puis sol usé terre/herbe olive
en bordures, cours habitées (tonneaux, caisses, bancs en bordure,
étals garnis), arbres/haies aux lisières, centre et chemins libres.
La correction applique ce langage à l'échelle de la ville vaste,
en gardant la demande de Dave du 2026-12-16 : **pierre dominante
sur place/rues/cours, moins de terre** — la terre/herbe ne revient
qu'entre les bâtiments, en cours-jardins et bordures, jamais en
nappe de terre partout, place fontaine presque sans végétation.

## Changements par fichier

### `ConstruirePremierPlanSolT1.cs` (réécrit, 75 → 215 lignes)
- Nappe de base : mélange **terre/herbe** image existant
  (`melange_terre_herbe_reference`, terre visible + touffes olive)
  au lieu du mélange pavés, tuile 10,9 m (désalignée des rues).
- **17 grandes zones tonales fondues** : disque central presque
  plein + 3 anneaux irréguliers à alpha décroissant (0,92 → 0,15)
  jusqu'à 1,18× le rayon, tuile propre à chaque zone (7,9-12,1 m),
  tri transparent distinct (-29..-23, avant la place -20),
  hauteurs 0,016-0,023 sous les sols de circulation opaques qui
  les coupent proprement.
  - Herbe olive (`herbe_bordure_reference`, 2 teintes) dans les
    vides extérieurs NE/E/SE/N/NW/W/SW/S et 4 cours-jardins
    intérieures entre place et premier rang.
  - Terre battue de cour autour des quartiers artisans, savoir,
    marché-écuries, boulangerie-mines + apron porte sud.
- Aucune zone herbe au centre : place et cadre de marche dégagés.

### `PaletteOliveT1.cs` (ajouts seulement)
- Teintes `TeinteHerbeJardin(/Claire)`, `TeinteMelangeJardin`,
  `TeinteTerreCour`, `TeintePavesChaude/Froide` (recoloration).
- `MateriauFonduSol(nomBase, texture, teinte, alpha)` : variante
  alpha d'un sol image existant (mêmes normales/occlusion), nom
  d'asset distinct par alpha, jamais d'écrasement du matériau
  opaque partagé.

### `AgrandirVilleT1.cs`
- **Bords fondus partout** : anneau elliptique (2 anneaux alpha
  intérieur/extérieur sous le bord opaque), 8 radiales (sous-couche
  fondue +3 m), allées et cours des 9 bâtiments du 2e anneau
  (noyau opaque 0,82×, anneaux fondus 0,55/0,25 jusqu'à 1,22×).
- **Tuile répétée cassée** : tuiles variées par couche/rue/cour
  (5,9-8,9 m selon graine), teintes pavés chaude/froide en
  alternance par cour. Même dessin image, recoloration seulement.
- **Bancs replacés** : bordure extérieure de l'anneau près du
  lampadaire (avant : bord intérieur isolé dans l'expanse pavée),
  face à la rue, dos à une haie basse, petit pad mélange fondu,
  garde ≥ 8,5 m de tout bâtiment et rue sud libre. Bancs sobres
  inchangés dans leur forme.
- **Étals sortis de la chaussée et garnis** : les 3 étals étaient
  sur l'anneau même (norme elliptique ~1,0) et vides. Replacés en
  bordure extérieure monde (59,3) est, (-67,3) ouest, (18,59) nord
  (norme 1,14-1,19, ≥ 15 m des bâtiments), face à la rue, pad
  fondu, plateau de denrées image existante + caisses de denrées +
  tonneau/caisse au sol, comme les étals de place de la référence.
- **Vides remplis en bordures** (positions vérifiées sur le plan :
  dans l'enceinte, hors rues/anneau, loin des bâtiments) :
  7 arbres de bordure de plus (19 au total, conifères inclus),
  5 haies basses de plus, 3 potagers clôturés de plus (5 au total,
  clôture basse 3 côtés, ouverture sud, terre à bord fondu),
  5 clusters tonneaux/caisses/pile de bois/buisson bas.
- **Poses fautives corrigées au passage** : haie dans la taverne
  (33,5;23 → cour est 38,18), arbre sur la rue nord-est
  (43,5;37 → 49,30), 2 haies sud sur la chaussée de l'anneau
  sorties en bordure.

### `ConstruirePlaceVilleT1.cs`
- **Transition fondue autour de la place** : 3 anneaux irréguliers
  alpha 0,55/0,32/0,16 (rayons 8,0 → 18,2 m) sous les rues et
  l'image d'anneaux : les pavés s'éteignent dans la cour-jardin
  façon référence, sans végétation ajoutée, marche dégagée.
- Rues de place : sous-couche fondue +3 m, tuile propre à chaque
  rue (6,2-7,2 m). Étals/bancs/lampadaires de place inchangés
  (déjà conformes à la référence à la tournée).

## Règles respectées
- Aucun design par code : images/modèles existants seulement
  (textures sol référence, denrées, PolyHaven CC0, nature P1),
  code = pose/alignement/recoloration/alpha d'intégration.
  Aucune nouvelle texture nécessaire.
- Place presque sans végétation, chemins/place dégagés, décor en
  bordures, bancs sobres, 14 bâtiments et routes inchangés.
- Matériaux ville-only (`T1_Ville*`, `T1_Jardin*`) : aucun nom
  partagé avec les Abords réécrit.
- Périmètre strict : 4 fichiers ville T1 + ce rapport. Abords,
  transfert, plan (`PlanVilleVasteT1`), outils de pose non touchés.

## Vérification locale (pas de Play)
- Équilibres accolades/parenthèses/crochets vérifiés sur les
  4 fichiers ; signatures relues contre `OutilsPoseT1`
  (`DisqueIrregulier`, `AnneauIrregulier`,
  `AnneauElliptiqueIrregulier`, `Chemin`, `ClotureBasse`,
  `ModeleExistant`, `Boite`) et `NatureVolumetriqueP1.Poser`.
  Pas de compilateur C#/Unity dans la VM : compilation à prouver
  au prochain rebuild sur le PC de Dave.
- Positions nouvelles contrôlées par calcul sur le plan
  (norme elliptique anneau/forteresse, distances bâtiments/rues)
  et schéma plan relu : pierre sur le réseau de circulation,
  cours-jardins dans les vides, centre libre.
- Textures relues en planche : `melange_terre_herbe` = sol de
  bordure de la référence ; `herbe_bordure` dense olive, utilisée
  en zones fondues à grande tuile, pas en nappe.

## Risques / à juger en Play sur le PC de Dave
- Rendu des fondus alpha superposés (tri -29..-22) et ombres
  reçues sur transparents : vérifier l'absence de bascule d'ordre
  en marchant/tournant la caméra, surtout anneau et cours.
- Densité d'herbe : si les zones herbe lisent trop « pelouse » ou
  trop sombres, baisser l'alpha central (0,92 → 0,75) ou la teinte,
  sans revenir à la nappe pavés.
- ~90 meshes transparents de sol ajoutés (zones + fondus, faible
  poly, batching statique) : vérifier FPS RTX 3050 en ville.
- Débris de briques éparpillés vus à la tournée : hors des fichiers
  ville T1 autorisés ici, non traités.
- Verdict visuel de Dave requis avant de déclarer la ville propre ;
  transfert/rebuild par le flux habituel (ville avant passe totale).

## Fichiers modifiés
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruirePremierPlanSolT1.cs`
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/AgrandirVilleT1.cs`
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruirePlaceVilleT1.cs`
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/PaletteOliveT1.cs`
- `Docs/correction-ville-abords-20261216-ville.md` (ce rapport)
