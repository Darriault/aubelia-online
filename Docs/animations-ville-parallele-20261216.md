# Audit animations personnages + ville intermédiaire — 2026-12-16

Audit local en lecture seule (instantané ~15 h 35–15 h 41 EST, pendant
que des lots parallèles ajoutaient UAL2 et des assets CC0 : leurs
fichiers ont été relus quand ils touchaient les animations, le reste
n'est pas audité). Aucun accès PC, aucun code/scène/sauvegarde touché ;
seul ce rapport est écrit. Aucun Play Unity dans la VM : les défauts
ci-dessous sont prouvés par le code/la géométrie ou nommés « probable
en Play » quand seul le moteur peut trancher.

Abréviations de chemins :

- `BUILDER` = `Assets/Aubelia/Personnage3D/Sculpte/Editor/PersonnagesSculptesBuilder.cs`
- `PRES` = `Assets/Aubelia/Personnage3D/Sculpte/Integration/PresentationSculptee.cs`
- `VALID` = `Assets/Aubelia/Personnage3D/Sculpte/Editor/ValidationAnimationsSculptes.cs`
- `AGRANDIR` = `Assets/Aubelia/PortComplet/Monde/T1/Editor/AgrandirVilleT1.cs`
- `PLACE` = `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruirePlaceVilleT1.cs`
- `CADRE` = `Assets/Aubelia/PortComplet/Monde/NatureP1/Editor/VegetationCadreVilleT1.cs`
- `NATURE` = `Assets/Aubelia/PortComplet/Monde/NatureP1/Editor/NatureVolumetriqueP1.cs`

## Verdict

La direction est bonne (vitesse réelle en m/s, Walk/Jog/Sprint séparés,
place presque sans végétation tenue, décor simple en bordures), mais
**quatre défauts P0 rendront le prochain Play décevant ou trompeur** si
on transfère tel quel :

1. **L'asset controller local est encore l'ancien** (Idle/Marche/
   Attaque, `canTransitionToSelf: 1`, seuils Vitesse 0,1) : tout le
   nouveau système n'existe que dans le builder. Sans le menu
   « Réparer controller animations » sur le PC, rien ne change en Play,
   et le runtime masque l'échec en silence (paramètres optionnels).
2. **L'incantation ne joue presque jamais** : début et effet sont dans
   le même appel, l'effet annule l'incantation immédiatement.
3. **L'attaque de base dure 1,53 s** contre 0,48 s d'état sprite et
   0,9 s de recharge : coup fantôme ou combo tronqué selon le timing.
4. **Un étal est exactement sous un arbre** (ouest, (-46 ; 2), distance
   0,00 m) et plusieurs décors tombent dans les potagers : le commentaire
   « vérifié hors rues/bâtiments » ne couvre pas décor-contre-décor.

## P0 — à corriger avant transfert/Play

### P0-1. Controller asset périmé + échec silencieux

- `Assets/Aubelia/Personnage3D/Sculpte/Animations/PersonnageSculpte.controller`
  contient toujours 3 états, 2 paramètres (Vitesse, Attaque),
  AnyState Attaque `m_CanTransitionToSelf: 1`, transitions Vitesse
  > 0,1 / < 0,1. Le système v2+UAL2 (24 états, 20 paramètres) n'est
  produit que par `BUILDER:650` (`ReparerControllerAnimations`) lancé
  à la main dans l'éditeur du PC.
- `PRES:610-627` rend chaque nouveau paramètre optionnel : avec
  l'ancien controller, Sort/Touche/Esquive/Nage/EnLAir/Mort/Incantation
  et tout UAL2 sont **silencieusement ignorés**, et `PRES:521-567`
  (`ValiderPrefab`) accepte l'ancien controller (il cherche seulement
  un clip contenant Idle, Walk/Jog et Attack). Dave verrait « rien n'a
  changé » sans aucun log d'erreur.
- Correctif : dans le protocole PC, menu Réparer + Valider **avant**
  Play, et faire échouer `ValiderPrefab` (ou au minimum loguer en
  erreur unique) si un paramètre v2 manque sur le joueur. À terme,
  régénérer l'asset sur le PC et le rapatrier en local pour que le
  dépôt reflète le jeu.

### P0-2. Incantation annulée dans le même appel

