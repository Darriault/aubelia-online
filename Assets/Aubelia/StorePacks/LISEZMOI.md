# StorePacks — intégration packs Unity Store gratuits (2026-12-16)

Préparé localement **sans PC** : aucun pack Store n'est inclus ici (les
packages sont liés au compte Unity de Dave). Ces scripts ne font rien
tant qu'un pack n'est pas ajouté au compte (0,00 $, sans label
Restricted), sauvegardé (backup + MD5) et importé en sélectif.

## Menus Unity : `Aubelia > Store packs`

| Menu | Effet | Garde-fou |
|---|---|---|
| 0 - Audit des packs importés | Rapport par pack : assets, prefabs, clips, licence | Lecture seule |
| 0 - Importer un .unitypackage en SELECTIF | Fenêtre Unity à cocher/décocher | Rappel backup, un pack à la fois, décocher démos |
| 0 - Ouvrir le protocole Play | `Tools/store-packs-20261216/protocole-play.md` | — |
| ShoreLine eau > 1 - Détecter API ripples | Liste les méthodes Ripple/Wake du pack (reflection) | Aucun appel, aucune dépendance compilée |
| ShoreLine eau > 2 - Scène test rivière | Scène test séparée + trigger `ContactRipplesStoreAubelia` | Fontaine/cascade/maps intacts |
| Rocks montagnes > 1 - Wrappers | Copies Aubelia recolorées gris-bleuté/olive + colliders + catalogue | Originaux intacts, aucune pose |
| Rocks montagnes > 2 - Scène test anneau | Anneau de test, sud bas | Aucune map touchée |
| Village > 1 - Wrappers | Copies palette chaude douce + ancre enseigne/porte + catalogue | Ville/enseignes/placements intacts |
| Village > 2 - Scène test rue | Rue de test échelle portes/joueur | Ville réelle intacte |
| Animations > 1 - Audit clips vs UAL | Durée/boucle/Humanoid/root motion + avatars présents | Lecture seule |
| Animations > 2 - Controller test | Controller jetable + turntable joueur sculpté | Controller UAL validé intouché |
| VFX > 1 - Audit | Prefabs particules, maxParticles, nom cible | Lecture seule |
| VFX > 2 - Copier les choisis | Copies sanitisées vers `Resources/AubeliaVfxStore` | Base CC0 jamais écrasée, colliders off, lumières bornées |

## Outils PC (`Tools/store-packs-20261216/`)

- `backup-avant-import.ps1 -Pack <id>` : Unity fermé, backup daté
  Assets/Packages/ProjectSettings + `manifest-md5.csv` + photo lecture
  seule des sauvegardes LocalLow.
- `verifier-md5.ps1` : intégrité du backup, ou diff avant/après import
  (supprimés doit être 0, aucun asset Aubelia écrasé).
- `rollback.ps1 -BackupPath <...> -Confirme` : restaure le projet,
  état actuel en quarantaine datée, sauvegarde de partie jamais
  restaurée automatiquement.
- `protocole-play.md` : gates Play par pack, verdict de Dave entre chaque.
- `registre-packs.csv` : prix/licence/date/verdict à remplir à chaque pack.

## Règles qui ne changent pas

Aucun design ni son par code ; qualité/logique avant rapidité ;
sauvegarde et placements de Dave intacts ; place presque sans
végétation ; sorts = impact torse monstre, départ à l'arme, bottes
visibles, visage dégagé ; animations Store adoptées seulement si elles
gagnent en zoom contre UAL CC0 ; rien n'est prouvé sans Play sur le PC.
