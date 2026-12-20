# Audit téléporteurs cercles Flyff/Ragnarok — ville ↔ Abords ↔ forêt

2026-12-16, audit parallèle en lecture seule du prototype local
`~/workspace/aubelia-unity-prototype`. Aucun accès PC, aucun code,
aucune scène, aucune sauvegarde touchés ; seul ce rapport est écrit.
Aucune compilation Unity ni Play Mode sur la VM : tout ce qui suit est
prouvé par lecture de code/données, le verdict reste le Play sur le PC.

État audité : le lot `Docs/portails-vegetation-20261216.md` (archive
`transferts/aubelia-portails-vegetation-20261216.tgz`, MD5 archive et
MD5 des 9 fichiers vérifiés identiques aux fichiers locaux actuels).
`QaPortailsMarche.cs` et `QaBatchSoir.cs` (20 h 32) ne sont **pas**
dans cette archive : à transférer séparément si le protocole les lance.

## Verdict court

- Ville ↔ Abords (cercles locaux) : géométrie et anti-rebond sains sur
  papier, à prouver en Play.
- Abords → forêt : branchement réparé (runtime + rebuild), spawn sûr.
- **Forêt → Abords : P0 probable, boucle de rebond entre scènes.**
  Le spawn en attente `abords/spawn_depuis_foret` n'est consommé par
  personne, et la continuité de sauvegarde renvoie en forêt, où le
  joueur réapparaît dans le trigger du portail retour. À corriger
  avant de déclarer les téléporteurs fonctionnels, et à tester en
  dernier, sauvegarde copiée, prêt à arrêter le Play.

## Carte des téléporteurs (données locales)

| Trajet | Déclencheur | Destination | Gate |
|---|---|---|---|
| Ville → Abords | Cercle `portail_abords` (0, -45), porte sud forteresse, polling rayon 1,45 m, \|Δy\| < 3 m (`CielPortailsForteresseAubelia.VerifierTeleportLocal`) | (0, -64,8), yaw 180° (face sud), recalage sol terrain + 0,15 m, `zone_abords_sud` | aucune |
| Abords → ville | Cercle `portail_ville` (0, -61,5), même polling | (0, -38), yaw 0° (face nord), `zone_fontaine` | aucune |
| Abords → forêt | `portail_foret` (2, -146), `TransitionZoneT2` + trigger 6 × 3,5 × 2,5 m (x -1..5, z -147,25..-144,75) | Scène `T2Foret`, spawn `spawn_depuis_abords` (-58, 0), yaw 90° | aucune (`gate=""` forcé runtime et builder) |
| Forêt → Abords | `portail_abords` forêt (-62, 0), yaw 270°, trigger monde x -63,25..-60,75, z -3..3 | Scène `T1VilleAbords`, spawn visé `spawn_depuis_foret` (2, -143) — **voir P0** | aucune |
| Forêt → ville (raccourci) | `portail_ville_raccourci` (-54, -38) | `spawn_joueur` ville (0,5, -4,5) | aucune |

Sources : `Monde/T1/DonneesAncragesT1.cs`, `Monde/T1/PlanVilleVasteT1.cs`
(`PorteSud` 0,-45), `Monde/T2/DonneesAncragesT2.cs`,
`Monde/CielPortailsForteresseAubelia.cs` lignes 189-292.
Attention : `Monde/RegistreZonesAubelia.cs` est périmé pour ce sujet
(coordonnées locales anciennes, gate Crypte vide, gate élémentaire
absente) — ne pas s'en servir pour les tests, les ancrages T1/T2 font foi.