- `Assets/Aubelia/PortComplet/Gameplay/CombatRuntime.cs:221-254` :
  `DebutIncantation` puis, immédiatement, `EffetArme` (target/front)
  ou l'effet self/zone/dash. Or `EffetArme`
  (`PresentateurVfxT1.cs:104-113`, idem T2:147-154) appelle
  `TerminerIncantation()` avant `JouerSort()`/`PlayAttack`.
  Résultat : pour target/front, le bool Incantation ne tient pas une
  frame, `Spell_Simple_Idle_Loop` ne joue jamais, seul le geste de
  lancer part — pendant que le nom du sort et l'anneau aux pieds
  restent affichés `incantation + 0,15 s` (`PresentateurVfxT1.cs:95-100`).
  Pour self/zone, l'effet part tout de suite et l'incantation joue
  **après**, sans geste de lancer à la fin. Pour dash,
  `TraineeDash` termine aussi l'incantation (`PresentateurVfxT1.cs:201`).
- Le blocage de déplacement, lui, dure bien `sort.incantation`
  (`JoueurT1.cs:295,449`) : le personnage est figé sans geste
  d'incantation, puis l'impact a déjà eu lieu. C'est l'inverse de
  l'anatomie Torebia (nom + anneau + incantation, puis départ à
  l'arme, impact torse).
- Correctif : séquencer dans `LanceurSorts` — `DebutIncantation`,
  attendre `sort.incantation` (coroutine/tick), puis `EffetArme` +
  projectile/impact. Si le gameplay veut l'impact instantané, retirer
  l'incantation visuelle des sorts instantanés plutôt que la jouer à
  l'envers. Même correctif T2 (`ExtensionJoueurT2.cs:429-430` fait
  Debut+Effet dans le même bloc).

### P0-3. Attaque 1,53 s vs recharge 0,9 s : fantôme ou troncature

- `Sword_Attack` = 1,53 s (mesuré en Play,
  `Docs/personnages-sculptes-20261216/rapport-tournee-ville-20261216.md:22`),
  état sprite `Attacking` = 0,48 s, frappe à 0,16 s
  (`DirectionalSpriteAnimator.cs:218-226`), recharge attaque de base
  0,9 s (`JoueurT1.cs:399-404`). Sortie d'état à exitTime 0,92
  (`BUILDER:506,556`) : le clip tient ~1,41 s + 0,14 s de fondu.
- Enchaîner à 0,9 s : le combo UAL2 (`PRES:373-389`, fenêtre 1,4 s)
  déclenche Attaque2, qui interrompt Attaque aux 2/3 — lisible comme
  combo, mais le premier coup ne finit jamais son geste, et la frappe
  gameplay (0,16 s) précède largement le geste visible.
