# Monstres Ultimate/Animals/Easy Enemy CC0 — intégration (2026-12-16)

Local seulement, **rien transféré** (parent décide). Montage de contrôle
(rendus Blender des FBX convertis, pose Idle) :
`Docs/monstres-ultimate-20261216-montage.png`.

## Provenance (écart vs plan Drive, assumé et documenté)
Les dossiers Drive publics des 3 packs ont été listés (Ultimate
Monsters `18m4KpzpEzhC9wl7jzr6dUc0N8Jozr79C` : Big/Blob/Flying > FBX,
Atlas_Monsters.png, License.txt ; Animals
`1uJ3N5HfB7jKTseJUNQr3N4YaN0UuEtHk` ; Easy Enemy
`1VbJIslXPWK-1KybQN6yezZrfJcw608qe`, liens depuis les pages
quaternius.com), mais **tout téléchargement Drive répond « Quota
exceeded »** depuis la VM (uc, usercontent, docs, confirm=t ; 429 sur
la page view). Repli : mêmes modèles en GLB sur les **uploads
officiels Quaternius de Poly Pizza** (CC0 1.0 affiché par modèle ;
bundles Ultimate Monsters `5oyGWAmOB6`, Animated Animal Pack
`ILAPXeUYiS`, Animated Enemies `a53OJwHrhh`), convertis en FBX avec
Blender 4.2.8 headless (`Tools/cache-monstres3d/convertir-glb-fbx.py`,
GLB sources en cache `Tools/cache-monstres3d/poly-glb/`).
Conversion de format seulement, aucun design : actions renommées sans
préfixe armature (`CharacterArmature|Idle` → `Idle`, take FBX
`CharacterArmature|Idle`), mesh parasite « Icosphere » sans matériau
ni skin retiré (gonflait les bounds donc l'échelle), empties `*_end`
retirés. **Pas d'atlas** : ces modèles sont en couleurs par matériaux
nommés (aucune image dans les GLB) ; l'`Atlas_Monsters.png` du Drive
n'a pas pu être récupéré et n'est pas requis par ces FBX. Quand le
quota Drive le permettra, les FBX d'origine peuvent remplacer ceux-ci
(mêmes clips attendus, à re-vérifier par strings).

## Familles branchées (prefab à construire, sinon repli sprite)
| Famille | Modèle | Clips builder |
|---|---|---|
| `gobelin`, `gobelin_ramasseur` | Orc (Big) | Idle/Walk/Punch/Death |
| `lapin_des_pres` | Bunny (Big) | Idle/Walk/Punch/Death |
| `geant_broyeur` | Yeti (Big) | Idle/Walk/Punch/Death |
| `loup_berges` | Wolf (Animals) | Idle/Walk/Attack/Death |
| `araignee_canopees`, `araignee_mere` | Spider (Easy Enemy) | Spider_Idle/Walk/Attack/Death |
| `rat_galeries`, `rat` | Rat (Easy Enemy) | Rat_Idle/Walk/Attack/Death |

Réserves non branchées au spawn (prefabs de test seulement, manifeste) :
`demon` (Demon), `grenouille` (Frog), `poisson` (Fish), `mushnub`,
`mushnub_evolue`, `blob_vert` (GreenBlob, attaque `Bite_Front`).

## Changements code (3 fichiers, réversibles)
1. `MonstresSculptesBuilder.cs` : 15 entrées ajoutées (22 au total).
2. `PresentationMonstreSculpte.cs` : whitelist +9 familles ;
   `ValiderPrefab` accepte `Punch`/`Bite` comme clip d'attaque
   (sinon tous les Big/Blob seraient rejetés en repli sprite).
3. `manifeste-monstres3d.json` : 7 familles `candidat_cc0` →
   `a_construire` avec modèle/clips réels, 6 réserves ajoutées.
Aucune scène, définition, stat, IA ni sauvegarde touchées. Retirer une
famille de la whitelist = retour sprite intégral.

## Validation faite (pas de Unity sur la VM)
- 12 FBX : en-tête `Kaydara FBX Binary`, tailles 284 Ko–3,9 Mo
  (bake de toutes les actions, d'où le poids des Big/Wolf),
  clips du builder présents par strings dans chaque FBX, MD5 dans
  `Docs/monstres-ultimate-20261216-manifeste-md5.txt`.
- Réimport Blender de chaque FBX + rendu Cycles pose Idle : modèles
  intacts, couleurs présentes, pieds au sol (montage ci-dessus).
- Équilibre accolades/parenthèses des 2 `.cs`, JSON manifeste valide.
- **Compilation C# et import Unity non prouvés** : à confirmer sur PC.

## Limites / risques à juger en Play (verdict Dave)
1. **Style cute/chibi** (gros yeux, lapin bipède à carotte, orc vert
   massif) vs ancre adulte Aubelia/aubergiste et références
   Ragnarok/Corepunk : recoloration seulement plus tard, aucun design
   par code ; si le style ne tient pas, ces familles restent en
   sprite (whitelist) en attendant l'art Aubelia.
2. **Échelles sur hauteur de bounds** : araignée (envergure pattes
   ~3× la hauteur → risque géante), loup (longueur ~2× hauteur),
   rat (queue dans les bounds), géant Yeti à 3,4 m. Calibrer les
   hauteurs de définition après tournée multi-angles + zoom.
3. **Yaw 180°** par défaut : modèle possiblement de dos selon FBX
   converti, à calibrer par famille comme les 7 précédentes.
4. Matériaux FBX convertis (diffuse Principled → FBX) : rendu URP,
   flash de dégâts `_BaseColor`, ombres, à vérifier ; pas de texture.
5. Clips supplémentaires présents (Run, Jump, Dance, Gallop…) non
   utilisés par le controller actuel (Idle/Marche/Attaque/Mort).

## Protocole PC
1. Extraire `transferts/aubelia-monstres-ultimate-20261216.tgz` à la
   racine du projet Unity (écrase seulement les fichiers listés au
   manifeste MD5 ; sauvegarde de Dave non touchée).
2. Vérifier les MD5, ouvrir Unity, laisser importer les 12 FBX.
3. Menu *Aubelia > Monstres sculptes > Construire prefabs (FBX
   locaux)* puis *Valider prefabs presents* : attendre 22/22 valides
   (log `[Aubelia] Monstres sculptes : X/22`).
4. Play : Abords (lapin, gobelin), forêt (loup, araignée, rat),
   géant ; tournée multi-angles + zoom, comparaison côte à côte
   sprites/références, noter yaw/échelles/style par famille.
5. Si une famille déplaît : la retirer de `FamillesBranchees`
   (repli sprite immédiat) et le noter au manifeste.
