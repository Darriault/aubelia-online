# Monstres sculptés — branchement gameplay (2026-12-16)

Local seulement, **rien transféré** (parent décide après compilation PC).
Suite de `Docs/monstres-sculptes-20261216.md` : `PresentationMonstreSculpte`
est maintenant branché au spawn, `JouerMort()` appelé à la mort,
`Reinitialiser()` à la réapparition. Aucun changement stats/IA/quêtes/
sauvegarde ; repli sprite intégral si prefab absent/invalide ou réglage
Paramètres « personnages sculptés » coupé.

## Principe (minimal, réversible)
Tous les spawns T1–T5 passent par `MonstreT1.Initialiser` ou
`MonstreT2.Initialiser` (vérifié par grep : bootstraps, directeurs
T1–T5, adds de boss, boss Mines T3, boss élémentaires T4, T5). Le
branchement est donc posé là, pas dans chaque spawner :

- `PresentationMonstreSculpte.Brancher(gameObject, famille, hauteur)`
  (nouveau helper statique) : pose le composant **seulement** si la
  famille est dans la liste blanche `FamillesBranchees` (= les 7
  entrées du builder), sinon retourne `null` et le monstre garde son
  sprite tel quel, sans composant ni log. Réutilisation du même
  GameObject : composant existant reconfiguré (changement de famille =
  ancienne instance détruite ; changement de hauteur seul = ré-échelle).
- Famille dérivée de l'art existant : T1 `Definition.DossierSprite`,
  T2 `Definition.DossierSpriteEffectif` (dérivé d'`ArtGodot`,
  indépendant du repli sprite). Hauteur = `Definition.Hauteur`.
