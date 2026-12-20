// Aubelia Online — Art P1 sons, couture intégration art
// (2026-12-15, local, aucun transfert). Branche les appels combat
// nommés par le lot VFX/sons : « appeler SortParElement/Arc depuis
// le combat (hooks prêts, aucun appelant modifié hors
// présentateurs) ». Point d'appel unique : DebutIncantation des
// présentateurs T1/T2 (T3 délègue à T2), donc chaque lancement
// réel (CombatRuntime + extensions T2/T3) sonne une fois, sur le
// lanceur — l'impact réel centré torse reste joué par le combat.
//   - DirecteurAudioT5 présent (jeu complet) : SortParElement /
//     Arc officiels (SignalerCoup + musique combat inclus) ;
//   - absent (tranches T1-T4 seules) : même événement réel de la
//     carte audio joué directement (AubeliaAudio.PlayAt), jamais
//     un son synthétisé, jamais un repli qui ment.
// Correspondance sort -> matière réelle (catalogue classes-sorts) :
// arc = tirs d'arc chasseur/fauconnier ; soin = soins directs ;
// bouclier = gardes/égides ; rune = runiste neutre + marques ;
// echo = tisseur (vortex/double inscription/chœur) ; tonnerre =
// foudre ; sinon élément du catalogue (feu/glace/foudre/terre/
// eau/vent/nature/lumiere). Ombre et neutre mêlée = silence assumé
// nommé (le balayage/impact réel du combat reste audible).
// Ultimes : matière du sort + gong sort_ultime en plus, sauf ombre
// (silence) et arc (arc décoché + gong). Essence runiste (R) :
// l'élément effectif n'est pas connu du présentateur, le son suit
// l'élément catalogue (feu) — défaut nommé, à brancher si Dave
// l'entend. Unity absent de la VM : aucun Play prétendu.
using UnityEngine;
using Aubelia.Audio;
using Aubelia.PortComplet.Gameplay;
using Aubelia.PortComplet.PhysiqueAudio;
using Aubelia.PortComplet.PhysiqueAudio.T5;

namespace Aubelia.PortComplet.ArtP1VfxSons
{
    public static class AudioSortsArtP1
    {
        /// <summary>Matière audio d'un sort : "arc", un élément de
        /// SortParElement, ou "" (silence assumé ombre/neutre).</summary>
        public static string MatierePour(SortDef sort)
        {
            if (sort == null) return "";
            switch (sort.slug)
            {
                // Arc réel décoché sur le lanceur.
                case "tir_double":
                case "pluie_de_fleches_des_champs":
                case "tir_de_corniche":
                    return "arc";
                // Soins directs : carillons Koshi soin.
                case "petit_soin":
                case "lumiere_douce":
                case "reveil":
                    return "soin";
                // Gardes/égides : épée sur bouclier réel.
                case "garde_levee":
                case "bouclier_d_aube_pale":
                case "egide_solaire":
                case "cercle_de_garde":
                case "provocation_du_chemin":
                    return "bouclier";
                // Runiste neutre + marques : pierre de rune réelle.
                case "eclat_runique":
                case "grande_inscription":
                case "marque_de_proie":
                case "oeil_du_rapace":
                    return "rune";
                // Tisseur d'échos : goutte de caverne en écho.
                case "vortex_de_rosee":
                case "double_inscription":
                case "choeur_des_echos":
                    return "echo";
                case "tonnerre_en_retour":
                    return "foudre";
                default:
                    break;
            }
            switch ((sort.element ?? "").ToLowerInvariant())
            {
                case "feu": return "feu";
                case "glace": return "glace";
                case "foudre": return "foudre";
                case "terre": return "terre";
                case "eau": return "eau";
                case "vent": return "vent";
                case "nature": return "nature";
                case "lumiere": return "lumiere";
                default: return ""; // ombre / neutre : silence assumé
            }
        }

        /// <summary>Joue le son de lancement réel du sort sur le
        /// lanceur. Retourne faux si silence assumé (ombre/neutre).</summary>
        public static bool JouerLancement(SortDef sort, Vector3 lanceur)
        {
            string matiere = MatierePour(sort);
            if (string.IsNullOrEmpty(matiere)) return false;
            bool ultime = sort.type == "ultime";
            var directeur = Object.FindFirstObjectByType<
                DirecteurAudioT5>();
            bool joue;
            if (directeur != null)
            {
                joue = matiere == "arc"
                    ? directeur.Arc(lanceur)
                    : directeur.SortParElement(matiere, lanceur);
                if (ultime)
                    joue |= directeur.SortParElement("ultime",
                                                     lanceur);
            }
            else
            {
                // Tranches sans racine T5 : même événement réel de
                // la carte, joué directement sur le lanceur.
                joue = JouerEvenement(matiere == "arc"
                    ? "combat/arc" : "sort/" + matiere, lanceur);
                if (ultime)
                    joue |= JouerEvenement("sort/ultime", lanceur);
            }
            return joue;
        }

        static bool JouerEvenement(string evenementId, Vector3 pos)
        {
            var ev = CarteEvenementsAudioAubelia.Trouver(evenementId);
            if (ev == null || ev.Clips.Length == 0
                || ev.Etat
                   == EtatEvenementAudioAubelia.ManquantAEnregistrer)
                return false;
            string clip = ev.Clips[Random.Range(0, ev.Clips.Length)];
            if (ev.Spatial3D) AubeliaAudio.PlayAt(clip, pos, ev.Volume);
            else AubeliaAudio.Ui(clip, ev.Volume);
            return true;
        }
    }
}
