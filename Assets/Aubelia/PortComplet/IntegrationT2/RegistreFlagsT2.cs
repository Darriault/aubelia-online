// Aubelia Online — T2 Intégration (2026-12-15, local seulement).
// Registre de flags PERSISTANT de la tranche T2 : la sauvegarde v2 du
// lot Quêtes (sidecar) ne porte ni les flags du monde (rivière
// détournée, portes élémentaires ouvertes) ni l'interface
// IRegistreFlagsAubelia attendue par PorteElementaireAubelia. Ce
// registre comble la couture sans toucher la v2 : fichier séparé
// aubelia-unity-personnage-{1..3}-t2-flags.json, à côté des fichiers
// v1/v2, même garde-fou (jamais le projet Godot), nom du personnage
// vérifié (un fichier d'un autre personnage est ignoré, jamais
// appliqué en silence). Les flags dérivables des quêtes (ex.
// riviere_detournee quand secret_chute est terminée) sont réinjectés
// par PontEvenementsT2 au chargement : le fichier n'est qu'un cache
// durable des ouvertures, pas une deuxième source de vérité de quête.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Aubelia.PortComplet.PhysiqueAudio;

namespace Aubelia.PortComplet.IntegrationT2
{
    public sealed class RegistreFlagsT2 : IRegistreFlagsAubelia
    {
        [Serializable]
        sealed class DonneesFlagsT2
        {
            public int version = 1;
            public string nom = "";
            public string[] flagsVrais = Array.Empty<string>();
        }

        readonly HashSet<string> _vrais = new HashSet<string>();
        readonly int _emplacement;
        readonly string _nomPersonnage;
        readonly string _dossier;

        public event Action<string, bool> FlagChange;
        /// <summary>Posé par les ponts selon le verrou P0 du
        /// coordinateur T1 : état incohérent = aucune écriture.</summary>
        public bool EcritureAutorisee = true;
        bool _fichierRefuse; // autre personnage / illisible / futur

        public RegistreFlagsT2(int emplacement, string nomPersonnage,
                               string dossier = null)
        {
            _emplacement = Math.Max(1, Math.Min(3, emplacement));
            _nomPersonnage = nomPersonnage ?? "";
            _dossier = string.IsNullOrEmpty(dossier)
                ? Path.Combine(Application.persistentDataPath,
                               "AubeliaUnity", "Sauvegardes")
                : dossier;
            if (_dossier.IndexOf("MMORPG_2D_Pixel",
                                 StringComparison.OrdinalIgnoreCase) >= 0)
                throw new InvalidOperationException(
                    "Refus : ce chemin vise le projet Godot. " +
                    "Sauvegarde Unity séparée.");
            Charger();
        }

        public string Chemin => Path.Combine(_dossier,
            "aubelia-unity-personnage-" + _emplacement + "-t2-flags.json");

        public bool Lire(string flag) =>
            !string.IsNullOrEmpty(flag) && _vrais.Contains(flag);

        public void Ecrire(string flag, bool valeur)
        {
            if (string.IsNullOrEmpty(flag)) return;
            bool change = valeur ? _vrais.Add(flag) : _vrais.Remove(flag);
            if (!change) return;
            Sauver();
            FlagChange?.Invoke(flag, valeur);
        }

        /// <summary>Réinjection sans événement (dérivation depuis les
        /// quêtes au chargement, avant que les portes lisent le flag).</summary>
        public void DefinirSilencieux(string flag, bool valeur)
        {
            if (string.IsNullOrEmpty(flag)) return;
            if (valeur) _vrais.Add(flag); else _vrais.Remove(flag);
        }

        public InstantaneFlagsAubelia Exporter() =>
            new InstantaneFlagsAubelia
            { FlagsVrais = new List<string>(_vrais) };

        public void Importer(InstantaneFlagsAubelia instantane)
        {
            _vrais.Clear();
            if (instantane != null && instantane.FlagsVrais != null)
                foreach (string f in instantane.FlagsVrais)
                    if (!string.IsNullOrEmpty(f)) _vrais.Add(f);
            Sauver();
        }

        void Charger()
        {
            try
            {
                if (!File.Exists(Chemin)) return;
                var d = JsonUtility.FromJson<DonneesFlagsT2>(
                    File.ReadAllText(Chemin));
                if (d == null || d.version > 1)
                { _fichierRefuse = true; return; }
                if (!string.IsNullOrEmpty(d.nom) &&
                    !string.IsNullOrEmpty(_nomPersonnage) &&
                    d.nom != _nomPersonnage)
                {
                    // Ignoré ET jamais écrasé (P0).
                    _fichierRefuse = true;
                    Debug.LogWarning("[T2/Intégration] Flags ignorés : " +
                        "fichier de « " + d.nom + " », personnage « " +
                        _nomPersonnage + " ».");
                    return;
                }
                if (d.flagsVrais != null)
                    foreach (string f in d.flagsVrais)
                        if (!string.IsNullOrEmpty(f)) _vrais.Add(f);
            }
            catch (Exception e)
            {
                _fichierRefuse = true; // illisible = intact (P0)
                Debug.LogWarning("[T2/Intégration] Flags illisibles (" +
                                 e.Message + ") : départ à vide, fichier "
                                 + "intact, flags dérivés des quêtes "
                                 + "réinjecteront en mémoire.");
            }
        }

        void Sauver()
        {
            if (!EcritureAutorisee || _fichierRefuse)
            {
                Debug.LogWarning("[T2/Intégration] Sauvegarde flags "
                                 + "bloquée (verrou P0) : fichier intact.");
                return;
            }
            try
            {
                Directory.CreateDirectory(_dossier);
                var d = new DonneesFlagsT2
                {
                    nom = _nomPersonnage,
                    flagsVrais = new List<string>(_vrais).ToArray(),
                };
                string tmp = Chemin + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(d, true));
                if (File.Exists(Chemin)) File.Replace(tmp, Chemin, null);
                else File.Move(tmp, Chemin);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[T2/Intégration] Échec sauvegarde " +
                                 "flags : " + e.Message);
            }
        }
    }
}
