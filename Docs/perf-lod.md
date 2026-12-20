# PERF/LOD — LODGroup, fusion, instancing (2026-12-15, local)

Suite du constat T5 (`Docs/port-complet-20261215/t5-parite-perf-durcissement.md` :
**aucun LODGroup, instancing limité, ~550 draw calls nature en forêt T2
pour un budget de 400**). Appliqué localement, **aucun transfert PC,
Unity absent de la VM : aucun Play Mode, aucune compilation, aucun fps
prétendus** — validation statique + estimations, verdict moteur sur le
PC de Dave (RTX 3050, 1080p, préréglage Moyen = 60 fps visés).
Design non dégradé : LOD0 = art P1 intact, placements/colliders/
hauteurs des builders inchangés, aucune texture baissée, sols HQ 2K
pleins en Moyen.

## Nature P1 — LODGroup + instancing (`NatureVolumetriqueP1.Poser`)

Tous les builders ville/forêt passent par `Poser` (16 appels : Corepunk
nature, T1 Abords/place, T2 forêt/Falaises) : le LOD s'applique partout
sans toucher un placement. Structure : racine (position/yaw/échelle/
collider) > pivot vent > rendus LOD0/1/2, `LODGroup` sur la racine.
Le pivot vent corrige au passage un bug existant : `VentNature.Update`
réécrivait `localRotation` de la racine et écrasait le yaw de pose en
Play — les arbres garderont maintenant leur orientation semée.

| Niveau | Contenu | Bascule (FOV 43° caméra basse) |
|---|---|---|
| LOD0 | art P1 intact : toutes grappes, tronc 3 plans, 4 sous-meshes teintés, ombre portée | arbre 9 m : < ~33 m ; buisson 1,1 m : < ~17 m |
| LOD1 | 1 grappe/2 élargie ×1,15, tronc 2 plans, 4 sous-meshes (teintes gardées), ombre portée | arbre ~33–95 m ; buisson ~17–46 m |
| LOD2 | 1 grappe/3 élargie ×1,30, tronc 1 plan, **fusion 2 sous-meshes** (feuillage teinte moyenne + tronc), ombre portée coupée | arbre > ~95 m (au-delà des ombres Moyen 70 m : aucune perte visible) ; buisson > ~46 m |
| Cull | — | arbre ~570 m (jamais dans une zone : silhouette d'horizon tenue, pas de trou) ; buisson ~115 m |

Haie : 2 LOD seulement (le pas /3 créerait des trous sur la longueur).
La cime (grappe la plus haute) est toujours gardée ; les layouts sont
ordonnés en anneaux/étages, le pas régulier garde chaque étage
(vérifié par le validateur sur `layouts_nature_p1.json`) :
chêne 23→13→9 grappes, conifère 32→17→12, parasol 21→11→8,
peuplier 16→8→7, buisson 14→8→6, haie 13→8 (2 LOD).
Seuils en fraction d'écran : le `lodBias` des préréglages T5 module
(Faible 0,7 = LOD plus tôt, Élevé 1,4 = plus loin). Pas de crossfade
(dither sur alpha-clip = bruit) ; silhouette élargie = pop minimal,
à juger en Play caméra basse.

**Instancing** : `enableInstancing = true` sur tous les matériaux
nature P1 (dont automne, LOD2, CC0) et palettes T1/T2. Même variante
de mesh + même matériau = batches instanciés. Estimation forêt T2 :
avant ~550 draw calls nature (95 arbres + buissons × 4 sous-meshes) ;
après, plafond théorique ~48 groupes instanciés LOD0 (4 espèces ×
3 variantes × 4 sous-meshes), tous niveaux confondus ~120 — sous le
budget forêt 400 avec le reste de la scène. **Honnêteté URP** : si le
SRP Batcher est actif dans l'asset URP du PC, il prend le relais sur
l'instancing (draw calls comptés pareil, coût CPU par draw faible) ;
dans les deux cas le gain CPU est réel, le LOD réduit en plus
l'overdraw alpha-clip et le shadow pass, qui sont les vrais coûts du
feuillage (les triangles nature sont négligeables : ~50/arbre).
Fougères CC0 et cailloux < 0,6 m : ombre portée coupée (shadow pass
pour une ombre quasi invisible sous canopée), ombres reçues gardées.

## Ville/forêt — fusion statique (static batching)

Nouvel outil partagé `Monde/PerfLod/Editor/OptimisationPerfLod.cs`
(menus *Aubelia > Perf LOD*) : `MarquerFusionStatique` pose
`BatchingStatic` seulement — fusion au build/Play, pièces toujours
éditables/déplaçables dans l'éditeur (placements de Dave respectés,
aucun mesh fusionné destructeur), pas d'occlusion/GI imposés.

Branché dans les builders (régénération par leurs menus habituels) :

- **Bâtiments Corepunk** (`ConstruireBatimentsCorepunk.Piece`) : murs/
  toits/porches/fenêtres fixes, ~9 matériaux partagés → batches par
  matériau au lieu d'un draw call par pièce.