- Ne pas enchaîner : le personnage reste en pose d'attaque ~0,9 s
  après la fin du blocage, épée en l'air, alors qu'il peut déjà
  marcher (locomotion AnyState seulement via triggers/bools, la
  transition Attaque→Idle attend l'exitTime même si Vitesse monte).
- Pire, tout trigger posé pendant que son état est actif ou qu'un état
  prioritaire tient **reste en file** dans Unity (aucun `ResetTrigger`
  nulle part) : `canTransitionToSelf=false` (`BUILDER:504`) empêche la
  relance immédiate, pas le coup fantôme à la sortie vers Idle.
  Cas concrets : Attaque2/3 posés pendant Mort/Touché, Sort posé
  pendant Mort, Touché répété pendant Touché (dégâts en rafale),
  Atterrissage posé pendant Esquive. À la sortie : geste sans input.
- Correctifs, par ordre : (a) `ResetTrigger` de tous les triggers
  one-shot quand Mort passe vrai et à l'entrée de chaque état one-shot
  (StateMachineBehaviour ou purge dans `PRES` quand l'état courant est
  la destination) ; (b) aligner la durée visible sur le gameplay :
  état Attaque `speed` ~1,7–2,0 et exitTime ~0,8, ou adopter un clip
  UAL2 plus court comme coup 1, puis vérifier en zoom que la frappe
  visuelle tombe près de 0,16–0,25 s ; (c) transition Attaque→Course
  si Vitesse > 2,9 après exitTime partiel, pour ne pas glisser en pose
  d'attaque en repartant.

### P0-4. Décor-contre-décor : étal sous un arbre, intrusions potagers

Mesuré hors moteur sur les positions du code (fontaine (-4,5 ; 3)) :

- **Étal ouest `AGRANDIR:375` (-46 ; 2) = arbre `AGRANDIR:402`
  (-41,5 ; -1) relatif, soit (-46 ; 2) monde : distance 0,00 m.**
  Le tronc (collider capsule 0,42 m) traverse le comptoir/auvent de
  l'étal 3,7 m. À déplacer (l'étal ou l'arbre) d'au moins 4 m.
- Potager sud (10 ; -38) `AGRANDIR:467` : arbre (12 ; -40) à 2,83 m du
  centre, **dans la clôture** ; panneau (7 ; -38) `AGRANDIR:387`
  aussi dans la clôture, sur l'axe des rangées.
- Potager nord (-4 ; 42) : arbre (-8 ; 44) dans l'emprise clôturée.
  Potager est (44 ; 14) : haie de bordure (46 ; 12) dans la clôture.
  Potager nord-ouest (-36 ; 38) : haie (-34 ; 40) dans la clôture.
  Ces haies/arbres « de bordure » ont été recalés au lot 12 sans
  revérifier les potagers posés dans le même builder.
- Cluster nord-ouest (-44 ; 38) `AGRANDIR:523` à 2,00 m de la haie
  (-44 ; 36) : tonneaux/caisses/buissons du cluster dans la haie.
- Correctif : un contrôle décor-contre-décor dans le validateur T1
  (distances minimales arbre/étal/panneau/cluster/potager, emprise
  clôturée des potagers = rectangle ±4,2 m) pour que le prochain
  recalage ne réintroduise pas ce type d'intersection. Aucun
  validateur ville ne contrôle aujourd'hui la végétation/décoration.

## Animations — clips, cadences, transitions

### Ce qui est sain

- Clips exacts UAL1 CC0 même rig, aucun retarget, previews FBX exclus
  (`BUILDER:348-356`), root motion coupé (`PRES` Instancier,
  `applyRootMotion=false`), joueur `AlwaysAnimate`, PNJ
  `CullUpdateTransforms`.
- Bandes physiques cohérentes avec le moteur (marche 4,2 m/s,
  course Shift 6,8 m/s, `MoteurPhysiquePersonnage.cs:33-34`) :
  Walk > 0,35, Jog > 2,9, Sprint > 5,6, hystérésis sur les descentes
  (`BUILDER:536-543`). Le déplacement normal lira en Jog, plus en
  Walk accéléré 1,6×.
- Priorités AnyState explicites et réordonnées (`BUILDER:598-612`) :
  Mort > TouchéFort > Touché > Esquive > Sort > Attaque/2/3 > Poing >
  Lancer > Blocage > Incantation > métiers > Nage > Atterrissage > Saut.

### Cadences : références non mesurées, cadence globale

- `PRES:862-872` : cadence = vitesse/1,7 (Walk), /4,1 (Jog), /6,6
  (Sprint), bornée 0,72–1,28 / 0,78–1,22 / 0,85–1,15. À 4,2 m/s :
  1,02 ; à 6,8 : 1,03. Mais les vitesses natives des clips (longueur
  d'enjambée ÷ durée) n'ont jamais été mesurées : Walk 1,33 s est
  connu, Jog/Sprint non. Si l'enjambée native du Jog vaut 3,4 m/s,
  les pieds glissent de ~20 % en permanence. À mesurer en Play
  (distance parcourue par cycle, zoom bottes) et ajuster les
  références 1,7/4,1/6,6, pas les clips.
- `Animator.speed` est global : Touché, Esquive, Sort, Atterrissage,
  Attaque2/3 ne sont pas dans la condition `cadence = 1`
  (`PRES:863-865`, seuls Attacking/Incantation/Mort/Nage/EnLAir/
  vitesse < 0,35 y sont). Un Touché en marche lente joue à 0,72×
  (ralenti), un Roll en dash rapide à ~1,15×, un Atterrissage en
  sprint accéléré. Correctif : cadence 1 dès que l'état courant n'est
  pas un état de locomotion, ou liste explicite des états one-shot.
- Le joueur ne marche jamais à 1,7 m/s (intention binaire 4,2/6,8) :
  Walk ne sert qu'aux accélérations/décélérations et aux PNJ — or les
  PNJ ville sont statiques (voir plus bas). La bande Walk sera surtout
  vue en transitions, où elle peut donner un pas hésitant au départ.

### Transitions de locomotion incomplètes

- Aucune transition Course→Idle, Sprint→Idle/Walk, Walk→Sprint
  (`BUILDER:536-543`). Arrêt net depuis Jog : la vitesse lissée
  (`PRES:856-861`, réponse 18/s) descend 4,2 → 2,55 en ~30 ms puis
  → 0,18 en ~150 ms, mais les fondus Course→Walk (0,18 s) puis
  Walk→Idle (0,14 s) s'enchaînent : ~0,3 s de pas sur place après
  l'arrêt physique. Même effet au départ (Idle→Walk dès 0,35 avant
  Idle→Course à 2,9, le lissage traverse la bande Walk).
  Correctif : transitions directes Course/Sprint→Idle (Vitesse < 0,18,
  fondu 0,10–0,12 s) et Walk→Sprint, ou blend tree 1D sur Vitesse.
- `interruptionSource = None` partout (`BUILDER:509`) : un trigger
  posé pendant un fondu AnyState (0,05–0,08 s) attend la fin du fondu
  — acceptable, mais combiné aux triggers en file (P0-3) ça empile
  les gestes en retard en combat dense.
- Sortie de tous les one-shots vers Idle seulement (`BUILDER:550-574`) :
  après un Roll/Touché en pleine course, retour Idle puis
  Idle→Course, soit un temps mort visuel jambes arrêtées pendant que
  le corps avance. Ajouter des sorties conditionnelles vers
  Course/Sprint selon Vitesse, ou un blend tree qui absorbe ça.

### Nage, saut, atterrissage, mort

- Nage : seuil unique 0,45 m/s sans hystérésis (`BUILDER:579-584`) —
  en pataugeant à la limite, NageIdle↔Nage peut flip-floper à chaque
  fondu de 0,18 s. Mettre 0,35/0,60 comme la locomotion. Sortie d'eau
  en course : Nage→Idle→Course, même temps mort que ci-dessus.
- Atterrissage : `PRES:920-923` déclenche après **toute** frame en
  l'air dès que `VitesseVerticale <= 0,5` — au sol elle vaut ~0, donc
  le commentaire « vraie chute seulement » est faux : micro-décollage
  sur une marche, un seuil de porche ou le bord de la fontaine =
  `Jump_Land` qui interrompt la course. Capturer la vitesse de chute
  ou la durée en l'air **avant** l'atterrissage et exiger par exemple
  chute > 2,5 m/s ou air > 0,35 s.
- Saut : `Jump_Loop` unique montée+chute, pas de `Jump_Start`
  (présent dans UAL1) : le décollage part directement en pose de
  boucle. Probable en Play : saut « mou » au départ. Ajouter
  Jump_Start en one-shot avant la boucle si le zoom le confirme.
- Mort : `JoueurT1.cs:500-506` pose Mort vrai puis faux dans le même
  appel, avant tout `LateUpdate` : `Death01` ne sera **jamais** vu
  (déjà nommé dans `Docs/animations-effets-store-20261216.md`, confirmé
  ici). Décider : délai de mort visible (1,2–1,8 s, corps au sol,
  puis réapparition) ou retirer l'état. En l'état, c'est du code mort
  qui peut en plus avaler des triggers en file (P0-3).

### PNJ et orientation

- PNJ ville statiques : aucun appelant de `DefinirVitesseManuelle`,
  `Moving`/`VitesseHorizontale` jamais posés pour `PnjT1` — tout le
  monde en Idle, **en phase** (même état par défaut, spawn simultané,
  aucun décalage de cycle dans `BUILDER` Etat ni dans `PRES`).
  Une place avec 6–10 PNJ qui respirent/balancent à l'unisson se
  remarque en caméra basse. Correctif simple : `cycleOffset`
  aléatoire déterministe par id à l'instanciation, ou
  `Animator.Play("Idle", 0, hash(id) % 1)`. À terme, patrouilles
  courtes près des maisons (référence village) plutôt que statues.
- Orientation joueur : rotation racine instantanée
  (`JoueurT1.cs:309,392`, `LookRotation` direct) — snap de 90–180°
  sans pivot, pieds qui glissent en rotation. Lisser le yaw racine
  (vitesse angulaire ~540–720°/s) sans toucher la physique.
- Orientation PNJ : 4 directions cardinales seulement, slerp 10/s
  (`PRES:890-906`) — le PNJ qui suit le joueur du regard pivote par
  quarts de tour. Acceptable en repli sprite, visible en sculpté :
  orienter vers la direction réelle du joueur quand il est proche.
- Armes : un seul geste d'épée pour toutes les classes/armes ; arc,
  bâton, dague n'ont pas de clip dédié (UAL1/UAL2 n'en fournissent
  pas dans les états branchés). Un chasseur qui tire avec
  `Sword_Attack`/`Spell_Simple_Shoot` se verra. Candidats Store déjà
  listés dans `Docs/animations-effets-store-20261216.md` — mais
  retarget Humanoid à prouver, l'Avatar des prefabs est vide
  (`m_Avatar: {fileID: 0}`).
