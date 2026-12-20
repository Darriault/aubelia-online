// Aubelia Online — Port complet, lot Physique/Elements/Son.
// Remplacement planifie des sons SYNTHETISES par les enregistrements
// reels deja presents (regle Dave : sons reels seulement, aucun genere
// par code). Ce lot ne modifie ni ne supprime aucun fichier existant :
// il rebranche a l'execution, et nomme la tranche de nettoyage.
//
// 1) FONTAINE (Assets/Aubelia/Fontaine/Audio/, 6 WAV synthetises par
//    bruit filtre + chirps Minnaert, doc fontaine-20261215) :
//      fontaine_boucle.wav  -> amb_fontaine (Freesound CC0, mhtaylor67)
//      eclaboussure_1..3    -> pas_eau_1..4 (Freesound CC0, Adielees9)
//      patauge_1..2         -> pas_eau_1..4 (idem, pas d'eau reels)
//    Limite honnete : pas_eau = pas lents dans l'eau, pas une grosse
//    gerbe de saut ; volume/hauteur selon la force (FontaineEau) vendent
//    l'impact en attendant une vraie eclaboussure CC0 dediee.
//    Tranche nettoyage (lot Fontaine/scene, apres verdict Dave en jeu) :
//    ConstruireFontaine.cs ne reference plus les 6 WAV, les retirer du
//    projet, verifier qu'aucune scene ne les serialise encore.
//
// 2) CINEMATIQUE (StreamingAssets/aubelia-cinematique-ouverture.mp4,
//    40,1 s, piste AAC generee) : piste video coupee, bande-son montee
//    uniquement avec les 62 clips reels (BandeSonCinematiqueReelleAubelia).
//    Tranche nettoyage (lot menu) : re-exporter le mp4 sans piste audio
//    ou muter avant Play() dans FluxAccueilAubelia.
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Fontaine;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    /// <summary>Une ligne du plan de remplacement (audit + nettoyage).</summary>
    [System.Serializable]
    public sealed class LigneRemplacementAudioAubelia
    {
        public string Synthetise;       // fichier/usage a eliminer
        public string RemplacantReel;   // clip(s) reel(s) existant(s)
        public string Licence;
        public string TrancheNettoyage; // qui finit le travail, quand
    }

    public static class PlanRemplacementAudioAubelia
    {
        public static readonly LigneRemplacementAudioAubelia[] Lignes =
        {
            new LigneRemplacementAudioAubelia
            {
                Synthetise = "Fontaine/Audio/fontaine_boucle.wav (7,4 s, bruit filtre)",
                RemplacantReel = "amb_fontaine",
                Licence = "CC0 — mhtaylor67, freesound.org/people/mhtaylor67/sounds/236980",
                TrancheNettoyage = "Lot Fontaine : ConstruireFontaine assigne amb_fontaine, retirer le WAV."
            },
            new LigneRemplacementAudioAubelia
            {
                Synthetise = "Fontaine/Audio/eclaboussure_1..3.wav (chirps synthetises)",
                RemplacantReel = "pas_eau_1..4 (repli reel, gerbe dediee a enregistrer)",
                Licence = "CC0 — Adielees9, freesound.org/people/Adielees9/sounds/369580",
                TrancheNettoyage = "Lot Fontaine : assigner pas_eau, retirer les 3 WAV ; " +
                                   "enregistrer/licencier une vraie gerbe CC0."
            },
            new LigneRemplacementAudioAubelia
            {
                Synthetise = "Fontaine/Audio/patauge_1..2.wav (synthetises)",
                RemplacantReel = "pas_eau_1..4",
                Licence = "CC0 — Adielees9 (idem)",
                TrancheNettoyage = "Lot Fontaine : assigner pas_eau, retirer les 2 WAV."
            },
            new LigneRemplacementAudioAubelia
            {
                Synthetise = "Cinematique mp4 : piste AAC generee (40,1 s)",
                RemplacantReel = "mus_exploration_pippin + mus_combat_clash-defiant (CC BY, " +
                                 "credit Kevin MacLeod) + amb_vent/oiseaux/riviere/feu + " +
                                 "cbt_epee/cbt_impact (CC0)",
                Licence = "CC BY 4.0 musique (credit obligatoire) + CC0 effets",
                TrancheNettoyage = "Lot menu : mp4 re-exporte sans audio ou mute avant Play()."
            },
            new LigneRemplacementAudioAubelia
            {
                Synthetise = "Godot sound_manager.gd : 38 sons proceduraux + 2 ambiances",
                RemplacantReel = "Voir CarteEvenementsAudioAubelia.CorrespondancesGodot " +
                                 "(reel / repli / manquant par nom)",
                Licence = "CC0 + CC BY selon clip",
                TrancheNettoyage = "Banque sorts/arc/mines reelle a enregistrer/licencier " +
                                   "avant de sonoriser sorts et mines."
            },
        };
    }

    /// <summary>
    /// A poser dans toute scene avec une fontaine : rebranche FontaineEau
    /// sur les clips reels AVANT son Awake (ordre d'execution -1000), car
    /// sa boucle demarre dans Awake avec le clip assigne. Les one-shots
    /// (eclaboussures/pas) sont relus a chaque impact, donc toujours a jour.
    /// Ne cree aucun son, ne touche ni la scene ni les placements.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class RemplacementAudioSynthetiseAubelia : MonoBehaviour
    {
        [Tooltip("Vide = toutes les FontaineEau de la scene.")]
        public FontaineEau[] fontaines;

        void Awake()
        {
            var cibles = fontaines != null && fontaines.Length > 0
                ? fontaines
                : FindObjectsByType<FontaineEau>(FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
            foreach (var fontaine in cibles)
                if (fontaine != null) AppliquerAFontaine(fontaine);
        }

        /// <summary>Rebranche une fontaine sur les enregistrements reels.</summary>
        public static bool AppliquerAFontaine(FontaineEau fontaine)
        {
            if (fontaine == null) return false;
            var moteur = AubeliaAudio.Engine;
            var boucle = moteur.Get("amb_fontaine");
            var pasEau = new[]
            {
                moteur.Get("pas_eau_1"), moteur.Get("pas_eau_2"),
                moteur.Get("pas_eau_3"), moteur.Get("pas_eau_4")
            };
            if (boucle == null || pasEau[0] == null)
            {
                Debug.LogWarning("[PhysiqueAudio] Clips reels fontaine introuvables " +
                                 "(amb_fontaine / pas_eau) : fontaine laissee telle quelle.");
                return false;
            }
            fontaine.boucleFontaine = boucle;
            fontaine.eclaboussures = pasEau; // repli reel assume, voir plan
            fontaine.pasDansEau = pasEau;
            return true;
        }
    }
}
