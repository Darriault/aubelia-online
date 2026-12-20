// Aubelia Online — Port complet, lot Physique/Elements/Son (editeur).
// Menu Aubelia > Port complet > Valider physique/elements/son :
// verifie sans Play Mode que le catalogue des 14 portes a des flags
// uniques, que les 78 clips reels existent dans Resources/AubeliaAudio
// avec licence/credit, qu'aucun evenement ne reference un clip
// synthetise, et liste les manquants assumes (saut, brulure, gel, ombre...).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.Editor
{
    public static class ValiderPhysiqueAudioAubelia
    {
        [MenuItem("Aubelia/Port complet/Valider physique/elements/son")]
        public static void Valider()
        {
            var problemes = new List<string>();

            var flags = new HashSet<string>();
            foreach (var porte in ElementsAccordagesAubelia.CataloguePortes)
                if (!flags.Add(porte.Flag))
                    problemes.Add("Flag de porte en double : " + porte.Flag);

            var clipsDisque = new HashSet<string>();
            foreach (var clip in Resources.LoadAll<AudioClip>("AubeliaAudio"))
                clipsDisque.Add(clip.name);
            problemes.AddRange(CarteEvenementsAudioAubelia.Verifier(
                nom => clipsDisque.Contains(nom)));
            if (CarteEvenementsAudioAubelia.RegistreClips.Count != 78)
                problemes.Add("Registre clips = " +
                    CarteEvenementsAudioAubelia.RegistreClips.Count + " (78 attendus).");
            if (clipsDisque.Count != CarteEvenementsAudioAubelia.RegistreClips.Count)
                problemes.Add("Clips sur disque (" + clipsDisque.Count +
                    ") != registre (" + CarteEvenementsAudioAubelia.RegistreClips.Count +
                    ") : mettre la carte a jour, licences comprises.");

            int manquants = 0, replis = 0;
            foreach (var ev in CarteEvenementsAudioAubelia.Evenements)
            {
                if (ev.Etat == EtatEvenementAudioAubelia.ManquantAEnregistrer) manquants++;
                if (ev.Etat == EtatEvenementAudioAubelia.RepliReel) replis++;
            }

            string resume = "[PhysiqueAudio] Portes catalogue : " +
                ElementsAccordagesAubelia.CataloguePortes.Count +
                " | clips reels : " + CarteEvenementsAudioAubelia.RegistreClips.Count +
                " | evenements : " + CarteEvenementsAudioAubelia.Evenements.Count +
                " (replis reels " + replis + ", manquants assumes " + manquants + ")" +
                " | correspondances Godot : " +
                CarteEvenementsAudioAubelia.CorrespondancesGodot.Count;
            if (problemes.Count == 0)
                Debug.Log(resume + " — OK, aucun probleme.");
            else
                Debug.LogError(resume + " — PROBLEMES :\n- " +
                               string.Join("\n- ", problemes));
        }
    }
}
