# Intégration packs Store — préparation locale sans PC (2026-12-16)

TL;DR : tout ce qui peut être préparé sans le PC de Dave l'est — menus
Editor d'import sélectif/audit/wrappers/scènes test pour ShoreLine,
Rocks, Village, Animations et VFX, pont ripples runtime sans dépendance
compilée, scripts PowerShell backup/MD5/rollback, protocole Play avec
gates par pack et registre. Aucun pack n'est inclus (compte de Dave),
aucune scène/sauvegarde touchée, rien n'est prouvé en Play.

## Contexte vérifié localement

- Projet `~/workspace/aubelia-unity-prototype`, Unity 6000.0.23f1.
- Aucun pack Asset Store intégré localement (audit
  `Docs/packs-store-parallele-20261216.md`) : normal et légal, les
  packages sont liés au compte Unity de Dave.
- Base existante réutilisée : adaptateur `VfxStoreAubelia`
  (`Resources/AubeliaVfxStore/`, base CC0 jamais écrasée par les menus),
  eau maison `EauAnimeeAubelia` (cascade/rivière/contact, reste la base
  si ShoreLine est refusé), animations UAL1/UAL2 CC0 déjà branchées
  (le Store ne remplace rien par défaut), prefab
  `Resources/AubeliaSculpte/JoueurSculpte.prefab` pour le turntable.
- Packs visés (prix 0,00 $ vérifiés 15-16 déc. dans les registres,
  à revérifier sur la fiche au moment de l'ajout, label Restricted
  absent) : ShoreLine 432064, Rocks and Terrains 281733, Medieval
  Village Vol.1 374316 (risque fiche 6000.4), Slavic Village 167010
  (repli), Spellcasting 326043 / Melee 165785 / RPG Animations 288783,
  Hovl Magic Effects 247933, Cartoon FX 109565, Particle Pack 127325,
  Magic Circle URP 344984.

## Livré

### Scripts Unity (`Assets/Aubelia/StorePacks/`)
- `Editor/StorePacksAubelia.cs` — catalogue des 11 packs (URL, usage,
  risque, mots-clés de détection), audit lecture seule avec contrôle
  `license.txt`, import `.unitypackage` **interactif sélectif**
  (`ImportPackage(path, true)`) avec rappel backup, fabrique de
  wrappers (copie du prefab, matériaux clones désaturés/teintés palette
  Aubelia, MeshCollider statique), scènes de test séparées.
- `Editor/StoreShoreLineRocksVillageAubelia.cs` — détection API
  ripples par reflection (rapport, aucun appel), scène test rivière +
  trigger de contact ; wrappers Rocks gris-bleuté/olive + catalogue
  taille/triangles/LOD + anneau de test sud bas ; wrappers Village
  palette chaude douce + ancre enseigne/porte + rue de test.
- `Editor/StoreAnimationsVfxAubelia.cs` — audit clips (durée, boucle,
  Humanoid, root motion) vs UAL + avatars présents, controller de test
  jetable + turntable ; audit VFX (maxParticles, nom cible
  `Famille_element`) et copie sanitisée vers `Resources/AubeliaVfxStore`
  (colliders désactivés, lumières bornées, maxParticles ≤ 600, noms
  CC0 existants jamais écrasés).
- `Runtime/ContactRipplesStoreAubelia.cs` — pont ripples sans
  dépendance compilée : au contact personnage/Rigidbody, cherche par
  reflection une méthode Ripple/Wake/SurfaceEffect du pack acceptant un
  `Vector3`, cadence par distance de pas, échec = pont inactif et eau
  Aubelia inchangée. Aucun son, aucun design par code.
- `LISEZMOI.md` — table des 13 menus et garde-fous.

Chaque menu détecte d'abord le pack : absent = dialogue clair avec la
procédure compte/backup/import, **rien n'est créé ni modifié**. Aucun
original du pack n'est modifié (wrappers à côté), aucune scène de Dave
n'est touchée (scènes `StorePacks/ScenesTest/`), aucune sauvegarde lue
ou écrite par les scripts Unity.

### Outils PC (`Tools/store-packs-20261216/`)
- `backup-avant-import.ps1 -Pack <id>` — refuse si Unity ouvert ;
  backup daté Assets/Packages/ProjectSettings (jamais Library/Temp),
  photo lecture seule des sauvegardes `LocalLow\*Aubelia*`,
  `manifest-md5.csv` complet.
- `verifier-md5.ps1` — intégrité d'un backup, ou diff avant/après
  import (ajoutés/modifiés/supprimés ; supprimés doit être 0, alerte si
  `Assets\Aubelia\*` modifié), code de sortie non nul si anomalie.
- `rollback.ps1 -Confirme` — vérifie l'intégrité MD5 avant de restaurer,
  état actuel mis en quarantaine datée (jamais supprimé), sauvegarde de
  partie **jamais** restaurée automatiquement.
- `protocole-play.md` — avant chaque pack (fiche 0,00 $/Restricted,
  backup, import sélectif sans démos, 0 erreur console, diff MD5,
  licence au registre, captures noms uniques) puis gates Play par pack :
  ShoreLine ripples au contact + style vs références ; Rocks
  silhouette/LOD/collision/sud bas ; Village échelle portes/palette ;
  Animations zoom vs UAL + Avatar Humanoid sur copie test ; VFX monstre
  cible visible, impact torse, départ arme, bottes visibles.
- `registre-packs.csv` — 11 lignes préremplies (URL, risques), colonnes
  prix/licence/dates/backup/verdict/captures à remplir sur le PC.

## Limites honnêtes

- **Non compilé, non joué** : Unity absent de la VM. Syntaxe vérifiée
  par relecture et équilibre des délimiteurs seulement ; la première
  ouverture sur le PC doit montrer 0 erreur console avant tout import.
  Les `.meta` seront générés par Unity au premier import du lot.
- Détection des packs par mots-clés de nom/dossier AssetDatabase :
  si un pack s'installe sous un nom inattendu, l'audit le dira
  « non importé » — ajouter le vrai dossier aux `MotsCles` du catalogue.
- API ShoreLine inconnue avant import : le pont reflection couvre les
  signatures `Vector3 (+ float/int/bool)` ; toute autre signature sera
  listée par le menu de détection et branchée alors, sans deviner.
- Chemin projet par défaut des `.ps1` :
  `C:\Users\darri\Documents\Aubelia Online Unity` (paramètre
  `-ProjectPath` si différent) ; dossier de sauvegarde cherché sous
  `AppData\LocalLow\*Aubelia*`, avertissement si introuvable.
- Risques version inchangés : Village fiche 6000.4, Spellcasting
  6000.0.59, VFX fiches 2021/2022 — test un pack à la fois, rollback
  prêt, verdict Play de Dave entre chaque pack.

## Ordre d'exécution sur le PC (quand Dave le redonne)

1. Transférer ce lot, ouvrir Unity, 0 erreur console.
2. ShoreLine : ajout compte → backup → import sélectif → audit →
   détection API → scène test → Play → verdict.
3. Puis Rocks → Village → Animations → VFX, même boucle, registre
   rempli à chaque étape. Aucune pose dans les vraies maps avant
   verdict explicite de Dave.
