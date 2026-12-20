// Aubelia Online — T5 Monde/Perf/Durcissement : audit de parité
// Godot -> Unity, domaine par domaine (plan maître §2, tranches
// T1-T4 livrées localement le 2026-12-15, SUIVI-JALONS).
// État honnête : « fait » = données + runtime + builder/intégration
// présents, validation statique verte ; ce n'est PAS un verdict
// Play (Unity absent de la VM, aucun Play prétendu, aucun
// transfert). « repli » = jouable avec art de remplacement nommé.
// « décision Dave » = ne pas trancher sans lui.
using System.Collections.Generic;

namespace Aubelia.PortComplet.Monde.T5
{
    public enum EtatParite
    {
        FaitStatique,   // livré + validé statiquement, Play à juger
        Partiel,        // fondation branchée, trous nommés
        RepliArt,       // logique faite, art de remplacement
        Absent,         // rien côté Unity
        DecisionDave,   // choix réservé à Dave
    }

    public sealed class LignePariteT5
    {
        public string Domaine;
        public string Godot;
        public string Unity;
        public EtatParite Etat;
        public string Preuve;     // doc / dossier / validateur
        public string Reste;      // écart nommé, jamais masqué
    }

    public static class DonneesPariteT5
    {
        static LignePariteT5 L(string d, string g, string u,
            EtatParite e, string p, string r) => new LignePariteT5
            { Domaine = d, Godot = g, Unity = u, Etat = e,
              Preuve = p, Reste = r };

