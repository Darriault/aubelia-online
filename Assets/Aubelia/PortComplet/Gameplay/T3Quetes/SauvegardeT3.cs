// Sauvegarde extension T3 (v3) — SIDECAR à côté des fichiers T1 v1 et
// T2 v2, jamais à leur place : le jeu T1/T2 seul relit toujours ses
// fichiers. Fichier : aubelia-unity-personnage-{1..3}-t3.json, même
// protocole (enveloppe SHA-256, .tmp -> flush -> .bak -> remplacement
// atomique). Migration v2 -> v3 : sidecar T3 absent mais extension T2
// présente = extension T3 créée depuis v2 (nom, zone, classe, élément,
// zones visitées) avec quêtes Mines vierges, étage max 0, stocks pleins.
// Sans v2, la migration v1->v2 de SauvegardeT2 sert de base (même
// résultat, message explicite). Version > 3 ou nom différent du v1 :
// refus, fichier intact. Garde-fou chemin Godot repris.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T3Quetes
{
    [Serializable]
    public sealed class DonneesExtensionT3
    {
        public int version = SauvegardeT3.VersionActuelle; // 3
        public string horodatageUtc = "";
        public string nom = "";                 // doit matcher le fichier v1
        public string zoneId = "mines_1_10";
        public float posX, posY, posZ, rotationY;
        public string classeId = "", evolutionId = "", elementChoisi = "";
        public string[] zonesVisitees = Array.Empty<string>();
        public ChaineQuetesT3.InstantaneT3 quetesT3 =
            new ChaineQuetesT3.InstantaneT3();
        public int etageMaxAtteint;             // 0 = jamais descendu
        public int[] bossGatesVaincus = Array.Empty<int>();
        public PaireInt[] chargesNoeuds = Array.Empty<PaireInt>();
        public PaireInt[] stocksMarchands = Array.Empty<PaireInt>();
        // Statistiques économie/forge (lecture joueur + équilibrage).
        public int orGagneQuetes, orGagneVentes, orDepenseAchats;
        public int orDepenseForge, tentativesForge, recoltes;
    }

    [Serializable]
    sealed class EnveloppeT3
    {
        public int version;
        public string sommeSha256 = "";
        public string donneesJson = "";
    }

    public sealed class SauvegardeT3
    {
        public const int VersionActuelle = 3;
        readonly string _dossier;
        readonly SauvegardeT1 _t1;
        readonly SauvegardeT2 _t2;

        public SauvegardeT3(string dossier = null)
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
            _t2 = new SauvegardeT2(_dossier);
        }

        public string CheminExtension(int emplacement) => Path.Combine(
            _dossier,
            $"aubelia-unity-personnage-{Math.Max(1, Math.Min(3, emplacement))}-t3.json");
        public bool ExisteExtension(int emplacement) =>
            EmplacementsAubelia.Valide(emplacement)
            && (File.Exists(CheminExtension(emplacement))
                || File.Exists(CheminExtension(emplacement) + ".bak"));

        /// <summary>Défense en profondeur (P0) : refuse d'écraser un
        /// sidecar illisible/version future ou celui d'un autre
        /// personnage. Le verrou du coordinateur T3 reste la
        /// première barrière (extension chargée ou absente).</summary>
        public bool SauverExtension(int emplacement, DonneesExtensionT3 d,
                                    out string message)
        {
            if (!EmplacementsAubelia.Valide(emplacement) || d == null
                || string.IsNullOrWhiteSpace(d.nom))
            {
                message = "Sauvegarde T3 refusée : emplacement ou "
                          + "personnage invalide, rien n'a été écrasé.";
                return false;
            }
            string chemin = CheminExtension(emplacement);
            if (File.Exists(chemin) || File.Exists(chemin + ".bak"))
            {
                string jsonAncien = Lire(chemin, out string msgAncien);
                var ancien = jsonAncien == null ? null
                    : JsonUtility.FromJson<DonneesExtensionT3>(jsonAncien);
                if (ancien == null || ancien.version > VersionActuelle)
                {
                    message = "Sauvegarde T3 refusée : sidecar existant "
                              + "illisible (" + msgAncien + ") — intact, "
                              + "rien n'a été écrasé.";
                    return false;
                }
                if (!string.IsNullOrEmpty(ancien.nom)
                    && ancien.nom != d.nom)
                {
                    message = "Sauvegarde T3 refusée : sidecar de "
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

        /// <summary>Charge l'extension T3 ; migre depuis v2 (ou v1 via v2)
        /// si absente. Retourne null + message clair si refus/illisible.</summary>
        public DonneesExtensionT3 ChargerExtension(int emplacement,
                                                   out string message,
                                                   out bool migreeDepuisV2)
        {
            migreeDepuisV2 = false;
            string chemin = CheminExtension(emplacement);
            if (File.Exists(chemin) || File.Exists(chemin + ".bak"))
            {
                string json = Lire(chemin, out message);
                if (json == null) return null;
                var d = JsonUtility.FromJson<DonneesExtensionT3>(json);
                if (d == null) { message = "Extension T3 illisible (JSON)."; return null; }
                if (d.version > VersionActuelle)
                {
                    message = $"Extension T3 version {d.version} plus récente " +
                              $"que le jeu ({VersionActuelle}) : refus, fichier intact.";
                    return null;
                }
                d.zonesVisitees ??= Array.Empty<string>();
                d.bossGatesVaincus ??= Array.Empty<int>();
                d.chargesNoeuds ??= Array.Empty<PaireInt>();
                d.stocksMarchands ??= Array.Empty<PaireInt>();
                d.quetesT3 ??= new ChaineQuetesT3.InstantaneT3();
                var v1 = _t1.ChargerPersonnage(emplacement, out _);
                if (v1 != null && !string.IsNullOrEmpty(d.nom)
                    && v1.nom != d.nom)
                {
                    message = $"Extension T3 de {d.nom} mais emplacement " +
                              $"occupé par {v1.nom} : refus d'appliquer.";
                    return null;
                }
                return d;
            }
            // Migration v2 -> v3 (SauvegardeT2 migre v1 -> v2 au besoin).
            var v2 = _t2.ChargerExtension(emplacement, out string msgV2,
                                          out bool migreeV1);
            if (v2 == null) { message = msgV2; return null; }
            migreeDepuisV2 = true;
            message = migreeV1
                ? "Sauvegarde v1 migrée vers les extensions T2 v2 + T3 v3."
                : "Sauvegarde v2 migrée vers l'extension T3 v3.";
            return new DonneesExtensionT3
            {
                nom = v2.nom,
                zoneId = DefinitionsQuetesT3.NormaliserZone(v2.zoneId),
                posX = v2.posX, posY = v2.posY, posZ = v2.posZ,
                rotationY = v2.rotationY,
                classeId = v2.classeId, evolutionId = v2.evolutionId,
                elementChoisi = v2.elementChoisi,
                zonesVisitees = v2.zonesVisitees ?? Array.Empty<string>(),
                quetesT3 = new ChaineQuetesT3.InstantaneT3(),
                etageMaxAtteint = 0,
            };
        }

        // ---- Conversion état <-> DTO (coordinateur) ----
        public static DonneesExtensionT3 DepuisEtat(
            EtatJoueurT1 j, ChaineQuetesT3 chaine, CoordinateurT3 coord)
        {
            var d = new DonneesExtensionT3
            {
                nom = j.Nom,
                zoneId = DefinitionsQuetesT3.NormaliserZone(j.ZoneId),
                posX = j.PosX, posY = j.PosY, posZ = j.PosZ,
                rotationY = j.RotationY,
                classeId = j.ClasseId, evolutionId = j.EvolutionId,
                elementChoisi = j.ElementChoisi,
                zonesVisitees = new List<string>(coord.ZonesVisitees).ToArray(),
                quetesT3 = chaine.Capturer(),
                etageMaxAtteint = coord.EtageMaxAtteint,
                bossGatesVaincus = chaine.BossGatesVaincus().ToArray(),
                orGagneQuetes = (int)Math.Min(int.MaxValue, coord.OrGagneQuetes),
                orGagneVentes = (int)Math.Min(int.MaxValue,
                                              coord.Economie.OrGagneVentes),
                orDepenseAchats = (int)Math.Min(int.MaxValue,
                                                coord.Economie.OrDepenseAchats),
                orDepenseForge = (int)Math.Min(int.MaxValue, coord.OrDepenseForge),
                tentativesForge = coord.TentativesForge,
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

        public static void VersEtat(DonneesExtensionT3 d, EtatJoueurT1 j,
                                    ChaineQuetesT3 chaine,
                                    CoordinateurT3 coord)
        {
            chaine.Restaurer(d.quetesT3);
            coord.EtageMaxAtteint = Math.Max(0, Math.Min(50, d.etageMaxAtteint));
            coord.OrGagneQuetes = d.orGagneQuetes;
            coord.OrDepenseForge = d.orDepenseForge;
            coord.TentativesForge = d.tentativesForge;
            coord.Recoltes = d.recoltes;
            coord.Economie.OrGagneVentes = d.orGagneVentes;
            coord.Economie.OrDepenseAchats = d.orDepenseAchats;
            coord.Economie.Stocks.Clear();
            foreach (var p in d.stocksMarchands)
                coord.Economie.Stocks[p.cle] = Math.Max(0, p.valeur);
            foreach (var p in d.chargesNoeuds)
                if (coord.Noeuds.TryGetValue(p.cle, out var noeud))
                    noeud.RestaurerCharges(p.valeur);
            foreach (var z in d.zonesVisitees)
                if (!coord.ZonesVisitees.Contains(z))
                    coord.ZonesVisitees.Add(z);
            // Classe/élément/position : le fichier v1 fait foi s'il est là.
            if (string.IsNullOrEmpty(j.EvolutionId)
                && !string.IsNullOrEmpty(d.evolutionId))
                j.EvolutionId = d.evolutionId;
            if (string.IsNullOrEmpty(j.ElementChoisi)
                && !string.IsNullOrEmpty(d.elementChoisi))
                j.ElementChoisi = d.elementChoisi;
        }

        // ---- Écriture atomique + backup + somme (même protocole T1/T2) ----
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
                var env = new EnveloppeT3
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
                message = "Extension T3 sauvegardée : " + chemin;
                return true;
            }
            catch (Exception e)
            {
                message = "Échec sauvegarde T3 (" + e.Message
                          + ") — ancien fichier intact.";
                return false;
            }
        }

        bool MemeContenu(string chemin, string donneesJson)
        {
            try
            {
                var env = JsonUtility.FromJson<EnveloppeT3>(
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
                var env = JsonUtility.FromJson<EnveloppeT3>(
                    File.ReadAllText(chemin));
                return env != null
                       && !string.IsNullOrEmpty(env.donneesJson)
                       && Somme(env.donneesJson) == env.sommeSha256;
            }
            catch { return false; }
        }

        string Lire(string chemin, out string message)
        {
            message = "Aucune extension T3 lisible : " + chemin;
            foreach (var candidat in new[] { chemin, chemin + ".bak" })
            {
                if (!File.Exists(candidat)) continue;
                try
                {
                    var env = JsonUtility.FromJson<EnveloppeT3>(
                        File.ReadAllText(candidat));
                    if (env == null || string.IsNullOrEmpty(env.donneesJson))
                        continue;
                    if (Somme(env.donneesJson) != env.sommeSha256)
                    { message = "Somme de contrôle invalide : " + candidat; continue; }
                    message = candidat.EndsWith(".bak")
                        ? "Extension T3 principale illisible : backup restauré."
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
