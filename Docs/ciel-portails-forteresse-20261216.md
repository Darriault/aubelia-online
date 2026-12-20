# Ciel, cercles de zone, arches et forteresse — 2026-12-16 (local)

Demandes de Dave après son test Play : ciel pas remarqué, cercle
animé au sol type Flyff/Ragnarok à chaque changement de zone,
portes seules dans le paysage qui brisent le décor, puis : ville
entourée d'une forteresse, portes seulement aux sorties de ville,
cercle animé au sol constant partout.

Aucun accès au PC, aucun transfert, aucun Play prétendu (Unity
absent de la VM). Lot runtime auto-installé par scène, même patron
que `EauAnimeeAubelia` : les scènes déjà construites en profitent
sans rebuild, placements `Dave*` et sauvegarde intacts.

## Ce qui est préparé

- **Ciel panorama** : la texture GrandsDecors existait déjà, mais en
  caméra basse la bande d'horizon était pâle et les nuages trop
  hauts — d'où « pas remarqué ». Même image recomposée
  (alignement seulement) : nuages descendus vers l'horizon,
  horizon bleui, saturation légère, dans
  `Monde/Resources/AubeliaCiel/ciel_aubelia_panorama.png`.
  Le composant garantit à chaque scène extérieure : skybox
  panorama posé, caméras en Skybox, teinte par biome
  (braise/givre/marais/cœur), rotation lente vivante, brume
  mélangée vers l'horizon (densité validée intacte). Intérieurs,
  Mines, Crypte, accueil intacts.
- **Cercle animé constant partout** : chaque ancrage
  `PointAncrageMonde` de type Portail (T1 ville/Abords, T2
  forêt/Falaises/Crypte, T3 Mines, T4 élémentaire — hors portes
  d'intérieur déjà intégrées aux bâtiments) reçoit en permanence
  3 anneaux image `zone_disc` existante en contre-rotation
  (diamètres 4,6 / 3,25 / 1,95 m), pulsation douce, motes dorées
  qui montent, étiquette destination crème/charbon (contraste
  doux). Tri 4-7 : au-dessus du sol, bottes visibles par-dessus.
- **Arches intégrées au décor** : le linteau/panneau droit des
  portails seuls est masqué au runtime (réversible, scène
  intacte) et remplacé par une arche de voussoirs pierre calée
  sur les vrais piliers détectés, clé de voûte, chaperon mousse
  olive et ailes de mur angulées décroissantes qui relient les
  piliers au paysage, colliders réels hors chemin. Matériaux
  repris de la scène (`mur_pierre`/`planches` existants). Grotte
  Crypte et gates sans piliers : cercle seul.
- **Forteresse de ville** (scène `T1VilleAbords` seulement) :
  enceinte pierre continue en ellipse centrée fontaine
  (-4,5 ; 3), 58 × 56 m (rayon bâti mesuré ~50 m dans
  `AgrandirVilleT1` : tous les bâtiments et l'entrée des Mines NE
  restent dedans), mur 7 m enterré de 2 m, chemin de ronde,
  créneaux, tours à toit conique, colliders réels. **Une seule
  ouverture : la porte sud** sur le chemin x=0 vers les Abords
  (z ≈ -52,8), tours de garde, arche, battants bois ouverts,
  lanternes chaudes émissives sans lumière (perf RTX 3050).
  Batching statique de l'enceinte.

## Fichiers

- `Assets/Aubelia/PortComplet/Monde/CielPortailsForteresseAubelia.cs`
  (MD5 `5f8c9e52b42d08c7d1cb16fc5c96818e`)
- `Assets/Aubelia/PortComplet/Monde/Resources/AubeliaCiel/ciel_aubelia_panorama.png`
  (MD5 `d3dc4e9201d0f346fbffb643aaeb0880`)
- Archive : `transferts/aubelia-ciel-portails-forteresse-20261216.tgz`
  (MD5 `a10452003e89c9f03b82beb8972c5ccd`)
- Planche : `Captures/ciel-portails-forteresse-20261216/planche-ciel-portails-forteresse-20261216.png`

## Protocole quand Dave redonne l'ordinateur

Backup daté, transfert MD5, timestamps forcés, Assets Refresh,
compilation 0 erreur, Play : ville (ciel à l'horizon en caméra
basse, enceinte + porte sud unique, essayer de sortir ailleurs —
le mur doit bloquer), porte sud → Abords → forêt (cercle animé +
arche à chaque portail), Falaises, Crypte/Mines (cercle sans
ciel), une carte T4, captures zoom noms uniques, sauvegarde MD5
avant/après.

## Défauts et limites nommés

- Mur en segments de boîtes pierre texturée (même langage que les
  portails existants), pas un modèle sculpté ; répétition à juger
  en Play, modèle Store médiéval déjà repéré si Dave veut mieux.
- Hauteur de sol du rempart par raycast terrain, repli y=0 : les
  tronçons nord/est/ouest hors terrain ville sont à vérifier en
  Play (mur flottant/enterré possible aux lisières).
- L'enceinte peut croiser arbres/rochers des grands décors posés
  en anneau ; intersections à corriger après tournée multi-angles.
- Arche runtime : voussoirs boîtes, pas de lierre sculpté ;
  étiquette destination en TextMesh, lisibilité à valider en zoom.
- Ciel : symétrie miroir du panorama en rotation 360° déjà nommée ;
  teintes biome à juger en Play.
- Aucune compilation Unity ni Play Mode sur la VM.
