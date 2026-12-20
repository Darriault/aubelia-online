// Sauvegarde extension T4 (v4) — SIDECAR à côté des fichiers T1 v1,
// T2 v2 et T3 v3, jamais à leur place : le jeu T1/T2/T3 seul relit
// toujours ses fichiers. Fichier : aubelia-unity-personnage-{1..3}-t4.json,
// même protocole (enveloppe SHA-256, .tmp -> flush -> .bak ->
// remplacement atomique). Migration v3 -> v4 : sidecar T4 absent mais
// extension T3 présente = extension T4 créée depuis v3 (nom, zone,
// classe, élément, zones visitées) avec quêtes Acte II vierges, gates
// fermées, spécialisation non choisie, stocks pleins. Sans v3, la
// migration v2->v3 (puis v1->v2) de SauvegardeT3 sert de base (même
// résultat, message explicite). Version > 4 ou nom différent du v1 :
// refus, fichier intact. Garde-fou chemin Godot repris.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T4Quetes
{
    [Serializable]
    public sealed class DonneesExtensionT4
    {
        public int version = SauvegardeT4.VersionActuelle; // 4
        public string horodatageUtc = "";
        public string nom = "";                 // doit matcher le fichier v1
        public string zoneId = "elem_hiver";
        public float posX, posY, posZ, rotationY;
        public string classeId = "", evolutionId = "", elementChoisi = "";
        public string[] zonesVisitees = Array.Empty<string>();
        public ChaineQuetesT4.InstantaneT4 quetesT4 =
            new ChaineQuetesT4.InstantaneT4();
        public string brancheSpecialisation = ""; // choix T4 (K)
        public int changementsSpecialisation;
        public PaireInt[] chargesNoeuds = Array.Empty<PaireInt>();
        public PaireInt[] stocksMarchands = Array.Empty<PaireInt>();
        // Statistiques économie (lecture joueur + équilibrage).
        public int orGagneQuetes, orGagneVentes, orDepenseAchats;
        public int orDepenseRepos, reposPris, recoltes;
    }

    [Serializable]
    sealed class EnveloppeT4
    {
        public int version;
        public string sommeSha256 = "";
        public string donneesJson = "";
    }

    public sealed class SauvegardeT4
    {
        public const int VersionActuelle = 4;
        readonly string _dossier;
        readonly SauvegardeT1 _t1;
        readonly SauvegardeT3 _t3;

        public SauvegardeT4(string dossier = null)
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
            _t3 = new SauvegardeT3(_dossier);
        }

        public string CheminExtension(int emplacement) => Path.Combine(
            _dossier,
            $"aubelia-unity-personnage-{Math.Max(1, Math.Min(3, emplacement))}-t4.json");
        public bool ExisteExtension(int emplacement) =>
            EmplacementsAubelia.Valide(emplacement)
            && (File.Exists(CheminExtension(emplacement))
                || File.Exists(CheminExtension(emplacement) + ".bak"));

        /// <summary>Défense en profondeur (P0) : refuse d'écraser un
        /// sidecar illisible/version future ou celui d'un autre
        /// personnage. Le verrou du coordinateur T4 reste la
        /// première barrière (extension chargée ou absente).</summary>
        public bool SauverExtension(int emplacement, DonneesExtensionT4 d,
                                    out string message)
        {
            if (!EmplacementsAubelia.Valide(emplacement) || d == null
                || string.IsNullOrWhiteSpace(d.nom))
            {
                message = "Sauvegarde T4 refusée : emplacement ou "
                          + "personnage invalide, rien n'a été écrasé.";
                return false;
            }
            string chemin = CheminExtension(emplacement);
            if (File.Exists(chemin) || File.Exists(chemin + ".bak"))
            {
                string jsonAncien = Lire(chemin, out string msgAncien);
                var ancien = jsonAncien == null ? null
                    : JsonUtility.FromJson<DonneesExtensionT4>(jsonAncien);
                if (ancien == null || ancien.version > VersionActuelle)
                {
                    message = "Sauvegarde T4 refusée : sidecar existant "
                              + "illisible (" + msgAncien + ") — intact, "
                              + "rien n'a été écrasé.";
                    return false;
                }
                if (!string.IsNullOrEmpty(ancien.nom)
                    && ancien.nom != d.nom)
                {
                    message = "Sauvegarde T4 refusée : sidecar de "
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

        /// <summary>Charge l'extension T4 ; migre depuis v3 (ou v2/v1 via
        /// v3) si absente. Retourne null + message clair si refus.</summary>
        public DonneesExtensionT4 ChargerExtension(int emplacement,
                                                   out string message,
                                                   out bool migreeDepuisV3)
        {
            migreeDepuisV3 = false;
            string chemin = CheminExtension(emplacement);
            if (File.Exists(chemin) || File.Exists(chemin + ".bak"))
            {
                string json = Lire(chemin, out message);
                if (json == null) return null;
                var d = JsonUtility.FromJson<DonneesExtensionT4>(json);
                if (d == null) { message = "Extension T4 illisible (JSON)."; return null; }
                if (d.version > VersionActuelle)
                {
                    message = $"Extension T4 version {d.version} plus récente " +
                              $"que le jeu ({VersionActuelle}) : refus, fichier intact.";
                    return null;
                }
                d.zonesVisitees ??= Array.Empty<string>();
                d.chargesNoeuds ??= Array.Empty<PaireInt>();
                d.stocksMarchands ??= Array.Empty<PaireInt>();
                d.quetesT4 ??= new ChaineQuetesT4.InstantaneT4();
                d.brancheSpecialisation ??= "";
                var v1 = _t1.ChargerPersonnage(emplacement, out _);
                if (v1 != null && !string.IsNullOrEmpty(d.nom)
                    && v1.nom != d.nom)
                {
                    message = $"Extension T4 de {d.nom} mais emplacement " +
                              $"occupé par {v1.nom} : refus d'appliquer.";
                    return null;
                }
                return d;
            }
            // Migration v3 -> v4 (SauvegardeT3 migre v2/v1 au besoin).
            var v3 = _t3.ChargerExtension(emplacement, out string msgV3,
                                          out bool migreeV2);
            if (v3 == null) { message = msgV3; return null; }
            migreeDepuisV3 = true;
            message = migreeV2
                ? "Sauvegarde ancienne migrée vers les extensions T3 v3 + T4 v4."
                : "Sauvegarde v3 migrée vers l'extension T4 v4.";
            return new DonneesExtensionT4
            {
                nom = v3.nom,
                zoneId = DefinitionsQuetesT4.NormaliserZone(v3.zoneId),
                posX = v3.posX, posY = v3.posY, posZ = v3.posZ,
                rotationY = v3.rotationY,
                classeId = v3.classeId, evolutionId = v3.evolutionId,
                elementChoisi = v3.elementChoisi,
                zonesVisitees = v3.zonesVisitees ?? Array.Empty<string>(),
                quetesT4 = new ChaineQuetesT4.InstantaneT4(),
            };
        }

        // ---- Conversion état <-> DTO (coordinateur) ----
        public static DonneesExtensionT4 DepuisEtat(
            EtatJoueurT1 j, ChaineQuetesT4 chaine, CoordinateurT4 coord)
        {
            var d = new DonneesExtensionT4
            {
                nom = j.Nom,
                zoneId = DefinitionsQuetesT4.NormaliserZone(j.ZoneId),
                posX = j.PosX, posY = j.PosY, posZ = j.PosZ,
                rotationY = j.RotationY,
                classeId = j.ClasseId, evolutionId = j.EvolutionId,
                elementChoisi = j.ElementChoisi,
                zonesVisitees = new List<string>(coord.ZonesVisitees).ToArray(),
                quetesT4 = chaine.Capturer(),
                brancheSpecialisation = coord.Specialisation.BrancheId,
                changementsSpecialisation = coord.Specialisation.Changements,
                orGagneQuetes = (int)Math.Min(int.MaxValue, coord.OrGagneQuetes),
                orGagneVentes = (int)Math.Min(int.MaxValue,
                                              coord.Economie.OrGagneVentes),
                orDepenseAchats = (int)Math.Min(int.MaxValue,
                                                coord.Economie.OrDepenseAchats),
                orDepenseRepos = (int)Math.Min(int.MaxValue,
                                               coord.Economie.OrDepenseRepos),
                reposPris = coord.Economie.ReposPris,
                recoltes = coord.Recoltes,
            };
            var charges = new List<PaireInt>();
            foreach (var noeud in coord.Noeuds.Values)
                charges.Add(new PaireInt { cle = noeud.Id,
                                           valeur = noeud.Charges });
            d.chargesNoeuds = charges.ToArray();
            var stocks = new List<PaireInt>();
            foreach (var kv in coord.Economie.Stocks)
                stocks.Add(new PaireInt { cle = kv.Key, valeur = kv.Value });
            d.stocksMarchands = stocks.ToArray();
            return d;
        }

        public static void VersEtat(DonneesExtensionT4 d, EtatJoueurT1 j,
                                    ChaineQuetesT4 chaine,
                                    CoordinateurT4 coord)
        {
            chaine.Restaurer(d.quetesT4);
            coord.OrGagneQuetes = d.orGagneQuetes;
            coord.Recoltes = d.recoltes;
            coord.Economie.OrGagneVentes = d.orGagneVentes;
            coord.Economie.OrDepenseAchats = d.orDepenseAchats;
            coord.Economie.OrDepenseRepos = d.orDepenseRepos;
            coord.Economie.ReposPris = d.reposPris;
            coord.Economie.Stocks.Clear();
            foreach (var p in d.stocksMarchands)
                coord.Economie.Stocks[p.cle] = Math.Max(0, p.valeur);
            foreach (var p in d.chargesNoeuds)
                if (coord.Noeuds.TryGetValue(p.cle, out var noeud))
                    noeud.RestaurerCharges(p.valeur);
            foreach (var z in d.zonesVisitees)
                if (!coord.ZonesVisitees.Contains(z))
                    coord.ZonesVisitees.Add(z);
            // Branche : seulement si elle prolonge l'évolution actuelle
            // (sinon choix à refaire, jamais appliqué en silence).
            var branche = SpecialisationT4.ParId(d.brancheSpecialisation);
            coord.Specialisation.BrancheId =
                branche != null && branche.EvolutionId == j.EvolutionId
                    ? branche.Id : "";
            coord.Specialisation.Changements =
                Math.Max(0, d.changementsSpecialisation);
            if (coord.Specialisation.BrancheId.Length > 0)
                j.AppliquerDeblocage("specialisation_choisie");
            // Classe/élément/position : le fichier v1 fait foi s'il est là.
            if (string.IsNullOrEmpty(j.EvolutionId)
                && !string.IsNullOrEmpty(d.evolutionId))
                j.EvolutionId = d.evolutionId;
            if (string.IsNullOrEmpty(j.ElementChoisi)
                && !string.IsNullOrEmpty(d.elementChoisi))
                j.ElementChoisi = d.elementChoisi;
        }

        // ---- Écriture atomique + backup + somme (même protocole T1-T3) ----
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
                var env = new EnveloppeT4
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
                message = "Extension T4 sauvegardée : " + chemin;
                return true;
            }
            catch (Exception e)
            {
                message = "Échec sauvegarde T4 (" + e.Message
                          + ") — ancien fichier intact.";
                return false;
            }
        }

        bool MemeContenu(string chemin, string donneesJson)
        {
            try
            {
                var env = JsonUtility.FromJson<EnveloppeT4>(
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
                var env = JsonUtility.FromJson<EnveloppeT4>(
                    File.ReadAllText(chemin));
                return env != null
                       && !string.IsNullOrEmpty(env.donneesJson)
                       && Somme(env.donneesJson) == env.sommeSha256;
            }
            catch { return false; }
        }

        string Lire(string chemin, out string message)
        {
            message = "Aucune extension T4 lisible : " + chemin;
            foreach (var candidat in new[] { chemin, chemin + ".bak" })
            {
                if (!File.Exists(candidat)) continue;
                try
                {
                    var env = JsonUtility.FromJson<EnveloppeT4>(
                        File.ReadAllText(candidat));
                    if (env == null || string.IsNullOrEmpty(env.donneesJson))
                        continue;
                    if (Somme(env.donneesJson) != env.sommeSha256)
                    { message = "Somme de contrôle invalide : " + candidat; continue; }
                    message = candidat.EndsWith(".bak")
                        ? "Extension T4 principale illisible : backup restauré."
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