- UAL2 métiers (Blocage, Poing, Lancer, Consommer, Récolte, Bûcheron,
  Coffre) : états et méthodes `PRES:397-407` branchés, **aucun
  appelant** dans le gameplay. `TreeChopping_Loop` est un clip en
  boucle posé en one-shot exitTime 0,92 : si un appelant arrive, il
  faudra un bool ou un redéclenchement, sinon un seul coup de hache.
  Ne pas annoncer ces gestes comme livrés tant qu'aucun système ne
  les appelle.
- Validateur animations (`VALID:40-106`) : paramètres, états, clips
  exacts, AnyState auto-relance — mais pas les transitions/seuils/
  durées/exitTimes, pas `isLooping` des clips *_Loop (aucun `.meta`
  FBX en local : les réglages d'import vivent sur le PC, un réimport
  peut déboucler Idle/Walk/Jog/Sprint/Swim/Jump sans que rien ne le
  signale), pas les doublons d'états/transitions, pas l'état par
  défaut. Étendre avant de s'y fier comme preuve.

## Ville intermédiaire — décoration et végétation simple

### Place : budget tenu, à ne pas rouvrir

- Place pavée r = 7,6 m (`PLACE:56,163-164`), **aucune végétation
  posée par PLACE** dans le disque ; seuls éléments végétaux de la
  place : 4 segments de haie basse 0,55–0,58 m à r = 3,05 m autour du
  bassin (`CADRE:81-95`), 2 arbres de coin à 11,1 m et 19,5 m de la
  fontaine (`CADRE:99-109`), 6 jardinières fleuries de bordure
  (`PLACE:300-312,367-370`, dont 2 à r = 10,1 m). C'est conforme à
  « presque sans végétation, espace de marche d'abord ». Le lot
  décoration simple n'a rien ajouté à la place : correct.
