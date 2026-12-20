// Aubelia Online — plan de la ville T1 (Dave, 2026-12-16).
//
// Historique : ville trop serrée (centres dès ~10 m) -> ville
// vaste essentielle 14 bâtiments (centres voisins dès 19,5 m,
// médiane 23,7 m, forteresse 84x68, anneau elliptique 54x46) ->
// demande de Dave après Play : « sol comme avant moins intense,
// ville maisons trop loin rapprocher intermédiaire essentiel ».
// Lot 12 local (par-dessus le lot 11 cours-jardins transféré) :
// ville INTERMÉDIAIRE essentielle, mêmes 14 bâtiments fonctionnels
// rapprochés (centres voisins 16,1-21,8 m, médiane 17,4 m, la
// plupart 16-22 m), forteresse 56x52, porte sud z=-45 avant les
// Abords (terrain z -60..-150 inchangé), entrée des Mines dedans.
//
// Anneau : l'ellipse 54x46 traversait les centres de l'écuries
// (0,7 m), de la bibliothèque (2,1 m), du marché (2,4 m) et du
// cartographe (2,6 m) — mesuré hors moteur. À espacement
// intermédiaire aucune ellipse ne peut enfiler les corridors
// entre bâtiments (recherche exhaustive : meilleur anneau
// elliptique à 4,0 m d'un centre). La rue en anneau devient donc
// un ruban continu fermé par points de corridor (milieux des
// passages entre bâtiments), lissé Chaikin sans dépassement :
// axe à >= 6,1 m de tout centre, >= 2,3 m de tout porche/mur
// (pavés demi-largeur 2,2 m : aucun bâtiment traversé, le bord
// mélange touche au plus le pied des murs comme une cour).
//
// Source unique du plan : builders bâtiments/place/anneau,
// terrain nature, ancrages PNJ/portails, forteresse runtime,
// grands décors et minimap lisent ces constantes. Le terrain
// ville garde sa taille (196x162, bord sud z=-60 collé aux
// Abords) : la lisière forestière autour de la forteresse
// réduite s'élargit, aucun semis nature dans l'enceinte.
// Aucun design ici : des positions et des rayons seulement.
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T1
{
    /// <summary>Une pose de bâtiment du 2e anneau (relatif fontaine).</summary>
    public struct PoseBatimentVille
    {
        public Vector2 RelatifFontaine;
        public int Type; // voir AgrandirVilleT1 (0 maison ... 12 écuries)
        public string Nom;

        public PoseBatimentVille(float x, float z, int type, string nom)
        {
            RelatifFontaine = new Vector2(x, z);
            Type = type;
            Nom = nom;
        }
    }

    public static class PlanVilleVasteT1
    {
        public static readonly Vector2 CentreFontaine = new Vector2(-4.5f, 3f);

        // Enceinte de forteresse intermédiaire : ellipse décalée au
        // nord pour garder la porte sud avant les Abords (z=-60).
        // Tous les bâtiments sont à l'intérieur (norme <= 0,90,
        // marge centre-mur >= ~5 m), entrée des Mines incluse
        // (norme 0,84).
        public static readonly Vector2 CentreForteresse = new Vector2(-2f, 7f);
        public const float RayonForteresseX = 56f;
        public const float RayonForteresseZ = 52f;
        // Point sud de l'ellipse sur l'axe du chemin x=0.
        public static readonly Vector2 PorteSud = new Vector2(0f, -45f);

        // Terrain ville : inchangé (lisière forestière plus large
        // autour de la forteresse réduite), bord sud collé aux
        // Abords à z=-60.
        public static readonly Vector2 TerrainMin = new Vector2(-102.5f, -60f);
        public static readonly Vector2 TerrainMax = new Vector2(93.5f, 102f);

        // Rue en anneau par corridors (voir en-tête) : points de
        // passage monde, dans l'ordre, boucle fermée par le builder
        // (lissage Chaikin, ruban continu). Centre/rayons = bornes
        // approximatives de la boucle (x -40..38, z -33..34), pour
        // les lecteurs qui veulent une emprise, pas une ellipse.
        public static readonly Vector2 CentreRueAnneau = new Vector2(-1f, 0.5f);
        public const float RayonRueAnneauX = 39f;
        public const float RayonRueAnneauZ = 33.5f;
        public static readonly Vector2[] PointsRueAnneau =
        {
            new Vector2(-21.5f, 25.3f), // passage auberge / bibliothèque
            new Vector2(-13f, 30.5f),   // nord-ouest de la mairie
            new Vector2(8f, 34f),       // nord de la mairie
            new Vector2(28f, 24f),      // passage taverne / boulangerie
            new Vector2(37f, 11f),      // est, bordure marché
            new Vector2(38f, -5f),      // est du marché
            new Vector2(38f, -11f),
            new Vector2(34f, -16f),     // sud-est du marché
            new Vector2(29f, -24f),     // est des écuries
            new Vector2(20f, -33f),     // sud des écuries
            new Vector2(7f, -30f),      // sud, jonction rue porte sud
            new Vector2(-14f, -25.5f),  // passage cuir / armurerie
            new Vector2(-25f, -23f),    // passage cuir / scierie
            new Vector2(-31f, -15f),    // nord de la scierie
            new Vector2(-34f, -8f),     // passage forge / maison
            new Vector2(-40f, -3f),     // ouest de la maison
            new Vector2(-31f, 11f),     // passage cartographe / auberge
            new Vector2(-31f, 22f),     // ouest de l'auberge
        };

        // --- Premier rang (positions monde, façades vers la place) ---
        public static readonly Vector2 Mairie = new Vector2(0f, 23f);
        public static readonly Vector2 Auberge = new Vector2(-21f, 17f);
        public static readonly Vector2 Taverne = new Vector2(21f, 17f);
        public static readonly Vector2 Maison = new Vector2(-30f, -4f);
        public static readonly Vector2 Marche = new Vector2(28f, -5f);
        public const float YawAuberge = -14f;
        public const float YawTaverne = 14f;
        public const float YawMaison = -38f;
        public const float YawMarche = 38f;

        // --- Deuxième anneau essentiel (relatif fontaine) ---
        // Bâtiments fonctionnels seulement, quartiers inchangés :
        // Savoir NW (musée/bibliothèque/cartographe), Artisans SW
        // (forge/cuir/scierie/armurerie), boulangerie NE, écuries
        // SE. Centres voisins du plan complet : 16,1-21,8 m.
        public static readonly PoseBatimentVille[] DeuxiemeAnneau =
        {
            new PoseBatimentVille(-33.5f, 26f, 4, "Musée — quartier du Savoir (Corepunk 3D)"),
            new PoseBatimentVille(-17.5f, 31f, 6, "Bibliothèque — quartier du Savoir (Corepunk 3D)"),
            new PoseBatimentVille(-36.5f, 9f, 7, "Cartographe — quartier du Savoir (Corepunk 3D)"),
            new PoseBatimentVille(39.5f, 28f, 8, "Boulangerie (Corepunk 3D)"),
            new PoseBatimentVille(-37.5f, -18f, 5, "Forge — quartier des Artisans (Corepunk 3D)"),
            new PoseBatimentVille(-11.5f, -20f, 9, "Atelier du cuir — Artisans (Corepunk 3D)"),
            new PoseBatimentVille(-29.5f, -32f, 10, "Scierie — quartier des Artisans (Corepunk 3D)"),
            new PoseBatimentVille(-7.5f, -37f, 11, "Armurerie — quartier des Artisans (Corepunk 3D)"),
            new PoseBatimentVille(24.5f, -26f, 12, "Écuries — quartier des Portes (Corepunk 3D)"),
        };

        // Entrée des Mines NE, à l'intérieur de l'enceinte.
        public static readonly Vector2 EntreeMinesVille = new Vector2(26f, 42f);

        // --- Portails d'intérieurs (devant les vrais porches) ---
        // Mêmes offsets porche qu'en ville vaste (1er rang : offset
        // monde conservé, yaws inchangés ; musée/forge : offset
        // avant/côté conservé, façade vers la fontaine).
        public static readonly Vector2 PortailAuberge = new Vector2(-19.5f, 11f);
        public static readonly Vector2 PortailTaverne = new Vector2(19.5f, 11.2f);
        public static readonly Vector2 PortailMairie = new Vector2(0f, 15.6f);
        public static readonly Vector2 PortailMaison = new Vector2(-27.8f, -9.3f);
        public static readonly Vector2 PortailMusee = new Vector2(-34.5f, 24.4f);
        public static readonly Vector2 PortailForge = new Vector2(-36f, -12.2f);
        // Spawns retour : 2,8 m devant le portail, hors trigger.
        public static readonly Vector2 SpawnDevantAuberge = new Vector2(-18.8f, 8.3f);
        public static readonly Vector2 SpawnDevantTaverne = new Vector2(18.8f, 8.5f);
        public static readonly Vector2 SpawnDevantMairie = new Vector2(0f, 12.8f);
        public static readonly Vector2 SpawnDevantMaison = new Vector2(-26.7f, -11.9f);
        public static readonly Vector2 SpawnDevantMusee = new Vector2(-32.8f, 22.2f);
        public static readonly Vector2 SpawnDevantForge = new Vector2(-33.5f, -11f);

        // --- PNJ de ville à leur poste logique ---
        // Aubergiste côté porte, hors axe de la rue auberge
        // (l'offset vaste tombait sur la rue raccourcie).
        public static readonly Vector2 PnjAubergiste = new Vector2(-15.9f, 10.4f);
        public static readonly Vector2 PnjMaire = new Vector2(-3.4f, 13.8f);
        // Dans l'ouverture, cote est, visible des deux sens sans
        // bloquer le chemin continu (avant : derriere tour/cloture).
        public static readonly Vector2 PnjGardePorteSud = new Vector2(4.0f, -42.2f);

        /// <summary>Distance elliptique normalisée à l'enceinte :
        /// &lt; 1 = dans la forteresse, 1 = sur le mur.</summary>
        public static float DistanceForteresse(float x, float z)
        {
            float dx = (x - CentreForteresse.x) / RayonForteresseX;
            float dz = (z - CentreForteresse.y) / RayonForteresseZ;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static bool DansForteresse(float x, float z, float marge = 0f)
        {
            return DistanceForteresse(x, z) < 1f - marge;
        }
    }
}
