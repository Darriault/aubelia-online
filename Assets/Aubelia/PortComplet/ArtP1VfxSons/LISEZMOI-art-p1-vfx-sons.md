# Art P1 — VFX strips début + évolutions + sons réels de sorts (15 déc. 2026)

Rapport complet : `Docs/port-complet-20261215/art-p1-vfx-sons.md`.
Local seulement, aucun transfert. Aucun design ni son par code.

| Fichier | Rôle |
|---|---|
| `CatalogueStripsVfxAubelia.cs` | 68 strips portés (28 début + 40 évolutions), 37 back/front, échelle/cadence catalogue |
| `PresentateurStripsArtP1.cs` | Impact torse, ellipse back/front bottes visibles, front, dash, marque |
| `Editor/ValiderArtP1VfxSons.cs` | Menu *Aubelia > Port complet > Art P1 Valider VFX et sons de sorts* |
| `manifeste-strips-debut.json` | 28 strips / 300 frames, MD5 des sources Godot |
| `Outils/importer_strips_debut.py` | Découpe strips Godot → frames Unity (pixel-exact, GUID déterministes) |
| `Outils/preparer_sons_sorts.py` | 16 clips réels CC0 sorts/arc/caverne (découpe, mono, −3 dBFS) |
| `Outils/generer_preuves_placement.py` | Planche + GIF composites étiquetés monstre visible |
| `manifeste-strips-evolutions.json` | 40 strips évolutions / 552 frames, MD5 des sources Godot |
| `Outils/importer_strips_evolutions.py` | Découpe strips évolutions Godot → frames Unity (pixel-exact) |
| `Outils/generer_preuves_evolutions.py` | Planches placement/contact 40 + 3 GIF composites monstre visible |
| `Outils/valider_art_p1.py` | Validation statique du lot (852 frames, couverture 142/142, Unity absent) |

Branchements hors lot : présentateurs T1/T2/T3 (délégation Art P1,
tous les sorts actifs/ultimes portés, repli = filet de sécurité), carte audio (registre 78 clips,
événements `sort/<élément>`, `combat/arc`, `nappe/mines`), audit/
directeur/crédits/budgets T5 (P0 sorts/arc fermé, ombre silencieuse
assumée), `Audio/CREDITS-AUDIO.md` section Art P1.
