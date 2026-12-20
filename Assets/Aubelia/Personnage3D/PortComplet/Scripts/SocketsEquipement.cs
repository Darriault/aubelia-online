// Aubelia - Port complet Unity, lot Personnages 3D (2026-12-15).
// Sockets d'equipement: 11 slots (meme liste que les kits Godot
// equipement-kits) attaches aux os du squelette Personnage3D, donc
// chaque piece suit le corps frame par frame dans toutes les animations.
// Les prefabs de pieces sont produits par PortCompletPersonnagesBuilder
// (menu Aubelia > Personnages 3D > Port complet) a partir des OBJ de
// PortComplet/Modeles/Kits/<kit>/ derives des images Godot.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.Personnage3D.PortComplet
{
    public enum SlotEquipement
    {
        Arme, Bouclier, Coiffe, Masque, Armure, Cape,
        Ceinture, Gants, Bottes, Anneau, Collier
    }

    [Serializable]
    public class PieceKit
    {
        public SlotEquipement slot;
        [Tooltip("Nom de l'os porteur (Hips, Chest, Head, Hand_R, ...)")]
        public string os;
        public GameObject prefab;
        public Vector3 decalage;
        public Vector3 rotationEuler;
    }

    [Serializable]
    public class KitEquipement
    {
        public string id;               // braise, voyageur, ...
        public List<PieceKit> pieces = new();
    }

    public class SocketsEquipement : MonoBehaviour
    {
        [Tooltip("Kits disponibles sur ce personnage (remplis par le builder editeur)")]
        public List<KitEquipement> kits = new();

        readonly Dictionary<SlotEquipement, List<GameObject>> _equipees = new();
        readonly Dictionary<string, Transform> _os = new();

        void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                _os[t.name] = t;
        }

        public Transform Os(string nom) => _os.TryGetValue(nom, out var t) ? t : null;

        /// <summary>Equipe un kit complet (remplace les pieces des memes slots).</summary>
        public bool EquiperKit(string kitId)
        {
            var kit = kits.Find(k => k.id == kitId);
            if (kit == null) { Debug.LogWarning($"[Aubelia] Kit introuvable: {kitId}"); return false; }
            foreach (var piece in kit.pieces) EquiperPiece(piece);
            return true;
        }

        public void EquiperPiece(PieceKit piece)
        {
            var os = Os(piece.os);
            if (os == null || piece.prefab == null)
            {
                Debug.LogWarning($"[Aubelia] Socket {piece.slot}: os/prefab manquant ({piece.os}).");
                return;
            }
            if (!_equipees.TryGetValue(piece.slot, out var liste))
                _equipees[piece.slot] = liste = new List<GameObject>();
            // Un slot peut porter plusieurs pieces (armure = torse + bras,
            // bottes = jambes + pieds): on ne vide le slot qu'au premier
            // appel d'un nouveau kit, via RetirerSlot explicite.
            var inst = Instantiate(piece.prefab, os);
            inst.name = piece.prefab.name;
            inst.transform.localPosition = piece.decalage;
            inst.transform.localRotation = Quaternion.Euler(piece.rotationEuler);
            inst.transform.localScale = Vector3.one;
            liste.Add(inst);
        }

        public void RetirerSlot(SlotEquipement slot)
        {
            if (!_equipees.TryGetValue(slot, out var liste)) return;
            foreach (var go in liste) if (go != null) Destroy(go);
            liste.Clear();
        }

        public void ToutRetirer()
        {
            foreach (var slot in new List<SlotEquipement>(_equipees.Keys)) RetirerSlot(slot);
        }

        /// <summary>Remplace proprement: vide les slots du kit puis equipe.</summary>
        public bool ChangerKit(string kitId)
        {
            var kit = kits.Find(k => k.id == kitId);
            if (kit == null) return false;
            var slots = new HashSet<SlotEquipement>();
            foreach (var p in kit.pieces) slots.Add(p.slot);
            foreach (var s in slots) RetirerSlot(s);
            return EquiperKit(kitId);
        }
    }
}
