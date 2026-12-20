# Lot 2026-12-17 — vanne écluse, animations Store, environnement vivant

Demandes Dave (2026-12-17 08:10) : corriger la porte random en forêt
(contre la montagne, réaliste, ne mène nulle part), intégrer toutes
les animations Store, passe environnement/détails/décors, maps
vivantes pas vides.

## Fait, transféré et prouvé en Play sur le PC de Dave

- Backup avant lot : `Backups\lot-20261217-avant-20261217-081705`
  (228 fichiers scènes + AubeliaSculpte). Sauvegarde en lecture seule
  pendant QA, MD5 identiques avant/après (personnage
  19ab41505b2888be27d42554a51754f0), lecture seule retirée à la fin.
  Unity laissé ouvert sur T5Accueil.
- **Vanne écluse** : l'ancienne porte à (24,26) dans l'herbe a
  disparu. Écluse enjambant le canal de sortie du bassin à z=30
  (axe rivière x=36,42) : piliers pierre dans les berges, pelle bois
  verticale dans l'eau, poutre, volant Ø1,4 m à jante sur plateforme
  pierre rive ouest au bout du sentier, culées rocheuses fusionnées
  au massif, canal de dérivation en terrasses bordé de pierres avec
  flaques résiduelles vers une bouche de tunnel sombre dans la
  montagne (26,6/37,6), panneau latéral hors axe. Ancrage poi_vanne
  (29,9/28,2) et interactable « Tourner la vanne » déplacés, refs
  VanneRiviereT2 OK (zoneEau déjà null avant, ShoreLine). Vanne
  détournée de Dave inchangée (lit sec).
- **Animations Store toutes activées par défaut** : mapper Humanoid
  menu 26 régénéré, controller copie complète
  PersonnageSculpteStoreHomme/Femme (speeds recalibrées, fini
  Attaque2 3,47 s), 9 états Store (Incantation/Sort Kevin, combo
  Attaque/2/3 DoubleL, Blocage, Touche, ToucheFort, Mort), 15 états
  UAL gardés (locomotion/nage/saut/métiers, aucun équivalent Store
  prouvé), hook runtime joueur+joueuse+tenues Classe_*, bascule
  Paramètres > Personnages Store/UAL, repli UAL auto. Preuve Play :
  journal tournée controller=PersonnageSculpteStoreHomme
  avatarHuman=True à tous les points, captures incantation bras
  levés et attaque épée. PNJ dialogue DoubleL non branché (pas de
  signal dialogue, plan dans Docs/store-animations-activation-20261217).
- **Environnement vivant** : couche additive idempotente sur les
  27 scènes (ville/Abords, forêt/Falaises/Crypte, Mines x5, T4 x18),
  props de cour, nature de bordure/lisière/alignement chemin, rives,
  feux de camp, particules biome, exclusions place/chemins/
  clairières/portails/spawns/portes, budgets tris. Itérations :
  ville 0→77→55→91, forêt 26→81 (cause : terrain nommé
  « …lit de rivière carvé » rejeté comme eau partout), marais
  3→101, lac 2→122, Val de Givre/Braise 223-224, Crevasse/
  Fournaise/Champs 122, Crypte 84, Mines 55-70, branches 39-56.
  Place fontaine dégagée, aucun chemin bouché vu en tournée.

## Captures

- Planche : Captures/lot-20261217/planche-lot-20261217-0855.jpg
- Tournées Play PC : Captures/tournee-lot-20261217-20261217-082534
  (13 pts), -083629, -084312, -084939 (10 pts) ; copies JPG locales
  Captures/lot-20261217-tournee1..4.
- Rapports PC : Captures/lot-20261217-rapport.txt,
  Captures/environnement-vivant-20261217-0849/,
  Captures/reparer-vanne-ecluse-t2-*.txt,
  Assets/Aubelia/StorePacks/Rapports/humanoid-mapping-20261217-082507.md.

## Défauts restants nommés

- Canal/tunnel vanne peu lisibles depuis le sentier sud (derrière
  les rochers ouest) ; écluse elle-même lisible contre le massif.
- Forêt 81 posés mais cadre chemin/clairière encore sobre ; Falaises
  56, branches T4 39-56, ville 91 : densité à juger par Dave en
  marche réelle, perf RTX 3050 non mesurée au Profiler.
- Buisson vert lime préexistant sur neige Val de Givre (décor
  existant, pas la couche env), HUD « Voyageur Niv.1 » = artefact
  chargement direct QA, pas la sauvegarde.
- Grip épée/combo speed ~3 et incantation à juger en zoom par Dave ;
  retour UAL possible dans Paramètres.
- Verdict Dave requis en Play depuis T5Accueil avant autre lot visuel.
