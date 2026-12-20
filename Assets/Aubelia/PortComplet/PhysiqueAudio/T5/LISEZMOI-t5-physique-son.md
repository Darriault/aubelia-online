# T5 FINAL — Physique / éléments / son (15 déc. 2026)

Lot exclusif `PhysiqueAudio/T5/`, local seulement, aucun transfert.
Rapport complet : `Docs/port-complet-20261215/t5-physique-son-final.md`.
Règles Dave : vraie physique chaque élément/objet/personnage,
**sons réels seulement** (banque existante de 62 clips, aucun
nouveau, aucun synthétisé, aucun repli qui ment), aucun design par
code. **Unity absent de la VM : aucun Play, aucune compilation
prétendus** — verdict sur le PC de Dave après T1-T4.

| Fichier | Rôle |
|---|---|
| `AuditEvenementsSilencieuxT5.cs` | Audit dédoublonné toutes zones : replis réels branchés, silencieux assumés priorisés P0/P1/P2 |
| `DirecteurAudioT5.cs` | Transitions musique combat/boss/endgame (hystérésis), émetteurs 3D réels, `JouerAudit` |
| `CatalogueObjetsPhysiquesT5.cs` | 18 presets endgame/donjons (masses, frictions, flottabilité logique) |
| `PiegePhysiqueT5.cs` | Pièges physiques : plaque à vrai poids, rocher gravité réelle, dards Rigidbody, herse, télégraphe |
| `DonjonsPhysiqueT5.cs` | 4 donjons + boss-gates mines + sanctuaire/éveil + contrats : objets, pièges, émetteurs, silencieux |
| `CreditsAudioT5.cs` | Crédits complets vérifiés : 62 clips, 4 CC BY obligatoires, 58 CC0, synthétisés interdits |
| `BudgetsAudioPhysiqueT5.cs` | Budgets audio/physique finaux par contexte (RTX 3050), banque mesurée 35 265 864 octets |
| `Editor/ValiderT5PhysiqueSonFinal.cs` | Menu *Aubelia > Port complet > T5 Valider physique-son final* |
| `Outils/valider_t5.py` | Validation statique locale (syntaxe, audit, crédits disque, budgets) |
| `Outils/generer_preuves_t5.py` | Planche schéma chiffré `Captures/t5-20261215/` (pas une capture Unity) |

## Branchement (lots scène/combat/sauvegarde)

1. Poser `DirecteurAudioT5` par zone/donjon : `contexteCalme`
   (Silence crypte/mines/sanctuaire), ancres émetteurs réelles.
2. Combat : `SignalerCoup(boss)` à chaque coup réel, `MortBoss`,
   `ContratAccepte/Termine`, `NiveauOuEveil`, `Defaite`.
3. Objets endgame : `CatalogueObjetsPhysiquesT5.AppliquerPreset`
   sur les modèles posés en scène ; pièges `PiegePhysiqueT5` avec
   corps/art posés, hook `ImpactReel` vers les dégâts combat.
4. Crédits du jeu : afficher `CreditsAudioT5.TexteCreditsJeu()`
   (CC BY obligatoire par piste).
5. Sans pose en scène, rien de T5 ne joue — nommé, pas déguisé.

## Silencieux finaux assumés

Sorts élémentaires et arc (P0), nappe caverne/mines/donjons,
wagonnet, tonnerre, gel/brûlure, cris de boss, musiques par
biome/boss/endgame dédiées, fanfares niveau/éveil/contrat :
détail et priorités dans l'audit. À enregistrer/licencier
CC0/CC BY, jamais synthétiser.
