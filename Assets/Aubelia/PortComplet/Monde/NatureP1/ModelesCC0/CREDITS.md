# Modeles CC0 — echantillon arbres 3D (2026-12-15)

Integre le 2026-12-15 au soir dans NatureVolumetriqueP1.Poser (builder
partage toutes cartes, verdict Play Dave : masses peintes etranges /
pas assez 3D) + PoserDecor T4 (P0-1 audit tournee nuit). Masses
peintes = repli si modele/texture absent. Verdict visuel en Play sur
le PC de Dave en attente (aucun transfert, Unity absent de la VM).
Textures feuilles olive derivees dans TexturesAubelia/ (script
../generer_feuilles_olive.py, originaux intacts) : les natives
lime/rouge saturees ne se desaturent pas par teinte materiau.

## Sources retenues

- **Quaternius — Stylized Nature MegaKit (Standard gratuit, 68/116 modeles)**
  https://quaternius.itch.io/stylized-nature-megakit
  Licence CC0 1.0 Universal (voir `Quaternius-MegaKit/LICENSE_Standard.txt`,
  fichier inclus dans le zip officiel). Modeles pris dans le dossier
  `FBX (Unity)` du zip : CommonTree_1, CommonTree_3, TwistedTree_1,
  Pine_1, Bush_Common + textures referencees.
  Credit non requis, appreciation : Models by Quaternius.
- **Quaternius — Textured LowPoly Trees / Textured Tree Pack (45 modeles)**
  https://quaternius.itch.io/textured-lowpoly-trees
  Licence CC0 1.0 Universal (voir `Quaternius-TexturedTrees/LICENSE.txt`).
  Modele pris : Birch_1 (bouleau, absent du MegaKit gratuit) + textures.

Telechargement : flux gratuit officiel itch.io (« No thanks, just take me
to the downloads »), sans compte, le 2026-12-15. Zips complets non
conserves dans le projet (MegaKit Standard 99 Mo, Textured Trees 11 Mo) ;
seul l'echantillon ci-dessus est copie ici. SHA-256 des zips et des
fichiers : voir `manifeste.json`.

## Sources evaluees, non retenues

- **KayKit — Forest Nature Pack** (Kay Lousberg)
  https://kaylousberg.itch.io/kaykit-forest — CC0, tier gratuit 100+
  modeles, FBX/glTF/OBJ, atlas gradient unique 1024, zip gratuit 6,1 Mo.
  Perf excellente (arbres ~300-1000 tris) mais style blob/jouet lisse,
  couleurs bonbon : trop loin de la cible Corepunk/Ragnarok. Repli perf
  seulement, pas la source principale.
- **Kenney — Nature Kit** https://kenney.nl/assets/nature-kit — CC0,
  330 modeles, FBX/GLB/OBJ. Style plat miniature (arbres ~1,3 m natif,
  ~166 tris mediane selon mesures tierces), trop jouet pour Aubelia.
  Non telecharge.

## Notes d'integration (faites le 2026-12-15, voir NatureVolumetriqueP1.cs)

- Feuillage MegaKit : alpha-cutout double face (alphaCutoff 0,2 dans le
  glTF), 2 materiaux par arbre (ecorce + feuilles). Vertex colors
  surtout blanches, AO sombre a la base du tronc : un materiau URP qui
  ignore les vertex colors reste correct, l'AO de base est un bonus.
- Couleurs natives trop lime/rouge pour la palette Aubelia :
  Leaves_NormalTree_C moyenne opaque ~RGB(88,124,0),
  Leaves_TwistedTree_C ~RGB(169,23,23) (automne). Prevoir teinte olive
  materiau ou echange de texture de feuilles (fonction prevue par le
  pack) ; ne pas poser tel quel sur la place.
- Bush_Common reference Leaves_TwistedTree_C (rouge) par defaut :
  rebrancher son materiau feuilles sur Leaves_NormalTree_C pour un
  buisson vert, ou l'assumer en accent automnal.
- Textures ecorce 2048 (3,9 a 5,7 Mo piece) : plafonner l'import Unity
  a 1024 (512 pour les normales si la perf l'exige).
- Pivots : base du tronc ~y=-0,24 m (MegaKit), 0,0 m (Birch_1) ;
  centrer sur le tronc, pas sur le centre de la canopee (TwistedTree
  surtout, canopee decalee).
- Tris eleves (voir manifeste) : LODGroup obligatoire, instancing par
  variante, ombres coupees au loin, comme le chantier PERF/LOD actuel.
