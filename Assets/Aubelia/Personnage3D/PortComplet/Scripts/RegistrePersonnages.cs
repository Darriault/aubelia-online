// Aubelia - Port complet Unity, lot Personnages 3D (2026-12-15).
// Registre data-driven: la parite Godot (12 modeles joueur, 14 PNJ,
// 4 maitres, 14 monstres, 6 kits x 11 slots) vit dans
// PortComplet/Donnees/registre-personnages.json, pas dans le code.
// Le builder editeur (PortCompletPersonnagesBuilder) lit le meme fichier.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.Personnage3D.PortComplet
{
    [Serializable]
    public class EntreePersonnage
    {
        public string id;
        public string sprite_godot;
        public string mesh_unity;
        public string statut;
        public float echelle = 1f;
        public bool ancre_style;
    }

    [Serializable]
    public class EntreeKit
    {
        public string id;
        public string[] slots;
        public string statut;
        public string regle;
    }

    [Serializable]
    public class RegistreData
    {
        public string version;
        public EntreePersonnage[] modeles_joueur;
        public EntreePersonnage[] pnj;
        public EntreePersonnage[] maitres;
        public EntreePersonnage[] monstres;
        public EntreeKit[] kits_equipement;
        public string[] animations;
    }

    public static class RegistrePersonnages
    {
        static RegistreData _data;
        static readonly Dictionary<string, EntreePersonnage> _parId = new();

        public static RegistreData Data => _data;

        public static bool Charger(TextAsset json)
        {
            if (json == null) { Debug.LogError("[Aubelia] Registre personnages: JSON manquant."); return false; }
            _data = JsonUtility.FromJson<RegistreData>(json.text);
            _parId.Clear();
            foreach (var liste in new[] { _data.modeles_joueur, _data.pnj, _data.maitres, _data.monstres })
                if (liste != null)
                    foreach (var e in liste) _parId[e.id] = e;
            Debug.Log($"[Aubelia] Registre personnages {_data.version}: {_parId.Count} entrees, " +
                      $"{_data.kits_equipement?.Length ?? 0} kits.");
            return true;
        }

        public static EntreePersonnage Chercher(string id) =>
            _parId.TryGetValue(id, out var e) ? e : null;

        public static bool EstPret(string id)
        {
            var e = Chercher(id);
            return e != null && !string.IsNullOrEmpty(e.mesh_unity);
        }
    }
}
