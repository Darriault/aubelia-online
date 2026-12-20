# Licences monstres sculptés 3D (vérifié 2026-12-16)

## Importé localement
- **Quaternius — Animated Monster Pack** (Slime, Bat, Skeleton, Dragon,
  FBX animés idle/marche-ou-vol/attaque/mort) : **CC0 1.0 Universal**.
  Licence dans l'archive : `Modeles/License-Quaternius-AnimatedMonsters.txt`.
  Source : https://opengameart.org/content/lowpoly-animated-monsters
  (page : auteur quaternius, « License(s): CC0 », FBX annoncés).
  MD5 : Slime `00eacf05acb6bc12b715a3639ac2f963`,
  Bat `e8b3a30a2c0ba5962881363624f58567`,
  Skeleton `432871bce7d6719816a40323b00784ba`,
  Dragon `437bdd533bbf419ad4aea6731509605c`.
  Clips vérifiés dans les FBX : Slime_Idle/Walk/Attack/Death,
  Bat_Flying/Attack/Hit/Death, Skeleton_Idle/Running/Attack/Death,
  Dragon_Flying/Attack/Hit/Death.
- **KayKit — Character Pack: Skeletons 1.0** (Skeleton_Minion/Warrior/
  Rogue/Mage, GLB) : **CC0 1.0**, `LICENSE.txt` vérifié dans l'archive
  officielle GitHub KayKit-Game-Assets. En cache seulement
  (`Tools/cache-monstres3d/kaykit-skeletons/`, hors Assets) car le projet
  n'a pas d'importateur glTF (`Packages/manifest.json` sans glTFast) :
  conversion GLB→FBX (Blender) ou ajout glTFast à décider avant import.
  Page : https://kaylousberg.itch.io/kaykit-skeletons (gratuit CC0,
  tiers EXTRA payant non utilisé).

- **Quaternius — Ultimate Monsters** (Orc, Bunny, Yeti, Demon, Frog,
  Fish, Mushnub, Mushnub_Evolved, GreenBlob) + **Ultimate Animated
  Animals** (Wolf) + **Easy Enemy** (Spider, Rat) : **CC0 1.0** sur
  les pages packs quaternius.com et sur chaque page modèle Poly
  Pizza. Dossiers Drive publics vérifiés (listes Big/Blob/Flying,
  FBX) mais téléchargement Drive en « Quota exceeded » depuis la VM
  le 2026-12-16 (tous endpoints, 429) : modèles pris en GLB sur les
  uploads officiels Quaternius Poly Pizza, convertis FBX Blender
  4.2.8 (format seulement, mesh parasite Icosphere retiré, clips
  renommés sans préfixe armature). Licences :
  `Modeles/License-Quaternius-UltimateMonsters.txt`,
  `License-Quaternius-UltimateAnimatedAnimals.txt`,
  `License-Quaternius-EasyEnemy.txt`. Pas d'atlas texture : couleurs
  par matériaux nommés. Détail, MD5 et protocole :
  `Docs/monstres-ultimate-20261216.md`.

## Candidats vérifiés, non importés (licence à re-vérifier dans le zip)
- Attention : les packs Quaternius récents (Bestiary, Fantasy Races)
  sont sous **QAL** (gratuit commercial, redistribution des assets
  interdite), pas CC0 — ne pas les mélanger sans le noter ici.
  Référence : https://quaternius.com/license.html

## Règle de style
Ces modèles CC0 sont la même famille sculptée que les personnages
(Quaternius/KayKit déjà validés par Dave) mais restent des bases à
recolorer/adapter aux références Aubelia (palette, proportions
adultes, comparaison côte à côte) avant livraison. Dragon et
squelette = proxys d'échelle/animation, jamais boss finaux livrés
tels quels. Aucun design par code : recoloration de matériaux et
échelle uniforme seulement dans ce lot.
