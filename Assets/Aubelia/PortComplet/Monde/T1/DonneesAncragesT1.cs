// Aubelia Online — T1 Monde (ville -> Abords), 2026-12-15.
// Source unique des ancrages T1 : les builders Editor posent ces points,
// les lots PNJ/monstres/quêtes les retrouvent par Nom (PointAncrageMonde).
// Positions monde en mètres. Ville : origine = centre de la place Corepunk
// (fontaine -4.5,3 ; spawn 0.5,-4.5, alignés ConstruireSceneCorepunk).
// Abords : champ contigu au sud, centre (0,0,-105), terrain 110 x 90
// (z de -60 à -150, collé au terrain nature ville qui finit à z=-60).
// Centre des Abords dégagé (rayon ~14 m sans pack ni décor, règle RO3),
// packs espacés de plus de 18 m entre eux. Aucun design ici : des données.
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T1
{
    public struct AncrageT1
    {
        public string Nom;
        public string ZoneId;
        public TypeAncrage Type;
        public Vector3 Position;
        public float YawDeg;
        public string Note;

        public AncrageT1(string nom, string zone, TypeAncrage type,
                         float x, float z, string note, float yaw = 0f)
        {
            Nom = nom; ZoneId = zone; Type = type;
            Position = new Vector3(x, 0f, z); YawDeg = yaw; Note = note;
        }
    }

    public static class DonneesAncragesT1
    {
        public static readonly Vector3 CentreAbords = new Vector3(0f, 0f, -105f);
        public static readonly Vector3 CentreFontaine = new Vector3(-4.5f, 0f, 3f);

        public static readonly AncrageT1[] Ville =
        {
            // Spawn rapproché bord sud-est de la place (avant 2,5,-6,5) :
            // fontaine entière dans le cadre en caméra basse, yaw -18°.
            new AncrageT1("spawn_joueur", "ville", TypeAncrage.SpawnJoueur, 0.5f, -4.5f,
                "aligné ConstruireSceneCorepunk.PositionSpawnJoueur, bord de place face fontaine"),
            new AncrageT1("poi_fontaine", "ville", TypeAncrage.PointInteret, -4.5f, 3f,
                "fontaine physique existante, centre de la place pavée T1 (rayon 11,5 m)"),
            // Nettoyage placements 2026-12-16 : chaque PNJ à son poste
            // logique (porte/étal), plus en anneau autour de la fontaine
            // ni sur un chemin (mesuré hors moteur). Bram reste au marché
            // est : sa forge Artisans est froide (q03) et le flux
            // q02 (marché) -> q03 ne doit pas imposer un aller-retour.
            new AncrageT1("pnj_aubergiste", "ville", TypeAncrage.Pnj,
                PlanVilleVasteT1.PnjAubergiste.x, PlanVilleVasteT1.PnjAubergiste.y,
                "devant l'auberge, côté porte, hors rue auberge, ancre de style", 40f),
            new AncrageT1("pnj_forgeron", "ville", TypeAncrage.Pnj, 11.6f, 0.8f,
                "Bram au marché est près des étals (forge froide q03), hors chemin marché", -40f),
            new AncrageT1("pnj_marchand", "ville", TypeAncrage.Pnj, 9.6f, 3.6f,
                "derrière l'étal rouge est (8,2/2,2), hors chemin taverne", -70f),
            new AncrageT1("pnj_boulangere", "ville", TypeAncrage.Pnj, 5.2f, -8.2f,
                "bordure sud-est visible près étal bleu, hors chemin", -70f),
            new AncrageT1("pnj_herboriste", "ville", TypeAncrage.Pnj, -7.6f, -5.2f,
                "bordure sud-ouest visible, centre et chemins libres", 55f),
            new AncrageT1("pnj_maire", "ville", TypeAncrage.Pnj,
                PlanVilleVasteT1.PnjMaire.x, PlanVilleVasteT1.PnjMaire.y,
                "conservateur côté porte mairie, hors rue mairie", 180f),
            new AncrageT1("pnj_garde_porte_sud", "ville", TypeAncrage.Pnj,
                PlanVilleVasteT1.PnjGardePorteSud.x, PlanVilleVasteT1.PnjGardePorteSud.y,
                "garde visible dans l'ouverture de la porte sud, hors axe du chemin continu", 180f),
            new AncrageT1("portail_abords", "ville", TypeAncrage.Portail,
                PlanVilleVasteT1.PorteSud.x, PlanVilleVasteT1.PorteSud.y,
                "porte sud de la forteresse : aucun rond ni teleporteur, " +
                "Abords contigus par le chemin continu, seuil musique/quetes."),
        };

        // Positions monde = locales Abords + CentreAbords (0,0,-105).
        public static readonly AncrageT1[] Abords =
        {
            new AncrageT1("spawn_depuis_ville", "abords", TypeAncrage.SpawnJoueur, 0f, -63f,
                "entrée nord des Abords, sur le chemin venant de la porte sud"),
            new AncrageT1("portail_ville", "abords", TypeAncrage.Portail, 0f, -61.5f,
                "retour ville par le chemin continu, ancrage logique seulement (aucun portail visuel)"),
            new AncrageT1("pnj_fermiere", "abords", TypeAncrage.Pnj, 7f, -71f,
                "près du panneau de croisement et des caisses, quêtes de champs", -120f),
            new AncrageT1("poi_panneau_croisement", "abords", TypeAncrage.PointInteret, 4f, -75f,
                "panneau bois T1 au croisement nord du chemin"),
            new AncrageT1("poi_grand_chene", "abords", TypeAncrage.PointInteret, -30f, -111f,
                "grand chêne repère ouest (image arbre_chene existante, quad croisé)"),
            new AncrageT1("poi_amas_rochers", "abords", TypeAncrage.PointInteret, 30f, -85f,
                "amas de rochers PolyHaven repère est"),
            new AncrageT1("monstres_scarabees", "abords", TypeAncrage.Monstre, 17f, -77f,
                "scarabées des champs, pack nord-est (niv. 1-2)"),
            new AncrageT1("monstres_slimes", "abords", TypeAncrage.Monstre, -20f, -93f,
                "slimes de sève, pack ouest (niv. 1-3)"),
            new AncrageT1("monstres_lapins", "abords", TypeAncrage.Monstre, 19f, -99f,
                "lapins des prés, pack est (niv. 1-3)"),
            new AncrageT1("monstres_gobelins", "abords", TypeAncrage.Monstre, 24f, -127f,
                "gobelin guetteur + ramasseur, camp sud-est (niv. 3-5)"),
            new AncrageT1("monstres_loups", "abords", TypeAncrage.Monstre, -23f, -129f,
                "loups des prés, pack sud-ouest (niv. 4-6)"),
            new AncrageT1("spawn_depuis_foret", "abords", TypeAncrage.SpawnJoueur, 2f, -143f,
                "arrivée depuis la forêt (tranche T2)"),
            new AncrageT1("portail_foret", "abords", TypeAncrage.Portail, 2f, -146f,
                "sortie sud vers la forêt (scène T2), piliers T1 en attendant"),
        };
    }
}
