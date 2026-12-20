// Aubelia Online — Port complet T5 FINAL, lot Physique/Elements/Son.
// Credits audio complets et verifies pour l'ecran de credits du jeu :
// 78 clips reels, 4 musiques Kevin MacLeod CC BY 4.0 (credit
// obligatoire par piste, ISRC), 44 Freesound CC0 (dont 16 sorts/
// arc/caverne Art P1), 30 Kenney CC0.
// Source de verite : Assets/Aubelia/Audio/CREDITS-AUDIO.md (verifie
// a la source le 15 dec. 2026) + registre CarteEvenementsAudioAubelia.
// Aucun son genere par code ; les 6 WAV fontaine synthetises sont
// interdits de lecture et absents du registre (verifie ici).
// Limite connue conservee : aperçus Freesound HQ au lieu des WAV
// originaux (compte gratuit requis) — a re-telecharger 1:1 pour la
// version finale, URLs dans CREDITS-AUDIO.md.
using System;
using System.Collections.Generic;
using System.Text;

namespace Aubelia.PortComplet.PhysiqueAudio.T5
{
    public static class CreditsAudioT5
    {
        public const int ClipsAttendus = 78;
        public const int MusiquesCCBYAttendues = 4;
        public const int ClipsCC0Attendus = 74;

        /// <summary>Texte complet a afficher dans les credits du jeu.</summary>
        public static string TexteCreditsJeu()
        {
            var sb = new StringBuilder();
            sb.AppendLine("AUDIO — aucun son genere par code.");
            sb.AppendLine("Tous les sons sont de vrais enregistrements ou " +
                          "de vraies compositions sous licence libre.");
            sb.AppendLine();
            sb.AppendLine("Musique (CC BY 4.0, credit obligatoire) :");
            foreach (var clip in CarteEvenementsAudioAubelia.RegistreClips)
                if (clip.CreditObligatoire)
                    sb.AppendLine(CarteEvenementsAudioAubelia
                        .CreditMusique(clip.Nom));
            sb.AppendLine();
            sb.AppendLine("Ambiances, eau, vent, pas, epee, enclume, " +
                          "sorts (feu, glace, tonnerre, terre, carillons, " +
                          "gong, bouclier, arc, caverne) — enregistrements " +
                          "reels Freesound, CC0 1.0 (domaine public) :");
            var auteurs = new SortedSet<string>();
            foreach (var clip in CarteEvenementsAudioAubelia.RegistreClips)
                if (clip.Licence == LicenceAudioAubelia.CC0 &&
                    clip.Auteur != "Kenney")
                    auteurs.Add(clip.Auteur);
            sb.AppendLine(string.Join(", ", auteurs) +
                          " (freesound.org, detail par clip dans " +
                          "Audio/CREDITS-AUDIO.md).");
            sb.AppendLine();
            sb.AppendLine("Interface, impacts, pas bois/pierre — Kenney " +
                          "(www.kenney.nl), packs Interface Sounds / " +
                          "RPG Audio / Impact Sounds, CC0 1.0.");
            sb.AppendLine();
            sb.AppendLine("Traitement limite a : decoupe, boucle sans " +
                          "couture, mono pour les emetteurs 3D, " +
                          "normalisation de niveau. Aucune synthese.");
            return sb.ToString();
        }

        /// <summary>
        /// Verification complete des credits/licences. clipExiste =
        /// test disque/Resources injecte (testable hors moteur).
        /// Vide = credits complets et coherents.
        /// </summary>
        public static List<string> Verifier(Func<string, bool> clipExiste)
        {
            var problemes = new List<string>(
                CarteEvenementsAudioAubelia.Verifier(clipExiste));
            int ccby = 0, cc0 = 0;
            foreach (var clip in CarteEvenementsAudioAubelia.RegistreClips)
            {
                if (clip.Licence == LicenceAudioAubelia.CCBY40)
                {
                    ccby++;
                    if (!clip.CreditObligatoire)
                        problemes.Add(clip.Nom + " : CC BY sans credit " +
                                      "obligatoire marque.");
                    if (!clip.Source.Contains("ISRC"))
                        problemes.Add(clip.Nom + " : ISRC absent de la source.");
                    if (string.IsNullOrEmpty(
                            CarteEvenementsAudioAubelia.CreditMusique(clip.Nom)))
                        problemes.Add(clip.Nom + " : texte de credit CC BY absent.");
                }
                else cc0++;
                foreach (var interdit in
                         CarteEvenementsAudioAubelia.ClipsSynthetisesInterdits)
                    if (clip.Nom == interdit)
                        problemes.Add(clip.Nom + " : clip synthetise interdit " +
                                      "present au registre.");
            }
            if (CarteEvenementsAudioAubelia.RegistreClips.Count != ClipsAttendus)
                problemes.Add("Registre " +
                    CarteEvenementsAudioAubelia.RegistreClips.Count +
                    " clips au lieu de " + ClipsAttendus + ".");
            if (ccby != MusiquesCCBYAttendues)
                problemes.Add(ccby + " musiques CC BY au lieu de " +
                              MusiquesCCBYAttendues + ".");
            if (cc0 != ClipsCC0Attendus)
                problemes.Add(cc0 + " clips CC0 au lieu de " +
                              ClipsCC0Attendus + ".");
            string texte = TexteCreditsJeu();
            foreach (var titre in new[] { "Village Consort",
                         "Pippin the Hunchback", "Teller of the Tales",
                         "Clash Defiant", "Kevin MacLeod", "Kenney",
                         "creativecommons.org/licenses/by/4.0" })
                if (!texte.Contains(titre))
                    problemes.Add("Credits jeu : mention absente : " + titre);
            return problemes;
        }
    }
}
