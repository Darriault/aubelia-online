// Sauvegarde Unity T1 — versionnée, atomique, avec backup et somme de
// contrôle. Unity REPART À ZÉRO : nouveau dossier/fichiers propres à Unity
// (Application.persistentDataPath/AubeliaUnity/Sauvegardes), jamais la
// sauvegarde Godot de Dave, jamais un chemin du projet Godot/PC.
// Réglages dans un fichier SÉPARÉ (reglages.json) : changer de personnage
// ne touche pas la caméra/les volumes, et l'inverse.
// Écriture : .tmp dans le même dossier -> flush disque -> copie de
// l'ancien en .bak -> remplacement atomique. Chargement : fichier
// principal, sinon .bak, sinon erreur claire (jamais d'écrasement muet).
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Quetes
{
    [Serializable] public sealed class PaireInt { public string cle; public int valeur; }
    [Serializable] public sealed class PaireTexte { public string cle; public string valeur; }

    [Serializable]
    public sealed class DonneesPersonnageT1
    {
        public int version = SauvegardeT1.VersionActuelle;
        public string horodatageUtc = "";
        public string nom = "Voyageur", apparence = "heros", cheveux = "defaut";
        public string classeId = "sans_classe", evolutionId = "", elementChoisi = "";
        public int niveau = 1, experience;
        public float vie, mana, endurance;
        // Défauts = naissance ville (Dave, 2026-12-17) : un DTO
        // vierge ou un champ absent ne doit jamais naître à
        // l'origine ni hors ville. Les sauvegardes existantes
        // portent leurs vraies valeurs, inchangées.
        public string zoneId = EtatJoueurT1.ZoneNaissance;
        public float posX = EtatJoueurT1.PosNaissanceX,
                     posY = EtatJoueurT1.PosNaissanceY,
                     posZ = EtatJoueurT1.PosNaissanceZ,
                     rotationY = EtatJoueurT1.RotationNaissance;
        public string essence = "feu";
        public string[] barreSorts = new string[5];
        public PaireInt[] niveauxSorts = Array.Empty<PaireInt>();
        public string[] deblocages = Array.Empty<string>();
        public string[] objetsQuete = Array.Empty<string>();
        public PaireInt[] caracteristiques = Array.Empty<PaireInt>();
        // Inventaire / équipement / forge (état existant sérialisé tel quel ;
        // rappel défaut hérité : + par item_id, pas par exemplaire)
        public int or; // int : JsonUtility ne garantit pas long
        public PaireInt[] sac = Array.Empty<PaireInt>();
        public PaireTexte[] equipe = Array.Empty<PaireTexte>();
        public PaireInt[] ameliorations = Array.Empty<PaireInt>();
        public int palierLame;
        public string accordageActuel = "";
        public ChaineQuetesT1.Instantane quetes = new ChaineQuetesT1.Instantane();
    }

    [Serializable]
    public sealed class DonneesReglagesT1
    {
        public int version = SauvegardeT1.VersionActuelle;
        public int presetCamera = 1;        // basse MMORPG par défaut (Dave)
        public float echelleInterface = 1f; // 0.8 .. 1.3
        public float volumeMusique = 0.8f, volumeEffets = 0.9f;
        public bool afficherTracker = true, afficherMinimap = true;
    }

    [Serializable]
    sealed class Enveloppe
    {
        public int version;
        public string sommeSha256 = "";
        public string donneesJson = "";
    }

    public sealed class SauvegardeT1
    {
        public const int VersionActuelle = 1;
        public const int Emplacements = 3;
        readonly string _dossier;

        /// <param name="dossier">Injectable pour les tests ; par défaut le
        /// dossier Unity du joueur (jamais le projet Godot).</param>
        public SauvegardeT1(string dossier = null)
        {
            _dossier = string.IsNullOrEmpty(dossier)
                ? Path.Combine(Application.persistentDataPath, "AubeliaUnity", "Sauvegardes")
                : dossier;
            if (_dossier.IndexOf("MMORPG_2D_Pixel", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new InvalidOperationException(
                    "Refus : ce chemin vise le projet Godot. La sauvegarde Unity est séparée.");
        }

        public string CheminPersonnage(int emplacement) =>
            Path.Combine(_dossier, $"aubelia-unity-personnage-{Borner(emplacement)}.json");
        public string CheminReglages => Path.Combine(_dossier, "aubelia-unity-reglages.json");
        static int Borner(int e) => Math.Max(1, Math.Min(Emplacements, e));
        /// <summary>Emplacement hors 1..3 = inexistant, jamais borné
        /// en silence vers l'emplacement 1 (P0).</summary>
        public bool Existe(int emplacement) =>
            EmplacementsAubelia.Valide(emplacement)
            && File.Exists(CheminPersonnage(emplacement));

        // ---- Personnage ----
        /// <summary>Sauve, défense en profondeur (P0) : refuse
        /// d'écraser un fichier illisible/version future, un autre
        /// personnage en sauvegarde normale, ou un emplacement occupé
        /// en création sans confirmation explicite d'écrasement.
        /// Le verrou du coordinateur reste la première barrière.</summary>
        public bool SauverPersonnage(int emplacement, DonneesPersonnageT1 d,
                                     bool nouveauPersonnage, out string message,
                                     bool confirmerEcrasement = false)
        {
            if (!EmplacementsAubelia.Valide(emplacement) || d == null
                || string.IsNullOrWhiteSpace(d.nom))
            {
                message = "Sauvegarde refusée : emplacement ou "
                          + "personnage invalide, rien n'a été écrasé.";
                return false;
            }
            string chemin = CheminPersonnage(emplacement);
            if (File.Exists(chemin) || File.Exists(chemin + ".bak"))
            {
                var ancien = ChargerPersonnage(emplacement, out string msgAncien);
                if (ancien == null)
                {
                    // Illisible/corrompu/version future : jamais
                    // écrasé, même en création confirmée. La voie
                    // propre = suppression confirmée à la sélection.
                    message = "Sauvegarde refusée : fichier existant "
                              + "illisible (" + msgAncien + ") — intact, "
                              + "rien n'a été écrasé.";
                    return false;
                }
                if (ancien.nom != d.nom && !confirmerEcrasement)
                {
                    message = $"L'emplacement {emplacement} contient déjà {ancien.nom} " +
                              $"(niv. {ancien.niveau}), pas {d.nom}. " +
                              "Écrasement refusé sans confirmation explicite.";
                    return false;
                }
                if (ancien.nom == d.nom && nouveauPersonnage
                    && !confirmerEcrasement)
                {
                    message = $"L'emplacement {emplacement} contient déjà {ancien.nom} " +
                              $"(niv. {ancien.niveau}). Création refusée "
                              + "sans confirmation explicite.";
                    return false;
                }
            }
            d.version = VersionActuelle;
            d.horodatageUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            return Ecrire(chemin, JsonUtility.ToJson(d, true), out message);
        }

        public DonneesPersonnageT1 ChargerPersonnage(int emplacement, out string message)
        {
            if (!EmplacementsAubelia.Valide(emplacement))
            {
                message = "Emplacement " + emplacement + " invalide (1 à 3).";
                return null;
            }
            string json = Lire(CheminPersonnage(emplacement), out message);
            if (json == null) return null;
            var d = JsonUtility.FromJson<DonneesPersonnageT1>(json);
            if (d == null) { message = "Sauvegarde illisible (JSON)."; return null; }
            if (d.version > VersionActuelle)
            {
                message = $"Sauvegarde version {d.version} plus récente que le jeu " +
                          $"({VersionActuelle}) : chargement refusé, fichier intact.";
                return null;
            }
            Migrer(d);
            return d;
        }

        /// <summary>Résumé pour l'écran de sélection (simpliste validé
        /// Dave). Distingue vide et illisible : un fichier illisible
        /// n'est jamais présenté comme un emplacement libre.</summary>
        public string Resume(int emplacement)
        {
            if (!EmplacementsAubelia.Valide(emplacement))
                return "Emplacement invalide";
            if (!Existe(emplacement)
                && !File.Exists(CheminPersonnage(emplacement) + ".bak"))
                return "Emplacement vide";
            var d = ChargerPersonnage(emplacement, out _);
            if (d == null)
                return "Sauvegarde illisible — rien n'a été écrasé";
            string classe = string.IsNullOrEmpty(d.evolutionId)
                ? d.classeId : d.evolutionId;
            return $"{d.nom} — niveau {d.niveau} — {classe} — {d.zoneId}";
        }

        // ---- Réglages (séparés du personnage) ----
        public bool SauverReglages(DonneesReglagesT1 r, out string message)
        {
            r.version = VersionActuelle;
            return Ecrire(CheminReglages, JsonUtility.ToJson(r, true), out message);
        }
        public DonneesReglagesT1 ChargerReglages()
        {
            string json = Lire(CheminReglages, out _);
            var r = json == null ? null : JsonUtility.FromJson<DonneesReglagesT1>(json);
            return r ?? new DonneesReglagesT1();
        }

        static void Migrer(DonneesPersonnageT1 d)
        {
            // v0 -> v1 : champs absents = valeurs par défaut du DTO.
            d.barreSorts ??= new string[5];
            if (d.barreSorts.Length != 5)
            {
                var b = new string[5];
                Array.Copy(d.barreSorts, b, Math.Min(5, d.barreSorts.Length));
                d.barreSorts = b;
            }
            d.niveauxSorts ??= Array.Empty<PaireInt>();
            d.deblocages ??= Array.Empty<string>();
            d.objetsQuete ??= Array.Empty<string>();
            d.sac ??= Array.Empty<PaireInt>();
            d.equipe ??= Array.Empty<PaireTexte>();
            d.ameliorations ??= Array.Empty<PaireInt>();
            d.caracteristiques ??= Array.Empty<PaireInt>();
            d.quetes ??= new ChaineQuetesT1.Instantane();
            d.version = VersionActuelle;
        }

        // ---- Écriture atomique + backup + somme ----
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
                var env = new Enveloppe
                {
                    version = VersionActuelle,
                    sommeSha256 = Somme(donneesJson),
                    donneesJson = donneesJson,
                };
                string tmp = chemin + ".tmp";
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                using (var sw = new StreamWriter(fs, new UTF8Encoding(false)))
                {
                    sw.Write(JsonUtility.ToJson(env, true));
                    sw.Flush();
                    fs.Flush(true); // sur le disque avant le remplacement
                }
                if (File.Exists(chemin))
                {
                    // Backup seulement si le principal actuel est une
                    // enveloppe valide : sinon on garderait le .bak
                    // sain au lieu de l'écraser par le fichier corrompu.
                    if (EnveloppeValide(chemin))
                        File.Copy(chemin, chemin + ".bak", true);
                    File.Replace(tmp, chemin, null);
                }
                else File.Move(tmp, chemin);
                message = "Sauvegardé.";
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Sauvegarde] Échec : " + e.Message);
                message = "Échec de sauvegarde — ancien fichier intact.";
                return false;
            }
        }

        bool MemeContenu(string chemin, string donneesJson)
        {
            try
            {
                var env = JsonUtility.FromJson<Enveloppe>(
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
                var env = JsonUtility.FromJson<Enveloppe>(
                    File.ReadAllText(chemin));
                return env != null
                       && !string.IsNullOrEmpty(env.donneesJson)
                       && Somme(env.donneesJson) == env.sommeSha256;
            }
            catch { return false; }
        }

        string Lire(string chemin, out string message)
        {
            foreach (var candidat in new[] { chemin, chemin + ".bak" })
            {
                if (!File.Exists(candidat)) continue;
                try
                {
                    var env = JsonUtility.FromJson<Enveloppe>(File.ReadAllText(candidat));
                    if (env == null || string.IsNullOrEmpty(env.donneesJson)) continue;
                    if (Somme(env.donneesJson) != env.sommeSha256)
                    {
                        message = "Somme de contrôle invalide : " + candidat;
                        continue; // essaie le backup
                    }
                    message = candidat.EndsWith(".bak")
                        ? "Fichier principal illisible : backup restauré." : "OK";
                    return env.donneesJson;
                }
                catch (Exception e) { message = e.Message; }
            }
            message = "Aucune sauvegarde lisible : " + chemin;
            return null;
        }

        static string Somme(string texte)
        {
            using (var sha = SHA256.Create())
            {
                var octets = sha.ComputeHash(Encoding.UTF8.GetBytes(texte ?? ""));
                var sb = new StringBuilder(octets.Length * 2);
                foreach (var b in octets) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // ---- Conversion état <-> DTO ----
        public static DonneesPersonnageT1 DepuisEtat(EtatJoueurT1 e, ChaineQuetesT1 chaine)
        {
            var d = new DonneesPersonnageT1
            {
                nom = e.Nom, apparence = e.Apparence, cheveux = e.Cheveux,
                classeId = e.ClasseId, evolutionId = e.EvolutionId,
                elementChoisi = e.ElementChoisi,
                niveau = e.Niveau, experience = e.Experience,
                vie = e.Vie, mana = e.Mana, endurance = e.Endurance,
                zoneId = e.ZoneId, posX = e.PosX, posY = e.PosY, posZ = e.PosZ,
                rotationY = e.RotationY, essence = e.Essence,
                barreSorts = (string[])e.BarreSorts.Clone(),
                deblocages = new List<string>(e.Deblocages).ToArray(),
                objetsQuete = e.ObjetsQuete.ToArray(),
                or = (int)Math.Min(int.MaxValue, e.Inventaire.Or),
                palierLame = e.Forge.PalierLame,
                accordageActuel = e.Forge.AccordageActuel,
                quetes = chaine != null ? chaine.Capturer() : new ChaineQuetesT1.Instantane(),
            };
            d.niveauxSorts = Paires(e.NiveauxSorts);
            d.caracteristiques = Paires(e.Carac.Valeurs);
            d.sac = Paires(e.Inventaire.Sac);
            d.ameliorations = Paires(e.Inventaire.Ameliorations);
            var eq = new List<PaireTexte>();
            foreach (var kv in e.Inventaire.Equipe)
                eq.Add(new PaireTexte { cle = kv.Key, valeur = kv.Value });
            d.equipe = eq.ToArray();
            return d;
        }

        public static void VersEtat(DonneesPersonnageT1 d, EtatJoueurT1 e)
        {
            e.Nom = d.nom; e.Apparence = d.apparence; e.Cheveux = d.cheveux;
            e.ClasseId = d.classeId; e.EvolutionId = d.evolutionId;
            e.ElementChoisi = d.elementChoisi;
            e.Niveau = Math.Max(1, d.niveau); e.Experience = Math.Max(0, d.experience);
            e.ZoneId = string.IsNullOrEmpty(d.zoneId)
                ? EtatJoueurT1.ZoneNaissance : d.zoneId;
            e.PosX = d.posX; e.PosY = d.posY; e.PosZ = d.posZ; e.RotationY = d.rotationY;
            // Repli premier placement : zone ville (ou absente)
            // avec position invalide = ancien défaut de création
            // « pos 0 », on naît au spawn ville. Une vraie
            // position sauvée, ville ou forêt, n'est jamais
            // touchée ; une zone hors ville invalide reste aux
            // ponts de continuité (jamais déplacée ici).
            if (EtatJoueurT1.EstZoneVille(e.ZoneId)
                && EtatJoueurT1.PositionInvalide(e.PosX, e.PosY, e.PosZ))
                e.PlacerNaissance();
            e.Essence = string.IsNullOrEmpty(d.essence) ? "feu" : d.essence;
            for (int i = 0; i < 5; i++) e.BarreSorts[i] = d.barreSorts[i] ?? "";
            e.NiveauxSorts.Clear();
            foreach (var p in d.niveauxSorts) e.NiveauxSorts[p.cle] = p.valeur;
            e.Deblocages.Clear();
            foreach (var id in d.deblocages) e.Deblocages.Add(id);
            e.ObjetsQuete.Clear(); e.ObjetsQuete.AddRange(d.objetsQuete);
            foreach (var p in d.caracteristiques)
                if (e.Carac.Valeurs.ContainsKey(p.cle)) e.Carac.Valeurs[p.cle] = p.valeur;
            e.Inventaire.Or = Math.Max(0, d.or);
            e.Inventaire.Sac.Clear();
            foreach (var p in d.sac) if (p.valeur > 0) e.Inventaire.Sac[p.cle] = p.valeur;
            e.Inventaire.Equipe.Clear();
            foreach (var p in d.equipe) e.Inventaire.Equipe[p.cle] = p.valeur;
            e.Inventaire.Ameliorations.Clear();
            foreach (var p in d.ameliorations)
                e.Inventaire.Ameliorations[p.cle] = Math.Max(0, Math.Min(10, p.valeur));
            e.Forge.PalierLame = Math.Max(0, Math.Min(5, d.palierLame));
            e.Forge.AccordageActuel = d.accordageActuel ?? "";
            e.Vie = d.vie; e.Mana = d.mana; e.Endurance = d.endurance;
            e.ReappliquerDeblocages();
            if (e.Vie <= 0f) e.Vie = e.VieMax; // jamais respawn mort au chargement
            e.BornerVitalite();
        }

        static PaireInt[] Paires(Dictionary<string, int> dict)
        {
            var liste = new List<PaireInt>();
            foreach (var kv in dict)
                liste.Add(new PaireInt { cle = kv.Key, valeur = kv.Value });
            return liste.ToArray();
        }
    }
}