- Réserve : 8 bancs à r = 6,1 m tous les 45° (`PLACE:233-239`) +
  haies à 3,05 m = couloir de marche annulaire d'environ 2 m entre
  bassin et bancs, passages entre bancs ~2,9 m. Lisible, mais dense
  en mobilier ; si Dave trouve la place « meublée », passer à 6 bancs
  avant de toucher à la végétation. Les en-têtes de `PLACE:14-21` et
  `CADRE:19-25` se contredisent sur le « propriétaire unique » du
  budget (jardinières oubliées) : corriger les commentaires pour
  éviter qu'un prochain lot « rééquilibre » à tort.

### Décoration simple (+33 touches) : bonne échelle, répétition visible

- Compte vérifié : cours 9 × (1 buisson opposé + 1 haie) = 18
  (`AGRANDIR:749-764`), potagers 5 × 2 buissons de coin = 10
  (`AGRANDIR:493-499`), clusters 5 × 1 buisson = 5
  (`AGRANDIR:813-817`). Hauteur 0,5 m, modèles CC0 existants, allées/
  porches/seuils dégagés, place et chemins intacts. L'échelle est la
  bonne ; ce qui se verra en Play, c'est la **répétition** :
  chaque cour du 2e anneau a exactement le même kit (3 tonneaux aux
  mêmes offsets, 2 caisses, pile de bois, clôture 2 segments,
  2 buissons symétriques ±4,6 m, 1 haie), seul le sens miroir et les
  yaw changent (`AGRANDIR:679-766`). En tournée multi-angles, 9 cours
  identiques lisent « généré ». Correctif léger : varier par graine
  le nombre de tonneaux (1–3), retirer la pile de bois ou la haie
  une cour sur trois, décaler les buissons de ±0,8 m.
- Le 1er rang (mairie/auberge/taverne/maison/marché) n'a pas reçu la
  décoration simple : clusters tonneaux/caisses de `PLACE:281-296`
  seulement. Asymétrie probable en Play : cours du fond habitées,
  façades de la place plus nues. Ajouter 1 buisson bas + 1 haie par
  façade du 1er rang, hors rues de place et portails.
