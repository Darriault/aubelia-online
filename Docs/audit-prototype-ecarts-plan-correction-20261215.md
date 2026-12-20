# Aubelia Unity — audit du prototype contre la règle obligatoire (2026-12-15)

Référence : `Docs/REGLE-OBLIGATOIRE-realisme-complet.md`.

## Verdict court

Le prototype contient de vraies fondations utiles — caméra FOV 20°/43°, palette UI douce,
sprites animés 4 directions, moteur physique de personnage, surfaces/éléments, quêtes
structurées, textures PBR dérivées d’images — mais **ce n’est pas encore un jeu complet
conforme**. C’est une collection de volets/démos non intégrés, avec des placeholders visuels
et audio, des bâtiments/props plats, des personnages 3D de code très loin des concepts,
et une physique d’objets presque absente.

État inventorié pendant l’audit : 1 scène Unity (`Assets/Scenes/CombatPrototype.unity`),
23 scripts C#, 327 PNG, 60 OBJ de parties de personnages, 7 WAV. `ProjectSettings/` ne
contient que `ProjectVersion.txt` (avec mention « placeholder »); les scènes ville/physique
sont à générer par menus/bootstrap, pas livrées comme scènes intégrées. Aucune compilation
Unity vérifiée sur la VM.

## Ce qui est déjà aligné (à conserver)

| Domaine | Aligné | Preuve |
|---|---|---|
| Caméra/lisibilité | FOV 20°, inclinaison 43°, personnage adulte, grand espace | `AubeliaRuntime.cs`, `AubeliaPersoBootstrap.cs`, docs ville/personnage |
| Palette UI | Obsidienne/or, crème sur charbon chaud, contraste doux | `Assets/Aubelia/UI/Scripts/AubeliaPalette.cs` |
| Personnage sprite | Homme-1/aubergiste même style, idle/marche/attaque 4 directions, ancrage pieds | `Assets/Aubelia/Personnage/`, planche/GIFs `Captures/personnage-20261215/` |
| Sorts | Impact torse cible, projectile depuis l’arme, zone au sol, soin self, nom d’incantation | `PlayerController.cs`, `SpellFx.cs`, LISEZMOI personnage |
| Physique personnage | Gravité, saut variable/coyote/buffer, surfaces, glace/boue, nage, vent, recul, chute | `Assets/Aubelia/Physique/Scripts/MoteurPhysiquePersonnage.cs` |
| Réactions élémentaires | Brûlure persistante, eau qui éteint, lave qui repousse, froid, éclaboussures/poussière | `EffetsElementaires.cs`, `Surfaces.cs`, `ZoneSurface.cs` |
| Textures image/PBR | Planches générées découpées, normales/rugosité/AO/metal-smooth dérivées | `Assets/Aubelia/TexturesRealistes/`, `Tools/decoupe_et_pbr.py` |
| Quêtes | Chaîne 1-10 en avant, dialogues courts, déblocages, données JSON | `Docs/trame-quetes-unity.md`, `Assets/Aubelia/Quetes/` |
| Audio spatial (moteur) | Émetteurs 3D, zones, jour/nuit, occlusion passe-bas | `Assets/Aubelia/Audio/Scripts/SpatialAmbience.cs` |

## Écarts bloquants

### P0 — Pas de jeu complet intégré
- Une seule scène livrée : combat. Ville réaliste, ville URP, physique, UI/audio et quêtes
  vivent en builders/bootstraps séparés (`ConstruireVille*.cs`, `PhysiqueBootstrap.cs`,
  `UiAudioDemoBootstrap.cs`, `QuestDemoBootstrap.cs`).
- Les quêtes simulent leurs objectifs (F6/F7) parce que monstres/objets/PNJ cibles ne sont
  pas dans les scènes; récompenses non branchées à inventaire/économie réels.
- Inventaire branché sur données d’exemple; pas de vrai personnage équipé, pas de drag & drop,
  tri, vente, forge, classes, sauvegarde de jeu complète.
- Correction : construire une **tranche verticale intégrée** unique (place/fontaine → champs →
  slimes/gobelin → quête 1-3 → inventaire/forge de base → sauvegarde), puis étendre.

