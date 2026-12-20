// Moteur de quêtes T4 — logique pure (aucun MonoBehaviour). Acte II
// élémentaire séquentiel en avant (6 cartes, gate par accordage entre
// chacune) + habitants des villages / contrats des 12 branches en
// parallèle. RETOUR AU DONNEUR (Dave, 2026-12-19) : dernier objectif
// = prête (? doré), remise chez le donneur (carte suivante seulement
// là), récompenses une seule fois, abandon seulement hors histoire.
// Gates ouvertes = drapeaux permanents
// (element_env Godot) : une fois traversée avec le bon accordage, la
// gate reste ouverte même si la lame change d'accordage ensuite.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.Gameplay.T4Quetes
{
    public enum EtatQueteT4
    { Verrouillee, Disponible, EnCours, Terminee }

    public sealed class ChaineQuetesT4
    {
        readonly Func<int> _niveau;
        readonly Func<bool> _t3Terminee;
        readonly Action<QueteT4> _recompenses;

        public readonly HashSet<string> Terminees = new HashSet<string>();
        public readonly HashSet<string> Actives = new HashSet<string>();
        public readonly Dictionary<string, int[]> Progression =
            new Dictionary<string, int[]>();
        public readonly Dictionary<string, int> Repetitions =
            new Dictionary<string, int>();
        public readonly List<string> Suivies = new List<string>(); // max 5
        /// <summary>Zones dont la gate a été traversée (accordage ok).</summary>
        public readonly HashSet<string> GatesOuvertes = new HashSet<string>();
        public const int SuiviMax = 5;

        public event Action<QueteT4, string[]> QueteCommencee;
        public event Action<QueteT4, ObjectifT4, int> ObjectifAvance;
        public event Action<QueteT4> QuetePreteARendre;
        public event Action<QueteT4, string[]> QueteTerminee;
        public event Action<QueteT4> QueteDisponible;
        public event Action<string[]> Dialogue;

        /// <param name="niveau">Niveau joueur (EtatJoueurT1).</param>
        /// <param name="t3Terminee">Descente T3 finie (boss 50, niv. 35).</param>
        /// <param name="recompenses">Octroi exp/or/items/déblocage.</param>
        public ChaineQuetesT4(Func<int> niveau, Func<bool> t3Terminee,
                              Action<QueteT4> recompenses)
        {
            _niveau = niveau ?? (() => 1);
            _t3Terminee = t3Terminee ?? (() => false);
            _recompenses = recompenses ?? (_ => { });
        }

        public IEnumerable<QueteT4> Toutes
        {
            get
            {
                foreach (var q in DefinitionsQuetesT4.Histoire) yield return q;
                foreach (var q in DefinitionsQuetesT4.Secondaires) yield return q;
            }
        }

        public EtatQueteT4 Etat(QueteT4 q)
        {
            if (q == null) return EtatQueteT4.Verrouillee;
            if (Actives.Contains(q.Id)) return EtatQueteT4.EnCours;
            if (Terminees.Contains(q.Id) && !q.Repetables)
                return EtatQueteT4.Terminee;
            return Disponible(q) ? EtatQueteT4.Disponible
                                 : EtatQueteT4.Verrouillee;
        }

        public bool Disponible(QueteT4 q)
        {
            if (q == null || Actives.Contains(q.Id)) return false;
            if (Terminees.Contains(q.Id) && !q.Repetables) return false;
            if (!_t3Terminee()) return false;          // T4 après boss 50 T3
            if (_niveau() < q.NiveauRequis) return false;
            if (!string.IsNullOrEmpty(q.PrerequisId)
                && !Terminees.Contains(q.PrerequisId)) return false;
            return true;
        }

        /// <summary>Prochaine quête histoire (disponible ou en cours).</summary>
        public QueteT4 HistoireCourante
        {
            get
            {
                foreach (var q in DefinitionsQuetesT4.Histoire)
                    if (!Terminees.Contains(q.Id)) return q;
                return null;
            }
        }

        /// <summary>Cartes principales débloquées : le Val de Givre
        /// d'emblée (après T3), +1 par gate d'histoire traversée.</summary>
        public List<string> CartesDebloquees()
        {
            var cartes = new List<string>();
            if (!_t3Terminee()) return cartes;
            cartes.Add(DefinitionsQuetesT4.Principales[0].Id);
            foreach (var q in DefinitionsQuetesT4.Histoire)
                if (q.DeblocageId.StartsWith("carte_")
                    && Terminees.Contains(q.Id))
                    cartes.Add(q.DeblocageId.Substring(6));
            return cartes;
        }

        public bool CarteDebloquee(string zoneId)
        {
            var z = DefinitionsQuetesT4.ZoneParId(zoneId);
            if (z == null) return false;
            // Branche : ouverte quand sa carte parente l'est.
            string parent = z.Principale ? z.Id : z.ParentId;
            return CartesDebloquees().Contains(parent);
        }

        public int ProgressionDe(QueteT4 q, int indexObjectif)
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
        public bool PreteARendre(QueteT4 q) =>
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
                Demarrer(q);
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
                    if (ProgressionDe(q, i) < q.Objectifs[i].Quantite)
                    {
                        Dialogue?.Invoke(new[] {
                            $"{q.Objectifs[i].Libelle} " +
                            $"({ProgressionDe(q, i)}/{q.Objectifs[i].Quantite})" +
                            $" — {q.LieuFin}. Puis reviens me voir." });
                        return true;
                    }
            }
            return false;
        }

        public bool Demarrer(QueteT4 q)
        {
            if (!Disponible(q)) return false;
            Actives.Add(q.Id);
            Progression[q.Id] = new int[q.Objectifs.Length];
            if (!Suivies.Contains(q.Id) && Suivies.Count < SuiviMax)
                Suivies.Add(q.Id);
            QueteCommencee?.Invoke(q, q.DialogueIntro);
            Dialogue?.Invoke(q.DialogueIntro);
            return true;
        }

        /// <summary>Signal gameplay (monstre mort, butin/récolte, objet,
        /// PNJ, zone). Zone normalisée : un loup du Lac Miroir ne compte
        /// pas pour la quête du Val de Givre. "" = non filtré (objets/
        /// PNJ rapportés sans zone par le Monde).</summary>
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
            foreach (var q in new List<QueteT4>(Toutes))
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
                    if (prog[i] >= o.Quantite) continue;
                    // Objectifs ordonnés : services du village, puis
                    // préparation, puis gate, puis gardien — logique
                    // réelle, jamais le boss avant la gate.
                    bool precedentsFinis = true;
                    for (int j = 0; j < i; j++)
                        if (prog[j] < q.Objectifs[j].Quantite)
                            precedentsFinis = false;
                    if (!precedentsFinis) continue;
                    prog[i] = Math.Min(o.Quantite,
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

        bool ObjectifsFinis(QueteT4 q)
        {
            if (!Progression.TryGetValue(q.Id, out var prog))
                return false;
            for (int i = 0; i < q.Objectifs.Length; i++)
                if (prog[i] < q.Objectifs[i].Quantite) return false;
            return true;
        }

        // Remise chez le donneur seulement (ParlerPnj, quête prête).
        void Terminer(QueteT4 q)
        {
            if (!Actives.Remove(q.Id)) return; // jamais deux remises
            bool premiere = Terminees.Add(q.Id);
            if (q.Repetables)
                Repetitions[q.Id] = Repetitions.TryGetValue(q.Id, out var n)
                    ? n + 1 : 1;
            if (!q.Repetables) Suivies.Remove(q.Id);
            if (premiere || q.Repetables) _recompenses(q);
            QueteTerminee?.Invoke(q, q.DialogueFin);
            Dialogue?.Invoke(q.DialogueFin);
            foreach (var s in Toutes)
                if (s.PrerequisId == q.Id && Disponible(s))
                    QueteDisponible?.Invoke(s);
        }

        /// <summary>Abandon : habitants/contrats seulement.</summary>
        public bool Abandonner(string queteId)
        {
            var q = DefinitionsQuetesT4.ParId(queteId);
            if (q == null || !q.Abandonnable || !Actives.Contains(q.Id))
                return false;
            Actives.Remove(q.Id);
            Progression.Remove(q.Id);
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

        // ---- Instantané sauvegarde (sidecar v4, voir SauvegardeT4) ----
        [Serializable]
        public sealed class InstantaneT4
        {
            public string[] terminees = Array.Empty<string>();
            public string[] actives = Array.Empty<string>();
            public string[] progressionCles = Array.Empty<string>();
            public string[] progressionValeurs = Array.Empty<string>(); // "1,0,3"
            public string[] repetitionsCles = Array.Empty<string>();
            public int[] repetitionsValeurs = Array.Empty<int>();
            public string[] suivies = Array.Empty<string>();
            public string[] gatesOuvertes = Array.Empty<string>();
        }

        public InstantaneT4 Capturer()
        {
            var s = new InstantaneT4
            {
                terminees = new List<string>(Terminees).ToArray(),
                actives = new List<string>(Actives).ToArray(),
                suivies = Suivies.ToArray(),
                gatesOuvertes = new List<string>(GatesOuvertes).ToArray(),
            };
            var cles = new List<string>(); var vals = new List<string>();
            foreach (var kv in Progression)
            { cles.Add(kv.Key); vals.Add(string.Join(",", kv.Value)); }
            s.progressionCles = cles.ToArray();
            s.progressionValeurs = vals.ToArray();
            var rc = new List<string>(); var rv = new List<int>();
            foreach (var kv in Repetitions) { rc.Add(kv.Key); rv.Add(kv.Value); }
            s.repetitionsCles = rc.ToArray();
            s.repetitionsValeurs = rv.ToArray();
            return s;
        }

        public void Restaurer(InstantaneT4 s)
        {
            Terminees.Clear(); Actives.Clear(); Progression.Clear();
            Repetitions.Clear(); Suivies.Clear(); GatesOuvertes.Clear();
            if (s == null) return;
            foreach (var id in s.terminees ?? Array.Empty<string>())
                if (DefinitionsQuetesT4.ParId(id) != null) Terminees.Add(id);
            foreach (var id in s.actives ?? Array.Empty<string>())
            {
                var q = DefinitionsQuetesT4.ParId(id);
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
            var rc = s.repetitionsCles ?? Array.Empty<string>();
            var rv = s.repetitionsValeurs ?? Array.Empty<int>();
            for (int i = 0; i < Math.Min(rc.Length, rv.Length); i++)
                Repetitions[rc[i]] = Math.Max(0, rv[i]);
            foreach (var id in s.suivies ?? Array.Empty<string>())
                if (Suivies.Count < SuiviMax && !Suivies.Contains(id))
                    Suivies.Add(id);
            foreach (var id in s.gatesOuvertes ?? Array.Empty<string>())
                if (DefinitionsQuetesT4.ZoneParId(id) != null)
                    GatesOuvertes.Add(id);
        }
    }
}
