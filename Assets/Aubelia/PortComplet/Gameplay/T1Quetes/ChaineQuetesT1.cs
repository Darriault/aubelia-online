// Chaîne de quêtes T1 1-10 — logique pure sur les données EXISTANTES
// (Assets/Aubelia/Quetes/Resources/Quetes/quetes.json, trame « La première
// minute volée », filtrée niveaux 1-10 : c'est déjà toute la trame).
// Règles Dave tenues par construction : dialogue 2 lignes/1 ligne (validé
// par QuestCatalog.Validate), objectif direct tuer/collecter/parler/
// atteindre/choisir, RETOUR AU DONNEUR (Dave, 2026-12-19) : objectifs
// remplis = quête prête (? doré), parler au donneur la termine et
// seulement là récompenses/déblocages/suivante. Déblocages 2/3/5/6/8/10.
// Différence avec QuestRuntime existant : ici on parle au donneur (PNJ
// stable du RegistreT1) pour démarrer, les récompenses passent par
// IRecompensesT1, et l'état est sérialisable pour la sauvegarde T1.
using System;
using System.Collections.Generic;
using Aubelia.Quetes;

namespace Aubelia.PortComplet.Gameplay.T1Quetes
{
    public sealed class ChaineQuetesT1
    {
        readonly QuestData[] _quetes;
        readonly IRecompensesT1 _recompenses;
        readonly Func<int> _niveauJoueur;

        public int Index { get; private set; }          // prochaine quête
        public bool Active { get; private set; }        // démarrée chez le donneur
        public int[] Progression { get; private set; } = Array.Empty<int>();
        public readonly HashSet<string> Terminees = new();
        public readonly Dictionary<string, string> Choix = new();
        public string QueteSuivieId = "";               // tracker (journal)

        public event Action<QuestData> QueteDisponible; // marqueur donneur
        public event Action<QuestData, string[]> QueteCommencee; // + dialogue intro
        public event Action<QuestData, ObjectifT1, int> ObjectifAvance;
        public event Action<QuestData> QuetePreteARendre; // objectifs remplis
        public event Action<QuestData, string[]> QueteTerminee;  // + dialogue fin
        public event Action<string[]> Dialogue;         // lignes courtes à afficher

        public ChaineQuetesT1(QuestData[] quetes, IRecompensesT1 recompenses,
                              Func<int> niveauJoueur)
        {
            // Filtre T1 : niveaux 1-10 seulement, ordre de la trame conservé.
            var liste = new List<QuestData>();
            foreach (var q in quetes ?? Array.Empty<QuestData>())
                if (q.niveau >= 1 && q.niveau <= 10) liste.Add(q);
            _quetes = liste.ToArray();
            _recompenses = recompenses;
            _niveauJoueur = niveauJoueur ?? (() => 1);
        }

        public IReadOnlyList<QuestData> Quetes => _quetes;
        public QuestData Courante => Index < _quetes.Length ? _quetes[Index] : null;
        public bool Terminee => Index >= _quetes.Length;
        public bool EnAttenteNiveau =>
            !Active && Courante != null && _niveauJoueur() < Courante.niveau;
        public bool Disponible =>
            !Active && Courante != null && _niveauJoueur() >= Courante.niveau;
        /// <summary>Prête à rendre : active et tous les objectifs
        /// remplis. État DÉDUIT (aucun champ de sauvegarde) : une
        /// ancienne sauvegarde active+objectifs pleins se recharge
        /// prête, jamais terminée en douce ni récompensée deux fois.</summary>
        public bool PreteARendre =>
            Active && Courante != null && ToutFait(Objectifs(Courante));

        /// <summary>Objectifs effectifs : données trame mappées + adaptation
        /// T1 (Atteindre les Abords en q04, en premier).</summary>
        public List<ObjectifT1> Objectifs(QuestData q)
        {
            var liste = new List<ObjectifT1>();
            var supp = RegistreT1.ObjectifSupplementaire(q.id);
            if (supp != null) liste.Add(supp);
            foreach (var o in q.objectifs ?? Array.Empty<QuestObjectiveData>())
                liste.Add(new ObjectifT1(Map(o.Type), o.cibleId, o.label, o.quantite));
            return liste;
        }
        static TypeObjectifT1 Map(QuestObjectiveType t) => t switch
        {
            QuestObjectiveType.Combat => TypeObjectifT1.Tuer,
            QuestObjectiveType.Objet => TypeObjectifT1.Collecter,
            QuestObjectiveType.Personnage => TypeObjectifT1.Parler,
            _ => TypeObjectifT1.Choisir,
        };

        public int ProgressionDe(int i) =>
            Progression.Length > i ? Progression[i] : 0;

        /// <summary>À appeler quand le niveau change / au chargement :
        /// annonce la quête devenue disponible (marqueur sur le donneur).</summary>
        public void Rafraichir()
        { if (Disponible) QueteDisponible?.Invoke(Courante); }