### P0 — Bâtiments/props plats, pas volumétriques
- `ConstruireVilleRealiste.Pose()` pose bâtiments, fontaine, marché, monstres et props sur des
  **quads verticaux**; arbres/buissons en quads croisés. Les cartes PBR améliorent la lumière,
  mais ne créent ni toit, ni faces latérales, ni intérieur, ni vraie profondeur.
- Colliders seulement sur quelques gros éléments; bancs, lampadaires, tonneaux, charrette,
  clôtures, arbres et monstres de la ville n’ont pas de présence physique complète.
- Le joueur ville (`JoueurAubelia`) se déplace par `transform.position +=`, sans gravité,
  collision, surface, animation ni réaction. Les monstres ville rebondissent/squashent par code.
- Correction : modèles 3D volumétriques texturés PBR pour bâtiments/props/arbres, intérieurs
  et portes fonctionnelles, colliders fidèles aux formes, joueur/monstres/PNJ sur le moteur
  physique commun.

### P0 — Personnages 3D de code loin des concepts réalistes
- Les concepts héros/héroïne/aubergiste sont au niveau visé, mais les OBJ livrés sont générés
  par `Docs/personnage3d-20261215/generer_personnages3d.py` : lathes/sphères/boîtes de code,
  textures échantillonnées/miroir, visage collé sur canvas. Les turntables montrent un
  mannequin facetté, visage illisible, vêtements sans plis/détails, mains/pieds simplifiés.
- Aucun script d’intégration/animation 3D dans `Personnage3D/Scripts/` au moment de l’audit;
  pas de rig Unity validé, pas de cloth/hair, pas d’équipement visible.
- Les sprites 2D sont cohérents entre eux, mais mélanger sprite pixel, concepts réalistes et
  mannequins 3D viole l’unicité de style tant que Dave n’a pas tranché la direction finale.
- Correction : choisir/verrouiller la direction (sprite peint OU 3D réaliste), puis produire
  les personnages finaux à ce niveau : modèle/sprite complet, animations, équipement, réactions.
  Ne pas présenter les OBJ actuels comme personnages finaux.

### P0 — Sons synthétisés, aucun son réel
- Les 7 WAV d’ambiance sont explicitement des « clips placeholder générés » / « synthétisés »,
  remplaçables 1:1 (`Docs/ui-audio-20261215.md`, `SpatialAmbience.cs`).
- Aucun son de pas par surface, impact d’arme, sort, monstre, porte, objet, forge, interface,
  eau/feu de proximité, foule réelle, voix/réaction PNJ.
- Correction : banque de vrais enregistrements sous licence avec registre de provenance;
  brancher chaque action/surface/état; variations et spatialisation; retirer les WAV synthétisés
  de toute livraison « terminée ».

### P1 — Interface : structure bonne, art absent
- Inventaire Flyff et HUD quêtes respectent structure/palette, mais icônes et portrait sont des
  **initiales colorées** (« D », « LB », « PS »…), visibles sur la capture inventaire.
- Panneaux/boutons construits en aplats UGUI; pas encore cadres/ornements en images au niveau
  Flyff/WoW/Aubelia, pas de vraie police de jeu intégrée, pas d’icônes HQ des 72 items.
- Correction : icônes/portrait/cadres en images, kits d’équipement visibles, sons UI réels,
  drag & drop/tri/vente, branchement aux vraies données.

### P1 — Physique des objets et du monde presque absente
- Le moteur personnage est prometteur, mais la scène combat détruit le collider du sol
  (`AubeliaPersoBootstrap.BuildGround`) alors que le joueur utilise le moteur physique :
  risque de chute/absence de surface tant que ce n’est pas intégré/testé dans Unity.
- Monstres combat sans moteur dans le bootstrap principal : déplacement direct par transform;
  PNJ aubergiste statique, sans collision/réaction/dialogue en scène.
- Aucun Rigidbody d’objet : tonneaux/caisses non poussables/cassables/flottants, portes fixes,
  charrette immobile, végétation sans vent, fontaine sans eau simulée/éclaboussures/son réel.
- Terrain physique = cubes colorés étiquetés (utile en test, interdit en final); particules
  feu/vent/poussière en aplats colorés sans textures travaillées.
