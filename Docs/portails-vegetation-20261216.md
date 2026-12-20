# Téléporteurs + végétation simple ville — 2026-12-16

## Diagnostic (prouvé sur le PC, lecture seule)

Dave : ville intermédiaire « beaucoup mieux », ajouter décoration et
végétation simple pour la rendre belle, vivante, réelle. Puis :
« les téléporteurs entre endroits fonctionnent pas ».

Audit GUID des scènes `Assets/Scenes/PortComplet` sur le PC :

- `T1VilleAbords.unity` (42 299 889 octets, modifiée 2026-12-16
  14 h 46) : 9 portails nommés, cercles animés présents
  (log : « 3 cercle(s) de changement de zone »), mais
  `TransitionZoneT2` = 0 référence, `PontEvenementsT2/T3/T4/T5` = 0.
  Seule scène de jeu avec ce trou complet.
- Toutes les autres scènes (T2 forêt/Falaises/Crypte, Mines T3,
  18 cartes T4, 6 intérieurs) ont leurs transitions et ponts.

Cause racine : le lot 13 (sol doux) a fait un **rebuild T1 seul**
après le rebuild jeu complet du lot 12.
`ConstruireSceneT1Complete.Construire()` recrée la scène entière et
ne reposait que les systèmes T1 : les racines additives T2 (transition
Abords → forêt + pont), T3, T4 et T5 ville ont été effacées. Les
cercles visuels (runtime `CielPortailsForteresseAubelia`) sont restés,
mais `portail_foret` n'avait ni transition ni écouteur pour charger
`T2Foret`. Les cercles ville ↔ Abords, eux, n'ont jamais téléporté :
design contigu (on marche par la porte sud), donc cercle décoratif.

## Correctifs préparés localement (9 fichiers, lot packagé)

Archive : `transferts/aubelia-portails-vegetation-20261216.tgz`
MD5 `b70bd6dff7a17154a74b4a0f459d3ea5`, liste et MD5 par fichier dans
`transferts/aubelia-portails-vegetation-20261216-{liste,md5}.txt`.
Aucune scène `.unity`, aucun `.meta`, aucune sauvegarde dans le lot.

1. `Monde/CielPortailsForteresseAubelia.cs` — auto-réparation runtime
   en scène ville : si `PontEvenementsT2` absent, repose
   `AssembleurT2` + pont ville ; branche `TransitionZoneT2` sur
   `portail_foret` (abords → foret, spawn_depuis_abords, trigger
   6 × 3,5 × 2,5 m). Marche sans rebuild sur la scène actuelle.
   Cercles ville ↔ Abords fonctionnels : marcher au centre du cercle
   de la porte sud arrive aux Abords (0, -64,8) face sud ; cercle
   nord des Abords ramène en ville (0, -38) face nord. Rayon serré
   1,45 m (passer à côté ne déclenche pas), anti-rebond 2,5 s,
   recalage au sol, signal zone/minimap/audio via
   `PontEvenementsT1.SignalerEntreeZone`.
2. `IntegrationT1/Editor/ConstruireSceneT1Complete.cs` — correctif
   permanent : le builder T1 repose `PoseSystemesT2.PoserVille()`,
   `PoseSystemesT3.PoserVille()`, `PoseSystemesT4.PoserVille()` et
   `PoseSystemesT5.PoserSceneJeu("ville", …)` avant de sauver
   (poses idempotentes). Validateur T1 renforcé : exige assembleur/
   ponts T2-T5, transition forêt, spawn et trigger — le trou du
   lot 13 échouerait maintenant la validation.
3. `Monde/T2/TransitionZoneT2.cs`, `Monde/T4/TransitionZoneT4.cs`,
   `Monde/T3/TransitionEtageT3.cs` — détection joueur par tag OU
   parent `JoueurT1` ; `OnTriggerStay` réessaie en restant dans un
   cercle ouvert (pont pas encore initialisé = plus de téléporteur
   mort) ; gates fermées exclues (pas de refus en boucle).
4. `IntegrationT2/3/4/PontEvenementsT*.cs` — refus de gate affiché
   en toast en jeu (avant : log console seulement, Dave voyait un
   cercle qui « ne fonctionne pas » sans explication).
5. `Monde/T1/Editor/AgrandirVilleT1.cs` — végétation simple, modèles
   CC0 volumétriques existants seulement, aucun design par code :
   +33 touches basses (0,5 m) — buisson opposé + haie derrière la
   clôture dans chacune des 9 cours du deuxième anneau (allée,
   porche et seuil dégagés), 1 buisson de plus par cluster de
   bordure (5), buissons aux coins sud des 5 potagers (10,
   ouverture centrale libre). Place à fontaine inchangée (règle
   Dave 2026-12-15 19 h 37 : presque sans végétation), chemins,
   rues, anneau, cercles et enseignes dégagés.

## État PC au moment du packaging

Unity ouvert sur le PC de Dave (PID 27436, démarré 2026-12-16
15 h 23 EST), aucun League. **Rien transféré** pour ne pas déclencher
de recompilation pendant son test. Scripts de diagnostic en lecture
seule laissés sur le PC : `C:\Users\darri\diag-portails.ps1` et
`C:\Users\darri\audit-portails.ps1` (à supprimer au prochain passage).

## Protocole dès que le PC est libre

Suivre `Docs/correction-ville-abords-20261216-protocole-pc.md` :
backup daté (sauvegardes + MD5 + lecture seule, scènes avec détection
`Dave*`, fichiers du lot présents avant), fermeture Unity seulement si
aucune scène modifiée depuis l'ouverture GUI (scène T1 modifiée
14 h 46 < démarrage Unity 15 h 23 : pas d'édition détectée à ce
contrôle, revérifier), transfert archive + liste + MD5 (BAD 0),
timestamps forcés, compilation batchmode 0 erreur CS.

Puis, dans l'ordre :

1. Rebuild T1 complète
   (`ConstruireSceneT1Complete.Construire`) — repose décoration +
   racines T2/T3/T4/T5.
2. Validateurs T1 (`QaBatchSoir.ValiderT1`) : nouveau contrôle
   portails inclus, 0 erreur exigée.
3. Play réel par marche (pas téléportation QA) : porte sud ville →
   Abords, Abords nord → ville, Abords sud → forêt, retour forêt →
   Abords, une porte intérieure aller-retour. Captures noms uniques,
   zoom cercles/bottes/étiquettes, logs `[Portails]`.
4. Tournée décoration multi-angles : place presque sans végétation,
   cours, clusters, potagers, porte sud, enseignes, PNJ bottes au
   sol. Comparaison référence place. Défauts nommés.
5. Clôture : MD5 sauvegarde après = avant, lecture seule et `.tmp`
   retirés, Unity rouvert sur `T5Accueil` si approprié.

Note : même sans rebuild, le seul transfert des scripts + redémarrage
Play répare le portail forêt et les cercles ville ↔ Abords
(auto-réparation runtime). La décoration, elle, exige le rebuild T1.