        /// <summary>Interaction PNJ (lot Monde : proximité + touche).
        /// Prête = remise (fin + récompenses) ; pas commencée = démarre
        /// si niveau suffit ; en cours pas prête = rappel court de
        /// l'objectif (? gris, jamais un mur de texte).</summary>
        public bool ParlerAuDonneur(string pnjId)
        {
            var q = Courante;
            if (q == null) return false;
            if (!RegistreT1.EstDonneur(q.id, pnjId)) return false;
            if (Active)
            {
                // Remise chez le donneur (? doré) : récompenses,
                // déblocage et quête suivante seulement ici.
                if (PreteARendre) { Completer(q); return true; }
                var objs = Objectifs(q);
                for (int i = 0; i < objs.Count; i++)
                    if (ProgressionDe(i) < objs[i].Quantite)
                    { Dialogue?.Invoke(new[] { $"{objs[i].Libelle} ({ProgressionDe(i)}/{objs[i].Quantite}) — {q.lieuFin}. Puis reviens me voir." }); break; }
                return true;
            }
            if (_niveauJoueur() < q.niveau)
            {
                Dialogue?.Invoke(new[] { $"Reviens au niveau {q.niveau}. Les Abords t'attendront." });
                return true;
            }
            Active = true;
            Progression = new int[Objectifs(q).Count];
            if (string.IsNullOrEmpty(QueteSuivieId)) QueteSuivieId = q.id;
            QueteCommencee?.Invoke(q, q.dialogueIntro ?? Array.Empty<string>());
            Dialogue?.Invoke(q.dialogueIntro ?? Array.Empty<string>());
            return true;
        }

        /// <summary>Progression rapportée par le gameplay (via EvenementsT1 /
        /// coordinateur). Ignore tout hors quête active. Dernier objectif
        /// rempli = quête PRÊTE (événement, ? doré, tracker vers le
        /// donneur) ; rien n'est octroyé avant le retour au donneur.</summary>
        public bool Signaler(TypeObjectifT1 type, string cibleId, int quantite = 1)
        {
            var q = Courante;
            if (!Active || q == null || quantite <= 0) return false;
            var objs = Objectifs(q);
            bool dejaPrete = ToutFait(objs);
            bool avance = false;
            for (int i = 0; i < objs.Count; i++)
            {
                if (objs[i].Type != type || objs[i].CibleId != cibleId) continue;
                if (ProgressionDe(i) >= objs[i].Quantite) continue;
                Progression[i] = Math.Min(objs[i].Quantite, ProgressionDe(i) + quantite);
                avance = true;
                ObjectifAvance?.Invoke(q, objs[i], Progression[i]);
            }
            if (avance && !dejaPrete && ToutFait(objs))
                QuetePreteARendre?.Invoke(q);
            return avance;
        }

        /// <summary>Choix structurant : "classe" (q05), "element" (q08),
        /// "evolution" (q10). La valeur est validée par le coordinateur.</summary>
        public bool Choisir(string cibleId, string valeur)
        {
            Choix[cibleId] = valeur;
            return Signaler(TypeObjectifT1.Choisir, cibleId);
        }

        bool ToutFait(List<ObjectifT1> objs)
        {
            for (int i = 0; i < objs.Count; i++)
                if (ProgressionDe(i) < objs[i].Quantite) return false;
            return true;
        }

        void Completer(QuestData q)
        {
            if (!Terminees.Add(q.id)) return; // idempotent : jamais 2x les récompenses
            Active = false;
            Index++;
            Progression = Array.Empty<int>();
            if (QueteSuivieId == q.id)
                QueteSuivieId = Courante != null ? Courante.id : "";
            _recompenses?.Octroyer(q);       // exp/or/objet/déblocage (coordinateur)
            QueteTerminee?.Invoke(q, q.dialogueFin ?? Array.Empty<string>());
            Dialogue?.Invoke(q.dialogueFin ?? Array.Empty<string>());
            Rafraichir();                    // suivante disponible chez son donneur
        }

        // ---- Sauvegarde ----
        [Serializable]
        public sealed class Instantane
        {
            public int index;
            public bool active;
            public int[] progression = Array.Empty<int>();
            public string[] terminees = Array.Empty<string>();
            public string[] choixCles = Array.Empty<string>();
            public string[] choixValeurs = Array.Empty<string>();
            public string queteSuivieId = "";
        }
        public Instantane Capturer() => new Instantane
        {
            index = Index, active = Active, progression = Progression,
            terminees = new List<string>(Terminees).ToArray(),
            choixCles = new List<string>(Choix.Keys).ToArray(),
            choixValeurs = new List<string>(Choix.Values).ToArray(),
            queteSuivieId = QueteSuivieId,
        };
        public void Restaurer(Instantane s)
        {
            if (s == null) return;
            Index = Math.Max(0, Math.Min(_quetes.Length, s.index));
            Active = s.active && Courante != null;
            Progression = s.progression ?? Array.Empty<int>();
            if (Active && Progression.Length != Objectifs(Courante).Count)
                Progression = new int[Objectifs(Courante).Count];
            Terminees.Clear();
            foreach (var id in s.terminees ?? Array.Empty<string>()) Terminees.Add(id);
            Choix.Clear();
            var cles = s.choixCles ?? Array.Empty<string>();
            var vals = s.choixValeurs ?? Array.Empty<string>();
            for (int i = 0; i < Math.Min(cles.Length, vals.Length); i++)
                Choix[cles[i]] = vals[i];
            QueteSuivieId = s.queteSuivieId ?? "";
        }
    }
}