- **OutilsPoseT1** `Boite`/`Cylindre`/sols/images croisées/modèles
  FBX : couvre place T1, Abords, forêt/Falaises/Crypte T2, et par
  héritage Mines T3 + monde élémentaire T4 (66 appels).
- **Exclusions mobiles** (`statique: false`) : volant de vanne T2
  (tourne en jeu, la fusion le figerait), battant de porte, plateforme
  d'ascenseur, manche de levier, couvercle de coffre T3.
- Menu *Appliquer fusion+instancing à la sélection* pour le décor
  déjà posé à la main, avec garde-fous (ignore Rigidbody/Animator/
  VentNature/LODGroup), annulable Ctrl+Z.
- Menu *Auditer la scène ouverte* : rendus, sous-meshes bruts,
  estimation draw calls après batching (pire cas LOD0, hors
  ombres/UI/particules), triangles, LODGroup, fusion, VentNature,
  rappel budgets ville 350 / forêt 400 / élémentaire 420.

## Budgets RTX 3050 (rappel T5, inchangés)

60 fps 1080p Moyen : ville 350, forêt/Falaises/Crypte 400, Mines 300,
carte élémentaire 420 (village 320), intérieur 200 draw calls ;
textures résidentes ≤ 700 Mo, 2K max, ombres 70 m Moyen.
Ce chantier attaque le poste n°1 (feuillage + pièces répétées) ;
les plafonds restent **à mesurer** au Profiler/Frame Debugger en Play
aux points chauds (place/fontaine, forêt, boss Mines, village
élémentaire), captures F9 aux mêmes points, avant/après.

## ProjectSettings — préparation, sans écraser le PC

Côté VM, `ProjectSettings/` ne contient que `ProjectVersion.txt`
(placeholder 6000.0.23f1) : **aucun fichier ProjectSettings créé ou
modifié ici** — les vrais réglages vivent sur le PC de Dave et ne
doivent jamais être écrasés par un transfert. Préparation = checklist
ci-dessous + menu *Aubelia > Perf LOD > Vérifier ProjectSettings
(lecture seule)* qui compare le projet ouvert aux cibles sans rien
écrire (produit, résolution, niveaux qualité, ombres, LOD bias,
mipmap, VSync, asset URP par réflexion, scènes BuildSettings).

Checklist à appliquer **sur le PC, dans Unity** (une fois, puis figé) :

- [ ] Player : nom *Aubelia Online*, icône, 1920×1080 fenêtre plein
  écran, Input System seul, sauvegarde/réglages séparés.
- [ ] Quality : 4 niveaux Faible/Moyen/Élevé/Ultra alignés sur
  `PrereglagesGraphiquesT5`, **défaut Moyen** (ombres 70 m, LOD bias
  1,0, textures pleines, MSAA 2×, plafond 60, VSync on).
- [ ] URP asset par niveau : render scale 0,85/1,0/1,0/1,15, MSAA
  0/2/4/4, ombres 45/70/100/140 m (cascades 2–4), **SRP Batcher ON**,
  HDR off sauf besoin prouvé, une seule directionnelle avec ombres.
- [ ] Static batching + GPU instancing activés (Player > Other
  Settings, défaut Unity) ; occlusion culling à baker seulement
  intérieurs/Mines quand ces scènes existeront.
- [ ] BuildSettings : accueil en premier + 27 scènes générées par
  builders, Windows x86_64, Mono d'abord.
- [ ] Import : laisser Unity créer les `.meta` manquants, figer les
  GUID, 0 erreur console, validateurs éditeur verts.

## Validation statique (2026-12-15)

- `python3 Tools/perf-lod/valider_perf_lod.py` : câblage LOD/
  instancing/fusion, simulation grappes par niveau sur layouts réels,
  distances de bascule, exclusions mobiles, ProjectSettings intact,
  syntaxe C# tree-sitter si disponible.
- `python3 Tools/t5/valider_t5_monde_perf.py` et
  `Tools/port-complet/valider_port_complet.py` : registres T5 mis à
  jour (conseils LOD/instancing marqués faits), 0 erreur attendue.
- Aucune compilation Unity, aucun Play, aucun transfert.

## Défauts et limites nommés

1. Estimations, pas mesures : sans Play sur le PC, aucun fps/draw
   call réel connu ; le pop LOD et l'ombre alpha-clip restent à juger
   en capture F9 caméra basse (place, forêt, Abords).
2. SRP Batcher vs instancing : le gain exact dépend de l'asset URP du
   PC (absent de la VM) ; les deux chemins sont préparés.
3. Rochers/tonneaux/maisons lointaines sans LOD dédié (instancing/
   fusion seulement) ; herbe Corepunk instanciée mais sans cull
   distance (420 touffes = 3 batches, coût = overdraw).
4. `VentNature.Update` par pose (~125 en forêt) non throttlé : coût
   estimé faible, à confirmer au Profiler avant de toucher au vent.
5. Occlusion culling non bakée (intérieurs/Mines à venir) ; scènes
   existantes sur le PC à régénérer par les menus builders pour
   hériter LOD/fusion — les placements manuels de Dave ne sont pas
   régénérés, utiliser le menu sélection si besoin.