Cercles visuels : 3 anneaux `zone_disc` diamètres 4,6 / 3,25 / 1,95 m
en contre-rotation, motes dorées, étiquette destination
(`ZoneCible` de l'ancrage), tri 4-7 sous les personnages. Le rayon
fonctionnel ville/Abords (1,45 m) est plus petit que l'anneau externe
(2,3 m de rayon) : marcher sur le bord du cercle visible ne téléporte
pas, il faut le centre. À juger en Play avec Dave : lisible façon
Flyff/Ragnarok ou frustrant ?

## P0 — Retour forêt → Abords : boucle de rebond (lecture de code)

Chaîne exacte :

1. En forêt, `TransitionZoneT2.Demander()` émet l'événement ;
   `PontEvenementsT2.SurTransition` pose `_zoneEnAttente="abords"`,
   `_spawnEnAttente="spawn_depuis_foret"`, appelle `_coord2.Sauver()`
   puis `LoadScene("T1VilleAbords")`. La sauvegarde écrit la zone
   **source** : `CoordinateurT1.Sauver` prend `PositionJoueur.ZoneId`,
   qui vaut `foret` en mode complet, et la position dans le trigger.
2. En scène T1, `PontEvenementsT1` (ordre 500) s'initialise avant
   `PontEvenementsT2` ville (ordre 700, dépendances strictement plus
   nombreuses) et téléporte le joueur à la position sauvée — des
   coordonnées forêt dans la scène ville — avec `ZoneId="foret"`.
3. `PontEvenementsT2.PlacerJoueur` (mode ville, `zoneId="ville"`) ne
   consomme le spawn en attente que si `_zoneEnAttente == zoneId`,
   donc `"abords" == "ville"` est faux : `spawn_depuis_foret` n'est
   jamais appliqué. Aucun autre pont ne lit ces statiques T2.
4. La branche continuité voit `zoneSauvee="foret"` et recharge
   `T2Foret` à la position sauvée, c'est-à-dire **dans le trigger**
   de `portail_abords` forêt. Nouvelle scène = anti-rebond remis à
   zéro, `OnTriggerEnter`/`OnTriggerStay` redéclenche la transition
   vers T1, qui redirige en forêt… boucle de chargements de scène
   jusqu'à arrêter le Play, sauf si le joueur sort du trigger pendant
   les quelques frames en forêt.

Le raccourci forêt → ville échappe au bug (`_zoneEnAttente="ville"`
correspond au pont ville) ; falaises/crypte → forêt aussi
(`"foret"` = pont forêt). Seul le retour vers les Abords casse,
parce que ville et Abords partagent une scène mais pas un `zoneId`.

Correctif minimal suggéré (non appliqué, audit lecture seule) : dans
`PontEvenementsT2.PlacerJoueur`, en mode ville, traiter
`_zoneEnAttente` valant `"abords"` ou `"ville"` comme une arrivée
dans cette scène : téléporter sur `_spawnEnAttente`, poser
`ZoneId`/`ZoneActuelleId` à `zone_abords_sud` (ou `zone_fontaine`),
signaler la zone, effacer l'attente, et court-circuiter la branche
continuité. Alternative complémentaire : dans `SurTransition`,
écrire la zone cible dans l'état avant `Sauver()` pour qu'une
sauvegarde ne décrive jamais la zone qu'on vient de quitter par un
portail. Ajouter un garde anti-boucle (refuser deux chargements de
la même paire de scènes en < 3 s avec log explicite) serait un filet
utile, pas un substitut.

## Anti-rebond et spawns : mesures

- Ville → Abords : arrivée (0, -64,8) à 3,3 m du centre du cercle
  retour (0, -61,5), rayon 1,45 m : rester immobile après l'anti-rebond
  de 2,5 s ne renvoie pas en ville. L'ancre `spawn_depuis_ville`
  (0, -63) n'est pas utilisée par le téléport local (arrivée 1,8 m
  plus au sud) — cohérent mais deux vérités à garder alignées.
- Abords → ville : arrivée (0, -38) à 7 m du cercle porte sud : sûr.
- Abords → forêt : spawn forêt (-58, 0) à 2,75 m du bord du trigger
  retour : sûr, pas de rebond en restant immobile.
