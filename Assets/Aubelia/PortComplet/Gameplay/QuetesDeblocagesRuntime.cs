using System;
using System.Collections.Generic;

namespace Aubelia.PortComplet.Gameplay
{
    // Machine à états quêtes/déblocages — logique seulement, aucun dialogue
    // ni art créé par code (textes courts fournis par les catalogues/trame).
    //
    // Règles Dave : objectif direct (combat, objet sur place, personnage),
    // chaîne en avant, RETOUR AU DONNEUR (2026-12-19) : objectifs
    // remplis = prête, Remettre(turn_in) termine et débloque la suite.
    // Non branché en jeu (chaînes T1-T5 font foi) ; aligné pour ne
    // pas réintroduire la fin sur place si réutilisé.
    // Déblocages : caractéristiques 2, forge 3, classe 5, +10 niveau 6,
    // éléments 8, évolution 10, Éprouvé 17, spécialisation 30, éveil 50.

    public enum EtatQuete { Verrouillee, Disponible, EnCours, Terminee, PreteARendre }

    public sealed class ProgressionQuete
    {
        public string Id;
        public EtatQuete Etat = EtatQuete.Verrouillee;
        public readonly Dictionary<string, int> Objectifs = new Dictionary<string, int>();
    }

    public sealed class QuetesDeblocagesRuntime
    {
        readonly CatalogueGameplay _cat;
        readonly Dictionary<string, ProgressionQuete> _quetes = new Dictionary<string, ProgressionQuete>();
        readonly HashSet<string> _deblocages = new HashSet<string>();

        public event Action<string> QuetePreteARendre;  // id
        public event Action<string> QueteTerminee;      // id
        public event Action<string> DeblocageObtenu;    // id du déblocage

        public QuetesDeblocagesRuntime(CatalogueGameplay cat)
        {
            _cat = cat;
            foreach (var q in cat.Quetes.quetesGodot)
                _quetes[q.id] = new ProgressionQuete { Id = q.id };
        }

        public EtatQuete Etat(string queteId) =>
            _quetes.TryGetValue(queteId, out var p) ? p.Etat : EtatQuete.Verrouillee;

        public bool ADeblocage(string deblocageId) => _deblocages.Contains(deblocageId);

        /// <summary>Disponible si niveau atteint et prérequis terminé (chaîne en avant).</summary>
        public void RafraichirDisponibilite(int niveauJoueur)
        {
            foreach (var q in _cat.Quetes.quetesGodot)
            {
                var p = _quetes[q.id];
                if (p.Etat != EtatQuete.Verrouillee) continue;
                bool prereqOk = string.IsNullOrEmpty(q.requires) ||
                                Etat(q.requires) == EtatQuete.Terminee;
                if (prereqOk && niveauJoueur >= q.level_min) p.Etat = EtatQuete.Disponible;
            }
        }

        public bool Accepter(string queteId)
        {
            if (Etat(queteId) != EtatQuete.Disponible) return false;
            _quetes[queteId].Etat = EtatQuete.EnCours;
            return true;
        }

        /// <summary>
        /// Avance un objectif (kill/collect/talk/explore/class/evolution…).
        /// Quand tout est rempli, la quête devient PRÊTE (? doré) ;
        /// récompense/déblocage/suivante seulement à Remettre(turn_in).
        /// </summary>
        public bool SignalerObjectif(string type, string cible, int niveauJoueur, int quantite = 1)
        {
            if (quantite <= 0) return false;
            bool avance = false;
            foreach (var q in _cat.Quetes.quetesGodot)
            {
                var p = _quetes[q.id];
                if (p.Etat != EtatQuete.EnCours) continue;
                // Avance par quête : celle d'une autre quête ne doit
                // pas terminer celle-ci sur un signal sans rapport.
                bool avanceQuete = false;
                foreach (var o in q.objectives)
                {
                    if (o.type != type || o.target != cible) continue;
                    p.Objectifs.TryGetValue(cible, out var fait);
                    p.Objectifs[cible] = Math.Min(o.count, fait + quantite);
                    avanceQuete = true;
                }
                avance |= avanceQuete;
                if (avanceQuete && ObjectifsRemplis(q, p))
                {
                    p.Etat = EtatQuete.PreteARendre;
                    QuetePreteARendre?.Invoke(q.id);
                }
            }
            return avance;
        }

        bool ObjectifsRemplis(QueteGodotDef q, ProgressionQuete p)
        {
            foreach (var o in q.objectives)
            {
                p.Objectifs.TryGetValue(o.target, out var fait);
                if (fait < o.count) return false;
            }
            return true;
        }

        /// <summary>Remise chez le PNJ turn_in (ou giver si turn_in
        /// vide) : termine une quête prête, une seule fois.</summary>
        public bool Remettre(string pnjId, int niveauJoueur)
        {
            foreach (var q in _cat.Quetes.quetesGodot)
            {
                string cible = string.IsNullOrEmpty(q.turn_in)
                    ? q.giver : q.turn_in;
                if (cible != pnjId
                    || Etat(q.id) != EtatQuete.PreteARendre) continue;
                Terminer(q, niveauJoueur);
                return true;
            }
            return false;
        }

        void Terminer(QueteGodotDef q, int niveauJoueur)
        {
            _quetes[q.id].Etat = EtatQuete.Terminee;
            QueteTerminee?.Invoke(q.id);
            if (!string.IsNullOrEmpty(q.rewards.unlock)) OctroyerDeblocage(q.rewards.unlock);
            RafraichirDisponibilite(niveauJoueur);
        }

        /// <summary>Octroi idempotent ; retourne true si nouveau (miroir GameData.grant_unlock).</summary>
        public bool OctroyerDeblocage(string deblocageId)
        {
            bool connu = false;
            foreach (var d in _cat.ClassesSorts.deblocages) connu |= d.id == deblocageId;
            if (!connu || !_deblocages.Add(deblocageId)) return false;
            DeblocageObtenu?.Invoke(deblocageId);
            return true;
        }

        /// <summary>Texte de verrouillage doux (miroir GameData.unlock_hint, sans noir dur).</summary>
        public string IndiceVerrouillage(string deblocageId)
        {
            foreach (var d in _cat.ClassesSorts.deblocages)
                if (d.id == deblocageId)
                    return d.nom + " verrouillé — niveau " + d.niveau +
                           ", quête de déblocage dans le livre de quêtes.";
            return "";
        }

        /// <summary>Prochaine quête de la trame Unity resserrée (1-10) non terminée, en avant.</summary>
        public QueteTrameUnityDef ProchaineTrameUnity(ISet<string> trameTerminees)
        {
            foreach (var q in _cat.Quetes.trameUnityExistante.quetes)
                if (!trameTerminees.Contains(q.id)) return q;
            return null;
        }
    }
}
