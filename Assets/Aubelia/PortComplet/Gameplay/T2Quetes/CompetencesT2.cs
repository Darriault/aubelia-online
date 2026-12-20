// Compétences T2 — arbre de points réel (logique pure). T1 apprenait les
// sorts de lignée automatiquement au niveau requis (défaut nommé T1) ;
// T2 pose l'arbre : points gagnés (barème catalogue Godot), dépenses par
// niveau de sort, prérequis, respec gratuit avant le niveau 20 (règle
// catalogue), synchronisation vers EtatJoueurT1.NiveauxSorts (barre 1-5 /
// combat lisent l'état T1, inchangé). L'état T2 est la source de vérité
// des niveaux achetés ; il est sauvegardé dans le sidecar v2.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.Gameplay.T2Quetes
{
    public sealed class CompetencesT2
    {
        readonly CatalogueGameplay _catalogue;
        public readonly Dictionary<string, int> Niveaux =
            new Dictionary<string, int>();

        public CompetencesT2(CatalogueGameplay catalogue)
        { _catalogue = catalogue; }

        /// <summary>Points gagnés au niveau (barème Godot : +1/niveau dès
        /// le 2, +2 évolution, +2 au 30, +3 au 50).</summary>
        public static int PointsGagnes(EtatJoueurT1 j) =>
            CatalogueGameplay.PointsCompetenceGagnes(
                j.Niveau, !string.IsNullOrEmpty(j.EvolutionId));

        public int PointsDepenses
        {
            get
            {
                int total = 0;
                foreach (var kv in Niveaux)
                {
                    var s = _catalogue.Sort(kv.Key);
                    if (s != null) total += s.coutPoints * kv.Value;
                }
                return total;
            }
        }

        public int PointsRestants(EtatJoueurT1 j) =>
            Math.Max(0, PointsGagnes(j) - PointsDepenses);

        public int NiveauDe(string slug) =>
            Niveaux.TryGetValue(slug, out var n) ? n : 0;

        /// <summary>Peut-on acheter le prochain niveau ? Raison lisible
        /// (CatalogueGameplay.PeutApprendre, même contrat que Godot).</summary>
        public bool PeutApprendre(EtatJoueurT1 j, string slug, out string raison) =>
            _catalogue.PeutApprendre(slug, j.Niveau, j.ClasseId, j.EvolutionId,
                                     Niveaux, PointsRestants(j), out raison);

        public bool Apprendre(EtatJoueurT1 j, string slug, out string message)
        {
            if (!PeutApprendre(j, slug, out message)) return false;
            Niveaux[slug] = NiveauDe(slug) + 1;
            Synchroniser(j);
            var s = _catalogue.Sort(slug);
            message = $"{s.nom} niveau {Niveaux[slug]} appris.";
            return true;
        }

        /// <summary>Respec gratuit avant le niveau 20 (règle catalogue).
        /// Au niveau 20+, aucun coût n'est défini côté Godot : refus nommé
        /// plutôt qu'un prix inventé.</summary>
        public bool Respec(EtatJoueurT1 j, out string message)
        {
            if (j.Niveau >= 20)
            {
                message = "Respec gratuit terminé (niveau 20) : coût à " +
                          "définir avec Dave, aucun prix inventé.";
                return false;
            }
            Niveaux.Clear();
            Synchroniser(j);
            message = "Points rendus. Répartis-les à nouveau.";
            return true;
        }

        /// <summary>Écrit les niveaux achetés dans l'état T1 (barre/combat).
        /// Les sorts auto-appris T1 hors arbre sont retirés : l'arbre T2
        /// fait foi dès qu'il est branché (défaut T1 corrigé, nommé).</summary>
        public void Synchroniser(EtatJoueurT1 j)
        {
            j.NiveauxSorts.Clear();
            foreach (var kv in Niveaux)
                if (kv.Value > 0) j.NiveauxSorts[kv.Key] = kv.Value;
            for (int i = 0; i < j.BarreSorts.Length; i++)
                if (!string.IsNullOrEmpty(j.BarreSorts[i])
                    && !j.NiveauxSorts.ContainsKey(j.BarreSorts[i]))
                    j.BarreSorts[i] = "";
            j.NotifierChange();
        }

        /// <summary>Migration douce : reprend les niveaux T1 existants qui
        /// appartiennent à la lignée, bornés au max du catalogue. Les
        /// points dépensés peuvent alors dépasser les points gagnés (auto-
        /// apprentissage T1) : PointsRestants borne à 0 et le respec
        /// gratuit avant 20 permet de repartir proprement.</summary>
        public void ReprendreDepuisT1(EtatJoueurT1 j)
        {
            Niveaux.Clear();
            foreach (var kv in j.NiveauxSorts)
            {
                var s = _catalogue.Sort(kv.Key);
                if (s == null) continue;
                if (s.classe != "sans_classe" && s.classe != j.ClasseId
                    && s.classe != j.EvolutionId) continue;
                Niveaux[kv.Key] = Math.Max(1, Math.Min(s.niveauMax, kv.Value));
            }
        }
    }
}
