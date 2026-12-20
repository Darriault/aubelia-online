# Sécurité sauvegarde P0 — implémentation locale (2026-12-16)

**Périmètre : local seulement.** Aucun accès PC/SSH, aucun transfert,
aucun Play, **aucune vraie sauvegarde touchée**. Répond aux audits
`Docs/interface-hud-20261216/` : D-01 (SUPPRIMER en un clic) et
P0-1 (HUD « Voyageur niveau 1 », emplacement chargé incohérent,
risque d'écrasement par F5/autosave).

## TL;DR

- **Suppression en deux temps** : 1er clic arme et nomme le
  personnage, bouton devient « CONFIRMER ? », 2e clic sur le même
  emplacement dans les 15 s supprime. RETOUR, changement
  d'emplacement, création, entrée ou délai dépassé = annulation.
  Le message de résultat n'est plus écrasé par le résumé.
- **Bon emplacement dès l'assembleur** : `AssembleurT1` charge
  l'emplacement choisi à la sélection (PlayerPrefs), plus toujours
  le 1. Le pont T5 n'est plus qu'un filet (recharge seulement si
  l'état est incohérent, log après 5 s d'attente au lieu du retry
  silencieux).
- **Aucune création silencieuse** : emplacement vide/illisible au
  démarrage = message clair + sauvegarde verrouillée. Plus aucun
  « Voyageur » créé/sauvé par l'assembleur.
- **Verrou anti-écrasement/autosave** : seul le personnage
  effectivement chargé (ou nouvellement créé) peut être sauvé, sur
  son emplacement, sous son nom. État par défaut, vide, chargement
  refusé ou identité divergente = F5, autosaves de quêtes et
  cascades T2-T5 bloqués avec raison affichée.
- **Vrais emplacements 1/2/3 à la sélection** : boutons avec résumé
  réel lu dans les fichiers, sélection surlignée, choix persisté au
  clic. Entrée dans le monde refusée sur emplacement vide/illisible.
- **Migration douce** : aucun format de fichier changé, aucune
  fonctionnalité retirée. Les sauvegardes existantes se chargent
  comme avant ; les sidecars T2-T5 absents se posent toujours à la
  première sauvegarde (migration), les existants doivent d'abord
  être chargés pour être réécrits.

## Détail des verrous (défense en profondeur)

1. **Logique pure nouvelle** `SecuriteSauvegardeT1.cs` (sans
   UnityEngine, testée hors moteur) :
   `VerrouSauvegardePersonnage` (états Aucun/Chargé/Nouveau/Refusé),
   `VerrouExtensionSauvegarde` (sidecars T2-T5),
   `ConfirmationSuppressionPersonnage` (deux temps, 15 s, même
   emplacement, usage unique), `EmplacementsAubelia` (1..3, clé
   PlayerPrefs unique `Aubelia.EmplacementChoisi`).
2. **CoordinateurT1** : `NouveauPersonnage` vérifie emplacement
   valide + occupé **avant** toute mutation (fini l'état Voyageur
   laissé en mémoire après un refus, cause C3 de l'audit) ;
   `Charger` en échec verrouille sans changer l'état affiché
   (fail-closed, cause C2) ; `Sauver` contrôle le verrou avant
   toute mutation/écriture — F5, autosave post-quête (planifiée
   seulement si autorisée), portails et cascades T2-T5 passent
   tous par là.
3. **Couche fichiers T1 + sidecars T2-T5** : refus d'écraser un
   fichier illisible/corrompu/version future (même en création
   confirmée — la voie propre est la suppression confirmée), refus
   d'écraser un autre nom en sauvegarde normale, refus de création
   sur emplacement occupé sans confirmation explicite, emplacement
   hors 1..3 refusé (plus de bornage silencieux vers le 1). Le
   `.bak` sain n'est plus écrasé par un fichier principal corrompu
   lors d'une écriture (enveloppe SHA vérifiée avant copie).
4. **Coordinateurs T2-T5** : verrou d'extension chacun + cascade
   fail-closed (si la couche inférieure refuse, le sidecar n'est
   pas touché ; avant, les extensions s'écrivaient même si T1
   échouait). Les ponts T2/T3/T4/T5 marquent l'extension
   chargée/refusée au chargement réel (y compris le cas v2
   auparavant silencieux dans les ponts T3/T4).
5. **Sidecars d'intégration** : flags T2 (`-t2-flags`) jamais
   écrasés s'ils sont d'un autre personnage/illisibles, écriture
   coupée si le verrou T1 est fermé, et enfin inclus dans la
   suppression d'emplacement (orphelin corrigé). Sidecar
   d'intégration T5 : lecture/écriture seulement si l'état est
   cohérent ; `SauverTout` refuse proprement.
6. **Sélection** (`CinematiqueOuvertureT5` + `AccueilT5`) :
   `Resume()` est devenu une lecture pure (avant, résumer un
   emplacement écrivait PlayerPrefs — lister 1/2/3 aurait corrompu
   le choix) ; résumé honnête (évolution affichée, « Sauvegarde
   illisible » distinct de « Emplacement vide ») ; création réussie
   prouvée par le fichier → écran de création fermé, emplacement
   sélectionné et résumé rafraîchi ; suppression verrouille aussi
   le coordinateur d'accueil.

## Ce qui n'a pas changé (migration douce)

- Formats v1-v5, noms de fichiers, enveloppe SHA-256 + `.bak`,
  réglages séparés, garde-fou chemin Godot : inchangés.
- Création, suppression (confirmée), F5, autosaves, migrations de
  sidecars, entrée en ville : toutes les fonctionnalités restent.
- `NomNouveauPersonnage` de l'assembleur : champ gardé (scènes/
  builders existants) mais ignoré, tooltip à jour.
- Cas hérité de l'ancien bug : si PlayerPrefs pointe un emplacement
  vide alors que le personnage réel est sur un autre, l'entrée est
  refusée avec message et rien n'est créé/écrasé ; choisir le bon
  emplacement à la sélection suffit.

## Limites nommées (à valider en Play sur le PC)

- **Aucun Play prétendu** : compilation Unity et comportement en
  scène restent à prouver sur le PC de Dave.
- Boutons d'emplacement posés en rangée au-dessus de la bande basse
  (ancres 0,25/0,50/0,75 × 0,24) : à caler sur capture, l'image de
  sélection contient toujours les personnages factices gravés
  (régénération d'image = chantier visuel séparé, D-05).
- F5 dans une scène avec assembleur T2-T5 mais sans pont ayant
  chargé l'extension : sauvegarde d'extension refusée avec raison
  (log du coordinateur), T1 reste sauvable via l'assembleur T1.
  C'est le comportement sûr voulu, à confirmer comme acceptable.
- Délai de confirmation suppression : 15 s (choix local, ajustable
  dans `ConfirmationSuppressionPersonnage.DelaiSecondes`).

## Tests hors moteur (faits ici)

- **Tests unitaires C# réels** de la logique pure du jeu :
  `Tools/tests-securite-sauvegarde/` compile
  `SecuriteSauvegardeT1.cs` tel quel (dotnet 8, hors Unity).
  Commande : `dotnet run --project Tools/tests-securite-sauvegarde`
  → **25/25 passent** (état par défaut/vide/refusé bloqués,
  identité/slot divergents bloqués, extension non chargée/refusée
  bloquée, migration permise, suppression deux temps : sans
  armement, autre slot, délai, usage unique, désarmement).
  Aucune vraie sauvegarde touchée (états en mémoire seulement).
- **Contrôle syntaxique Roslyn** (`csc.dll` du SDK dotnet) sur les
  19 fichiers C# modifiés/nouveaux : aucune erreur de syntaxe
  (CS1xxx) ; seules les erreurs attendues de types Unity absents
  (CS0246/CS0538) hors moteur. Ce n'est **pas** une compilation
  Unity.
- **Invariants vérifiés dans le code** : plus aucun appel
  `NouveauPersonnage` dans l'assembleur/pont T5 ; plus aucun
  `_autosaveDans = 0.5f` non gardé ; `File.Delete` uniquement dans
  la suppression confirmée de l'accueil (hors AutoTests) ;
  `Resume()` sans écriture PlayerPrefs.

## Fichiers modifiés / créés

Nouveaux :
- `Assets/Aubelia/PortComplet/Gameplay/T1Quetes/SecuriteSauvegardeT1.cs` (+ `.meta`)
- `Tools/tests-securite-sauvegarde/Program.cs`
- `Tools/tests-securite-sauvegarde/TestsSecuriteSauvegarde.csproj`
- `Docs/securite-sauvegarde-p0-20261216.md` (ce rapport)
- `Docs/securite-sauvegarde-p0-20261216-manifeste-md5.txt`

Modifiés :
- `Assets/Aubelia/PortComplet/Gameplay/T1Quetes/AssembleurT1.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T1Quetes/CoordinateurT1.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T1Quetes/SauvegardeT1.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T2Quetes/CoordinateurT2.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T2Quetes/SauvegardeT2.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T3Quetes/CoordinateurT3.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T3Quetes/SauvegardeT3.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T4Quetes/CoordinateurT4.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T4Quetes/SauvegardeT4.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T5Quetes/CoordinateurT5.cs`
- `Assets/Aubelia/PortComplet/Gameplay/T5Quetes/SauvegardeT5.cs`
- `Assets/Aubelia/UI/T5/CinematiqueOuvertureT5.cs`
- `Assets/Aubelia/PortComplet/IntegrationT2/PontEvenementsT2.cs`
- `Assets/Aubelia/PortComplet/IntegrationT2/RegistreFlagsT2.cs`
- `Assets/Aubelia/PortComplet/IntegrationT3/PontEvenementsT3.cs`
- `Assets/Aubelia/PortComplet/IntegrationT4/PontEvenementsT4.cs`
- `Assets/Aubelia/PortComplet/IntegrationT5/AccueilT5.cs`
- `Assets/Aubelia/PortComplet/IntegrationT5/PontEvenementsT5.cs`

Manifeste MD5 : voir le fichier manifeste ci-dessus (à vérifier
après transfert, avant ouverture Unity).

## Procédure de vérification PC (sans écraser la vraie sauvegarde)

1. **Backup daté d'abord** : copier tout le dossier
   `%USERPROFILE%\AppData\LocalLow\<compagnie>\<produit>\AubeliaUnity\Sauvegardes`
   (Application.persistentDataPath) vers un dossier daté hors du
   jeu. Noter les MD5 des fichiers du personnage réel (référence
   « avant »). Ne jamais tester suppression/corruption sur lui.
2. Transférer les fichiers du manifeste, vérifier les MD5, ouvrir
   Unity : **compilation 0 erreur** avant tout Play.
3. Play accueil → sélection : les 3 emplacements affichent les
   vrais résumés (nom/niveau/évolution) ou « Emplacement vide » ;
   cliquer chaque emplacement met à jour le résumé et le surlignage.
4. Sur l'emplacement du personnage réel : ENTRER DANS LE MONDE →
   HUD = même nom/classe/niveau que la sélection (plus de
   Voyageur). F5 → « Partie sauvegardée. », quitter, relancer,
   revérifier. Comparer les MD5 : seul l'emplacement joué a changé,
   les autres fichiers sont identiques à l'étape 1.
5. Emplacement vide : ENTRER refusé avec message, aucun fichier
   créé. CRÉER un personnage jetable dessus → retour sélection,
   résumé à jour, entrée OK, HUD = nouveau personnage.
6. Suppression, **sur le jetable seulement** : SUPPRIMER une fois →
   « CONFIRMER ? » + nom affiché, rien supprimé ; RETOUR annule ;
   réarmer puis changer d'emplacement annule ; réarmer, attendre
   16 s, le bouton revient à SUPPRIMER ; réarmer + CONFIRMER →
   emplacement vide, fichiers v1-v5/flags/sidecar du jetable partis,
   personnage réel intact (MD5 inchangés).
7. Fichier illisible, **sur un jetable recréé** : fermer le jeu,
   corrompre à la main son fichier principal seulement → sélection
   affiche le résumé via `.bak`, entrée OK (restauration backup).
   Recréer un jetable, corrompre principal **et** `.bak` →
   sélection « Sauvegarde illisible », entrée refusée, création
   refusée sans écrasement, suppression en deux temps fonctionne.
   Restaurer ensuite depuis le backup de l'étape 1 si besoin.
8. Autosave : sur le jetable, terminer une quête → sauvegarde auto
   sans erreur ; vérifier que le fichier du jetable a changé et
   aucun autre.
9. Capture de l'écran de sélection pour caler les ancres des
   boutons d'emplacement contre l'image (défaut visuel nommé).
