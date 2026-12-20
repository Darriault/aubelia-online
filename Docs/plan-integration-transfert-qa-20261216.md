# Plan d'intégration / transfert / QA — quand Dave redonne le PC (2026-12-16)

Préparé en local seulement : aucun accès PC/SSH, aucun transfert, aucun Play
prétendu, aucun code gameplay modifié par ce document. Sources inspectées :
`Docs/interface-hud-20261216/` (5 rapports), `Docs/personnages-sculptes-20261216/`
(6 rapports + lot), `Docs/port-complet-20261215/` (rapports du 16 déc. :
grands décors, polish maps, enseignes, intérieurs, minimap), plus
`Docs/monstres-sculptes-20261216.md` et `Docs/monstres-sculptes-branchement-20261216.md`.

Projet PC : `C:\Users\darri\Documents\Aubelia Online Unity`, Unity 6000.0.23f1.
Sauvegardes : `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Aubelia Online Unity\AubeliaUnity\Sauvegardes\aubelia-unity-personnage-*.json*`.

## 1. État des lots (ce qui attend, ce qui est déjà prouvé)

### Déjà transférés et prouvés en Play réel sur le PC (ne pas refaire)
- Intérieurs nuit (iter1–4, MD5 36/36 + correctifs), enseignes/noms/minimap
  intérieur/audio (6/6 entrée-sortie), enseignes restantes (12/12 + 3 correctifs),
  personnages sculptés v2 + intégration volet B (21/21, tournée ville).
  Références : rapports correspondants dans `Docs/port-complet-20261215/` et
  `Docs/personnages-sculptes-20261216/rapport-tournee-ville-20261216.md`.

### En attente de transfert (préparés localement, NON transférés)
| Lot | Contenu | Archive / manifeste local | Builder à lancer sur PC |
|---|---|---|---|
| L1 Sécurité sauvegarde (HUD P0) | Confirmation SUPPRIMER (D-01), bon emplacement chargé dès l'assembleur, verrou anti-écrasement | **Diffs seulement** dans `Docs/interface-hud-20261216/*.md` — code pas encore appliqué, à appliquer localement puis packager | aucun (runtime) |
| L2 Polish maps | 7 scripts + 2 textures (caméra donjon, taverne/poutres, forêt/Falaises, T4 ombres/sol Cœur) | `transferts/aubelia-polish-maps-20261216.tgz` (9 fichiers) + `liste-`/`md5-polish-maps-20261216.txt` | T5 intérieurs, rebuild T2, T4/Monde/19 (voir §4) |
| L3 Grands décors / verticalité | 7 fichiers + dépendances déjà dans le projet à vérifier (rock_07, caisse, herbe, pins) | `Docs/port-complet-20261215/manifeste-transfert-grands-decors-20261216.json` (MD5 par fichier) | T5 jeu complet **ou** Grands décors > 2, puis > 3 valider |
| L4 PNJ sculptés tous + tenues classes | 111 fichiers + MD5, 65 Mo (25 PNJ + 22 archétypes + 13 classes = 73 prefabs à générer) | `Docs/personnages-sculptes-20261216/lot/lot-pnj-sculptes-20261216.tar.gz` + `.md5` | Personnages sculptes > Construire tous PNJ…, puis Valider intégration |
| L5 Monstres sculptés + branchement | `Assets/Aubelia/Monstres3D/` + `Tools/monstres3d/` + 4 fichiers gameplay modifiés (MonstreT1/T2, BossMinesT3, PresentationMonstreSculpte) | pas d'archive packagée — à packager (liste + MD5) avant transfert | Monstres sculptes > Construire prefabs, puis Valider |
| L6 Minimap/cartes restantes | Minimap T4 18 cartes (`CarteMondeT4.cs`, rapport t4-nuit-pnj-minimap), légende grande carte, minimap T2 crypte/intérieurs (HUD P1) | vérifier si déjà inclus dans un lot transféré ; sinon packager | T4 > Valider l'intégration T4 |
| L7 HUD reste (P0 fils coupés + P1) | Dialogues/toast T2→T5, tracker, barre de sorts unique, PileEchap, touches, persistance réglages, lisibilité/états, Flyff/WoW finition, caractéristiques (après décision Dave) | **Diffs seulement** — appliquer localement par tranche, packager chaque tranche | aucun (runtime), rebuild scènes seulement si un builder UI est touché |

## 2. Ordre d'intégration imposé

