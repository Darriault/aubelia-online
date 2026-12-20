// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Branchement T1 de la fontaine existante (FontaineEau, verifiee dans le
// code le 15 dec.) : onde 2D 96x96 qui rebondit sur la margelle, gerbe
// proportionnelle a la vitesse d'impact reelle, patauge 0,44 m via
// ZoneSurface, personnages ET Rigidbody detectes (tonneau jete = vague).
// Ce composant, pose dans la scene ville AVANT le premier frame (ordre
// -1000), rebranche le son sur les clips REELS (amb_fontaine + pas_eau,
// CC0) avant l'Awake de FontaineEau : les 6 WAV synthetises ne jouent
// jamais. Il verifie aussi la coherence physique et le dit dans le log.
// NE PAS appeler en plus AubeliaAudio.InstallEmitters pour la fontaine :
// la boucle appartient a FontaineEau (double boucle = defaut nomme).
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Fontaine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    [DefaultExecutionOrder(-1000)]
    public class FontaineT1 : MonoBehaviour
    {
        [Tooltip("Vide = toutes les FontaineEau de la scene.")]
        public FontaineEau[] fontaines;
        [Tooltip("Verifier et journaliser la coherence au demarrage.")]
        public bool verifierAuDemarrage = true;

        readonly List<FontaineEau> _branchees = new List<FontaineEau>();
        public IReadOnlyList<FontaineEau> Branchees => _branchees;

        void Awake()
        {
            var cibles = fontaines != null && fontaines.Length > 0
                ? fontaines
                : FindObjectsByType<FontaineEau>(FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
            foreach (var fontaine in cibles)
            {
                if (fontaine == null) continue;
                if (RemplacementAudioSynthetiseAubelia.AppliquerAFontaine(fontaine))
                    _branchees.Add(fontaine);
            }
            if (_branchees.Count == 0)
                Debug.LogWarning("[T1/Fontaine] Aucune fontaine branchee sur le son reel " +
                                 "(FontaineEau absente ou clips amb_fontaine/pas_eau introuvables).");
        }

        void Start()
        {
            if (!verifierAuDemarrage) return;
            foreach (var fontaine in _branchees)
                foreach (var probleme in Verifier(fontaine))
                    Debug.LogWarning("[T1/Fontaine] " + probleme);
        }

        /// <summary>
        /// Coherence physique/son verifiee statiquement (pas un Play) :
        /// profondeur de patauge, clips reels, zone d'eau presente.
        /// </summary>
        public static List<string> Verifier(FontaineEau fontaine)
        {
            var problemes = new List<string>();
            if (fontaine == null) { problemes.Add("fontaine null"); return problemes; }

            float profondeur = fontaine.niveauEau - fontaine.hauteurFond;
            if (profondeur <= 0.1f || profondeur >= 0.95f)
                problemes.Add("profondeur bassin " + profondeur.ToString("0.00") +
                              " m : attendu patauge ~0,44 m (< 0,95 m = pas de nage, bottes visibles).");
            if (fontaine.rayonBassin < 1.5f)
                problemes.Add("rayon bassin " + fontaine.rayonBassin +
                              " m : trop petit pour sauter dedans avec elan.");
            if (fontaine.debit <= 0f)
                problemes.Add("debit 0 : jets etes, l'eau ne bouge plus (regle Dave).");

            VerifierClip(fontaine.boucleFontaine, "boucle", problemes);
            if (fontaine.eclaboussures != null)
                foreach (var clip in fontaine.eclaboussures)
                    VerifierClip(clip, "eclaboussure", problemes);
            if (fontaine.pasDansEau != null)
                foreach (var clip in fontaine.pasDansEau)
                    VerifierClip(clip, "pas dans l'eau", problemes);

            var zone = fontaine.GetComponentInChildren<ZoneSurface>();
            if (zone == null)
                problemes.Add("ZoneSurface patauge absente (creee par FontaineEau.Awake : " +
                              "verifier apres demarrage, pas avant).");
            else if (!zone.EstEau)
                problemes.Add("zone enfant non-eau : " + zone.type);
            return problemes;
        }

        static void VerifierClip(AudioClip clip, string role, List<string> problemes)
        {
            if (clip == null) { problemes.Add(role + " : clip manquant"); return; }
            foreach (var interdit in CarteEvenementsAudioAubelia.ClipsSynthetisesInterdits)
                if (clip.name == interdit)
                    problemes.Add(role + " : clip SYNTHETISE interdit encore branche : " +
                                  clip.name + " (regle Dave : sons reels seulement).");
        }

        /// <summary>Relais pour sorts/impacts : gerbe + vague a un point du bassin.</summary>
        public void Eclabousser(Vector3 positionMonde, float force01)
        {
            foreach (var fontaine in _branchees)
                fontaine.Eclabousser(positionMonde, force01);
        }

        /// <summary>
        /// Jeter un objet physique dans le bassin : FontaineEau le detecte
        /// (scan Rigidbody), la vague et le son suivent sa vitesse reelle ;
        /// ReactionPhysiqueObjetAubelia gere flottabilite/extinction.
        /// </summary>
        public void LancerObjetDansBassin(Rigidbody objet, Vector3 impulsion)
        {
            if (objet == null) return;
            objet.WakeUp();
            objet.AddForce(impulsion, ForceMode.Impulse);
        }
    }
}
