# CC0 village + montagnes/rochers — intégré localement (2026-12-16)

Préparé localement seulement : aucun Unity sur la VM, aucun accès au PC de
Dave, aucun Play prétendu. Aucun design par code : modèles et textures
d'origine des packs, le code assigne matériaux URP/colliders/LOD et place
des couches optionnelles.

## Contenu intégré

`Assets/Aubelia/AssetsExternesGratuits/CC0VillageMontagnes/` — 72 modèles
FBX sélectionnés (pas les packs entiers), 24 textures, licences par source,
`catalogue-selection.json` (usage + bounds OBJ mesurés par pièce).
Builder : `Assets/Aubelia/AssetsExternesGratuits/Editor/CreerPrefabsCC0VillageMontagnes.cs`.

| Source (tier gratuit) | Pièces | Usage Aubelia |
|---|---|---|
| Quaternius Medieval Village MegaKit — Standard, itch.io | 18 modulaires : murs plâtre/pierre (plein, fenêtre large, porte), coin bois, toits tuiles 6x8/4x6/tour, toit bois, porte, fenêtre, cheminée, wagon, clôture, escalier extérieur, plancher, balcon | silhouettes de bâtiments dédiés à assembler (bibliothèque, boulangerie…) sur grille 2 m, intérieur/extérieur |
| Quaternius Stylized Nature MegaKit — Standard, itch.io | Rock_Medium_1/2/3 + 3 pebbles | rochers d'anneau variés (texture Rocks_Diffuse, tons gris-olive mesurés, pas de lime) |
| Quaternius Fantasy Props MegaKit — Standard, itch.io | 19 : Stall_Empty, Stall_Cart_Empty, caisses fruits/légumes, Barrel_Apples, Bag, Crate_Wooden, Banner_1, Lantern_Wall, Bench, Bookcase_2, BookStand, livres, Shelf_Arch, Anvil, Workbench, Cauldron, Pot_1 | marché, bibliothèque, forge |
| Kenney Nature Kit 2.1 — kenney.nl | 18 : rock_largeA–F, rock_tallA/B/D/F/H/J, cliff_large/cornerLarge/blockSlope/cave/waterfall_rock | anneaux grands décors : pics et falaises variés, fin de la répétition du seul rock_07 |
| Kenney Castle Kit 2.0 — kenney.nl | 11 : tower-square (+roof, +mid-windows), wall, wall-corner, wall-narrow-gate, gate, metal-gate, rocks-large/small, flag-banner-long | ville forteresse (tuiles ~1 unité, échelle ×4 dans l'échantillon) |

Textures : basecolor + normales « Godot-Unity » des packs (2048), colormap
Kenney Castle. Les cartes ORM/roughness packées ne sont pas intégrées :
URP Lit ne les lit pas sans shader dédié (smoothness scalaire posée par le
builder). Kenney Nature n'a pas de texture : couleurs de matériaux
d'origine, verts lime éventuels désaturés vers gris-olive chaud par le
builder (recoloration seulement, règle pas-de-lime).

Échelles mesurées (bounds OBJ du pack) : murs Quaternius 2 × 3,125 m,
toit 6x8 ≈ 8,25 × 9,68 m, étal 1,85 × 2,63 m, Rock_Medium ≈ 3 × 2,3 m,
Kenney ≈ 1 unité (à scaler uniformément, jamais déformer).

## Licences (vérifiées à la source le 2026-12-16)

- Les 5 packs : **CC0 1.0 Universal**, texte de licence inclus dans chaque
  zip officiel et copié dans chaque dossier source (`LICENCE-*.txt`).
  Usage commercial permis, aucun crédit requis, redistribution permise.
- Quaternius MegaKits : tier **Standard gratuit** seulement (itch.io,
  « name your own price » à 0 $ ; Pro/Source payants non téléchargés).
  Pages quaternius.com et fiches itch.io annoncent CC0 pour ces packs.
  Note : quaternius.com/license.html affiche désormais une « Quaternius
  Asset License » générique ; pour ces packs précis, la fiche, la page du
  pack et le `License_Standard.txt` du zip disent CC0 — c'est ce texte qui
  est conservé ici.
- Kenney : CC0 (page du kit + `License.txt` du zip), téléchargés via le
  lien signé officiel kenney.nl (« Continue without donating »).
- MD5 des zips sources téléchargés : nature MegaKit
  `a49a8b80d12f72b2d7f3082fba566c8d`, village MegaKit
  `0b0cd23b4a25998ca427dd92b710caf1`, props MegaKit
  `3e16e219e30be2e1ff82a21854776d96`, Kenney Nature
  `76777290568bf80e1ba928a23c73a441`, Kenney Castle
  `157868e81a1748e2604cef4c861a8d6e`.

## Non téléchargé : Quaternius Medieval Village Pack (Drive)

Dossier public `18T92VcNldHG0ugWo1u0hSJGDLua-n7o5` listé au complet
(10 bâtiments : Bell_Tower, Blacksmith, House_1–4, Inn, Mill, Sawmill,
Stable ; 33 props dont MarketStand_1/2, Cart, Well, Gazebo, Rock_1–3 ;
formats FBX/OBJ/Blend + License.txt + Preview.jpg). Page
quaternius.com/packs/medievalvillage.html : CC0, 44 modèles.
**Tous les téléchargements testés le 2026-12-16 renvoient
« Google Drive - Quota exceeded »** (`uc?export=download&id=`,
`drive.usercontent.google.com/download`, avec/sans `confirm=t`, FBX, OBJ
et License.txt) : quota du fichier partagé, réessayer plus tard
(Drive annonce jusqu'à 24 h). IDs de la sélection visée pour reprise
rapide : License `1LR9tv4lpj1lS5ndYkWMWxZLHaAKjCNDk`, Inn FBX
`1xvTGMIJ8tRqbuuZo5igMoUt0egER_4GI`, Blacksmith
`1jJXgJ1reaMrLWMXbO7pKp0I_bpWRiUHI`, House_1
`1CznBFGM58ugGFg5b4u8N4ZSyfzjevXkb`, Mill
`1FYWy4FdEZPZRYqaNX_FjsGrfOEGlqFvm`, MarketStand_1
`1GfRE2FlFQ0O-Dzt2NgSkr2JCHsnPE-XL`, Well
`1wcU--H52kBdnbIJFxX6Eoqd1HW2rwHHE`, Rock_1
`1bX0GoJsTrl1DirkFpnjsajk2LvqJ-amy` (liste complète re-dérivable via
`https://drive.google.com/embeddedfolderview?id=<dossier>#list`).
Ces bâtiments complets (auberge, forge, moulin…) restent le morceau
manquant pour des silhouettes dédiées prêtes à poser ; en attendant, le
Village MegaKit modulaire + les props couvrent marché/bibliothèque/forge.

## Builder et branchement optionnel

Menu **Aubelia > Assets gratuits > CC0 village+montagnes** :

1. **Créer prefabs (URP, colliders, LOD)** — 72 prefabs dans
   `CC0VillageMontagnes/Prefabs/`, matériaux URP Lit partagés dans
   `Materiaux/` (jeu de textures choisi par le nom de matériau FBX
   d'origine), MeshCollider statique forme réelle (boîte pour petits
   props/bibliothèque), LODGroup 1 niveau + cull à 0,8 % d'écran,
   flags statiques rochers/modulaire/forteresse. Aucune scène touchée.
2. **Poser anneau rochers variés (scène courante)** — couche additive
   séparée « CC0 - anneau rochers varies (optionnel) », 30 rochers
   alternant 13 modèles (Quaternius/Kenney/castle rocks) autour des
   bornes de la scène, hauteur 9–15 m au nord, 4,5–7 m au sud (caméra
   basse), enfoncés de 12 %, exclusions 20 m autour de tout `Dave*` et
   16 m autour de Fontaine/Place. Ne modifie ni ne remplace
   `ConstruireGrandsDecors` (rock_07) : à comparer, garder ou retirer.
3. **Poser échantillon village/marché (hors place)** — cour d'essai à
   l'est des bornes de la scène (jamais dans la place), pièces
   village/marché/bibliothèque/forge/forteresse espacées de 8 m pour
   verdict zoom de Dave avant tout usage en ville. Kenney Castle ×4.
4. **Retirer les couches optionnelles** — supprime seulement les deux
   racines CC0, refuse si un placement `Dave*` s'y trouve.

Aucun menu ne sauvegarde la scène (Ctrl+S à Dave), aucun builder existant
n'est modifié, aucun placement Dave* n'est déplacé.

## Limites honnêtes

- Style **low-poly stylisé** : contraire à la règle réalisme final
  d'Aubelia (voir `Docs/assets-gratuits-licences-20261215.md`). À traiter
  comme silhouettes/placeholders de qualité et variété de rochers
  d'arrière-plan, pas comme art final de ville, tant que Dave n'a pas
  jugé en Play contre ses références (Corepunk/Ragnarok).
- Tier Standard = sous-ensembles (Nature 68/116 modèles ; les gros
  rochers/montagnes du Pro ne sont pas là) : l'anneau obtient sa hauteur
  par échelle uniforme des Rock_Medium/Kenney, pas par des meshes de
  montagne dédiés.
- Pas d'Unity sur la VM : import FBX, assignation des matériaux par nom,
  échelle/orientation réelles, colliders et LOD **non prouvés en moteur**.
  Le builder journalise les modèles manquants ; vérifier la console.
- L'anneau optionnel pose au niveau `solY` estimé des bornes de scène :
  ancrage à vérifier en Play (terrain non plat = rochers flottants ou
  enterrés), trouées devant les portails à rouvrir à la main si besoin.
- Bench (Fantasy Props) : vérifier au zoom qu'il reste sobre (règle
  bancs de Dave) avant usage place/ville.

## Protocole PC (Dave / agent sur le PC)

1. Extraire l'archive de transfert à la racine du projet Unity
   (écrase seulement les fichiers listés au manifeste MD5 ; sauvegarde
   et placements Dave* intacts, aucun fichier de scène dans l'archive).
2. Ouvrir Unity, laisser importer, vérifier la console (aucune erreur
   de compilation du builder, textures 2048).
3. Menu 1 (créer prefabs) → console « Prefabs crees : 72/72 ».
4. Ouvrir une scène de carte extérieure, menu 3 (échantillon) →
   captures zoom multi-angles comparées aux références, verdict Dave
   pièce par pièce (surtout banc, étal, toit tuiles, tour castle ×4).
5. Menu 2 (anneau) sur une copie/une carte test → Play caméra basse :
   ancrage, sud dégagé, portails libres, place intacte, perf RTX 3050.
   Garder, ajuster ou menu 4 pour retirer ; Ctrl+S seulement si validé.
6. Réessayer le Drive Medieval Village Pack plus tard (quota) pour les
   bâtiments complets Inn/Blacksmith/Mill/House_1–4.
