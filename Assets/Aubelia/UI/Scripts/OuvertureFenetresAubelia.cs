// Ouverture des fenêtres du jeu depuis le menu complet et la
// barre bas-gauche façon WoW (Dave, 2026-12-19) : personnage,
// quêtes, inventaire, carte, compétences, paramètres. Résolu
// par nom de type (chaque tranche T1-T5 a ses fenêtres, une
// seule présente par scène) — aucun couplage dur entre lots.
using System.Reflection;
using UnityEngine;

namespace Aubelia.UI
{
    public static class OuvertureFenetresAubelia
    {
        // Personnage = inventaire Flyff (vrai personnage au
        // centre, équipement autour), comme demandé.
        public static bool Personnage() => Basculer(new[]
            { "InventaireFlyffT1", "InventoryFlyffWindow" });

        public static bool Inventaire() => Personnage();

        public static bool Quetes() => Basculer(new[]
        {
            "JournalQuetesT1", "LivreQuetesT2", "JournalMinesT3",
            "JournalActe2T4", "JournalEndgameT5",
        });

        public static bool Carte() => Basculer(new[]
        {
            "CarteMinimapT2", "CarteMinesT3", "CarteMondeT4",
            "CarteEndgameT5", "MinimapT1",
        }, "BasculerCarte");

        public static bool Competences() => Basculer(new[]
            { "FenetreCompetencesT2", "FenetreSpecialisationT4" });

        // Bouton Paramètres bas-gauche / touche P : bascule le
        // menu vertical du jeu (ouvre, ou ferme s'il est ouvert).
        public static bool Parametres() => Basculer(new[]
            { "FenetreParametresCreditsT5" }, "Basculer", creer: true);

        // Échap / Options de l'accueil : ouvre le menu vertical
        // du jeu façon WoW (jamais une bascule qui le referme).
        public static bool MenuJeu() => Basculer(new[]
            { "FenetreParametresCreditsT5" }, "OuvrirMenu", creer: true);

        static bool Basculer(string[] types,
                             string methode = "Basculer",
                             bool creer = false)
        {
            foreach (string nom in types)
            {
                foreach (var mb in Object
                             .FindObjectsByType<MonoBehaviour>(
                                 FindObjectsSortMode.None))
                {
                    if (mb == null || mb.GetType().Name != nom)
                        continue;
                    MethodInfo m = null;
                    foreach (string candidat in new[]
                             { methode, "Basculer", "Ouvrir" })
                    {
                        m = mb.GetType().GetMethod(candidat,
                            BindingFlags.Public |
                            BindingFlags.Instance);
                        if (m != null) break;
                    }
                    if (m == null) continue;
                    m.Invoke(mb, null);
                    return true;
                }
            }
            if (creer)
            {
                // Paramètres complets créables partout (accueil,
                // scène sans assembleur T5).
                foreach (var asm in System.AppDomain.CurrentDomain
                             .GetAssemblies())
                {
                    foreach (var t in asm.GetTypes())
                    {
                        if (t.Name != types[0]) continue;
                        var go = new GameObject(t.Name);
                        var comp = go.AddComponent(t);
                        var m = t.GetMethod(methode,
                            BindingFlags.Public |
                            BindingFlags.Instance);
                        if (m != null)
                        {
                            m.Invoke(comp, null);
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>Quitter le jeu. Appelé par le menu du jeu
        /// après confirmation + sauvegarde (PontEvenementsT5.
        /// SauverTout) ; ici, seulement la sortie. En éditeur,
        /// arrête le Play au lieu de fermer Unity.</summary>
        public static void Quitter()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
