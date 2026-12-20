# Audit nuit — sons / performance / finition sortie (2026-12-17, local)

**Périmètre tenu : audit et préparation locale seulement.** Aucun Play/QA
Unity lancé (ni local — Unity absent de la VM — ni sur le PC de Dave, en
parallèle d'autres lots), aucun SSH, aucun transfert, aucune sauvegarde
touchée. Tout ce qui exige le moteur est dans la checklist manuelle §7,
à rouler une seule fois, dans l'ordre, quand le PC est libre.

État local mesuré ce soir : 398 fichiers C# Assets, 6 547 fichiers Assets
(786 Mo `Assets/Aubelia`), 3 scènes disque locales seulement
(`CombatPrototype`, `PhysiquePrototype`, `PersonnagesSculptes`) — les
34 scènes de jeu vivent sur le PC (générées par builders) ;
`ProjectSettings/` local = `ProjectVersion.txt` seul (placeholder intact).
**La copie locale n'est pas un projet buildable** : la sortie se juge sur
le PC, ce document prépare ce jugement.

## 1. Sons — réels seulement, doublons, volumes

- **Banque : 78 clips réels** dans `Audio/Resources/AubeliaAudio`
  (35 Mo) : 4 musiques Kevin MacLeod CC BY 4.0, Freesound CC0
  (ambiances/pas/sorts), Kenney CC0 (UI/impacts). Crédits complets :
  `Assets/Aubelia/Audio/CREDITS-AUDIO.md`, affichés en jeu par
  `FenetreParametresCreditsT5` → `CreditsAudioT5.TexteCreditsJeu()`
  (vérifié dans le code, ISRC inclus). **Aucun `AudioClip.Create`** ni
  synthèse runtime dans tout `Assets` (balayage complet).
- **Doublons audio : 0** (MD5 des 84 fichiers audio du projet, banque +
  fontaine). Import sain : 13 clips streaming (musiques + nappes
  longues), 65 compressés en mémoire, `amb_caverne` (22 s) en mémoire —
  acceptable.
- **Les 6 WAV synthétisés de la fontaine** (`Fontaine/Audio/*.wav`,
  synthèse physique du 15 déc.) sont toujours sur disque mais
  **neutralisés en profondeur** : builder rebranché sur `amb_fontaine` +
  `pas_eau_1..4` réels, `FontaineEau.ClipSynthetiseInterdit` bloque
  boucle ET one-shots même si une vieille scène PC les sérialise encore
  (silence assumé + warning), liste d'interdits dans
  `CarteEvenementsAudioAubelia`. Reste : les retirer du projet PC après
  vérification des références sérialisées des scènes (checklist §7.2) —
  pas avant, un retrait aveugle casse des références.
- **Volumes mesurés** (ffmpeg volumedetect, 78 clips, moyenne/crête) :
  crêtes saines partout (≤ −2,1 dB) sauf musiques ville/combat à
  −0,1/0,0 dB (originaux MacLeod non retouchés, gain moteur 0,32 :
  aucun écrêtage en jeu). Gains musique par piste déjà compensés dans
  le moteur (auberge +13 dB relatif relevé ×2,2 plafonné 0,85).
  **Outliers corrigés ce soir** (gain par clip dans
  `AubeliaAudioEngine.PlayAt`, aucun fichier ré-encodé) :
  `pas_eau_2` ×1,9 (−38,6 dB vs ~−33 sœurs), `pas_herbe_1` ×1,8
  (−27,9 vs ~−21,5), `pas_gravier_2` ×1,9 (−29,7 vs ~−22,6) — un pas
  sur quatre « disparaissait » — et `sort_terre` ×0,55 (−13,8 dB,
  ~10 dB au-dessus des autres sorts). À confirmer à l'oreille (§7.3).
- **Validateur nouveau** : `Tools/audio/valider_banque_audio.py`
  (compte, doublons MD5, crédits, loadType, interdits hors Resources,
  gains présents, zéro synthèse) → **tout vert** ce soir.

## 2. Ambiance par biome et intérieurs (branchements vérifiés en code)

Directeurs par tranche, tous sur la même banque réelle, fondus croisés :

| Zone | Musique | Nappes/émetteurs |
|---|---|---|
| Ville/Abords (T1) | Ville / Exploration, Combat en fight | marché, fontaine, forge, rivière, feu 3D ; oiseaux jour/grillons nuit |
| Auberge / forge intérieur | Auberge / silence + `amb_forge` | feu de foyer |
| Forêt/Falaises (T2) | Exploration | vent + oiseaux, rivière 3D |
| Crypte (T2) | silence | nappes coupées (0,0,0), torches `amb_feu`, gouttes `amb_caverne` |
| Mines 1-50 (T3) | silence, Combat en fight | `amb_caverne`, forges de mine, lave `amb_feu` |
| Élémentaire (T4) | Ville au village, Exploration dehors | émetteurs par élément, sanctuaire silence |
| Intérieurs (6) | Auberge (contexte T5) | `SetInteriorFactor(0,12)` : nappes extérieures étouffées, restauré à la sortie |
| Cinématique/accueil | Ville après fondu | bande-son réelle dédiée |

Manques assumés et honnêtes (déjà documentés, pas des régressions) :
pas de neige/boue/sable dédiés (repli terre, glace→gravier), ombre
silencieuse, bulles de lave et crépitement de ronces sans enregistrement
réel honnête. Qualité finale : aperçus Freesound HQ au lieu des WAV
originaux (compte gratuit requis) — remplacement 1:1 avant sortie
commerciale, sources listées dans CREDITS-AUDIO.

## 3. Performance RTX 3050 (statique, aucun fps prétendu)

Cible inchangée : 60 fps 1080p Moyen, budgets draw calls ville 350 /
forêt-Falaises-Crypte 400 / Mines 300 / élémentaire 420 / intérieur 200.

- Validateurs relancés ce soir : `valider_perf_rtx3050.py` **tout vert**,
  `valider_perf_lod.py` **68 OK / 0 erreur**. LOD nature actif
  (44 appels `NatureVolumetriqueP1.Poser`), instancing aligné, fusion
  statique branchée dans les builders, caches per-frame en place.
- **Pop-in (règle Dave 17 déc. : tout visible de loin)** : caméra
  `farClip` forcé ≥ 450 m, `layerCullDistances` remis à zéro,
  occlusion culling caméra désactivé (`CameraRig`) — rien ne disparaît
  par proximité côté caméra. Reste le cull LOD des buissons ~116 m
  (arbres ~570-825 m, jamais atteint) : un buisson de 1,1 m à 116 m en
  caméra basse est sous le pixel, mais c'est le seul pop théorique —
  à juger en Play (§7.4), levier = relever le seuil LOD2 buisson si
  Dave le voit, au prix de draw calls forêt.
- **Ombres** : 1 directionnelle Soft par scène, points/spots sans
  ombres partout ; audits Blueprint signalent `shadowDistance` URP
  > 70 m (cible Moyen) — l'asset URP vit sur le PC, à vérifier/régler
  là (§7.4), pas à l'aveugle ici.
- **Risques connus inchangés** (détail `Docs/perf-rtx3050-20261216.md`) :
  draw calls réels jamais mesurés au Profiler ; kits équipement
  55-70 k tris ; 328 textures NPOT ; `Resources` ~2 383 fichiers
  embarqués au build ; **1 736 fichiers Assets sans `.meta`** (défauts
  d'import PC, GUID à figer là-bas, jamais créés ici) ; 28 groupes de
  gros doublons > 200 Ko (~21 Mo disque, surtout modelsheets Concept
  ×2 et tenues PNJ/archétype — hors build si non référencés, sauf
  `ciel_aubelia_panorama.png` présent aussi dans `Resources`, 1,15 Mo
  embarqués en double : candidat nettoyage sûr après vérif références).
- 127 méthodes Update/Late/FixedUpdate runtime (112 le 16 déc.) : coût
  à confirmer au Profiler avant tout throttle (vent/nameplates =
  visuel validé par Dave).

## 4. Compilation et scènes BuildSettings

- **Aucune compilation Unity possible ici** (pas d'Unity, pas de
  dotnet/mono dans la VM ce soir) : syntaxe du fichier touché vérifiée
  par équilibre d'accolades seulement. Console 0 erreur = première
  étape checklist PC, avant tout Play.
- **BuildSettings attendus : 34 scènes en tête** — `T5Accueil` +
  27 scènes de jeu + 6 intérieurs — inscrites par
  `ConstruireJeuCompletT5.InscrireBuildSettings` (conserve les
  prototypes de Dave après). Localement aucune n'existe : impossible
  de vérifier l'état réel sans le PC. Risque classique : un builder
  partiel (T2/T3/T4/intérieurs) relancé seul réécrit sa part — après
  tout rebuild partiel, relancer l'inscription complète ou vérifier
  la liste (§7.1).
- Chargements par nom (`LoadScene("T1VilleAbords")`, `T2Foret`,
  `T2Crypte`, défilés Blueprint…) : exigent entrées **activées** —
  une scène décochée dans BuildSettings = téléporteur mort silencieux
  côté joueur. À cocher dans la checklist.

## 5. Menus maîtres

263 `MenuItem` éditeur au total — c'est le vrai risque d'usage, pas le
code. Les entrées à utiliser, et elles seules, pour la finition :

1. `Aubelia/Blueprint/TOUT APPLIQUER (toutes les scènes)` — menu maître
   demandé par Dave : 27 scènes, sauvegarde par scène, journal daté,
   termine sur `T5Accueil`. QA lecture seule en batchmode
   (`QaToutesScenes`, pas de menu, volonté de Dave).
2. `Aubelia/…/Construire le jeu complet T5` (`ConstruireJeuCompletT5`)
   — rebuild + inscription BuildSettings 34 scènes. **Destructif pour
   les placements manuels non protégés `Dave*`** : backup daté avant
   (§6), jamais en réflexe.
3. Audits : `Aubelia/Blueprint/Lot B — Audit RTX 3050 (scène active)`,
   audits ancrage par lot, `Aubelia/Perf LOD/…` (rapport textures,
   snapshot scène).

Tout le reste (lots A-D par carte, builders T1-T4, « ancien, ne pas
utiliser » déjà étiquetés) = outils de chantier, à ne pas lancer
pendant la validation de sortie. Recommandation polish : renommer le
préfixe des menus de chantier en `Aubelia/(chantier) …` après la
sortie — pas maintenant, ça casserait les habitudes et les docs.

## 6. Sauvegarde, sécurité, plan de backups datés

État code (audit du 16 déc. toujours en place, revérifié ce soir) :
enveloppe SHA-256 + `.bak` sain jamais écrasé par un principal corrompu,
remplacement atomique (`File.Replace`), verrou anti-écrasement (seul le
personnage chargé sauve, sur son emplacement), suppression en deux
temps 15 s, aucune création silencieuse « Voyageur », sidecars T2-T5
fail-closed, flags jamais renommés. Tests hors moteur :
`Tools/tests-securite-sauvegarde` (25/25 le 16 déc. ; non relançables
ici, dotnet absent — à relancer sur PC ou VM équipée).

**Plan de backups datés (à appliquer avant toute session de finition) :**

1. Avant transfert/rebuild/Play de validation : copier
   `%USERPROFILE%\AppData\LocalLow\<compagnie>\<produit>\AubeliaUnity\Sauvegardes`
   vers `Documents\AubeliaBackups\sauvegardes-AAAAMMJJ-HHMM\`, noter les
   MD5 du personnage réel. Jamais de test suppression/corruption sur lui.
2. Avant `TOUT APPLIQUER` ou jeu complet T5 : zip daté de
   `Assets/Scenes/PortComplet/` + `ProjectSettings/` vers
   `Documents\AubeliaBackups\scenes-AAAAMMJJ-HHMM.zip` — **hors
   `Assets/`** (leçon du 17 déc. : un backup de scripts sous Assets =
   erreurs CS0111 en cascade).
3. Avant retrait des WAV fontaine / doublons : copie datée des fichiers
   retirés hors projet, liste dans le journal de session.
4. Garder les 3 derniers backups de chaque type, supprimer les plus
   vieux à la main. Un backup non daté n'existe pas.

## 7. Checklist de validation manuelle complète (PC, une session)

Ordre strict, cocher au fur et à mesure, noter date/heure et verdicts.

### 7.1 Compilation et scènes
- [ ] Backup daté §6.1 + §6.2 fait, MD5 personnage réel notés.
- [ ] Fichiers du manifeste de ce lot transférés, MD5 vérifiés.
- [ ] Unity ouvert : console **0 erreur** (warnings listés, pas ignorés).
- [ ] Build Settings : 34 scènes en tête, toutes **cochées**, `T5Accueil`
      en premier ; prototypes après, décochés ou assumés.
- [ ] `QaToutesScenes` batchmode ou TOUT APPLIQUER : journal 27/27,
      aucune racine Blueprint en double, objets `Dave*` intacts.

### 7.2 Sons — provenance
- [ ] Console sans warning « Boucle synthetisee interdite » en ville
      (sinon : scène fontaine à rebrancher, puis retrait daté des
      6 WAV `Fontaine/Audio/` et re-contrôle références).
- [ ] Crédits en jeu (P → crédits) : 4 pistes MacLeod nommées + CC BY.

### 7.3 Sons — écoute par biome (casque, volumes par défaut)
- [ ] Cinématique → accueil → sélection : musique ville, clics UI nets.
- [ ] Ville place : fontaine 3D qui suit la distance, marché, forge au
      loin ; pas pierre/terre distincts ; aucun pas en l'air/saut.
- [ ] Auberge : musique auberge au niveau de la ville (pas −13 dB),
      foyer, nappes dehors étouffées ; sortie = retour propre.
- [ ] Forge intérieur : `amb_forge` + enclume, pas de musique.
- [ ] Abords/forêt : oiseaux jour, grillons si nuit, rivière 3D,
      pas herbe réguliers (plus de pas muet 1/4), combat = musique
      combat puis retour exploration sans coupure.
- [ ] Falaises : vent dominant. Crypte : silence musical, gouttes,
      torches. Mines : `amb_caverne`, lave, aucun oiseau sous terre.
- [ ] Élémentaire : village = musique ville, dehors = exploration,
      sanctuaire = silence.
- [ ] Sorts : terre au même niveau que feu/glace/foudre (plus de
      tonnerre de sol dominant) ; impact centré monstre, swing lanceur.
- [ ] Réglages volumes (général/musique/ambiance/effets/interface) :
      chaque curseur agit, persiste après relance.

### 7.4 Performance RTX 3050 (Moyen, 1080p, VSync, plafond 60)
- [ ] Asset URP : `shadowDistance` ≤ 70 m en Moyen, SRP Batcher actif.
- [ ] Profiler + Stats aux 8 points chauds de
      `Docs/perf-rtx3050-20261216.md` (place 360°, forêt combat,
      Falaises vue longue, Crypte, Mines boss, village élémentaire,
      intérieur, accueil→ville) : fps moyen/1 % bas, draw calls vs
      budgets, GC/frame ~0, textures résidentes < 700 Mo/zone.
- [ ] Rotation caméra basse en forêt : aucun pop buisson visible
      (~116 m) ni arbre ; horizon tenu aux Falaises/élémentaire.
- [ ] Frame Debugger sur le pire point : shadow pass et transparents
      identifiés avant tout levier.

### 7.5 Sauvegarde et sécurité (personnage jetable seulement)
- [ ] Sélection : 3 emplacements, résumés réels, entrée refusée sur vide.
- [ ] Entrée → HUD = même nom/classe/niveau ; F5 → relance → intact ;
      MD5 des autres emplacements inchangés.
- [ ] Suppression jetable : 2 temps, annulations (RETOUR, changement
      d'emplacement, 16 s), puis confirmation = fichiers partis.
- [ ] Corruption jetable : principal corrompu → restauration `.bak` ;
      principal + `.bak` corrompus → « illisible », aucun écrasement.

### 7.6 Finition sortie
- [ ] Tournée complète ville → Abords → forêt → Falaises/Crypte →
      Mines → élémentaire → éveil 50 sans téléporteur mort ni toast
      d'erreur ; défilés rocheux, aucun rond au sol.
- [ ] 6 intérieurs : entrée/sortie par porte, retour au bon spawn.
- [ ] Paramètres : caméra basse défaut, choix iso/intermédiaire
      sauvegardé ; contraste doux lisible en capture zoom.
- [ ] Build joueur (pas seulement Play) : lancement depuis le build,
      accueil → ville, sauvegarde du build séparée de l'éditeur.

## 8. Défauts — bloquants vs polish

**Bloquants sortie (à prouver/corriger sur PC, rien de nouveau en code) :**
1. Compilation Unity + console 0 erreur jamais prouvées pour l'état
   du 17 déc. (398 C#) — tout le reste en dépend.
2. BuildSettings réels (34 scènes cochées) non vérifiables localement ;
   un rebuild partiel peut les avoir réécrits.
3. Draw calls/fps réels RTX 3050 jamais mesurés au Profiler — budgets
   seulement estimés.
4. WAV synthétisés fontaine encore dans le projet PC : neutralisés,
   mais à retirer après vérif des références sérialisées (règle Dave).
5. Crédits CC BY à voir affichés en jeu (code branché, jamais vu).

**Polish / après verdict :** gains pas/sort_terre à confirmer à
l'oreille ; cull buisson 116 m ; `shadowDistance` URP ; doublon ciel
Resources 1,15 Mo ; 1 736 `.meta` à figer sur PC ; NPOT 328 ; kits
équipement lourds ; WAV Freesound originaux ; pas neige/boue ;
renommage menus chantier ; `Resources` → Addressables (chantier).

## 9. Fichiers de ce lot

- Modifié : `Assets/Aubelia/Audio/Scripts/AubeliaAudioEngine.cs`
  (gain par clip mesuré, clamp volume).
- Nouveaux : `Tools/audio/valider_banque_audio.py`,
  `Docs/audit-nuit-sons-perf-finition-20261217.md` (ce rapport),
  manifeste MD5 daté à côté.
- Tests locaux : validateur audio tout vert ; perf RTX 3050 tout vert ;
  perf/LOD 68 OK ; équilibre accolades du C# touché OK. Aucun Play,
  aucune compilation Unity, aucun fps prétendu.
