# P0 animations — incantation séquencée, attaque alignée, échec v2 visible — 2026-12-16

Travail **local seulement** (aucun SSH/PC/transfert/Play). Corrige les
P0-1 à P0-3 de `Docs/animations-ville-parallele-20261216.md` dans le
code, en tenant compte de `Docs/animations-effets-store-20261216.md`.
Aucun chiffre gameplay changé (SP, recharges, dégâts, durées
d'incantation du catalogue inchangés ; seuls le **moment** de
résolution et la **durée visible** du geste d'attaque changent).
Non touchés, comme demandé : `PontEvenementsT2.cs`,
`QaPortailsMarche.cs`, `AgrandirVilleT1.cs`, assets CC0/monstres/store,
scènes, sauvegardes, controller asset (il se régénère par le menu
Réparer sur le PC, GUID préservé).

## P0-1 — Échec visible si controller v2 absent/incomplet sur le joueur

`PresentationSculptee.cs` :

- Liste cœur v2 exigée sur le joueur/joueuse : `Vitesse` (Float),
  `Attaque`, `Sort`, `Touche`, `Esquive`, `Atterrissage` (Trigger),
  `Incantation`, `Mort`, `Nage`, `EnLAir` (Bool).
- `ValiderPrefab(prefab, exigerControllerV2)` : appelé avec `true`
  pour le joueur dans `Evaluer`. Paramètres lisibles et manquants →
  candidat invalide, raison explicite
  « controller v2 absent/incomplet, paramètres manquants : … »,
  `Debug.LogError` une fois par message (pas de spam), puis cascade
  normale tenue de classe → base sculptée → **repli sprite intégral**
  (jamais de corps invisible, jamais d'animation à moitié en silence).
- Filet instance dans `Instancier` : sur un prefab asset,
  `animator.parameters` peut être vide et `ValiderPrefab` ne peut pas
  trancher ; sur l'instance ils sont lisibles. Manquant cœur v2 →
  erreur rouge + destruction de l'instance + repli sprite, avant
  tout affichage. Paramètres UAL2 absents (combo/métiers) =
  `LogWarning` visible une fois, sculpté conservé (cœur v2 suffit).
- PNJ inchangés : tolérants, bascule progressive comme avant.

`ValidationAnimationsSculptes.cs` (menu Valider) : les prefabs
`JoueurSculpte`, `JoueuseSculptee`, `Classe_joueur*`,
`Classe_joueuse*` sont validés avec exigence v2 ; contrôle ajouté
des durées/sorties d'attaque (voir P0-3). Un controller réparé
**avant** ce correctif échoue donc au Valider, pas en Play.

## P0-2 — Incantation séquencée (T1 + T2 + T3, donc T4/T5 via extensions)

Séquence désormais, pour `target` / `front` / `self` / `zone` /
`dash` : `DebutIncantation` (nom au-dessus de la tête + anneau aux
pieds + clip `Spell_Simple_Idle_Loop`) tient **toute** la durée
`sort.incantation`, déplacement bloqué, **puis** résolution :
effet d'arme / geste de lancer, projectile parti de l'arme, impact
centré torse, ellipse au sol bottes visibles, traînée dash derrière,
et effet gameplay secondaire (soin, buff, dash physique, zone posée,
dégâts élémentaires T2/T3) au même moment. Avant, début et effet
partaient dans le même appel : `EffetArme` coupait l'incantation
avant la première frame et l'impact précédait le geste.

- `CombatRuntime.cs` (`LanceurSorts`) : file de résolutions en
  attente planifiées à `maintenant + sort.incantation`, vidée par
  `Tick` (déjà appelé chaque frame par JoueurT1 et les extensions).
  Nouveau paramètre optionnel `aResolution` de `Lancer` pour
  l'effet secondaire de l'appelant ; `PlanifierResolution` partage
  la même planification pour le chemin `target` T2/T3 (dégâts
  élémentaires dédiés, jamais en double avec le runtime).
  Sort instantané (`incantation = 0`, dont tous les dash) :
  résolution immédiate, aucun délai inventé.
- `FinIncantation` ajouté au contrat `IPresentateurVfxSorts`
  (implémenté T1, T2, T3 par délégation) : `self`/`zone` coupent le
  bool d'incantation et jouent le geste de lancer **à la
  résolution** (avant : aucun geste de fin, incantation jouée après
  l'effet). `target`/`front` passent par `EffetArme`, `dash` par
  `TraineeDash`, inchangés dans leur placement (règles Dave :
  départ arme, impact torse, pas de gros effet devant le lanceur
  sauf projectile/front déclaré, ellipse plate bottes visibles).
- `JoueurT1.cs` : effet secondaire en callback de résolution ;
  `BloquerIncantation(durée)` exposé aux extensions.
- `ExtensionJoueurT2.cs` / `ExtensionJoueurT3.cs` : chemin `target`
  et autres placements séquencés de la même façon ; blocage
  déplacement pendant l'incantation via `Joueur.BloquerIncantation`
  (avant, un sort T2/T3 laissait le personnage glisser en pose
  d'incantation) ; lancement refusé pendant incantation/attaque T1.
  T4/T5 ne lancent pas de sorts directement (vérifié par grep) :
  ils passent par ces extensions, donc couverts.
- Relances gratuites T3 (écho fidèle, chœur, rune) : rejeu
  **instantané assumé**, sans nouvelle incantation ni blocage —
  c'est l'écho d'un sort déjà incanté ; les séquencer empilerait
  des incantations pendant que le joueur bouge. Documenté en code.

Interruption / mort / cible morte :

- Mort du joueur pendant l'incantation : `JoueurT1` appelle
  `Interrompre()` sur son lanceur, lève le blocage, purge les
  triggers ; T2/T3 s'abonnent à `EvenementsCombatT1.JoueurMort`
  pour interrompre le leur. Aucun effet fantôme après réapparition.
  SP/recharge déjà dépensés le restent (chiffres inchangés).
- Cible morte pendant l'incantation : le geste de lancer joue,
  l'impact est abandonné (`CibleValide` runtime, gardes
  `ImpactCible` T2/T3, recul `frappe_maladroite` T1). Cible morte
  pendant le vol du projectile : pas d'impact visuel ni dégâts sur
  le cadavre (callbacks projectile T1 runtime/T2/T3 gardés).
- Dégâts reçus pendant l'incantation : pas d'interruption (aucune
  règle d'interruption n'existait ; en inventer une changerait le
  gameplay). Le clip Touché peut interrompre visuellement le geste,
  la résolution a lieu quand même — à trancher par Dave si voulu.

## P0-3 — Attaque alignée 0,9 s, purge des triggers, sorties locomotion

Durées mesurées localement dans les FBX (AnimationStack
LocalStop / 46 186 158 000) : `Sword_Attack` **1,533 s** (confirme
le 1,53 s mesuré en Play), `Sword_Regular_B` 0,533 s,
`Sword_Regular_C` 2,000 s, `Spell_Simple_Shoot` 0,500 s,
`Roll` 1,467 s, `Jump_Land` 1,267 s.

`PersonnagesSculptesBuilder.cs` (menu Réparer, idempotent) :

- Vitesse d'état `Attaque`/`Attaque2`/`Attaque3` calculée sur la
  longueur réelle du clip : `speed = clamp(clip / 0,85, 0,75, 2,4)`
  → 1,80 / 0,75 / 2,35, durée visible ~0,85 / 0,71 / 0,85 s.
  Sortie Idle `exitTime 0,85` + fondu 0,12 s = sortie ~0,84 s,
  **avant** la recharge 0,9 s : plus de pose d'attaque qui tient
  0,9 s après le blocage, plus de combo tronqué aux 2/3. La frappe
  gameplay sprite reste à 0,16 s ; le geste accéléré rapproche le
  contact visuel de ce moment (à confirmer en zoom Play).
- Sorties vers `Course` (`Vitesse > 2,9`, bande Jog) dès ~55 % du
  geste d'attaque, 60 % pour Touché/Esquive/Sort, 50 % pour
  Atterrissage : repartir en course ne glisse plus en pose
  d'attaque/one-shot jusqu'à l'exitTime complet.

`PresentationSculptee.cs` (purge anti-coups fantômes) :

- `ResetTrigger` de tous les triggers one-shot à la mort
  (`PurgerTriggersOneShot`, appelée par JoueurT1 et au front
  montant Mort) et du trigger de l'état one-shot à son entrée
  (doublon posé pendant le fondu jeté, pas rejoué à la sortie).
- Garde à la source : `Declencher`/`JouerAttaque` ne posent pas un
  trigger dont l'état est déjà actif ou en cours d'entrée
  (Touché pendant Touché, Esquive pendant Esquive…), ni aucun
  geste one-shot pendant Mort. C'est ce qui mettait les triggers
  en file dans Unity malgré `canTransitionToSelf=false`.
- Atterrissage déclenché seulement depuis un état de base
  (locomotion/saut/incantation) : posé pendant Esquive/Touché, il
  interrompait le geste ou rejouait en fantôme.
- Cadence `Animator.speed = 1` hors états de locomotion : un Touché
  en marche lente ne joue plus à 0,72×, la fin du geste d'attaque
  n'est plus accélérée/ralentie par la cadence de pas.

## Fichiers modifiés (10 code + ce rapport)

- `Assets/Aubelia/PortComplet/Gameplay/CombatRuntime.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T1Combat/JoueurT1.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T1Combat/PresentateurVfxT1.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T2Combat/ExtensionJoueurT2.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T2Combat/PresentateurVfxT2.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T3Combat/ExtensionJoueurT3.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T3Combat/PresentateurVfxT3.cs`
- `Assets/Aubelia/Personnage3D/Sculpte/Integration/PresentationSculptee.cs`
- `Assets/Aubelia/Personnage3D/Sculpte/Editor/PersonnagesSculptesBuilder.cs`
- `Assets/Aubelia/Personnage3D/Sculpte/Editor/ValidationAnimationsSculptes.cs`

MD5 : `Docs/p0-animations-incantation-attaque-20261216-md5.txt`
(chemins relatifs au projet).

## Preuves locales (sans Unity)

- Relecture complète des fichiers avant édition ; grep de cohérence :
  3 seuls implémenteurs de `IPresentateurVfxSorts` (T1/T2/T3), tous
  avec `FinIncantation` ; 3 seuls appelants de `Lancer` (T1/T2/T3) ;
  aucun `DebutIncantation` suivi d'un effet dans le même appel hors
  rejeu gratuit T3 documenté ; T4/T5 sans lancement direct.
- Durées de clips mesurées dans les FBX binaires locaux (parseur
  FBX 7400, AnimationStack) : voir P0-3. `Sword_Attack` 1,533 s
  recoupe la mesure Play de l'audit.
- Équilibre accolades/parenthèses/crochets vérifié sur les 10
  fichiers (hors chaînes/commentaires) ; signatures et appels
  relus un par un.
- **Limite** : aucun compilateur C# ni Unity dans la VM — pas de
  compilation ni de Play prétendus. La première compilation se
  fera sur le PC (protocole ci-dessous).

## Risques / limites nommés

- Controller asset local toujours l'ancien tant que le menu Réparer
  n'a pas tourné sur le PC : c'est précisément ce que P0-1 rend
  visible (erreur rouge + sprite) au lieu de silencieux. Rapatrier
  le controller régénéré en local après le Play reste à faire.
- `Roll` 1,467 s et `Jump_Land` 1,267 s restent longs (exitTime
  0,92) ; les sorties Course atténuent, mais si Dave voit une
  roulade/atterrissage qui traîne, aligner leurs speeds comme
  l'attaque dans un lot suivant — non fait ici (hors P0-3).
- Geste d'attaque accéléré (1,8×/2,35×) : lisibilité à confirmer
  en zoom (contact visuel vs frappe gameplay 0,16 s, bottes/arme).
  Si trop rapide, baisser la cible 0,85 s du builder, pas les clips.
- Cible morte pendant l'incantation T2/T3 : certains effets
  secondaires non-dégâts peuvent encore se poser sur le cadavre
  (marque, texte d'état) ; dégâts/impacts, eux, sont gardés.
- Nom du sort + anneau restent affichés ~0,45–0,5 s minimum par
  les présentateurs, y compris pour les sorts instantanés :
  flash de nom après impact possible sur les sorts à incantation 0.
- Écho/chœur T3 instantanés : nom + anneau + geste dans la même
  frame, assumé (rejeu), à valider visuellement.

## Protocole Play exact (PC de Dave, quand il redonne l'ordinateur)

1. Backup daté + MD5 sauvegardes (lecture seule pendant QA),
   transfert du lot, MD5 BAD=0, Assets Refresh.
2. Compilation : **0 erreur CS** dans la Console. Toute erreur sur
   `FinIncantation`/`PlanifierResolution`/`PurgerTriggersOneShot`
   = un fichier du lot manquant au transfert.
3. Menu **Aubelia > Personnages sculptes > Reparer controller
   animations** (orthographe exacte du menu, sans accents).
   Attendre dans la Console les lignes
   `[Aubelia] etat Attaque speed 1,80 …`, `Attaque2 speed 0,75`,
   `Attaque3 speed 2,35` et le log « Controller sculpte v2 + UAL2 ».
4. Menu **Aubelia > Personnages sculptes > Valider animations v2**.
   Attendre `[Aubelia] Animations v2 OK : …`. Toute erreur
   « duree visible », « sans sortie Course » ou « controller v2 »
   = Réparer pas (re)passé après transfert, recommencer 3–4.
   Ne pas entrer en Play sur un Valider rouge.
5. Play ville/Abords, captures noms uniques, zoom
   pieds/visage/arme, caméra tournée multi-angles :
   - **Incantation target longue** (ex. `tir_de_corniche` 1,2 s
     Fauconnier, ou `enduction_de_braise` 0,5 s Lame des Cendres) :
     nom au-dessus de la tête + anneau aux pieds + clip
     d'incantation pendant toute la durée, déplacement bloqué,
     **aucun** effet/impact avant la fin ; puis geste de lancer,
     projectile parti de l'arme, impact centré torse, dégâts
     au-dessus du monstre. Bottes visibles, rien devant le lanceur.
   - **Incantation self** (`petit_soin` 0,5 s sans classe) : nom +
     anneau, puis geste + soin à la fin seulement (PV/nombre vert
     après le geste, pas avant). **Zone** (télégraphe puis clic,
     ex. `grande_inscription` 1,5 s) : disque + réticule séparés,
     Échap/clic droit annule sans coût ; clic confirme → nom +
     anneau pendant l'incantation, ellipse plate au point visé et
     zone active à la résolution, bottes visibles si dedans.
     **Front** (`mur_elementaire` 0,8 s / `bouclier_d_aube_pale`
     0,3 s) : geste d'arme/bouclier à la fin, pas au début.
     **Dash** (`pas_d_arme`) : immédiat, traînée derrière, Roll.
   - **Cible morte pendant l'incantation** : tuer la cible avec un
     autre moyen pendant un cast long → geste joué, aucun impact
     ni dégâts sur le cadavre. **Mort pendant l'incantation** :
     mourir en castant → réapparition sans effet du sort, sans
     blocage, sans geste fantôme.
   - **Attaque de base** : clic répété au rythme de la recharge
     (0,9 s) → combo Attaque → Attaque2 → Attaque3 lisible, chaque
     geste se termine avant le coup suivant, impact torse au
     contact visuel ; un seul clic → retour Idle/Course net, pas
     d'épée en l'air qui traîne ; attaquer puis repartir en course
     (Shift) → sortie en Jog/Sprint sans glisser en pose d'attaque.
   - **Coups fantômes** : dégâts en rafale (Touché répété),
     esquive pendant un Touché, saut+atterrissage en course,
     attaque pendant la mort/réapparition → aucun geste sans input
     à la sortie d'état.
   - **Échec v2 visible** (test négatif, une fois) : avant l'étape
     3 sur un controller non réparé, Play doit montrer le joueur en
     **sprite** avec une erreur rouge « controller v2
     absent/incomplet … Reparer controller animations » dans la
     Console — jamais un sculpté silencieux sans sort/incantation.
     Après Réparer + Valider OK, le sculpté revient.
6. Revérifier MD5 sauvegarde avant de retirer la lecture seule ;
   rapatrier le controller régénéré en local pour que le dépôt
   reflète le jeu.
