// Moteur de quêtes T5 — logique pure (aucun MonoBehaviour). Éveil
// séquentiel niveau 50 (7 quêtes, une par élément + finale) puis
// contrats d'endgame répétables en parallèle, palier Standard ou
// Éprouvé (choisi au départ, figé pour la complétion, sauvegardé).
// RETOUR AU DONNEUR (Dave, 2026-12-19) : dernier objectif = prête
// (? doré), remise chez le donneur, récompenses via callback une
// seule fois par complétion, abandon seulement pour les contrats.
// Mêmes signaux que T1-T4 (EvenementsT1), zone normalisée par T4.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T4Quetes;

namespace Aubelia.PortComplet.Gameplay.T5Quetes
{
    public enum EtatQueteT5
    { Verrouillee, Disponible, EnCours, Terminee }

    public sealed class ChaineQuetesT5
    {
        readonly Func<int> _niveau;
        readonly Func<bool> _bossFinalTermine; // gardien_du_coeur (T4)
        readonly Action<QueteT5, PalierContratT5> _recompenses;

        public readonly HashSet<string> Terminees = new HashSet<string>();
        public readonly HashSet<string> Actives = new HashSet<string>();
        public readonly Dictionary<string, int[]> Progression =
            new Dictionary<string, int[]>();
        public readonly Dictionary<string, int> Repetitions =
            new Dictionary<string, int>();
        public readonly Dictionary<string, int> RepetitionsEprouve =
            new Dictionary<string, int>();
        public readonly Dictionary<string, PalierContratT5> PaliersActifs =
            new Dictionary<string, PalierContratT5>();
        public readonly List<string> Suivies = new List<string>(); // max 5
        public const int SuiviMax = 5;

        public event Action<QueteT5, string[]> QueteCommencee;
        public event Action<QueteT5, ObjectifT4, int> ObjectifAvance;
        public event Action<QueteT5> QuetePreteARendre;
        public event Action<QueteT5, PalierContratT5, string[]> QueteTerminee;
        public event Action<QueteT5> QueteDisponible;
        public event Action<string[]> Dialogue;

        public ChaineQuetesT5(Func<int> niveau, Func<bool> bossFinalTermine,
                              Action<QueteT5, PalierContratT5> recompenses)
        {
            _niveau = niveau ?? (() => 1);
            _bossFinalTermine = bossFinalTermine ?? (() => false);
            _recompenses = recompenses ?? ((_, __) => { });
        }

        public IEnumerable<QueteT5> Toutes
        {
            get
            {
                foreach (var q in DefinitionsEndgameT5.Eveil) yield return q;
                foreach (var q in DefinitionsEndgameT5.Contrats) yield return q;
            }
        }

        /// <summary>Éveil complet terminé : palier Éprouvé débloqué.</summary>
        public bool EveilComplet =>
            Terminees.Contains("eveil_complet_q");

        public int EveilsTermines
        {
            get
            {
                int n = 0;
                foreach (var q in DefinitionsEndgameT5.Eveil)
                    if (Terminees.Contains(q.Id)) n++;
                return n;
            }
        }

        public EtatQueteT5 Etat(QueteT5 q)
        {
            if (q == null) return EtatQueteT5.Verrouillee;
            if (Actives.Contains(q.Id)) return EtatQueteT5.EnCours;
            if (Terminees.Contains(q.Id) && !q.Repetables)
                return EtatQueteT5.Terminee;
            return Disponible(q) ? EtatQueteT5.Disponible
                                 : EtatQueteT5.Verrouillee;
        }

        public bool Disponible(QueteT5 q)
        {
            if (q == null || Actives.Contains(q.Id)) return false;
            if (Terminees.Contains(q.Id) && !q.Repetables) return false;
            if (!_bossFinalTermine()) return false; // endgame après T4
            if (_niveau() < q.NiveauRequis) return false;
            if (q.PrerequisId == DefinitionsEndgameT5.QueteOuverture)
                return true; // déjà vérifié par _bossFinalTermine
            if (!string.IsNullOrEmpty(q.PrerequisId)
                && !Terminees.Contains(q.PrerequisId)) return false;
            return true;
        }

        /// <summary>Prochaine quête d'éveil (disponible ou en cours),
        /// null quand l'éveil est complet.</summary>
        public QueteT5 EveilCourant
        {
            get
            {
                foreach (var q in DefinitionsEndgameT5.Eveil)
                    if (!Terminees.Contains(q.Id)) return q;
                return null;
            }
        }

        public PalierContratT5 PalierDe(string queteId) =>
            PaliersActifs.TryGetValue(queteId, out var p)
                ? p : PalierContratT5.Standard;