- Correction : classification physique de chaque objet, prefabs avec collider/masse/matériau,
  interactions eau/feu/vent, végétation animée, fontaine/rivière vivantes, PNJ/monstres sur
  le même moteur que le joueur.

### P1 — Images : bonnes sources, résolution/cohérence inégales
- Textures réalistes découpées souvent ~350-650 px de large pour des bâtiments de 9-13 m :
  risque de flou au zoom; anciennes textures ville encore plus petites par endroits.
- Cartes PBR dérivées par luminance (Sobel) : utiles, mais normales/AO/rugosité approximatives,
  métal toujours 0; à valider matière par matière en zoom.
- `NaturePeinte/` et `Fontaine/` contiennent des sources/textures en cours, pas encore un
  système intégré (fontaine sans modèle/script/audio au moment de l’audit).
- Correction : régénérer/retoucher en HQ les assets visibles de près, valider PBR par matière,
  registre de provenance, captures zoom avant/après.

### P2 — Validation moteur absente
- Captures ville/UI/personnage = prévisualisations/compositing/maquettes, pas captures Unity
  réelles; docs le disent honnêtement. Aucune preuve Play Mode, performance sur PC de Dave,
  ni build.
- Correction : import Unity réel, correction des erreurs, captures F9/vidéos/GIFs en jeu,
  test performance (RTX 3050, 16 Go RAM), comparaison côte à côte aux références.

## Plan de correction par phases

### Phase 0 — Verrouillage (avant tout nouvel asset)
1. Dave tranche la direction personnages/monde : sprite peint Aubelia **ou** 3D réaliste;
   un seul style ensuite. Consigner le choix dans la règle.
2. Créer le registre de conformité des éléments (visuel, volume, physique, réaction, audio,
   intégration, validation) et y inscrire tous les placeholders actuels comme bloqueurs.
3. Figer palette monde/UI, échelles réelles, caméra FOV 20°/43°, règles de sorts.

### Phase 1 — Tranche verticale conforme
1. Une scène intégrée : place/fontaine volumétrique + auberge/taverne/marché/mairie en 3D,
   arbres/props volumétriques, sols HQ, collisions complètes, intérieurs de départ.
2. Joueur + aubergiste + slime + gobelin sur moteur physique commun, animations/réactions,
   quête 1-3 réelles, inventaire avec vraies icônes/portrait, sauvegarde.
3. Sons réels de la tranche : ambiance place/fontaine/marché, pas par surface, combat/sorts,
   UI, PNJ/monstres. Retirer les WAV synthétisés de la tranche.
4. Preuve : vidéo/GIF Unity réel + captures zoom + comparaison références; verdict Dave.

### Phase 2 — Remplacement systématique des placeholders
1. Personnages : modèles/sprites finaux, classes/tenues/kits cohérents, équipement visible,
   cheveux/visages sans dérive, animations complètes.
2. Monde : toutes zones en volume (abords, forêt, falaises, mines, crypte, villages élémentaires),
   végétation/eau/feu/vent réactifs, objets poussables/cassables/flottants selon leur nature.
3. Interface : cadres/icônes/portraits en images, livre de quêtes, forge +10, boutique, cartes,
   sons UI; aucune initiale à la place d’un objet.
4. Audio : banque réelle complète, musique/ambiances par zone, réactions vocales/sonores.

### Phase 3 — Jeu complet et durcissement
1. Quêtes 1-50 branchées au monde réel, classes/évolutions/spécialisation/éveil, économie,
   forge/accordages, boss/gates, équilibrage.
2. Optimisation LOD/streaming/ombres pour le PC de Dave sans baisser la qualité visible.
3. Audit final élément par élément contre la règle; aucun placeholder restant non approuvé
   explicitement par Dave.

## Bloqueurs à ne plus présenter comme « faits »

- Bâtiments/props en quads plats, même PBR.
- Personnages 3D OBJ de code et turntables actuels.
- WAV d’ambiance synthétisés.
- Icônes/portrait en initiales.
- Terrains de test en cubes colorés et particules en aplats.
- Quêtes simulées F6/F7, données d’inventaire d’exemple, démos isolées.
- Captures de prévisualisation présentées comme captures Unity.
