# Audit du dossier Documents du PC — 2026-12-19

Lecture seule, aucune suppression. Dossier audité : `C:\Users\darri\Documents`, hors le vrai jeu `Aubelia Online Unity`.

## Résumé

- Vrai jeu `Aubelia Online Unity` : 29,61 Go, 72 583 fichiers (contexte seulement, non audité en détail).
- Tout le reste : **3,32 Go, 118 éléments au premier niveau**. Le problème est surtout visuel : 98 de ces 118 éléments sont des restes de travail Aubelia (backups épars, archives, parts de transfert, scripts/manifestes).
- Espace libre sur C: : 128,3 Go. Aucune urgence d'espace; c'est un ménage de clarté.

## Répartition du hors-jeu

| Catégorie | Taille | Éléments |
|---|---:|---:|
| Projet Godot `Aubelia_Online_3D` | 957 Mo | 1 |
| Backups central `AubeliaBackups` | 825 Mo | 1 (78 sous-dossiers/fichiers) |
| Dossiers transfert/parts (`Aubelia_Online_3D_transfert`, `..._transfert2`, `ville3-parts`) | 636 Mo | 3 |
| Backups épars (dossiers `*backup*` au premier niveau) | 365 Mo | 32 |
| Outil Godot 4.7.2 (dossier extrait + zip) | 267 Mo | 2 |
| Archives de transfert (zip/tgz) | 142 Mo | 14 |
| Parts fondu (`fondu-part-00` à `14`) | 90 Mo | 15 |
| Autre/personnel | 39 Mo | 13 |
| Scripts/manifestes (.ps1/.txt) | 0,6 Mo | 37 |

Plus gros éléments hors-jeu : `Aubelia_Online_3D` 957 Mo, `AubeliaBackups` 825 Mo, `Aubelia_Online_3D_transfert` 261 Mo, `ville3-parts` 190 Mo, `Aubelia_Online_3D_transfert2` 186 Mo, `Godot_4.7.2` 181 Mo, `Aubelia_backup_avant_bundle_20261215-102350` 151 Mo.

## Doublons vérifiés

- Aucun doublon exact (SHA256) parmi les fichiers du premier niveau de plus de 100 Ko.
- Parts qui doublent une archive présente, total des parts exactement égal à l'archive :
  - `fondu-part-*` (90,2 Mo) = `aubelia-fondu-20261214.tar.gz` (90,2 Mo).
  - Parts dans `Aubelia_Online_3D_transfert2` (92,4 Mo) = `aubelia_20261212.zip` dans le même dossier.
  - Parts dans `ville3-parts` (94,9 Mo) = `ville3.tar` dans le même dossier.
- Dans `AubeliaBackups`, 7 groupes de fichiers identiques (SHA256), 44,7 Mo récupérables, dont une scène `T3Mines1_10.unity` en double (43,1 Mo) entre `remplissage-visible-20261218-082934` et `rework-T3Mines1_10-20261217-222435`, plus 6 paires de scènes d'intérieurs sauvegardées deux fois le 17 décembre au soir.
- Godot 4.7.2 existe en dossier extrait (181 Mo) et en zip (86 Mo) : un des deux suffit.

## À garder tel quel

- `Aubelia_Online_3D` (projet Godot de référence) tant que la décision Unity/Godot n'est pas tranchée.
- `AubeliaBackups` récent (17-19 décembre) tant que le jeu n'est pas validé stable par Dave; contient les backups avant rework/cartes/portails.
- Personnel/autre (39 Mo) : non touché.
- `unity-recovery-codes.txt` : contenu non lu; à déplacer dans un coffre/gestionnaire de mots de passe plutôt que le laisser en clair dans Documents.

## Ménage proposé (par niveau de risque, rien fait)

1. **Ranger sans supprimer (gain visuel immédiat)** : créer un seul dossier, par exemple `Documents\AubeliaArchives`, et y déplacer les 32 backups épars, 14 archives, 15 parts fondu, 37 scripts/manifestes et 3 dossiers de transfert. Le premier niveau passerait d'environ 118 à une quinzaine d'éléments.
2. **Suppression à faible risque après ton OK** : les parts qui doublent une archive présente (fondu 90 Mo + transfert2 92 Mo + ville3 95 Mo = 277 Mo) et le zip Godot si le dossier extrait est gardé (86 Mo). Total environ 363 Mo.
3. **Après validation du jeu** : politique de rétention des backups — garder un jalon compressé (par exemple `scenes-nuit-20261217-2048.zip`, 75 Mo) et les backups des derniers jours, archiver ou supprimer les backups par scène du rework du 17 décembre et les doublons d'intérieurs (44,7 Mo de doublons exacts dans `AubeliaBackups`).
4. **À décider** : les dossiers de transfert du 12-14 décembre (636 Mo) sont probablement des étapes de transfert terminées; vérifier `savegame.json` dans `Aubelia_Online_3D_transfert` avant toute suppression, puis archiver ou supprimer.
5. Dossiers vides au premier niveau (`Games`, `RIFT`, `Visual Studio 2022`, `League of Legends`) : probablement recréés par leurs applications, les laisser ou les retirer sans enjeu.