        public static readonly LignePariteT5[] Lignes =
        {
            L("Zones — registre",
              "31 zones (ville F5, Prontera F6, Abords, forêt, " +
              "Falaises, Crypte, Mines 1-50, 6 intérieurs, " +
              "6 cartes + 12 branches élémentaires)",
              "Registre 31 zones data-driven, graphe + gates " +
              "repris de Godot",
              EtatParite.FaitStatique,
              "Monde/RegistreZonesAubelia.cs, monde-zones.md",
              "Prontera et intérieurs sans scène (voir lignes " +
              "dédiées)"),
            L("Zones — scènes jouables",
              "33 scènes .tscn + décor 3D étages Mines",
              "Builders T1 (ville+Abords), T2 (3 zones), T3 " +
              "(5 tranches Mines), T4 (18 cartes) ; intégration " +
              "T4 = 27 scènes BuildSettings ; 2 scènes seulement " +
              "sur disque, le reste est généré par menus",
              EtatParite.FaitStatique,
              "t1/t2/t3/t4-integration.md, validateurs " +
              "103/143/334 OK",
              "Aucune scène générée vérifiée en Play ; build " +
              "Windows impossible sans générer + ProjectSettings " +
              "complets (checklist T5)"),
            L("Zones — intérieurs visitables",
              "Taverne multi-pièces, auberge, forge, mairie, " +
              "maison, musée (art dédié)",
              "6 intérieurs au registre, portes à charnière + " +
              "ancres posées, aucune scène d'intérieur construite",
              EtatParite.Partiel,
              "RegistreZonesAubelia.cs, t1-physique-son.md",
              "Scènes intérieures à construire en images au " +
              "niveau des références ; battants de porte absents"),
            L("Zones — Prontera F6",
              "Grande ville alternative séparée, sols HQ",
              "Rien (volontaire)",
              EtatParite.DecisionDave,
              "PLAN §2/§3, SUIVI-JALONS",
              "Ne remplace jamais la ville F5 sans verdict de " +
              "Dave en jeu ; porter seulement sur son signal"),
            L("Classes",
              "Écuyer puis 8 classes + évolutions, Éprouvé 17, " +
              "spécialisation 30, éveil 50",
              "13 classes, évolutions T2/T3, spécialisation " +
              "16 branches (proposition), pont Gardien -> éveil",
              EtatParite.Partiel,
              "gameplay-classes-sorts-quetes.md, " +
              "t4-combat-specialisation.md (514 OK)",
              "Branches de spécialisation/chiffres à valider " +
              "par Dave ; éveil 50 = lot T5 combat ; soin/" +
              "recharge/rayon spécialisation non branchés (T4)"),
            L("Sorts — données et placement",
              "142 strips VFX validés, placement strict " +
              "(arme sur lanceur, impact torse, départ à " +
              "l'arme, zone ellipse + silhouette, télégraphes)",
              "62 sorts actifs + 13 passifs, 75 icônes MD5, " +
              "présentateurs VFX au placement Torebia/RO3, " +
              "zones télégraphiées",
              EtatParite.FaitStatique,
              "Gameplay/, t1/t2/t3/t4 combat, planches + GIF " +
              "monstre visible",
              "Strips Godot non portés en 3D/particules au " +
              "même niveau : art VFX final à refaire en images " +
              "(registre défauts T5)"),
            L("Quêtes / histoire",
              "58 quêtes (19 histoire, 12 habitants, " +
              "7 déblocage, 7 répétables, 6 contrats, 5 chasse, " +
              "2 collecte), progression 1-50",
              "Chaînes 1-10, 11-20, 20-35, acte II 35-50 " +
              "(24 histoire + habitants + 12 contrats), " +
              "zéro grind, objectifs en monde",
              EtatParite.FaitStatique,
              "t1/t2/t3/t4 quêtes (179/337/525/645 OK)",
              "Équilibrage 11-50 au ressenti en Play ; " +
              "contrats endgame/éveil = T5 quêtes"),
            L("Interface",
              "HUD complet, inventaire Flyff validé, livre WoW " +
              "obsidienne/or, compétences, minimap, contraste doux",
              "HUD/minimap/tracker, inventaire Flyff 11 slots, " +
              "journal L, carte M, forge F, villages V, " +
              "spécialisation K, contraste doux",
              EtatParite.FaitStatique,
              "interface-equipement-forge.md, planches T1-T4",
              "Art d'interface en images (pas de rectangles de " +
              "code) à finir ; rebinding complet + échelle UI + " +
              "accessibilité absents ; lisibilité zoom en Play"),
            L("Équipement / forge / économie",
              "6 kits cohérents 66 équipements, forge +10 " +
              "lueur/accordages, matériaux par palier",
              "66 équipements 6 kits x 11 slots, forge +10 " +
              "échec doux + trempes/accordages, matériaux " +
              "T1-T6, marchands comptoirs 15/25/45",
              EtatParite.FaitStatique,
              "InterfaceEquipement/, t3-quetes-economie-forge.md",
              "Icônes alignées sur pièces portées simplifiées " +
              "au signal de Dave ; équipement visible suit le " +
              "verdict personnages 3D"),
            L("Éléments / physique",
              "Environnements élémentaires, gates par accordage",
              "14 portes + gates multi-éléments, glace/lave/" +
              "marais/brume/ronces/éboulis, saut/nage/endurance, " +
              "fontaine qui réagit, objets poussables, wagonnet",
              EtatParite.FaitStatique,
              "PhysiqueAudio/ T1-T4, planches physique-son",
              "Portage ascenseur non branché au moteur joueur ; " +
              "wagonnets sur sol plat ; supports texturés " +
              "(rails/cage/leviers/filons) en repli"),
            L("Personnages / PNJ / monstres",
              "Joueur homme/femme style aubergiste, marche " +
              "4 directions, PNJ bulles, bestiaire + boss",
              "Joueur sprite directionnel (repli assumé), " +
              "registre 12 modèles/14 PNJ/4 maîtres/14 monstres, " +
              "kits Braise+Voyageur 3D, clips animés",
              EtatParite.RepliArt,
              "personnages-3d.md, t1-combat-personnages.md",
              "PNJ sans corps sauf aubergiste ; 3D plus élancé " +
              "(6,2 têtes), visage illisible en zoom, mains " +
              "sans doigts, frange magenta Braise : sculpture " +
              "ou image->3D, décision Dave (défaut P0)"),
            L("Son / musique",
              "58 fichiers audio, gestionnaire complet",
              "62 clips réels / 50 événements, directeurs " +
              "T1-T4, audio spatial + occlusion, aucun son " +
              "synthétisé nouveau",
              EtatParite.Partiel,
              "physique-elements-son.md, CREDITS-AUDIO.md",
              "Sons de sorts/élémentaires/mines manquants en " +
              "silence assumé (18 événements sorts) ; " +
              "cinématique à re-sonoriser en réel"),
            L("Cinématique / menus / sélection",
              "Sélection de personnage",
              "Flux cinématique -> menu Entrer -> sélection " +
              "simpliste noir/or validée « Très bien de même »",
              EtatParite.Partiel,
              "MenuAccueil/FluxAccueilAubelia.cs, SUIVI-JALONS",
              "Cinématique finale avec assets 3D finaux ; " +
              "personnalisation cheveux sur modèle fixe ; " +
              "emplacements de personnages"),
            L("Sauvegarde",
              "Sauvegarde Dave jamais écrasée",
              "Atomique 3 emplacements, sidecar v4 compatible " +
              "v1-v3, flags monde/boss/gates persistés",
              EtatParite.FaitStatique,
              "t1/t2/t3/t4 quêtes-interface, auto-tests",
              "Repartir à zéro en Unity recommandé, décision " +
              "Dave ; jamais d'écrasement silencieux"),
            L("Réglages / accessibilité / perf",
              "Touches reconfigurables, réglages graphiques",
              "Caméra basse par défaut + choix iso/basse/" +
              "intermédiaire persisté ; préréglages graphiques " +
              "T5 (ce lot) ; budgets perf par zone T5",
              EtatParite.Partiel,
              "ReglagesAubelia.cs, Monde/T5/",
              "Rebinding, échelle UI, options accessibilité, " +
              "mesure perf réelle RTX 3050 en Play"),
        };

        public static Dictionary<EtatParite, int> CompterParEtat()
        {
            var d = new Dictionary<EtatParite, int>();
            foreach (var l in Lignes)
                d[l.Etat] = d.TryGetValue(l.Etat, out var n) ? n + 1 : 1;
            return d;
        }
    }
}