- Évaluation immédiate dans `Initialiser` (après `Anim.Init`, l'enfant
  `Sprite` existe depuis l'`Awake` de `DirectionalSpriteAnimator`) :
  pas de frame en double corps. Seul l'enfant `Sprite` est masqué en
  3D ; ombre de contact, nom/barre, ancres, télégraphes intacts.
- Mort : `Mourir()` appelle `JouerMort()`. Si le sculpté est actif, la
  coroutine de disparition joue le clip 0,9 s (nameplate masquée) puis
  échelle 0, au lieu du rétrécissement ; sinon comportement sprite
  inchangé. Réapparition : échelle restaurée + `Reinitialiser()`
  (état Mort sans transition de sortie dans le controller : le
  `Play("Idle")` de `Reinitialiser` est ce qui en sort — indispensable).
  Adds de boss (`EstAddBoss`, Destroy 0,6 s) : `JouerMort()` est appelé
  avant le Destroy, clip amorcé seulement.
- Boss Mines : `BossMinesT3.AppliquerPresentationBoss` re-`Configurer`
  le sculpté à `HauteurBoss` 3,35 m (la définition spawn à 2,6 m), en
  miroir du re-`Anim.Init` sprite existant.

## Fichiers modifiés (4)
1. `Assets/Aubelia/Monstres3D/Scripts/PresentationMonstreSculpte.cs`
   — `Brancher`/`FamilleBranchee`/`FamillesBranchees`, `Configurer`
   reconfigurable (famille/hauteur), échelle factorisée
   (`AppliquerEchelle` + `_hauteurBounds` mémorisé), `HauteurVol`
   chauve-souris 0,35 m posé par `Brancher`.
2. `Assets/Aubelia/PortComplet/Gameplay/T1Combat/MonstreT1.cs`
   — champ `_sculpte`, branchement fin d'`Initialiser`, `JouerMort`
   dans `Mourir`, clip de mort/réinitialisation dans
   `DisparaitreEtReapparaitre`.
3. `Assets/Aubelia/PortComplet/Gameplay/T2Combat/MonstreT2.cs`
   — idem T1.
4. `Assets/Aubelia/PortComplet/Gameplay/T3Combat/BossMinesT3.cs`
   — re-`Configurer` à 3,35 m dans `AppliquerPresentationBoss`.

Aucune scène, aucun prefab, aucune définition touchés. Réversible :
retirer une famille de `FamillesBranchees` (ou le réglage Paramètres)
revient au sprite partout.

## Familles branchées (prefab à construire par le menu, sinon repli)
| Famille | Où elle spawn | Hauteur |
|---|---|---|
| `slime` | T1 Abords (0,85 m) | définition |
| `slime_seve` | T4/T5 packs | définition |
| `slime_poussiere` | T2 Crypte, T3 Mines, T4/T5 | définition |
| `slime_cristal` (+ élite) | T2 Crypte, T3 Mines, T4/T5 | définition (élite plus grand) |
| `chauve_souris` | T2 Falaises/Crypte, T3 Mines, T4/T5 | 0,7 m + vol 0,35 m |
| `veilleur_brume` | T2 boss Crypte (proxy squelette) | 2,6 m |
| `gardien_profondeurs` | T3 boss Mines (proxy dragon, re-échellé 3,35 m) ; **aussi boss T4** réutilisant l'art gardien (2,8 m) | définition / 3,35 m |

## Non branchées et pourquoi
Lapin, gobelin (+ ramasseur), loup, dryade, loutre, araignées
(canopées/mère/petite), rat, scarabée, géant, maître de brume, boss
élémentaires signature : aucun prefab construit (candidats CC0 / art
Aubelia, voir manifeste) — aucun composant posé, sprite intégral.
Ajouter une famille = construire/valider son prefab + l'ajouter à
`FamillesBranchees` (une ligne).

## Validation statique faite (pas de Unity sur la VM)
- Grep : tous les `AddComponent<MonstreT1/T2>` passent par
  `Initialiser` ; aucun monstre posé en scène/prefab.
- Signatures : `Configurer(string, float)`, `JouerMort()`,
  `Reinitialiser()`, `SculpteActif`, `IdFamille` conformes à l'API
  réelle ; états/paramètres du controller builder (Idle/Marche/
  Attaque/Mort, Vitesse/Attaque/Mort) concordent avec la présentation.
- Équilibre accolades/parenthèses des 4 fichiers vérifié par script.
- Aucun asmdef : `Aubelia.Monstres3D` visible depuis T1/T2/T3
  (Assembly-CSharp), comme `Aubelia.Personnage` déjà référencé.
- **Compilation C# non prouvée** (pas de compilateur Unity ici) :
  à confirmer sur le PC avant Play.

## Risques / à vérifier en Play (PC de Dave)
1. **Prérequis** : menu *Aubelia > Monstres sculptes > Construire
   prefabs* puis *Valider* — sans prefabs, tout reste en sprite
   (log « Repli sprite monstre … prefab absent », une fois par famille).
2. Yaw 180° par défaut : modèle possiblement de dos (0/180 selon FBX),
   à calibrer par famille, tournée multi-angles + zoom.
3. Échelles sur bounds : slime 0,85 m (bounds inclut-il l'attaque ?),
   chauve-souris envergure vs hauteur 0,7 m + vol 0,35 m (nameplate à
   1,04 m, corps possiblement au-dessus), veilleur squelette étiré à
   2,6 m, dragon boss à 3,35 m dans l'arène Mines.
4. Clip de mort tronqué à 0,9 s avant disparition (durées Death
   inconnues) ; adds de boss détruits à 0,6 s.
5. Boss T4 en proxy dragon (art gardien réutilisé) : verdict Dave —
   exclusion facile si refusé (famille + zone).
6. Flash de dégâts reporté sur matériaux FBX d'origine (`_BaseColor`
   URP supposé), ombre portée 3D + ombre de contact sprite superposées.
7. Réglage Paramètres coupé/rallumé en jeu : bascule sprite↔3D sans
   double corps, y compris pendant la mort/réapparition.
8. Comparaison côte à côte références (Ragnarok/Corepunk, palette
   Aubelia) avant tout verdict visuel : matériaux Quaternius bruts,
   variantes slime non recolorées.
