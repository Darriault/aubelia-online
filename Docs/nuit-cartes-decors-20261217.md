# Lot nuit cartes/décors/environnement/collisions/éclairage — 2026-12-17 soir

Préparation **locale seulement** : aucun Play/QA Unity lancé (autres agents UI
en cours), aucun transfert PC fait par ce lot, Unity absent de la VM —
**aucune compilation Unity ni aucun Play validés ici**, verdict sur le PC de
Dave. Scènes absentes localement (elles vivent sur le PC) : audit statique
des builders lots A-D + pilote Z1 + runtime ciel/portails, corrections
additives idempotentes, aucun design par primitives, aucun flag
`element_env_*`/`exploration_*` touché, `Dave*` préservé par ascendance,
sauvegarde jamais touchée.

## Fichiers modifiés (2 code + ce rapport)

- **Nouveau** `Assets/Aubelia/Blueprint/Editor/BlueprintNuitCartes20261217.cs`
  (598 lignes, MD5 `4eb80e6f58696f6e931c6b2aff8ee1f0`) — menus
  `Aubelia > Blueprint > Nuit 17 déc — cartes/décors (appliquer, scène
  active)` et `... audit cartes/décors (scène active)`. Ne pose aucun
  décor, ne sauvegarde pas la scène.
- **Modifié** `Assets/Aubelia/PortComplet/Monde/CielPortailsForteresseAubelia.cs`
  (MD5 `2090e3f142fbc90d6c52a3a5576a4198`) — brume d'horizon par biome au
  lieu du bleu unique, teintes ciel forêt/pierre/crevasse ajoutées,
  trigger défilé réarmé au runtime pour `TransitionZoneT2` déjà posée
  (T1/T2/T3 ; avant : T4 seulement), destination/spawn/gate/chargement
  jamais touchés, aucun téléporteur inventé.
- Ce rapport `Docs/nuit-cartes-decors-20261217.md`.

Vérifié ici : parse syntaxe Roslyn des 2 fichiers (0 erreur CS1xxx — pas
une compilation Unity), aucun backup `.cs` sous Assets créé, aucun
`PlayerPrefs`/save/flag dans le nouveau fichier.

## Constats (cohérence blueprint/Z1, toutes cartes)

1. **Éclairage/biomes** : seul Z1 réglait brume/ambient/teinte soleil par
   biome ; le runtime ciel ramenait la brume vers un bleu unique même sur
   Braise/Fournaise/Cendre (chaud) et Marais/Tourbières/Voile (vert-gris).
   Corrigé : table biome unique éditeur+runtime (braise chaud, marais
   vert-gris densité 0,0060, givre Z1 inchangé, aurore violet doux, forêt
   verte, pierre grise, ville doré), leviers qui survivent au runtime
   (`AmbianceZoneT2.brumeJour/densiteBrumeBase/teinteSoleil` + ambient
   Trilight), intérieurs/Mines/Crypte/accueil intacts, skybox intacte.
2. **Ombres** : `shadowStrength` 0,62 validé n'était garanti par aucun lot
   A-D (rebuild = retour possible au 1,0, tas noirs). Réimposé sur la
   directionnelle active ; directionnelles surnuméraires et lumières
   locales sans ombres (RTX 3050), logué.
3. **Pop-in** : far 450 m, occlusion non bakée coupée, LOD cull final
   0,15 % + crossfade réappliqués déterministes (mêmes valeurs lots/Z1),
   caméras d'aperçu UI (`targetTexture`) jamais touchées, `Dave*` exclu,
   overrides d'instance prefab enregistrés.
4. **Collisions portails/défilés** : trigger invisible réarmé à l'éditeur
   sur tout ancrage Portail (volume existant conservé s'il est valide,
   sinon 7,5×4×7 m dans l'axe), ville↔Abords contigus exclus (aucun
   téléporteur, chemin continu), portes intérieur exclues, gate/destination
   intacts. Runtime : idem T2 existante.
5. **Collisions maisons** : BoxCollider ajouté seulement si nom
   maison/bâtiment, hauteur ≥ 2 m, aucun collider dans la hiérarchie, hors
   `Dave*`, pas penché (12-80° = abstention loguée, pas de collider tordu).
