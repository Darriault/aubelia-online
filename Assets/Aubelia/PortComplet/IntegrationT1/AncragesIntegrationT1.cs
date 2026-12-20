// Aubelia Online — T1 Intégration (2026-12-15).
// Ancrages complémentaires qui manquaient entre les 4 lots T1 :
//  - PNJ combat sans ancrage Monde (boulangère, herboriste, maître écuyer,
//    Noé) : positions cohérentes ville/Abords, alignées sur la trame
//    (boulangère à la fontaine q02, maître écuyer au camp q05, Noé à
//    l'entrée des Mines q07) ;
//  - POI q06-q10 de la trame (camp des maîtres, entrée des Mines, pont,
//    stèles, lisière, entrée de la Crypte) posés DANS les Abords, en
//    progression sud le long du chemin : aucun aller-retour, aucun chemin
//    inutile (règle Dave). Les zones T2 (vraies Mines/Crypte/forêt)
//    remplaceront ces POI d'attente sans changer les ids.
// Données seulement, aucun design : le builder Editor pose ces points,
// le runtime (Pont/DirecteurQuetes) les retrouve par nom.
using UnityEngine;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1;

namespace Aubelia.PortComplet.IntegrationT1
{
    public static class AncragesIntegrationT1
    {
        // Nettoyage placements 2026-12-16 : pnj_boulangere/pnj_herboriste
        // retirés d'ici — ils existent déjà dans DonneesAncragesT1.Ville
        // (source unique) ; les poser deux fois créait deux
        // PointAncrageMonde même nom en scène (minimap en double).
        public static readonly AncrageT1[] Ville =
        {
            new AncrageT1("porte_auberge", "ville", TypeAncrage.PointInteret,
                PlanVilleVasteT1.PortailAuberge.x, PlanVilleVasteT1.PortailAuberge.y,
                "seuil de l'auberge (arrivée du chemin auberge T1) : battant " +
                "physique à brancher si l'art de scène l'identifie", 40f),
            new AncrageT1("porte_forge", "ville", TypeAncrage.PointInteret,
                PlanVilleVasteT1.PortailTaverne.x, PlanVilleVasteT1.PortailTaverne.y,
                "seuil côté taverne/forge de Bram (arrivée du chemin taverne) : " +
                "battant physique à brancher si l'art de scène l'identifie", -40f),
        };

        // Progression sud dans les Abords (terrain z -60..-150, centre
        // 0/-105) : camp -> mines -> pont -> stèles -> lisière -> crypte,
        // dans l'ordre de la trame q05..q10, jamais de retour en arrière.
        public static readonly AncrageT1[] Abords =
        {
            new AncrageT1("poi_camp_maitres", "abords", TypeAncrage.PointInteret, -12f, -112f,
                "q05/q06 camp des quatre maîtres, ouest du centre dégagé"),
            new AncrageT1("pnj_maitre_ecuyer", "abords", TypeAncrage.Pnj, -15f, -110f,
                "maître Écuyer au camp (q05), pas en ville", 60f),
            new AncrageT1("pnj_maitre_chasseur", "abords", TypeAncrage.Pnj, -9f, -110f,
                "maître Chasseur au camp (q05)", -60f),
            new AncrageT1("pnj_maitre_runiste", "abords", TypeAncrage.Pnj, -15f, -115f,
                "maître Runiste au camp (q05)", 120f),
            new AncrageT1("pnj_maitre_pelerin", "abords", TypeAncrage.Pnj, -9f, -115f,
                "maître Pèlerin au camp (q05)", -120f),
            new AncrageT1("pnj_bram_camp", "abords", TypeAncrage.Pnj, -12f, -108.5f,
                "Bram au camp, enclume de campagne (q06, dialogue explicite : " +
                "pas d'aller-retour en ville)", 180f),
            new AncrageT1("poi_entree_mines", "abords", TypeAncrage.PointInteret, 26f, -120f,
                "q06/q07 entrée des Mines d'attente T1 (rochers + poutres), " +
                "est des Abords ; vraie descente = tranche T3"),
            new AncrageT1("pnj_noe", "abords", TypeAncrage.Pnj, 22f, -117f,
                "Noé à l'entrée des Mines (donneur q07)", -90f),
            new AncrageT1("poi_pont_riviere", "abords", TypeAncrage.PointInteret, 2f, -132f,
                "q07/q08 pont de planches sur le chemin sud ; rivière " +
                "physique absente des Abords T1 (défaut nommé, T2 forêt)"),
            new AncrageT1("pnj_noe_pont", "abords", TypeAncrage.Pnj, 5f, -131f,
                "Noé rejoint sur le pont (objectif q07 noe_pont)", -90f),
            new AncrageT1("poi_steles_falaises", "abords", TypeAncrage.PointInteret, -18f, -138f,
                "q08/q09 stèles de pierre sud-ouest (rochers dressés)"),
            new AncrageT1("interactable_stele_brume", "abords", TypeAncrage.Pnj, -16f, -136f,
                "stèle de Brume, donneur q08", 45f),
            new AncrageT1("pnj_collecteur", "abords", TypeAncrage.Pnj, -14f, -140f,
                "le collecteur aux stèles (donneur q09)", 45f),
            new AncrageT1("poi_lisiere_foret", "abords", TypeAncrage.PointInteret, 12f, -142f,
                "q09/q10 lisière de la forêt, sud-est des Abords"),
            new AncrageT1("interactable_ombre_joueur", "abords", TypeAncrage.Pnj, 12f, -140f,
                "ton ombre à la lisière (donneur q10)", 180f),
            new AncrageT1("poi_entree_crypte", "abords", TypeAncrage.PointInteret, 2f, -145f,
                "q10 entrée de la Crypte d'attente, devant le portail forêt ; " +
                "vraie Crypte = tranche T2"),
        };

        /// <summary>Position monde d'un ancrage T1 (Monde ou Intégration),
        /// repli si l'id est inconnu. Y = 0 : le runtime pose au sol.</summary>
        public static Vector3 Position(string nom, Vector3 repli)
        {
            foreach (var a in DonneesAncragesT1.Ville)
                if (a.Nom == nom) return a.Position;
            foreach (var a in DonneesAncragesT1.Abords)
                if (a.Nom == nom) return a.Position;
            foreach (var a in Ville)
                if (a.Nom == nom) return a.Position;
            foreach (var a in Abords)
                if (a.Nom == nom) return a.Position;
            return repli;
        }
    }
}
