# ART P1 Nature — masses peintes volumétriques olive (2026-12-15, local)

Défaut P1 visé (`Docs/port-complet-20261215/JEU-COMPLET-T1-T5.md` § Défauts,
`t1-monde.md`, `t2-monde.md`, `cible-visuelle-verrouillee.md` §3/§Écarts 2) :
arbres/buissons en **images croisées** (silhouette plate en diagonale) et
**bulles lime** procédurales du builder nature Corepunk. Cible : Corepunk
exactement (conifères en étages, feuillus en masses irrégulières, tronc et
racines visibles, ombre de contact, verts olive désaturés, centre dégagé).
Aucun transfert, Unity absent de la VM : **aucun Play Mode prétendu**,
verdict moteur sur le PC de Dave.

Planche cible / avant / prévu (prévisualisation hors moteur étiquetée,
relue en zoom) :
`Captures/art-p1-nature-20261215/planche-art-p1-nature-cible-prevu-20261215.png`

## Solution retenue (aucun design par code)

**Masses peintes en volume** : grappes **découpées** dans les images
réalistes existantes du projet (`Assets/Aubelia/TexturesRealistes/
arbre_chene.png`, `arbre_parasol.png`, `arbre_peuplier.png`,
`buisson_fleurs.png`), **recolorées olive**, disposées en anneaux/étages
3D autour du tronc image (3 plans à 60°, racines peintes). Le code ne fait
que découper / recolorer / ancrer / intégrer (règle Dave).