6. **Audit scène active chiffré** : renderers, volants à vérifier
   (bounds vs terrain, faux positifs nommés exclus : toits/canopées/
   horizon/étiquettes/motes), penchés (baked X-90 exempté), maisons sans
   collider, portails sans trigger, récoltes visibles nommées, effets de
   sort non classés en décor, rubans terre en neige, LOD > 0,4 %, caméras
   pop-in, directionnelles/Soft, locales avec ombres, végétation place
   < 14 m de la fontaine (place dégagée), brume/ambient courants.
   Attendus logués dans l'audit. Territoires/packs et récoltes par carte
   restent ceux des lots A-D (audits par lot inchangés) ; chemins
   alphamap B/C non repeints = restant déjà nommé des lots, inchangé.

## Risques / limites honnêtes

- Valeurs biome nouvelles (hors Z1/ville validés) : douces et réversibles
  par réapplication, mais **à juger en Play caméra basse** par Dave,
  surtout marais (densité) et braise (chaleur). Si trop fort : ajuster la
  table dans les 2 fichiers (mêmes valeurs des deux côtés).
- Audit volants = heuristique bounds/terrain : « à vérifier », pas un
  verdict ; les audits ancrage par lot restent la référence chiffrée.
- BoxCollider maison sur bounds : peut englober un porche/auvent inclus
  dans le même mesh ; vérifier en Play qu'on entre toujours par la porte
  (portes intérieur exclues du trigger, pas du collider maison).
- Forteresse ville runtime en primitives texturées (pré-existant, ville
  intermédiaire validée par Dave) : **non touchée** ce soir — la remplacer
  par des prefabs Kenney Castle CC0 présents localement est un chantier
  visuel séparé à valider en captures, pas un correctif de nuit en aveugle.
- Plafond 420 draw calls Mines, packs Falaises mélangés, alphamap B/C :
  restants déjà nommés des lots A-D, inchangés par ce lot.

## Ordre d'application / test manuel (par scène)

**Avant transfert** : backup daté hors Assets sur le PC des 2 fichiers
remplacés/ajoutés (ex. `Docs/nuit-cartes-20261217/backup-<horodatage>/`,
chemins relatifs conservés), MD5 local = PC après transfert, MD5 sauvegarde
Dave avant/après inchangés, ne jamais écraser la sauvegarde. Aucun backup
`.cs` sous `Assets/`.

1. Compiler : ouvrir Unity, Console = 0 erreur (sinon renvoyer l'erreur).
2. Si pas déjà fait : `Aubelia > Blueprint > TOUT APPLIQUER` (lots A-D +
   Z1, 27 scènes) — ce lot nuit passe **après**, scène par scène.
3. Par scène, dans cet ordre : T1VilleAbords → T2Foret → T2Falaises →
   T2Crypte → T4ForetProfonde → T4ClairiereSeve → T4NidRacines →
   T4MaraisDeBrume → T4TourbieresVoile → T4VoilePerdu → T4TerresDeBraise →
   T4ChampsCendre → T4FournaiseAncienne → T4HautesPierres →
   T4CarriereAdamantite → T4TombeTailleur → T4LacMiroir →
   T4CrevasseGivre → T4CoeurElementaire → T4JardinsAurore →
   T4SanctuaireSept → T3Mines1_10 → 11_20 → 21_30 → 31_40 → 41_50 →
   T4ValDeGivre (contrôle : valeurs Z1 inchangées).
   Pour chacune : ouvrir la scène, menu Nuit **appliquer**, lire le log
   (biome, abstentions), menu Nuit **audit**, comparer aux attendus,
   **Ctrl+S**. Réappliquer = idempotent, mêmes valeurs.
4. Play manuel (une carte par biome d'abord : ville, forêt, marais,
   braise, givre) : ciel visible caméra basse, brume de la bonne teinte
   sans voiler la place/les chemins, place fontaine dégagée et marchable,
   marcher dans chaque défilé (téléportation, pas de rond, étiquette),
   porte sud ville à pied sans téléporteur, entrer dans 2-3 maisons
   (collider ne bloque pas la porte), packs séparés hors chemins,
   récolte E, regard loin sans pop-in, ombres douces pas de tas noirs.
5. Si un biome déplaît : noter la carte + capture, ajustement table
   seulement, pas de rebuild.