- Retour forêt visé : `spawn_depuis_foret` (2, -143) à 1,75 m du bord
  nord du trigger `portail_foret` (z -144,75) : sûr **une fois le P0
  corrigé**.
- Falaises/Crypte (hors périmètre, contrôle rapide) : spawns à
  2,75 m / 1,75 m des bords de trigger retour : sûrs.
- Anti-rebond local = délai seul (2,5 s), pas d'exigence de sortie du
  cercle : sans danger vu les distances ci-dessus, mais si un futur
  déplacement d'ancre rapproche une arrivée à < 1,45 m du cercle
  opposé, le rebond devient automatique après 2,5 s immobile.
- `TransitionZoneT2` : anti-rebond 2 s par instance, posé **avant**
  l'émission ; `OnTriggerStay` réessaie toutes les 2 s tant que le
  joueur reste dans un portail sans gate. C'est le filet « pont pas
  encore initialisé », mais si le chargement échoue (scène absente
  des BuildSettings, pont jamais initialisé), ça boucle indéfiniment :
  log + `Sauver()` + tentative de `LoadScene` toutes les 2 s. Aucun
  plafond de tentatives ni message joueur dans ce cas.
- Polling ville/Abords en `Update` : à 6,8 m/s (course), traverser le
  diamètre utile de 2,9 m prend ~0,43 s, aucun risque de sauter le
  cercle sauf chute de FPS extrême. `|Δy| < 3 m` autorise le téléport
  en plein saut/chute à travers la porte sud.
- `MoteurPhysiquePersonnage.Teleporter` coupe le CharacterController,
  zéro la vélocité et l'impulsion : pas d'élan conservé après cercle.
  `PointReapparition` est écrasé à chaque téléport local et à chaque
  arrivée T2 : mourir aux Abords/forêt réapparaît au dernier portail,
  pas au spawn de zone — comportement à confirmer avec Dave.

## Gates

- Le trajet ville-Abords-forêt n'a **aucune gate** : un personnage
  niveau 1 peut entrer en forêt (zone 8-20 selon les données T2).
  Si c'est voulu (liberté Flyff/Ragnarok), le noter ; sinon c'est un
  trou de progression, pas un bug de téléporteur.
- Le runtime écrase `gate=""`, `messageRefus=""` et
  `chargerSceneAutomatiquement=false` sur `portail_foret` à chaque
  scan, même si un builder futur y met une gate : la réparation
  runtime doit un jour cesser d'écraser une transition déjà correcte.
- Gates forêt sortantes (falaises `quete:araignee_canopees`, crypte
  `objet:cle_brume`, élémentaire `accordage:glace`) : refus = toast +
  son réel `ui_erreur` depuis le lot, vérificateur fail-closed sans
  pont. Mais `OnTriggerStay` exclut les gates : entrer dans un cercle
  fermé avant l'initialisation du pont affiche un refus, puis rester
  dedans ne réessaie jamais — il faut sortir et rentrer. Même chose
  après avoir débloqué la gate en restant dans le cercle.
- `VerifierGate` retourne faux si le pont n'est pas initialisé :
  refus « fermé » trompeur pendant les premières frames, sans
  distinction « pas encore prêt ».

## Réparation runtime et rebuild T1

- Cause racine déjà prouvée sur le PC (rebuild T1 seul du lot 13) :
  confirmée par le code, `ConstruireT1VilleAbords.ConstruireTout`
  recrée et **sauvegarde** la scène avant que l'intégration repose
  les systèmes. Si une pose additive (T2/T3/T4/T5) lève une
  exception, le fichier de scène sur disque est déjà la version sans
  systèmes : rebuild non atomique, backup de scène obligatoire avant.
- Correctif builder : `ConstruireSceneT1Complete` repose
  `PoseSystemesT2/T3/T4.PoserVille()` + `PoseSystemesT5` avant la
  sauvegarde finale. Poses idempotentes par `RacineFraiche`, mais
  celle-ci ne retire que la **première** racine du nom : un doublon
  préexistant survit à tous les rebuilds.
