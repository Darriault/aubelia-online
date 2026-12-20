# Kit UI peint Aubelia — HUD (lot C / audit A, 2026-12-17)

Source : `~/workspace/mmorpg-3d-godot/assets/ui/` (assets image générés et
validés côté Godot, absents d'Unity avant ce lot — voir
`Docs/interface-intense-20261217/comparatif-godot-mmo.md` §5.1).
Copie locale seulement, aucun transfert PC dans ce lot.

Copiés tels quels : `minimap_bezel.png` (128), `portrait_ring.png` (96),
`boss_crest.png` (40), `icon_attack/dodge/parry.png` (128),
`icon_bag/journal/settings/skills.png` (48), `icon_gold.png` (32).

Dérivés par redimensionnement seulement (art intact, code =
découper/redimensionner/aligner/recolorer/intégrer) :
`item_slot.png` 815×797 → 256×250, `panel_background.png` 1542×1058 →
768×527, `title_bar.png` 1920×393 → 1024×210 (depuis `assets/ui/flyff/`).

`masque_cercle.png` : masque alpha circulaire dérivé du bezel (intérieur
du `minimap_bezel`), invisible à l'écran, sert au Mask UGUI de la minimap
ronde.

Non copiés dans ce lot HUD (lot fenêtres) : `flyff/window_frame.png`,
`flyff/tab.png`, `flyff/button.png`, menu Échap (`fond_menu_esc.jpg`,
`menu_*.png`), `parchemin_quetes.jpg`.

Intégration : `CarteAubeliaCommune.SpriteHud/ImageHud/FondPanneauHud`
(9-slice), `HudCombatT1` (anneau portrait, cases item_slot, bandeau
boussole title_bar, rose des vents icon_skills), minimaps T1/T2/T3/T4
(bezel + masque rond + zoom), `QuestHud` (panel_background, toast
title_bar), grandes cartes M T2/T3/T4 (panel_background ; T5 garde sa
palette accessibilité).
