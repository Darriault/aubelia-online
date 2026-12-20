// Sauvegarde extension T5 (v5) — SIDECAR à côté des fichiers v1-v4,
// jamais à leur place : le jeu T1-T4 seul relit toujours ses fichiers.
// Fichier : aubelia-unity-personnage-{1..3}-t5.json, même protocole
// (enveloppe SHA-256, .tmp -> flush -> .bak -> remplacement atomique).
// Migration v4 -> v5 : sidecar T5 absent mais extension T4 présente =
// extension T5 créée depuis v4 (nom, zone, classe, élément) avec
// éveil/contrats vierges, apparence/cheveux repris du v1 via le
// coordinateur, accessibilité = réglages globaux courants. Sans v4,
// la migration v3->v4 (puis v2/v1) de SauvegardeT4 sert de base.
// Version > 5 ou nom différent du v1 : refus, fichier intact.
// Garde-fou chemin Godot repris.
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T5Quetes
{
    [Serializable]
    public sealed class DonneesExtensionT5
    {
        public int version = SauvegardeT5.VersionActuelle; // 5
        public string horodatageUtc = "";
        public string nom = "";                 // doit matcher le fichier v1
        public string zoneId = "elem_coeur";
        public float posX, posY, posZ, rotationY;
        public string classeId = "", evolutionId = "", elementChoisi = "";
        // Création/personnalisation : modèle fixe + cheveux seulement.
        public string apparence = "heros", cheveux = "defaut";
        public ChaineQuetesT5.InstantaneT5 quetesT5 =
            new ChaineQuetesT5.InstantaneT5();
        public AccessibiliteT5.InstantaneAccessibiliteT5 accessibilite =
            new AccessibiliteT5.InstantaneAccessibiliteT5();
        // Statistiques endgame (lecture joueur + équilibrage).
        public int orGagneEndgame, contratsTermines, contratsEprouveTermines;
    }

    [Serializable]
    sealed class EnveloppeT5
    {
        public int version;
        public string sommeSha256 = "";
        public string donneesJson = "";
    }

    public sealed class SauvegardeT5
    {
        public const int VersionActuelle = 5;
        readonly string _dossier;
        readonly SauvegardeT1 _t1;
        readonly SauvegardeT4 _t4;

        public SauvegardeT5(string dossier = null)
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
            _t4 = new SauvegardeT4(_dossier);
        }

        public string CheminExtension(int emplacement) => Path.Combine(
            _dossier,
            $"aubelia-unity-personnage-{Math.Max(1, Math.Min(3, emplacement))}-t5.json");
        public bool ExisteExtension(int emplacement) =>
            EmplacementsAubelia.Valide(emplacement)
            && (File.Exists(CheminExtension(emplacement))
                || File.Exists(CheminExtension(emplacement) + ".bak"));

        /// <summary>Défense en profondeur (P0) : refuse d'écraser un
        /// sidecar illisible/version future ou celui d'un autre
        /// personnage. Le verrou du coordinateur T5 reste la
        /// première barrière (extension chargée ou absente).</summary>
        public bool SauverExtension(int emplacement, DonneesExtensionT5 d,
                                    out string message)
        {
            if (!EmplacementsAubelia.Valide(emplacement) || d == null
                || string.IsNullOrWhiteSpace(d.nom))
            {
                message = "Sauvegarde T5 refusée : emplacement ou "
                          + "personnage invalide, rien n'a été écrasé.";
                return false;
            }
            string chemin = CheminExtension(emplacement);
            if (File.Exists(chemin) || File.Exists(chemin + ".bak"))
            {
                string jsonAncien = Lire(chemin, out string msgAncien);
                var ancien = jsonAncien == null ? null
                    : JsonUtility.FromJson<DonneesExtensionT5>(jsonAncien);
                if (ancien == null || ancien.version > VersionActuelle)
                {
                    message = "Sauvegarde T5 refusée : sidecar existant "
                              + "illisible (" + msgAncien + ") — intact, "
                              + "rien n'a été écrasé.";
                    return false;
                }
                if (!string.IsNullOrEmpty(ancien.nom)
                    && ancien.nom != d.nom)
                {
                    message = "Sauvegarde T5 refusée : sidecar de "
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

        /// <summary>Charge l'extension T5 ; migre depuis v4 (ou v3/v2/v1
        /// via v4) si absente. Retourne null + message clair si refus.</summary>
        public DonneesExtensionT5 ChargerExtension(int emplacement,
                                                   out string message,
                                                   out bool migreeDepuisV4)
        {
            migreeDepuisV4 = false;
            string chemin = CheminExtension(emplacement);
            if (File.Exists(chemin) || File.Exists(chemin + ".bak"))
            {
                string json = Lire(chemin, out message);
                if (json == null) return null;
                var d = JsonUtility.FromJson<DonneesExtensionT5>(json);
                if (d == null) { message = "Extension T5 illisible (JSON)."; return null; }
                if (d.version > VersionActuelle)
                {
                    message = $"Extension T5 version {d.version} plus récente " +
                              $"que le jeu ({VersionActuelle}) : refus, fichier intact.";
                    return null;
                }
                d.quetesT5 ??= new ChaineQuetesT5.InstantaneT5();
                d.accessibilite ??=
                    new AccessibiliteT5.InstantaneAccessibiliteT5();
                d.apparence ??= "heros";
                d.cheveux ??= "defaut";
                var v1 = _t1.ChargerPersonnage(emplacement, out _);
                if (v1 != null && !string.IsNullOrEmpty(d.nom)
                    && v1.nom != d.nom)
                {
                    message = $"Extension T5 de {d.nom} mais emplacement " +
                              $"occupé par {v1.nom} : refus d'appliquer.";
                    return null;
                }
                return d;
            }
            // Migration v4 -> v5 (SauvegardeT4 migre v3/v2/v1 au besoin).
            var v4 = _t4.ChargerExtension(emplacement, out string msgV4,
                                          out bool migreeV3);
            if (v4 == null) { message = msgV4; return null; }
            migreeDepuisV4 = true;
            message = migreeV3
                ? "Sauvegarde ancienne migrée vers les extensions T4 v4 + T5 v5."
                : "Sauvegarde v4 migrée vers l'extension T5 v5.";
            var v1m = _t1.ChargerPersonnage(emplacement, out _);
            return new DonneesExtensionT5
            {
                nom = v4.nom,
                zoneId = DefinitionsQuetesT4.NormaliserZone(v4.zoneId),
                posX = v4.posX, posY = v4.posY, posZ = v4.posZ,
                rotationY = v4.rotationY,
                classeId = v4.classeId, evolutionId = v4.evolutionId,
                elementChoisi = v4.elementChoisi,
                apparence = v1m != null ? v1m.apparence : "heros",
                cheveux = v1m != null ? v1m.cheveux : "defaut",
                quetesT5 = new ChaineQuetesT5.InstantaneT5(),
                accessibilite = AccessibiliteT5.Capturer(),
            };
        }

        // ---- Conversion état <-> DTO (coordinateur) ----
        public static DonneesExtensionT5 DepuisEtat(
            EtatJoueurT1 j, ChaineQuetesT5 chaine, CoordinateurT5 coord)
        {
            return new DonneesExtensionT5
            {
                nom = j.Nom,
                zoneId = DefinitionsQuetesT4.NormaliserZone(j.ZoneId),
                posX = j.PosX, posY = j.PosY, posZ = j.PosZ,
                rotationY = j.RotationY,
                classeId = j.ClasseId, evolutionId = j.EvolutionId,
                elementChoisi = j.ElementChoisi,
                apparence = j.Apparence,
                cheveux = CreationPersonnageT5.Valider(
                    j.Apparence, j.Cheveux).Id,
                quetesT5 = chaine.Capturer(),
                accessibilite = AccessibiliteT5.Capturer(),
                orGagneEndgame = (int)Math.Min(int.MaxValue,
                                               coord.OrGagneEndgame),
                contratsTermines = coord.ContratsTermines,
                contratsEprouveTermines = coord.ContratsEprouveTermines,
            };
        }

        public static void VersEtat(DonneesExtensionT5 d, EtatJoueurT1 j,
                                    ChaineQuetesT5 chaine,
                                    CoordinateurT5 coord)
        {
            chaine.Restaurer(d.quetesT5);
            coord.OrGagneEndgame = d.orGagneEndgame;
            coord.ContratsTermines = Math.Max(0, d.contratsTermines);
            coord.ContratsEprouveTermines =
                Math.Max(0, d.contratsEprouveTermines);
            // Apparence/cheveux : le v1 fait foi s'il est là ; sinon le
            // miroir v5, toujours validé sur le modèle fixe.
            if (CreationPersonnageT5.ApparenceValide(d.apparence)
                && string.IsNullOrEmpty(j.Apparence))
                j.Apparence = d.apparence;
            var coiffure = CreationPersonnageT5.Valider(j.Apparence,
                                                        j.Cheveux);
            j.Cheveux = coiffure.Id;
            CreationPersonnageT5.Choisir(j.Apparence, j.Cheveux);
            // Accessibilité du personnage chargé.
            AccessibiliteT5.Restaurer(d.accessibilite);
            // Éveil déjà terminé avant T5 (drapeau T4) : les drapeaux
            // élémentaires restent à gagner par les quêtes d'éveil.
            if (chaine.EveilComplet)
                j.AppliquerDeblocage(
                    DefinitionsEndgameT5.DeblocageEveilComplet);
        }

        // ---- Écriture atomique + backup + somme (même protocole T1-T4) ----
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
                var env = new EnveloppeT5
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
                message = "Extension T5 sauvegardée : " + chemin;
                return true;
            }
            catch (Exception e)
            {
                message = "Échec sauvegarde T5 (" + e.Message
                          + ") — ancien fichier intact.";
                return false;
            }
        }

        bool MemeContenu(string chemin, string donneesJson)
        {
            try
            {
                var env = JsonUtility.FromJson<EnveloppeT5>(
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
                var env = JsonUtility.FromJson<EnveloppeT5>(
                    File.ReadAllText(chemin));
                return env != null
                       && !string.IsNullOrEmpty(env.donneesJson)
                       && Somme(env.donneesJson) == env.sommeSha256;
            }
            catch { return false; }
        }

        string Lire(string chemin, out string message)
        {
            message = "Aucune extension T5 lisible : " + chemin;
            foreach (var candidat in new[] { chemin, chemin + ".bak" })
            {
                if (!File.Exists(candidat)) continue;
                try
                {
                    var env = JsonUtility.FromJson<EnveloppeT5>(
                        File.ReadAllText(candidat));
                    if (env == null || string.IsNullOrEmpty(env.donneesJson))
                        continue;
                    if (Somme(env.donneesJson) != env.sommeSha256)
                    { message = "Somme de contrôle invalide : " + candidat; continue; }
                    message = candidat.EndsWith(".bak")
                        ? "Extension T5 principale illisible : backup restauré."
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
