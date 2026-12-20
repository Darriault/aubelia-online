// Aubelia Online — T5 Monde/Perf/Durcissement : checklist
// build Windows + plan de verdicts Dave. Constats statiques
// 2026-12-15 qui conditionnent le build : ProjectSettings/
// ne contient que ProjectVersion.txt (6000.0.23f1 placeholder)
// — pas de QualitySettings/EditorBuildSettings/URP asset sur
// disque ; 2 scènes .unity sur disque, les 27 scènes du jeu
// sont générées par les builders T1-T4 sur le PC de Dave ;
// 1039 assets sans .meta (créés au premier import, GUID à
// figer ensuite). Aucun build prétendu côté VM (Unity absent).
namespace Aubelia.PortComplet.Monde.T5
{
    public sealed class EtapeBuildT5
    {
        public string Phase;
        public string Etape;
        public string Critere;   // coché seulement si prouvé
    }

    public static class ChecklistBuildWindowsT5
    {
        static EtapeBuildT5 E(string ph, string et, string cr) =>
            new EtapeBuildT5 { Phase = ph, Etape = et,
                Critere = cr };

        public static readonly EtapeBuildT5[] Etapes =
        {
            E("0. Verdicts avant build",
              "Verdicts Play T1 puis T2/T3/T4 de Dave, défauts " +
              "nommés corrigés, transfert incrémental MD5 + " +
              "backup daté, sauvegarde/placements intacts",
              "Signal explicite de Dave, Unity/Godot fermés " +
              "pendant le transfert"),
            E("1. Projet propre",
              "Ouvrir dans Unity 6000 LTS du PC, laisser " +
              "l'import créer les .meta manquants, commiter/" +
              "sauvegarder les GUID figés, 0 erreur console",
              "Console 0 erreur, validateurs éditeur T1-T5 " +
              "verts (menus Aubelia > T1..T5)"),
            E("2. ProjectSettings",
              "Player : nom Aubelia Online, icône, 1920x1080 " +
              "fenêtré plein écran, Input System seul ; " +
              "Quality : 4 niveaux alignés préréglages T5 ; " +
              "URP asset : render scale/MSAA/ombres par niveau",
              "Préréglage Moyen par défaut au premier lancement, " +
              "choix persisté après redémarrage"),
            E("3. Scènes",
              "Générer les scènes par builders (T4 complet = " +
              "base T3 + 18 cartes), vérifier BuildSettings " +
              "27 scènes + scène d'accueil en premier",
              "Chaque transition portail charge sans erreur, " +
              "spawn + sauvegarde v4 relus"),
            E("4. Perf RTX 3050",
              "Profiler aux points chauds (place/fontaine, " +
              "forêt, boss Mines 10, village élémentaire, " +
              "Cœur) en Moyen puis Élevé, F9 aux mêmes points",
              "60 fps tenus en Moyen 1080p ou écarts nommés " +
              "avec budget dépassé identifié (BudgetsPerfT5)"),
            E("5. Build Windows",
              "Build Settings : Windows x86_64, Mono d'abord " +
              "(itération rapide), IL2CPP seulement quand " +
              "stable ; Development Build OFF pour le " +
              "livrable, ON pour le premier test perf",
              "AubeliaOnline.exe lance hors éditeur, " +
              "cinématique -> menu -> sélection -> ville"),
            E("6. Durcissement",
              "Sauvegarde atomique + backup testés (coupure " +
              "pendant écriture), réglages séparés, aucun " +
              "écrasement silencieux, logs Player.log lisibles, " +
              "alt-tab/résolutions 1080p-120Hz testés",
              "Recharger après crash simulé sans perte ; " +
              "ancienne sauvegarde v1-v3 migrée"),
            E("7. Livraison Dave",
              "Dossier build daté + notes de version + " +
              "défauts nommés restants (registre T5), jamais " +
              "par-dessus son projet/sauvegarde",
              "Verdict Dave sur le build, pas seulement " +
              "l'éditeur"),
        };

        // Plan de verdicts : un par tranche, dans l'ordre,
        // chacun avec ses preuves. Aucun transfert de la
        // suivante sans verdict explicite (règle PLAN §3).
        public static readonly string[] PlanVerdictsDave =
        {
            "T1 : boucle ville->Abords 1-10 en Play + F9 place " +
            "(grille cible verrouillée) — EN ATTENTE, bloque tout.",
            "T2 : forêt/Falaises/Crypte 11-20, classe 5, " +
            "éléments 8, livre WoW — après T1.",
            "T3 : Mines 1-50 boss-gates, forge +10, " +
            "Éprouvé 17 — après T2.",
            "T4 : 6+12 cartes, gates accordage, " +
            "spécialisation 30 (16 branches à valider) — " +
            "après T3.",
            "T5 : éveil 50, contrats endgame, préréglages " +
            "graphiques + perf mesurée RTX 3050, build " +
            "Windows testé hors éditeur — après T4.",
            "Décisions réservées à Dave : sculpture 3D vs " +
            "repli sprites, Prontera F6, sauvegarde à zéro " +
            "ou import Godot, branches spécialisation/éveil.",
        };
    }
}
