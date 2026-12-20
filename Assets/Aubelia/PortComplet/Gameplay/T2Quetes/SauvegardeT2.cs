// Sauvegarde extension T2 (v2) — SIDECAR à côté du fichier T1 v1, jamais
// à sa place : le fichier personnage T1 reste lisible par le jeu T1 seul
// (verdict T1 en attente, on ne casse rien). Fichier :
// aubelia-unity-personnage-{1..3}-t2.json, même protocole que T1
// (enveloppe SHA-256, .tmp -> flush -> .bak -> remplacement atomique).
// Migration v1 -> v2 : si le sidecar est absent mais le fichier v1
// existe, l'extension est créée depuis v1 (nom, niveau, zone, position,
// classe, évolution, élément, niveaux de sorts) avec quêtes T2 vierges.
// Version > 2 : refus, fichier intact. Nom différent du v1 : refus
// (sidecar d'un autre personnage, jamais appliqué en silence).
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T2Quetes
{
    [Serializable]
    public sealed class DonneesExtensionT2
    {
        public int version = SauvegardeT2.VersionActuelle; // 2
        public string horodatageUtc = "";
        public string nom = "";                 // doit matcher le fichier v1
        // Miroir explicite (demande T2) : zones/position/classe/éléments.
        // Défaut ville (Dave, 2026-12-17) : un sidecar vierge ne
        // doit jamais déclarer une naissance en forêt ; migration
        // et DepuisEtat écrivent la vraie zone normalisée.
        public string zoneId = "ville";
        public float posX, posY, posZ, rotationY;
        public string classeId = "", evolutionId = "", elementChoisi = "";
        public string[] zonesVisitees = Array.Empty<string>();
        public ChaineQuetesT2.InstantaneT2 quetesT2 = new ChaineQuetesT2.InstantaneT2();
        public PaireInt[] niveauxSortsT2 = Array.Empty<PaireInt>();
    }

    [Serializable]
    sealed class EnveloppeT2
    {
        public int version;
        public string sommeSha256 = "";
        public string donneesJson = "";
    }

    public sealed class SauvegardeT2
    {
        public const int VersionActuelle = 2;
        readonly string _dossier;
        readonly SauvegardeT1 _t1;

        public SauvegardeT2(string dossier = null)
        {
            _dossier = string.IsNullOrEmpty(dossier)
                ? Path.Combine(Application.persistentDataPath,
                               "AubeliaUnity", "Sauvegardes")
                : dossier;
            if (_dossier.IndexOf("MMORPG_2D_Pixel",
                                 StringComparison.OrdinalIgnoreCase) >= 0)
                throw new InvalidOperationException(
                    "Refus : ce chemin vise le projet Godot. Sauvegarde Unity séparée.");
            _t1 = new SauvegardeT1(_dossier);
        }

        public string CheminExtension(int emplacement) => Path.Combine(
            _dossier,
            $"aubelia-unity-personnage-{Math.Max(1, Math.Min(3, emplacement))}-t2.json");
        public bool ExisteExtension(int emplacement) =>
            EmplacementsAubelia.Valide(emplacement)
            && (File.Exists(CheminExtension(emplacement))
                || File.Exists(CheminExtension(emplacement) + ".bak"));

        /// <summary>Défense en profondeur (P0) : refuse d'écraser un
        /// sidecar illisible/version future ou celui d'un autre
        /// personnage. Le verrou du coordinateur T2 reste la
        /// première barrière (extension chargée ou absente).</summary>
        public bool SauverExtension(int emplacement, DonneesExtensionT2 d,
                                    out string message)
        {
            if (!EmplacementsAubelia.Valide(emplacement) || d == null
                || string.IsNullOrWhiteSpace(d.nom))
            {
                message = "Sauvegarde T2 refusée : emplacement ou "
                          + "personnage invalide, rien n'a été écrasé.";
                return false;
            }
            string chemin = CheminExtension(emplacement);
            if (File.Exists(chemin) || File.Exists(chemin + ".bak"))
            {
                string jsonAncien = Lire(chemin, out string msgAncien);
                var ancien = jsonAncien == null ? null
                    : JsonUtility.FromJson<DonneesExtensionT2>(jsonAncien);
                if (ancien == null || ancien.version > VersionActuelle)
                {
                    message = "Sauvegarde T2 refusée : sidecar existant "
                              + "illisible (" + msgAncien + ") — intact, "
                              + "rien n'a été écrasé.";
                    return false;
                }
                if (!string.IsNullOrEmpty(ancien.nom)
                    && ancien.nom != d.nom)
                {
                    message = "Sauvegarde T2 refusée : sidecar de "
                              + ancien.nom + ", état actuel " + d.nom
                              + ". Rien n'a été écrasé.";
                    return false;
                }
            }
            d.version = VersionActuelle;
            d.horodatageUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            return Ecrire(CheminExtension(emplacement),
                          JsonUtility.ToJson(d, true), out message);
        }

        /// <summary>Charge l'extension ; migre depuis v1 si absente.
        /// Retourne null + message clair si rien de lisible / refus.</summary>
        public DonneesExtensionT2 ChargerExtension(int emplacement,
                                                   out string message,
                                                   out bool migreeDepuisV1)
        {
            migreeDepuisV1 = false;
            string chemin = CheminExtension(emplacement);
            if (File.Exists(chemin) || File.Exists(chemin + ".bak"))
            {
                string json = Lire(chemin, out message);
                if (json == null) return null;
                var d = JsonUtility.FromJson<DonneesExtensionT2>(json);
                if (d == null) { message = "Extension T2 illisible (JSON)."; return null; }
                if (d.version > VersionActuelle)
                {
                    message = $"Extension T2 version {d.version} plus récente " +
                              $"que le jeu ({VersionActuelle}) : refus, fichier intact.";
                    return null;
                }
                d.zonesVisitees ??= Array.Empty<string>();
                d.niveauxSortsT2 ??= Array.Empty<PaireInt>();
                d.quetesT2 ??= new ChaineQuetesT2.InstantaneT2();
                // Cohérence avec le personnage v1 du même emplacement.
                var v1 = _t1.ChargerPersonnage(emplacement, out _);
                if (v1 != null && !string.IsNullOrEmpty(d.nom)
                    && v1.nom != d.nom)
                {
                    message = $"Extension T2 de {d.nom} mais emplacement " +
                              $"occupé par {v1.nom} : refus d'appliquer.";
                    return null;
                }
                return d;
            }
            // Migration v1 -> v2.
            var ancien = _t1.ChargerPersonnage(emplacement, out string msgV1);
            if (ancien == null) { message = msgV1; return null; }
            migreeDepuisV1 = true;
            message = "Sauvegarde v1 migrée vers l'extension T2 v2.";
            return new DonneesExtensionT2
            {
                nom = ancien.nom,
                zoneId = DefinitionsQuetesT2.NormaliserZone(ancien.zoneId),
                posX = ancien.posX, posY = ancien.posY, posZ = ancien.posZ,
                rotationY = ancien.rotationY,
                classeId = ancien.classeId, evolutionId = ancien.evolutionId,
                elementChoisi = ancien.elementChoisi,
                zonesVisitees = new[]
                    { DefinitionsQuetesT2.NormaliserZone(ancien.zoneId) },
                niveauxSortsT2 = ancien.niveauxSorts ?? Array.Empty<PaireInt>(),
                quetesT2 = new ChaineQuetesT2.InstantaneT2(),
            };
        }

        // ---- Conversion état <-> DTO ----
        public static DonneesExtensionT2 DepuisEtat(
            EtatJoueurT1 j, ChaineQuetesT2 chaine, CompetencesT2 competences,
            IEnumerable<string> zonesVisitees)
        {
            var d = new DonneesExtensionT2
            {
                nom = j.Nom,
                zoneId = DefinitionsQuetesT2.NormaliserZone(j.ZoneId),
                posX = j.PosX, posY = j.PosY, posZ = j.PosZ,
                rotationY = j.RotationY,
                classeId = j.ClasseId, evolutionId = j.EvolutionId,
                elementChoisi = j.ElementChoisi,
                zonesVisitees = new List<string>(zonesVisitees).ToArray(),
                quetesT2 = chaine.Capturer(),
            };
            var paires = new List<PaireInt>();
            foreach (var kv in competences.Niveaux)
                paires.Add(new PaireInt { cle = kv.Key, valeur = kv.Value });
            d.niveauxSortsT2 = paires.ToArray();
            return d;
        }

        public static void VersEtat(DonneesExtensionT2 d, EtatJoueurT1 j,
                                    ChaineQuetesT2 chaine,
                                    CompetencesT2 competences,
                                    List<string> zonesVisitees)
        {
            chaine.Restaurer(d.quetesT2);
            competences.Niveaux.Clear();
            foreach (var p in d.niveauxSortsT2)
                if (p.valeur > 0) competences.Niveaux[p.cle] = p.valeur;
            competences.Synchroniser(j);
            zonesVisitees.Clear();
            foreach (var z in d.zonesVisitees)
                if (!zonesVisitees.Contains(z)) zonesVisitees.Add(z);
            // Classe/élément/position : le fichier v1 fait foi s'il est là ;
            // l'extension ne les réapplique que s'ils sont vides côté T1
            // (restauration depuis sidecar seul).
            if (string.IsNullOrEmpty(j.EvolutionId)
                && !string.IsNullOrEmpty(d.evolutionId))
                j.EvolutionId = d.evolutionId;
            if (string.IsNullOrEmpty(j.ElementChoisi)
                && !string.IsNullOrEmpty(d.elementChoisi))
                j.ElementChoisi = d.elementChoisi;
        }

        // ---- Écriture atomique + backup + somme (même protocole T1) ----
        bool Ecrire(string chemin, string donneesJson, out string message)
        {
            try
            {
                // Contenu identique (horodatage ignore) : ne rien
                // reecrire. F5/autosave en cascade T1-T5 appelaient
                // Sauver() plusieurs fois la meme frame ; chaque
                // reecriture ecrasait le .bak par un quasi-identique
                // et perdait la generation precedente.
                if (File.Exists(chemin)
                    && MemeContenu(chemin, donneesJson))
                {
                    message = "Deja sauvegarde (inchange) : " + chemin;
                    return true;
                }
                Directory.CreateDirectory(_dossier);
                var env = new EnveloppeT2
                {
                    version = VersionActuelle,
                    sommeSha256 = Somme(donneesJson),
                    donneesJson = donneesJson,
                };
                string tmp = chemin + ".tmp";
                using (var fs = new FileStream(tmp, FileMode.Create,
                                               FileAccess.Write))
                using (var sw = new StreamWriter(fs, new UTF8Encoding(false)))
                {
                    sw.Write(JsonUtility.ToJson(env, true));
                    sw.Flush(); fs.Flush(true);
                }
                if (File.Exists(chemin))
                {
                    // .bak sain jamais écrasé par un principal corrompu.
                    if (EnveloppeValide(chemin))
                        File.Copy(chemin, chemin + ".bak", true);
                    File.Replace(tmp, chemin, null);
                }
                else File.Move(tmp, chemin);
                message = "Extension T2 sauvegardée : " + chemin;
                return true;
            }
            catch (Exception e)
            {
                message = "Échec sauvegarde T2 (" + e.Message
                          + ") — ancien fichier intact.";
                return false;
            }
        }

        bool MemeContenu(string chemin, string donneesJson)
        {
            try
            {
                var env = JsonUtility.FromJson<EnveloppeT2>(
                    File.ReadAllText(chemin));
                if (env == null || string.IsNullOrEmpty(env.donneesJson)
                    || Somme(env.donneesJson) != env.sommeSha256)
                    return false;
                return SansHorodatage(env.donneesJson)
                       == SansHorodatage(donneesJson);
            }
            catch { return false; }
        }

        static string SansHorodatage(string json)
            => System.Text.RegularExpressions.Regex.Replace(
                json ?? "",
                "\"horodatageUtc\"\\s*:\\s*\"[^\"]*\"",
                "\"horodatageUtc\": \"\"");

        bool EnveloppeValide(string chemin)
        {
            try
            {
                var env = JsonUtility.FromJson<EnveloppeT2>(
                    File.ReadAllText(chemin));
                return env != null
                       && !string.IsNullOrEmpty(env.donneesJson)
                       && Somme(env.donneesJson) == env.sommeSha256;
            }
            catch { return false; }
        }

        string Lire(string chemin, out string message)
        {
            message = "Aucune extension T2 lisible : " + chemin;
            foreach (var candidat in new[] { chemin, chemin + ".bak" })
            {
                if (!File.Exists(candidat)) continue;
                try
                {
                    var env = JsonUtility.FromJson<EnveloppeT2>(
                        File.ReadAllText(candidat));
                    if (env == null || string.IsNullOrEmpty(env.donneesJson))
                        continue;
                    if (Somme(env.donneesJson) != env.sommeSha256)
                    { message = "Somme de contrôle invalide : " + candidat; continue; }
                    message = candidat.EndsWith(".bak")
                        ? "Extension T2 principale illisible : backup restauré."
                        : "OK";
                    return env.donneesJson;
                }
                catch (Exception e) { message = e.Message; }
            }
            return null;
        }

        static string Somme(string texte)
        {
            using (var sha = SHA256.Create())
            {
                var octets = sha.ComputeHash(
                    Encoding.UTF8.GetBytes(texte ?? ""));
                var sb = new StringBuilder(octets.Length * 2);
                foreach (var b in octets) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