- `Assets/Aubelia/PortComplet/Monde/NatureP1/generer_atlas.py` →
  `Textures/atlas_nature_p1.png` (2048×2560, 17 tuiles : 5 grappes chêne,
  3 parasol, 3 peuplier, 3 buisson, 3 troncs) + `atlas_nature_p1.json`.
  Recoloration : teinte tirée vers olive H 0,23 à 45 %, saturation verts
  ×0,78 (source déjà olive réaliste ; le ×0,52 de T1 visait l'herbe lime),
  valeur ×0,97 plafonnée 0,72, fleurs adoucies ×0,58 (rose poudre).
  **Mesuré : saturation moyenne des verts opaques de l'atlas = 0,452**,
  dans la bande cible verrouillée 0,43–0,55. Bords de découpe fondus en
  ellipse ondulée (pas de rectangle visible).
- `generer_layouts.py` → `Textures/layouts_nature_p1.json` : ancrage des
  grappes, hauteur normalisée 1. Chêne 23 grappes (noyau ombre + anneaux
  milieu/lumière), parasol 21, peuplier 16 (colonne), **conifère 32**
  (5 étages de galettes d'aiguilles retombantes, pitch +10…+26°, cime),
  buisson 14, haie 13. Nuances ombre/milieu/lumière par sous-mesh.
- `Editor/NatureVolumetriqueP1.cs` : mesh combiné par variante
  (3 variantes/espèce, jitter déterministe, assets sauvés sous
  `NatureP1/Meshes/` au premier build), 4 sous-meshes
  (ombre/milieu/lumière/tronc) sur atlas unique = **4 draw calls/arbre**,
  matériaux URP Lit alpha-clip 0,38 double face, normales tirées vers le
  haut (lumière de canopée douce, jamais de grappe noire de profil),
  ombres portées/reçues, `VentNature` existant (amplitude 0,35° arbres),
  collider capsule tronc (rayon en mètres, comme avant), variante automne
  (teinte orangée, accent Corepunk). Menu :
  *Aubelia > Nature P1 > Régénérer variantes*.

## CC0 téléchargé (licences vérifiées)

Poly Haven, **CC0 1.0** (https://polyhaven.com/license, vérifiée le
2026-12-15 : usage commercial libre, aucun crédit requis). Téléchargés via
l'API publique, **MD5 vérifiés contre l'API** (manifeste
`NatureP1/PolyHavenCC0/manifest-telechargement.json`) :

| Asset | Fichiers | Usage |
|---|---|---|
| `fern_02` | FBX 2K (219 Ko) + diffuse/alpha 2K fusionnés | Fougères sous-bois Corepunk (remplace les lames par code) |
| `shrub_04` | FBX 2K (833 Ko) + diffuse/alpha 2K fusionnés | Arbuste CC0 disponible via `PoserModeleCC0` (accent/haie), pas encore semé |

Rejetés honnêtement : les arbres scannés Poly Haven (`jacaranda_tree`
FBX 129 Mo / 312 k polys, `island_tree_02` 1,76 M, `fir_sapling` 433 k,
`pine_tree_01` 17 M) sont inutilisables en forêt semée sur RTX 3050 ;
`shrub_02/03` épars/lime à la vignette. Les packs nature gratuits Asset
Store/Kenney/Quaternius sont low-poly stylisés = contraires au réalisme
final (voir `Docs/assets-gratuits-licences-20261215.md`), non utilisés.

## Branchement builders (positions/hauteurs/colliders inchangés)

| Builder | Avant | Après |
|---|---|---|
| `Corepunk3D/Editor/ConstruireNatureCorepunk.cs` | arbres/buissons/haies blobs icosphériques + texture feuilles générée par code, fougères lames | conifères étagés + chêne/peuplier/automne volumétriques, buissons/haies volumétriques, fougères CC0 `fern_02` ; génération blobs **supprimée** (−202 lignes) |
| `T1/Editor/ConstruireAbordsT1.cs` | 52 arbres + 3 repères + 30 buissons images croisées | mêmes poses, espèces volumétriques |
| `T1/Editor/ConstruirePlaceVilleT1.cs` | remplacement bulles → image croisée | remplacement → buisson volumétrique (anciennes scènes ; les nouveaux buissons Corepunk portent un nom distinct et ne sont plus remplacés) |
| `T2/Editor/ConstruireForetT2.cs` | 95 arbres (dont pin peint croisé) + buissons croisés | chêne/conifère/peuplier/parasol volumétriques ; souches champignons gardées en image croisée (nommé) |
| `T2/Editor/ConstruireFalaisesT2.cs` | 78 pins/feuillus + 30 buissons croisés | conifères étagés/chêne + buissons volumétriques |

Aucune scène touchée, aucun placement de Dave modifié : seuls les
builders changent, les scènes se régénèrent par leurs menus habituels
(T1, T2, Corepunk 3D). `ImageCroisee` ne sert plus qu'aux souches
(T2 forêt/crypte) et aux lots T3/T4 hors périmètre P1.

## Validation statique (2026-12-15)

- Syntaxe C# tree-sitter : les 6 fichiers créés/modifiés = **0 erreur**.
- `python3 Tools/port-complet/valider_port_complet.py` : **OK, 0 erreur**,
  2 avertissements préexistants (AubeliaPalette ambigu ; assets sans
  `.meta`, créés par Unity au premier import).
- Atlas régénéré par script, saturation verts mesurée 0,452 (bande cible).
- Prévisualisation hors moteur des layouts réels à 0/45/90° relue en zoom :
  masse pleine sous tous les angles, tronc/racines lisibles, conifère en
  étages, plus aucune bulle ni silhouette plate diagonale. Étiquetée
  prévisualisation, pas un rendu moteur.
- MD5 des 6 fichiers CC0 = MD5 API Poly Haven.

## Défauts restants / honnêteté

- Pas des modèles 3D sculptés : grappes peintes en volume. De très près
  (caméra basse collée à un arbre), une grappe reste une carte alpha ;
  à distance de jeu MMORPG (personnage ~10 % d'écran) la masse tient.
- Ombre alpha-clip : dépend du réglage URP shadow caster alpha test du
  projet ; à vérifier en Play (ombre de canopée trouée attendue, pas un
  disque plein).
- 4 draw calls/arbre : forêt T2 ~95 arbres + buissons ≈ 550 draw calls
  nature. Si le Play rame sur RTX 3050, étape suivante = fusion par
  cellule de grille ou LOD (non fait ici, à mesurer d'abord).
- Fougère CC0 = jeu de 3 plantes par FBX, échelle/orientation à juger en
  capture ; `shrub_04` non semé tant que son rendu n'est pas jugé.
- Touffes d'herbe Corepunk encore en lames + texture lame générée
  (hors défaut P1 arbres/buissons, nommé).
- Verdict demandé à Dave : Play caméra basse, F9 place (arbre + haie +
  buisson dans le cadre) et F9 forêt/Abords, comparés à la planche et à
  la grille `cible-visuelle-verrouillee.md` §3.