        public int QuantiteCible(QueteT5 q, int indexObjectif) =>
            DefinitionsEndgameT5.QuantiteEffective(
                q.Objectifs[indexObjectif], PalierDe(q.Id));

        public int ProgressionDe(QueteT5 q, int indexObjectif)
        {
            if (Terminees.Contains(q.Id) && !Actives.Contains(q.Id))
                return q.Objectifs[indexObjectif].Quantite;
            return Progression.TryGetValue(q.Id, out var p)
                   && indexObjectif < p.Length ? p[indexObjectif] : 0;
        }

        /// <summary>Prête à rendre : active et tous les objectifs
        /// remplis. État DÉDUIT (aucun champ de sauvegarde) : une
        /// ancienne sauvegarde active+objectifs pleins se recharge
        /// prête (? doré), jamais terminée en douce ni récompensée
        /// deux fois. Récompenses/déblocage/suivante seulement à la
        /// remise chez le donneur (Dave, 2026-12-19).</summary>
        public bool PreteARendre(QueteT5 q) =>
            q != null && Actives.Contains(q.Id) && ObjectifsFinis(q);

        /// <summary>Parler à un PNJ/interactable, dans l'ordre WoW :
        /// 1) remise d'une quête prête chez ce donneur (? doré) ;
        /// 2) objectif Parler d'une quête active (si cet objectif
        /// remplit la quête ET que ce PNJ est son donneur, remise
        /// dans la même interaction, pas de double dialogue) ;
        /// 3) démarrage d'une quête disponible chez ce donneur (!).
        /// Le rappel ? gris est séparé (EssayerRappel) pour ne pas
        /// bloquer les tranches inférieures du coordinateur.
        /// Retourne true si quelque chose a été traité.</summary>
        public bool ParlerPnj(string pnjId)
        {
            if (string.IsNullOrEmpty(pnjId)) return false;
            foreach (var q in Toutes)
                if (q.DonneurId == pnjId && PreteARendre(q))
                { Terminer(q); return true; }
            var pretesAvant = new HashSet<string>();
            foreach (var q in Toutes)
                if (PreteARendre(q)) pretesAvant.Add(q.Id);
            if (SignalerInterne(TypeObjectifT1.Parler, pnjId, 1, "",
                                annoncerPrete: false))
            {
                bool remiseFaite = false;
                foreach (var q in Toutes)
                {
                    if (pretesAvant.Contains(q.Id) || !PreteARendre(q))
                        continue;
                    // Une remise par interaction ; les autres prêtes
                    // sont annoncées et gardent leur ? doré.
                    if (q.DonneurId == pnjId && !remiseFaite)
                    { Terminer(q); remiseFaite = true; }
                    else QuetePreteARendre?.Invoke(q);
                }
                return true;
            }
            foreach (var q in Toutes)
            {
                if (q.DonneurId != pnjId || !Disponible(q)) continue;
                Demarrer(q, PalierContratT5.Standard);
                // Donneur = premier objectif Parler : lui parler pour
                // prendre la quête compte, pas de re-dialogue absurde.
                if (q.Objectifs.Length > 1
                    && q.Objectifs[0].Type == TypeObjectifT1.Parler
                    && q.Objectifs[0].CibleId == pnjId)
                    SignalerInterne(TypeObjectifT1.Parler, pnjId, 1, "",
                                    annoncerPrete: true);
                return true;
            }
            return false;
        }

        /// <summary>Rappel ? gris : re-parler au donneur d'une quête
        /// active pas prête rappelle le premier objectif non rempli.
        /// Appelé par le coordinateur seulement si aucune tranche
        /// n'a rien traité (remise/démarrage/objectif d'abord).</summary>
        public bool EssayerRappel(string pnjId)
        {
            if (string.IsNullOrEmpty(pnjId)) return false;
            foreach (var q in Toutes)
            {
                if (q.DonneurId != pnjId || !Actives.Contains(q.Id)
                    || PreteARendre(q)) continue;
                for (int i = 0; i < q.Objectifs.Length; i++)
                    if (ProgressionDe(q, i) < QuantiteCible(q, i))
                    {
                        Dialogue?.Invoke(new[] {
                            $"{q.Objectifs[i].Libelle} " +
                            $"({ProgressionDe(q, i)}/{QuantiteCible(q, i)})" +
                            $" — {q.LieuFin}. Puis reviens me voir." });
                        return true;
                    }
            }
            return false;
        }

        public bool Demarrer(QueteT5 q, PalierContratT5 palier)
        {
            if (!Disponible(q)) return false;
            if (palier == PalierContratT5.Eprouve && !EveilComplet)
                return false; // Éprouvé = récompense de l'éveil complet
            Actives.Add(q.Id);
            Progression[q.Id] = new int[q.Objectifs.Length];
            PaliersActifs[q.Id] = q.Repetables
                ? palier : PalierContratT5.Standard;
            if (!Suivies.Contains(q.Id) && Suivies.Count < SuiviMax)
                Suivies.Add(q.Id);
            QueteCommencee?.Invoke(q, q.DialogueIntro);
            Dialogue?.Invoke(q.DialogueIntro);
            return true;
        }