1. **Sécurité sauvegarde d'abord (L1)** — avant tout Play avec la vraie
   sauvegarde. Tant que L1 n'est pas prouvé : ne jamais cliquer SUPPRIMER à la
   sélection (effacement sans confirmation), ne pas sauvegarder/F5 par-dessus
   un état « Voyageur — Sans classe — Niv. 1 » (mauvais emplacement chargé,
   risque d'écrasement par autosave).
2. **Placements / scènes (L2 puis L3)** — les lots qui rebuildent des scènes,
   un à la fois, avec vérification des placements de Dave après chacun.
   L2 avant L3 : le builder T5 de L3 repose les grands décors dans les
   27 scènes ; il doit partir de scènes déjà à jour du polish.
3. **Personnages/monstres sculptés (L4 puis L5)** — prefabs générés par menus,
   aucune scène rebuildée ; après les placements pour juger pieds/ancrages
   sur le décor final.
4. **Minimap/cartes (L6)** — après les scènes finales (fonds/points par zone).
5. **HUD (L7)** — en tranches, dans l'ordre de
   `Docs/interface-hud-20261216/synthese-interface-hud.md` §« Ordre
   d'application » (étapes 2 à 7). Caractéristiques seulement après décision
   de Dave (effet Force/Dextérité, touche — C est prise par nager).

Un seul lot à la fois : transfert → compilation → builder → Play QA →
critères (§6) → lot suivant. Jamais deux lots non prouvés empilés.

## 3. Procédure par lot (checklist exécutable)

### Avant de toucher au PC
- [ ] Signal explicite de Dave, Unity fermé sur le PC (vérifier aucun
      processus Unity), Dave ne joue pas pendant le transfert.
- [ ] Gel des chantiers parallèles : aucun agent ne modifie les fichiers du
      lot pendant le transfert/QA (voir conflits §7).
- [ ] Lot packagé localement : archive `.tgz`, `liste-<lot>.txt` (chemins
      relatifs), `md5-<lot>.txt` (`<md5>  <chemin>` par fichier), script
      `transferts/transfert-<lot>-pc.ps1` sur le modèle de
      `transferts/transfert-sculptes-v2-pc.ps1`. Les `.meta` voyagent avec
      leurs assets (GUID préservés) ; **jamais de `.unity` local transféré
      par-dessus les scènes du PC** (les scènes du PC sont la référence,
      placements de Dave inclus — les scènes locales sont périmées).
- [ ] Vérifier localement que l'archive ne contient ni sauvegarde, ni
      `Library/`, ni fichier hors liste.

### Sauvegarde et placements — avant
- [ ] Backup daté sur le PC : `Backups\<lot>-yyyyMMdd-HHmmss\` contenant
      copie de chaque fichier de la liste présent sur le PC (noter
      `ABSENT_AVANT` pour les nouveaux), + les prefabs/scènes que le builder
      du lot va régénérer.
- [ ] Copie des sauvegardes de partie dans le backup
      (`sauvegardes-avant-<lot>\`), MD5 de chaque `aubelia-unity-personnage-*.json*`
      journalisé (`SAVE_AVANT <nom> md5=…`), puis fichiers mis en **lecture
      seule** pendant tout le QA.
- [ ] Snapshot placements : MD5 des scènes `.unity` du PC avant, et liste des
      objets racine `Dave*` (nom + position) par scène touchée par un builder.
      C'est la référence « placements de Dave intacts ».

### Transfert
- [ ] Envoi archive + liste + MD5 + script (scp via le proxy Tailscale ;
      jamais de binaire caté dans le tunnel, scripts complexes en `.ps1`).
- [ ] Extraction à la racine du projet PC, puis **MD5 fichier par fichier :
      BAD = 0 obligatoire** ; tout BAD = stop, re-transfert du fichier, pas
      de Play.
- [ ] **Timestamps forcés** sur tous les fichiers du lot (touch à l'heure
      courante + marge) pour forcer réimport/recompilation — leçon iter10 :
      Unity peut ne pas recompiler un fichier dont le timestamp semble ancien.
- [ ] Dépendances déjà présentes vérifiées par MD5 (ex. L3 : rock_07, caisse,
      herbe, pins du manifeste) ; dépendance absente/divergente = stop.

### Unity : refresh, compilation, builders
- [ ] Ouvrir Unity 6000 LTS, **Assets > Refresh**, attendre la fin d'import.
- [ ] Compilation : console sans nouvelle `error CS`, `Tundra build success`.
      Toute erreur = stop, corriger localement, re-packager (jamais corriger
      à la main sur le PC sans reporter localement).
- [ ] Lancer les menus builders du lot dans l'ordre du §4, lire chaque bilan
      console (échecs nommés = défauts à traiter, pas à ignorer).
- [ ] Sauvegarder les scènes modifiées par les builders (Ctrl+S scène par
      scène), vérifier que seuls les objets attendus ont changé : MD5 scènes
      après vs avant + objets `Dave*` inchangés (nom/position identiques).
- [ ] Valider par les menus de validation du lot (console lue en entier).

### Play QA — tournées multi-angles / zoom
- [ ] Play caméra basse MMORPG par défaut (F2), plus iso (F1) et
      intermédiaire (F3) aux points clés ; tourner la caméra 360° aux coins
      de carte et longer les bordures (collision douce, anneaux dans le cadre).
- [ ] Captures F9 **noms de fichiers uniques** (horodatés) à chaque point —
      jamais réutiliser un nom (cache = ancienne capture affichée à Dave).
- [ ] Zoom sur chaque sujet : visages/pieds/tenues (personnages), enseignes,
      noms PNJ, minimap à taille réelle, fenêtres HUD comparées côte à côte
      aux références Flyff/WoW, décor comparé à la référence Corepunk/Aubelia
      et Ragnarok/RO3. Relire les captures comme Dave avant tout envoi.
- [ ] Sauvegarde toujours en lecture seule pendant la tournée ; arrivée en
      zone par portail/marche réelle, jamais en modifiant la sauvegarde.

### Après la tournée
- [ ] Quitter Play, retirer les `.tmp` de Play, **MD5 des sauvegardes
      revérifiés identiques à `SAVE_AVANT`**, lecture seule retirée seulement
      après cette vérification.
- [ ] Rapport du lot : MD5 n/n, compilation, menus lancés, points de tournée,
      captures, défauts restants nommés, verdict demandé à Dave.
- [ ] Ne déclarer le lot « fait » qu'après verdict de Dave en jeu ; sinon
      correctif ciblé = nouveau mini-lot (backup daté + MD5), jamais de passe
      aveugle.

## 4. Menus builders par lot (ordre exact)

- **L2 Polish maps** : 1) Crypte telle quelle d'abord (caméra donjon runtime,
  rien à builder) ; 2) `Aubelia > T5 > Reconstruire accueil et intérieurs`
  (ou Art P2 > 8) ; 3) rebuild T2 complet jouable (forêt/Falaises) ;
  4) `Aubelia > T4 > Monde > 19` les 18 cartes (ou au minimum 06 Cœur +
  17 Jardins pour valider, puis les 18).
- **L3 Grands décors** : `Aubelia > T5 > Construire jeu complet T1–T5 jouable`
  (pose dans les 27 scènes) **ou** `Aubelia > Grands décors > 2` sur les
  scènes existantes ; puis `Aubelia > Grands décors > 3` (validation,
  corniches refusées éventuelles = défauts nommés). Ne pas lancer le T5
  complet si un autre lot non prouvé a touché `ConstruireJeuCompletT5.cs`.
- **L4 PNJ sculptés** : `Aubelia > Personnages sculptes > Construire tous
  PNJ + archetypes + tenues classes` (73 prefabs + copies Resources), puis
  `… > Valider intégration (repli sprites)` — attendre 73/73, erreur
  seulement si un repli sprite manque. Ne **pas** lancer « Construire
  prototype + scene » (crée une nouvelle scène) sauf prefabs de base absents,
  scène sauvegardée avant.
- **L5 Monstres sculptés** : `Aubelia > Monstres sculptes > Construire
  prefabs (FBX locaux)`, puis `… > Valider prefabs presents`. Sans prefabs,
  repli sprite journalisé une fois par famille (comportement attendu, pas un
  bug) — mais le lot n'est prouvé que prefabs construits.
- **L6 Minimap/cartes** : `Aubelia > T4 > Valider l'intégration T4` après
  transfert ; aucune reconstruction de scène attendue.
- **L1/L7 HUD** : aucun builder ; si un diff touche un builder UI/scène,
  rebuild de la scène concernée seulement, placements revérifiés.

## 5. Tournées Play minimales par lot

- **L1** : sélection personnage (emplacements 1/2/3 réels, SUPPRIMER demande
  confirmation en deux temps — tester sur un emplacement jetable, jamais sur
  le personnage de Dave), chargement du bon emplacement dès l'arrivée en
  ville (nom/classe/niveau corrects, pas de « Voyageur » créé en silence),
  F5/autosave ne réécrivent pas un autre emplacement, redémarrage complet.
- **L2** : Crypte (murs de premier plan, caméra donjon), taverne
  (poutres/intérieur), forêt 12 points + zoom cascade/chemin, Falaises,
  T4 Cœur + Jardins à heure figée (cycle 360 s/jour — noter l'heure des
  captures), place de ville dégagée presque sans végétation.
- **L3** : au minimum Abords (T1), forêt + Falaises + Crypte (T2), Mines
  palier 5 (T3), Val de Givre + Hautes-Pierres + une branche (T4). À chaque
  corniche : 4 angles caméra basse + 1 iso, montée **sans sauter**, sommet
  (coffre E, récompense une seule fois, rechargement sans double gain),
  descente en paliers, alcôve basse ; longer les 4 bordures, portails libres,
  centres de combat dégagés (kite autour d'un pack), FPS/draw calls au pire
  point sur la RTX 3050.
- **L4** : ville (place, boulangère, Bram, marchand, conservateur,
  herboriste), intérieurs (tavernier, voyageur, clerc, habitante), forêt
  (maître-chasseur, cartographe), Mines palier (contremaître, éclaireuse),
  une plaza T4 ; face/dos/profils, zoom visages/pieds/tenues, comparaison
  aubergiste ancre + sprites ; bascule Paramètres sculptés/sprites dans les
  deux sens ; choix de classe q05 puis évolution q10 (tenue change en
  direct), gars et fille, nage fontaine, attaque F/clic + sorts 1–5 (impact
  centre torse cible).
- **L5** : Abords (slime), Falaises/Crypte (chauve-souris vol, slimes),
  boss Crypte et boss Mines (échelles 2,6 m / 3,35 m), une plaza T4
  (slime_sève) ; yaw par famille (de dos = défaut), mort/réapparition,
  bascule Paramètres pendant un combat, nom/barre lisibles, pas de double
  corps ni double ombre.
- **L6** : minimap dans chaque type de zone (ville, intérieur ×6, forêt,
  Crypte, Mines, 18 cartes T4 échantillon + branches), grande carte (M)
  légende, points joueur/PNJ/porte dans le cadre, étiquette de zone exacte,
  aucun fond herbe en crypte/intérieur, aucun doublon de minimap.
- **L7** : par tranche — fenêtres I/B/N/L/M/F/O/P une à la fois et empilées,
  Échap = une seule action, saisie recherche/nom sans déclencher I/B,
  barre de sorts affichée = lancée (1–5 + recharge), dialogues/toast dès la
  forêt, tracker ≤ 5, forge table +1..+10 visible sans payer + verrou
  niveau 3, caméra choisie respectée au redémarrage, captures zoom vs
  références Flyff/WoW, contraste doux (jamais noir dur sur blanc dur).

## 6. Critères d'acceptation (tous requis, par lot)

1. MD5 transfert n/n BAD 0, dépendances vérifiées, timestamps forcés.
2. Compilation 0 nouvelle erreur, validateurs du lot lus et sans erreur
   bloquante (avertissements connus listés dans le rapport).
3. Sauvegarde de Dave : MD5 avant = après, lecture seule retirée après
   vérification, aucun `.tmp` restant, aucun emplacement créé/écrasé.
4. Placements de Dave : objets `Dave*` inchangés, aucune scène locale
   écrasée, seuls les objets du builder ont changé.
5. Tournée §5 complète, captures noms uniques relues en zoom, comparaison
   explicite aux références, défauts restants nommés (pas masqués).
6. Espace de marche/combat dégagé (place, chemins, centres de cartes),
   PNJ entiers bottes visibles, noms lisibles contraste doux.
7. Verdict de Dave en jeu obtenu avant de passer au lot suivant quand le lot
   change le visuel ou le gameplay ressenti.

## 7. Dépendances et conflits de fichiers entre chantiers

- **`ConstruireJeuCompletT5.cs`** : touché par intérieurs (déjà prouvé),
  hook grands décors (L3) et rebuilds polish (L2). Un seul lot le modifie à
  la fois ; lancer « T5 jeu complet » rebuild tout — ne le faire qu'une fois
  par session de lots, après L2, et revérifier placements ensuite.
- **`JoueurT1.cs` / `PnjT1.cs`** : branchement sculptés (prouvé), noms monde
  (prouvé), alias PNJ tous (L4), tracker/dialogues HUD (L7). Appliquer L7
  par-dessus la version L4, jamais l'inverse ; re-packager après chaque lot.
- **`MonstreT1.cs` / `MonstreT2.cs` / `BossMinesT3.cs`** : branchement
  monstres (L5) ; tout diff HUD combat (cadre de cible, buffs) doit partir
  de la version L5.
- **`CameraRig.cs` / `MenuParametresAubelia.cs` / `ReglagesAubelia.cs`** :
  bascule sculptés/sprites (prouvé), caméra donjon (L2), PileEchap/persistance
  caméra/une seule fenêtre Paramètres (L7). Conflit direct L2↔L7 : L2 d'abord,
  L7 rebasé dessus.
- **`PersonnagesSculptesBuilder` en double** signalé par le validateur global
  : en réalité deux `partial class` (`PersonnagesSculptesBuilder.cs` +
  `PrefabsPnjSculptesBuilder.cs`) — faux positif probable, mais à confirmer
  par la compilation PC au lot L4 ; idem GUID scène sculptée et
  `Resources.Load` arme signalés préexistants.
- **Prefabs générés sur le PC** (`Sculpte/Prefabs/`, `Resources/AubeliaSculpte/`,
  prefabs monstres, controllers) : produits par les menus, absents des lots ;
  un rollback de scripts sans rollback des prefabs générés peut laisser des
  prefabs orphelins (repli sprite les neutralise, mais les lister au rapport).
- **Scènes** : générées/rebuildées sur le PC, jamais transférées depuis la VM ;
  tout builder qui rebuild une scène invalide les captures QA précédentes de
  cette scène.
- **HUD L1/L7 non appliqués** : les diffs des 4 rapports supposent le code
  actuel ; si L4/L5/L2 modifient un fichier visé par un diff HUD, ré-auditer
  le diff avant application. Fichiers partagés UI : `UiFactory`,
  `AubeliaPalette.cs` (registre de fenêtres L7).
- **Minimap** : `MinimapT1.cs` (prouvé), `CarteMondeT4.cs` (L6), grande carte
  et légende (L7) — même famille, appliquer L6 avant la finition carte L7.

## 8. Rollback

Déclencheurs : MD5 BAD persistant, erreur de compilation nouvelle, sauvegarde
modifiée, placements `Dave*` déplacés, Play cassé (corps invisible, zone
inaccessible), ou Dave rejette le visuel.

1. Quitter Play, fermer Unity.
2. Restaurer depuis `Backups\<lot>-yyyyMMdd-HHmmss\` chaque fichier écrasé
   (même arborescence), supprimer les fichiers `ABSENT_AVANT` ajoutés par le
   lot, et les prefabs/scènes régénérés par son builder (restaurer leurs
   copies du backup ; à défaut, les supprimer pour revenir au repli sprite).
3. Si un builder a rebuildé des scènes : restaurer les `.unity` du backup
   (snapshot §3) — c'est la seule restauration de scène autorisée, elle
   ramène les placements de Dave à l'état d'avant lot.
4. Sauvegarde : si un MD5 diffère, restaurer la copie
   `sauvegardes-avant-<lot>\`, revérifier MD5, retirer lecture seule,
   supprimer les `.tmp`. Ne jamais laisser une sauvegarde « presque pareille ».
5. Timestamps forcés sur les fichiers restaurés, Assets Refresh,
   compilation 0 erreur, Play de contrôle ville (arrivée, PNJ, minimap)
   avant de déclarer le rollback terminé.
6. Rapport de rollback : cause, fichiers restaurés/supprimés, MD5 sauvegarde
   final, ce qui reste à corriger localement. Le lot repart en préparation
   locale, pas en rafistolage sur le PC.

## 9. Rappels permanents

- Qualité/logique avant rapidité, aucun design ni son par code, comparaison
  côte à côte aux références (Ragnarok/RO3, Corepunk/Aubelia, Flyff/WoW,
  aubergiste ancre) avant livraison à Dave.
- Place de ville presque sans végétation, espace de marche d'abord ; centres
  de combat et chemins toujours dégagés.
- Aucun verdict visuel moteur depuis la VM : parse/validateurs locaux ≠ Play.
  Le verdict se fait en Play sur le PC de Dave.
