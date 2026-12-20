// Aubelia Online — Port complet Godot -> Unity, lot Monde/Ville/Zones.
// Types de données du registre de zones. Aucun design par code : ce fichier
// ne dessine rien, il décrit où poser les images/modèles existants.
using System;
using UnityEngine;

namespace Aubelia.PortComplet.Monde
{
    public enum TypeZone { Ville, Champ, Foret, Donjon, Mines, Elementaire, Branche, Interieur, VilleAlternative }
    public enum TypeAncrage { SpawnJoueur, Pnj, Monstre, Portail, PointInteret, Boss }

    [Serializable]
    public sealed class SortieZone
    {
        public string Id;              // ex. "ville_vers_abords"
        public string ZoneCible;       // id du registre
        public string SpawnCible;      // nom d'ancrage dans la zone cible
        public string Gate;            // "" ou glace/ronces/brume/rocher/quete:<id>/boss
        public string Message;         // texte affiché (repris de Godot quand connu)
        public SortieZone(string id, string cible, string spawn, string gate = "", string message = "")
        { Id = id; ZoneCible = cible; SpawnCible = spawn; Gate = gate; Message = message; }
    }

    [Serializable]
    public sealed class AncrageZone
    {
        public string Nom;             // ex. "pnj_aubergiste"
        public TypeAncrage Type;
        public Vector3 PositionLocale; // mètres, origine = centre de la zone
        public float YawDeg;
        public string Note;            // qui/quoi le lot PNJ/monstres y posera
        public AncrageZone(string nom, TypeAncrage type, Vector3 pos, string note = "", float yaw = 0f)
        { Nom = nom; Type = type; PositionLocale = pos; Note = note; YawDeg = yaw; }
    }

    [Serializable]
    public sealed class ZoneAubelia
    {
        public string Id;
        public string Nom;
        public TypeZone Type;
        public int NiveauMin;          // 0 = zone sociale/sans niveau
        public int NiveauMax;
        public string Biome;
        public string Element;         // "", eau, nature, feu, ombre, terre, lumiere
        public string Village;         // village/camp rattaché (zones élémentaires)
        public string SceneGodot;      // source de vérité du port
        public string[] TexturesSolGodot;   // chemins res:// de référence (apparence à reproduire en 3D)
        public string[] TexturesRouteGodot;
        public string MusiqueCible;    // clip réel existant (Audio/Resources) ou "a_enregistrer"
        public string AmbianceCible;
        public SortieZone[] Sorties;
        public AncrageZone[] Ancrages;
        public string EtatUnity;       // honnête : existant / a_construire / cible
    }
}