- Réparation runtime (`ReparierPortailsVille`) : ne repose que T2.
  Sans rebuild, T3/T4/T5 ville restent absents de la scène actuelle
  (continuité Mines/Acte II/endgame toujours cassée en ville).
  Et si `PontEvenementsT2` est absent mais `AssembleurT2` présent
  (état partiel), elle ajoute un **deuxième** AssembleurT2 : double
  livre/carte, double F5, double `SurTransition` (double sauvegarde
  + double `LoadScene` la même frame). Le contrôle devrait porter
  sur chaque composant, pas seulement le pont.
- Scan unique 0,35 s après chargement de scène, `_scanFait` ensuite
  figé : ancrages posés plus tard = cercles et réparation manqués
  pour toute la session dans la scène. Un chargement additif
  redéclenche un scan sur la scène active : racines de cercles en
  double, anciens anneaux figés (références effacées). Probabilité
  faible en chargement Single, à connaître.
- Réparation par nom d'ancre sans contrôle `ZoneId` : le dernier
  `portail_abords`/`portail_ville`/`portail_foret` trouvé gagne.
  Aucun doublon connu dans les données T1 actuelles.
- Étiquettes destination lues depuis `PointAncrageMonde.ZoneCible` :
  si la scène PC ancienne a des ancrages sans ce champ, cercle sans
  étiquette ou étiquette fausse, la réparation ne le repose pas.
- `HauteurSol` local : raycast terrains seulement, repli y=0. Aux
  arrivées (0, -64,8) et (0, -38), un terrain sans `TerrainCollider`
  ni « terrain » dans le nom enterrerait ou ferait flotter le joueur.
- Validateur T1 renforcé : présence seulement. Il ne vérifie ni les
  doublons de ponts, ni `zoneId/modeComplet/spawnDefaut` du pont
  ville, ni `zoneSource/gate`/taille du trigger, ni les positions
  d'ancres contre le plan, ni `T2Foret`/`T1VilleAbords` dans les
  BuildSettings (absents du prototype local, présents seulement sur
  le PC après builder jeu complet), ni la transition retour dans la
  scène forêt. Le trou du lot 13 échouerait, un pont ville mal
  configuré passerait.
- `QaPortailsMarche` : trois faux positifs possibles. Étape 01
  réussit dès que z < -60, y compris en marchant à travers la porte
  sans téléport ; étape 02 dès que z > -45, idem en marchant ;
  étape 04 dès que la scène active est `T1VilleAbords`, y compris
  l'instant transitoire avant le rebond P0 vers la forêt. Elle
  prouve l'étape 03 (scène forêt) et la marche réelle, pas les
  téléports locaux ni le retour. Renforcer : exiger un saut de
  position > 10 m entre deux ticks pour 01/02, et pour 04 exiger
  scène T1 **et** position proche de (2, -143) **et** stabilité 5 s.

## Tests Play exacts (PC, dans l'ordre)

Préparation : backup daté sauvegarde + scènes (protocole existant),
personnage de test ou copie de sauvegarde pour l'étape 7, console
visible, captures à noms uniques. Noter chaque log `[Portails]`,
`[T2] Transition`, `[T2/Intégration]`.

1. **Ville → Abords par le centre** : partir de la place, marcher au
   centre du cercle porte sud (0, -45). Attendu : téléport immédiat
   vers (0, -64,8) face sud, log `[Portails] Teleporteur cercle
   ville -> Abords`, musique/minimap Abords, bottes au sol en zoom.
   Rester immobile 5 s : aucun retour en ville.
2. **Bord du cercle** : revenir en ville (étape 3), repasser à
   ~2 m du centre du cercle (sur l'anneau externe visible, hors
   centre). Attendu actuel : pas de téléport, marche continue à
   travers la porte ; zone Abords signalée par le déclencheur de
   seuil. Verdict Dave : acceptable ou rayon à élargir ?