        /// <summary>Signal gameplay, zone normalisée T4 : un loup du Lac
        /// Miroir ne compte pas pour le contrat de Givreval. "" = non
        /// filtré (objets/PNJ rapportés sans zone par le Monde).</summary>
        public bool Signaler(TypeObjectifT1 type, string cibleId,
                             int quantite = 1, string zoneId = "") =>
            SignalerInterne(type, cibleId, quantite, zoneId,
                            annoncerPrete: true);

        bool SignalerInterne(TypeObjectifT1 type, string cibleId,
                             int quantite, string zoneId,
                             bool annoncerPrete)
        {
            bool traite = false;
            string zone = DefinitionsQuetesT4.NormaliserZone(zoneId);
            foreach (var q in new List<QueteT5>(Toutes))
            {
                if (!Actives.Contains(q.Id)) continue;
                if (zone.Length > 0 && type != TypeObjectifT1.Atteindre
                    && q.ZoneId != zone) continue;
                var prog = Progression[q.Id];
                bool avanceQuete = false;
                for (int i = 0; i < q.Objectifs.Length; i++)
                {
                    var o = q.Objectifs[i];
                    if (o.Type != type || o.CibleId != cibleId) continue;
                    if (prog[i] >= QuantiteCible(q, i)) continue;
                    bool precedentsFinis = true;
                    for (int j = 0; j < i; j++)
                        if (prog[j] < QuantiteCible(q, j))
                            precedentsFinis = false;
                    if (!precedentsFinis) continue;
                    prog[i] = Math.Min(QuantiteCible(q, i),
                                       prog[i] + Math.Max(1, quantite));
                    traite = true;
                    avanceQuete = true;
                    ObjectifAvance?.Invoke(q, o, prog[i]);
                    break; // un signal = un objectif par quête
                }
                // Dernier objectif = PRÊTE, pas terminée : le
                // retour au donneur octroie tout (ParlerPnj).
                if (annoncerPrete && avanceQuete && PreteARendre(q))
                    QuetePreteARendre?.Invoke(q);
            }
            return traite;
        }

        bool ObjectifsFinis(QueteT5 q)
        {
            if (!Progression.TryGetValue(q.Id, out var prog))
                return false;
            for (int i = 0; i < q.Objectifs.Length; i++)
                if (prog[i] < QuantiteCible(q, i)) return false;
            return true;
        }

        // Remise chez le donneur seulement (ParlerPnj, quête prête).
        void Terminer(QueteT5 q)
        {
            if (!Actives.Contains(q.Id)) return; // jamais deux remises
            var palier = PalierDe(q.Id);
            Actives.Remove(q.Id);
            PaliersActifs.Remove(q.Id);
            bool premiere = Terminees.Add(q.Id);
            if (q.Repetables)
            {
                Repetitions[q.Id] =
                    Repetitions.TryGetValue(q.Id, out var n) ? n + 1 : 1;
                if (palier == PalierContratT5.Eprouve)
                    RepetitionsEprouve[q.Id] =
                        RepetitionsEprouve.TryGetValue(q.Id, out var e)
                            ? e + 1 : 1;
            }
            if (!q.Repetables) Suivies.Remove(q.Id);
            if (premiere || q.Repetables) _recompenses(q, palier);
            QueteTerminee?.Invoke(q, palier, q.DialogueFin);
            Dialogue?.Invoke(q.DialogueFin);
            foreach (var s in Toutes)
                if (s.PrerequisId == q.Id && Disponible(s))
                    QueteDisponible?.Invoke(s);
        }

        /// <summary>Abandon : contrats seulement, jamais l'éveil.</summary>
        public bool Abandonner(string queteId)
        {
            var q = DefinitionsEndgameT5.ParId(queteId);
            if (q == null || !q.Abandonnable || !Actives.Contains(q.Id))
                return false;
            Actives.Remove(q.Id);
            Progression.Remove(q.Id);
            PaliersActifs.Remove(q.Id);
            Suivies.Remove(q.Id);
            return true;
        }

        public bool BasculerSuivi(string queteId)
        {
            if (Suivies.Remove(queteId)) return true;
            if (Suivies.Count >= SuiviMax) return false;
            Suivies.Add(queteId);
            return true;
        }