- Arbres de cour `AGRANDIR:399-419` : 14 arbres à 9–23 m des
  bâtiments, norme d'enceinte 0,71–0,94 — c'est un anneau périmétrique
  près du mur, pas des arbres de cour. L'intérieur entre 1er et 2e
  rang reste sans canopée ; en caméra basse, le fond de ville sera
  vert, le milieu sec. Deux ou trois arbres intérieurs hors rues/
  anneau (vérifiés décor-contre-décor) vaudraient mieux que 14 au mur.
- Haies de bordure `AGRANDIR:422-437` : 11 haies isolées de 1,3 m,
  sans clôture ni bâtiment d'appui pour la plupart — risque « haie
  posée dans le vide » en Play, surtout (46 ; 12), (44 ; -2),
  (-49 ; -8) près du mur. Les adosser (clôture, mur, cluster) ou les
  retirer au profit des cours.

### Colliders et traversées

- Buissons/haies de décoration simple : `rayonCollider = 0`
  (`AGRANDIR:498,758,764,817`) donc **traversables** — le joueur
  marchera dans les buissons de cour et les haies derrière clôture.
  Pour du 0,5 m en bordure c'est défendable, mais les buissons de
  coin de potager sont dans l'ouverture sud : on traversera le
  buisson pour entrer. Mettre un petit collider (0,25–0,35 m) sur
  les buissons de potager/cluster, garder 0 dans les cours.
- Rangées de potager : collider capsule rayon 0,3 m au centre
  seulement (`AGRANDIR:487-488`, `NATURE:745-755`) pour une haie de
  ~2 m : on traverse les extrémités des rangées. Étendre ou accepter
  explicitement.
- Arbres : capsule tronc 0,42 m, canopée traversable — correct.
  Bancs/étals/lampadaires : colliders par boîte/cylindre
  (`OutilsPoseT1.Boite/Cylindre`), donc solides, y compris l'assise
  des bancs (on peut monter dessus par la physique, à vérifier en
  Play : saut sur banc de place).
- Nettoyage final `ConstruireT1VilleAbords.cs:151-194` : toute
  végétation dont les bounds (LOD0+LOD1 encapsulés, bâtiment élargi
  de 0,8 m) intersectent un bâtiment est **désactivée en silence**
  (log du compte seulement). Les buissons/haies de cour à 6,6–6,9 m
  du centre, contre des AABB de bâtiments tournés, peuvent être
  retirés cour par cour de façon imprévisible : la décoration simple
  livrée en Play peut différer du plan sans que personne sache
  lesquelles ont sauté. Loguer les noms retirés et vérifier le compte
  après rebuild (attendu : 33 touches présentes et actives).

### Cohérence du mobilier, lumières, vent

- Deux gammes de mobilier coexistent : banc place 1,55 m / étal place
  auvent 2,5 m / lampadaire place 2,84 m (`PLACE:860-980`) contre
  banc anneau 1,9 m / étal bordure auvent 3,7 m / lampadaire anneau
  3,7 m (`AGRANDIR:820-925`). L'étal de bordure est ~50 % plus grand
  que celui de la place : en tournée, ça lira comme deux villages.
  Aligner sur la gamme place (référence Dave) ou assumer et documenter.
  Rappel règle Dave : bancs sobres, bois simple — les deux modèles
  sont des assemblages de boîtes texturées ; si le rendu Play les
  montre « design par code », les remplacer par les modèles CC0
  village en cours d'import plutôt que raffiner les boîtes.
- Lampadaires : 4 place (intensité 4,5, portée 8) + ceux de l'anneau
  (7, portée 10), tous point lights sans ombres, toujours allumés.
  En plein jour, halos chauds visibles sur les pavés ; en perf URP,
  ~8 point lights sur la place/anneau plus enseignes. Vérifier en
  Play jour/nuit et borner (extinction de jour ou intensité réduite).
- Vent : `VentNature` par plante, amplitude 0,35° arbre / 0,2°
  buisson, phase par position (`NATURE:644-650`,
  `Assets/Aubelia/NaturePeinte/Scripts/VentNature.cs:10-15`) — sommet
  d'arbre 7,5 m déplacé de ~5 cm : vivant sans être intense, phases
  désynchronisées. Correct. Coût : ~100 `Update` de vent en ville
  plus LOD0/LOD1 dupliqués par pose (`NATURE:652-743`) ; acceptable
  sur RTX 3050 si le reste tient, à confirmer au compteur FPS en Play.