3. **Abords → ville** : centre du cercle nord (0, -61,5). Attendu :
   arrivée (0, -38) face nord, dans la forteresse, log
   `Abords -> ville`, musique/minimap ville. Immobile 5 s : stable.
   Puis ressortir en marchant à côté du cercle : pas de téléport,
   zone bascule au seuil.
4. **Sprint + saut** : traverser chaque cercle en course, puis en
   sautant dedans. Attendu : téléport dans les deux cas, vélocité
   nulle à l'arrivée, pas de chute ni de glissement.
5. **Abords → forêt** : marcher dans `portail_foret` (2, -146) par
   le nord. Attendu : log `[T2] Transition abords -> foret (spawn
   spawn_depuis_abords)`, chargement `T2Foret`, arrivée (-58, 0)
   face est, bottes au sol, étiquette « Abords » sur le cercle
   retour derrière. Immobile 5 s : aucun rebond. Sauvegarder,
   quitter, recharger : réapparition en forêt à la position sauvée.
6. **Gates forêt (refus lisible)** : sans quête araignée, marcher
   dans le cercle Falaises (62, 12) ; sans clé, cercle Crypte
   (47, 36). Attendu : toast de refus en jeu + son d'erreur, pas de
   chargement, pas de spam en restant dedans ; sortir/rentrer
   réaffiche le refus une fois.
7. **Forêt → Abords (P0, en dernier, sauvegarde copiée)** : marcher
   dans le cercle retour (-62, 0). Attendu sain : arrivée Abords
   (2, -143) face nord, stable 10 s, puis cercle ville fonctionnel.
   Symptôme P0 prédit : éclairs de chargement T1 ↔ forêt en boucle,
   logs de transition répétés — arrêter le Play immédiatement,
   restaurer la copie, appliquer le correctif avant tout retest.
   Ne pas tester ceci avec la seule sauvegarde de Dave.
8. **Raccourci forêt → ville** : cercle (-54, -38). Attendu :
   arrivée place (0,5, -4,5), zone ville, stable. (Isole le P0 :
   si 8 marche et 7 boucle, c'est bien le `zoneId` abords.)
9. **Rebuild T1 puis retest** : après backup et garde `Dave*`,
   `ConstruireSceneT1Complete.Construire`, validateur T1 = 0 erreur,
   vérifier dans la hiérarchie un seul exemplaire de chaque pont
   T2/T3/T4/T5 et d'`AssembleurT2`, puis refaire 1, 3, 5, 7. Le log
   `[Portails] Pont T2 ville absent… repose au runtime` ne doit
   **plus** apparaître après rebuild ; s'il apparaît, le rebuild
   n'a pas reposé la racine T2.
10. **Continuité sauvegarde** : sauvegarder aux Abords sud
    (z < -100), recharger : réapparition aux Abords, pas en ville ni
    en forêt ; idem en ville et en forêt. Mourir aux Abords et en
    forêt : noter le point de réapparition réel (dernier portail
    vs spawn de zone) pour verdict Dave.

## Risques restants nommés

- P0 retour forêt (ci-dessus) : bloquant pour « les téléporteurs
  fonctionnent ».
- Boucle de réessai infinie `OnTriggerStay` si un chargement échoue.
- Doublons de systèmes non détectés (réparation runtime partielle,
  `RacineFraiche` première racine seulement, validateur présence).
- Rebuild T1 non atomique : scène écrasée avant les poses additives.
- Rayon fonctionnel 1,45 m vs cercle visible 2,3 m : ressenti à juger.
- Aucune gate de niveau/quête vers la forêt.
- `PointReapparition` écrasé par les portails : design à confirmer.
- Registre de zones périmé : risque de tests/décisions sur de
  mauvaises coordonnées tant qu'il n'est pas resynchronisé ou marqué.
- Rien de tout ceci n'est prouvé en moteur : compilation, triggers
  réels, hauteurs de sol et étiquettes restent à valider en Play PC.