        // ---- Instantané sauvegarde (sidecar v5, voir SauvegardeT5) ----
        [Serializable]
        public sealed class InstantaneT5
        {
            public string[] terminees = Array.Empty<string>();
            public string[] actives = Array.Empty<string>();
            public string[] progressionCles = Array.Empty<string>();
            public string[] progressionValeurs = Array.Empty<string>();
            public string[] repetitionsCles = Array.Empty<string>();
            public int[] repetitionsValeurs = Array.Empty<int>();
            public string[] repetitionsEprouveCles = Array.Empty<string>();
            public int[] repetitionsEprouveValeurs = Array.Empty<int>();
            public string[] paliersActifsCles = Array.Empty<string>();
            public int[] paliersActifsValeurs = Array.Empty<int>();
            public string[] suivies = Array.Empty<string>();
        }

        public InstantaneT5 Capturer()
        {
            var s = new InstantaneT5
            {
                terminees = new List<string>(Terminees).ToArray(),
                actives = new List<string>(Actives).ToArray(),
                suivies = Suivies.ToArray(),
            };
            var cles = new List<string>(); var vals = new List<string>();
            foreach (var kv in Progression)
            { cles.Add(kv.Key); vals.Add(string.Join(",", kv.Value)); }
            s.progressionCles = cles.ToArray();
            s.progressionValeurs = vals.ToArray();
            CapturerCompteurs(Repetitions, out s.repetitionsCles,
                              out s.repetitionsValeurs);
            CapturerCompteurs(RepetitionsEprouve,
                              out s.repetitionsEprouveCles,
                              out s.repetitionsEprouveValeurs);
            var pc = new List<string>(); var pv = new List<int>();
            foreach (var kv in PaliersActifs)
            { pc.Add(kv.Key); pv.Add((int)kv.Value); }
            s.paliersActifsCles = pc.ToArray();
            s.paliersActifsValeurs = pv.ToArray();
            return s;
        }

        static void CapturerCompteurs(Dictionary<string, int> source,
                                      out string[] cles, out int[] valeurs)
        {
            var c = new List<string>(); var v = new List<int>();
            foreach (var kv in source) { c.Add(kv.Key); v.Add(kv.Value); }
            cles = c.ToArray(); valeurs = v.ToArray();
        }

        public void Restaurer(InstantaneT5 s)
        {
            Terminees.Clear(); Actives.Clear(); Progression.Clear();
            Repetitions.Clear(); RepetitionsEprouve.Clear();
            PaliersActifs.Clear(); Suivies.Clear();
            if (s == null) return;
            foreach (var id in s.terminees ?? Array.Empty<string>())
                if (DefinitionsEndgameT5.ParId(id) != null) Terminees.Add(id);
            foreach (var id in s.actives ?? Array.Empty<string>())
            {
                var q = DefinitionsEndgameT5.ParId(id);
                if (q == null || (Terminees.Contains(id) && !q.Repetables))
                    continue;
                Actives.Add(id);
                Progression[id] = new int[q.Objectifs.Length];
            }
            var cles = s.progressionCles ?? Array.Empty<string>();
            var vals = s.progressionValeurs ?? Array.Empty<string>();
            for (int i = 0; i < Math.Min(cles.Length, vals.Length); i++)
            {
                if (!Progression.TryGetValue(cles[i], out var prog)) continue;
                var morceaux = vals[i].Split(',');
                for (int j = 0; j < Math.Min(prog.Length, morceaux.Length); j++)
                    if (int.TryParse(morceaux[j], out var v))
                        prog[j] = Math.Max(0, v);
            }
            RestaurerCompteurs(s.repetitionsCles, s.repetitionsValeurs,
                               Repetitions);
            RestaurerCompteurs(s.repetitionsEprouveCles,
                               s.repetitionsEprouveValeurs,
                               RepetitionsEprouve);
            var pc = s.paliersActifsCles ?? Array.Empty<string>();
            var pv = s.paliersActifsValeurs ?? Array.Empty<int>();
            for (int i = 0; i < Math.Min(pc.Length, pv.Length); i++)
                if (Actives.Contains(pc[i]))
                    PaliersActifs[pc[i]] = pv[i] == (int)PalierContratT5.Eprouve
                        ? PalierContratT5.Eprouve : PalierContratT5.Standard;
            foreach (var id in s.suivies ?? Array.Empty<string>())
                if (Suivies.Count < SuiviMax && !Suivies.Contains(id))
                    Suivies.Add(id);
        }

        static void RestaurerCompteurs(string[] cles, int[] valeurs,
                                       Dictionary<string, int> cible)
        {
            cles ??= Array.Empty<string>();
            valeurs ??= Array.Empty<int>();
            for (int i = 0; i < Math.Min(cles.Length, valeurs.Length); i++)
                if (DefinitionsEndgameT5.ParId(cles[i]) != null)
                    cible[cles[i]] = Math.Max(0, valeurs[i]);
        }
    }
}