## Correctifs prioritaires (ordre suggéré)

1. **Protocole** : Réparer controller + Valider avant tout Play ;
   rapatrier le controller régénéré en local ; erreur visible si
   paramètres v2 absents sur le joueur. (`BUILDER:650`, `PRES:521-567`)
2. **Séquence incantation** : attendre `sort.incantation` avant
   effet/projectile, T1+T2+T3. (`CombatRuntime.cs:221-254`,
   `ExtensionJoueurT2.cs:429-430`)
3. **Triggers** : purge `ResetTrigger` à l'entrée des one-shots et à
   la mort ; durée Attaque alignée gameplay (speed/exitTime) ;
   sorties one-shot vers Course/Sprint selon Vitesse.
   (`BUILDER:504-574`, `PRES:373-410`)
4. **Décor-contre-décor** : déplacer étal ou arbre ouest (-46 ; 2) ;
   sortir arbre/panneau/haies des potagers ; validateur distances
   décor + compte des 33 touches actives après nettoyage.
   (`AGRANDIR:372-392,399-437,464-526`,
   `ConstruireT1VilleAbords.cs:151-194`)
5. **Locomotion** : transitions directes vers Idle depuis
   Course/Sprint ; cadence 1 hors locomotion ; mesurer enjambées
   Jog/Sprint en Play et recaler 4,1/6,6. (`BUILDER:536-543`,
   `PRES:862-872`)
6. **Atterrissage/Nage/Mort** : seuil de chute réel ; hystérésis nage
   0,35/0,60 ; délai de mort visible ou retrait de l'état.
   (`PRES:913-923`, `BUILDER:579-586`, `JoueurT1.cs:500-506`)
7. **Vie PNJ** : décalage de phase Idle par id ; yaw joueur lissé ;
   orientation PNJ continue de près. (`PRES:890-906`,
   `JoueurT1.cs:309,392`)
8. **Ville finition** : varier les kits de cour par graine ;
   décoration simple aussi au 1er rang ; 2–3 arbres intérieurs hors
   rues ; aligner mobilier anneau sur gamme place ; colliders
   buissons potager/cluster. (`AGRANDIR:679-766,820-925`)

## Protocole Play de vérification (PC de Dave, quand il redonne la machine)

- Sauvegarde : backup + MD5 avant/après, lecture seule pendant QA,
  comme d'habitude ; aucun rebuild de scène pour les animations
  (controller en place, GUID préservé), rebuild T1 seulement pour la
  décoration.
- Animations, captures/GIF noms uniques, zoom bottes/visage/arme :
  départ/arrêt net à 4,2 et 6,8 m/s (pas sur place ?), enjambée Jog/
  Sprint mesurée sur 10 m, attaque simple puis enchaînée ×3 puis
  attente (fantôme ?), sort target avec incantation 0,8 s (geste
  avant impact ?), sort self/zone, dash Roll, dégâts reçus en course,
  saut + chute de hauteur, nage arrêt/mouvement à la limite 0,45,
  mort. Comparer côte à côte à la référence (petit personnage, grand
  espace, impact torse) avant de déclarer quoi que ce soit.
- Ville, tournée multi-angles caméra basse + un plan large :
  place (presque sans végétation, couloir bancs), étal ouest, chaque
  potager, 3 cours du 2e rang + façades 1er rang, anneau bancs/
  lampadaires, porte sud. Compter les touches de décoration actives
  dans la hiérarchie et comparer au plan (33). Défauts restants nommés
  dans le rapport de tournée, pas seulement « ça a l'air beau ».

## Limites de cet audit

- Pas de compilation ni Play dans la VM ; durées de clips autres que
  Idle/Walk/Sword_Attack non mesurées (FBX binaire, pas d'outil
  d'extraction local) ; enjambées natives Jog/Sprint/Roll inconnues.
- Les assets CC0 village/montagnes et le rapport
  `Docs/effets-animations-cc0-20261216.md` arrivés pendant l'audit ne
  sont pas audités ; UAL2 l'est seulement pour ses états/transitions.
- Géométrie ville mesurée sur positions du code, pas sur la scène du
  PC : placements `Dave*`, bounds réels des bâtiments et hauteurs de
  sol peuvent déplacer les conclusions de quelques décimètres, pas
  l'étal sous l'arbre (distance 0).
