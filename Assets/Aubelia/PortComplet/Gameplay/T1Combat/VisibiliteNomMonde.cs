using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    /// <summary>
    /// Visibilité partagée des noms/libellés monde (PNJ T1, points
    /// d'interaction T1) — tranche noms/minimap 2026-12-16, défauts
    /// tournée intérieurs : noms visibles à travers cloisons/murs à
    /// distance et très grands quand le PNJ est proche de la caméra.
    ///   - échelle contenue : le libellé rétrécit quand la caméra
    ///     approche (taille écran à peu près constante, plafond à
    ///     l'échelle historique de loin, jamais plus grand) ;
    ///   - fondu distance joueur (plein -> invisible) ;
    ///   - occlusion ligne de vue caméra -> libellé : seuls les
    ///     colliders nommés Mur*/Cloison* comptent (murs pleins et
    ///     cloisons des intérieurs Art P2, murs Crypte/maisons),
    ///     jamais les PNJ, le joueur, les props, tables, comptoirs
    ///     ou panneaux image — un nom derrière un comptoir ou une
    ///     table reste lisible, derrière une cloison il disparaît.
    ///     Linteaux exclus (le nom sous un linteau de porte reste
    ///     visible par l'ouverture), mur sud coupe basse et battant
    ///     de porte en layer Ignore Raycast déjà exclus du raycast.
    /// Aucun design : règles de lisibilité seulement, contraste doux
    /// crème/contour brun fin porté par les fonds des appelants.
    /// </summary>
    /// <summary>État d'un marqueur de quête au-dessus d'un PNJ,
    /// sémantique fidèle Godot (quest_manager.gd marker_for) +
    /// principes WoW/ESO, couleurs adoucies Aubelia (jamais de
    /// jaune dur ni de gris froid) :
    ///   DisponibleHistoire « ! » or doux — quête d'histoire prête ;
    ///   DisponibleSecondaire « ! » bleu doux — contrat/secondaire ;
    ///   PretARendre « ? » or doux — objectif rempli, à rapporter ;
    ///   EnCours « ? » gris — quête en cours chez ce PNJ
    ///     (rappel d'objectif en lui parlant, ? gris pas prête) ;
    ///   NiveauInsuffisant « ! » gris-brun — reviens plus tard
    ///     (WoW : ! gris), jamais confondu avec un donneur prêt.
    /// Priorité d'affichage (un seul marqueur, WoW/Godot) :
    /// PretARendre > Disponible > EnCours > NiveauInsuffisant.</summary>
    public enum EtatMarqueurQuete
    {
        Aucun, DisponibleHistoire, DisponibleSecondaire,
        PretARendre, EnCours, NiveauInsuffisant,
    }

    public static class VisibiliteNomMonde
    {
        public static string SymboleMarqueur(EtatMarqueurQuete etat)
            => etat switch
            {
                EtatMarqueurQuete.DisponibleHistoire => "!",
                EtatMarqueurQuete.DisponibleSecondaire => "!",
                EtatMarqueurQuete.NiveauInsuffisant => "!",
                EtatMarqueurQuete.PretARendre => "?",
                EtatMarqueurQuete.EnCours => "?",
                _ => "",
            };

        public static Color CouleurMarqueur(EtatMarqueurQuete etat)
            => etat switch
            {
                // Godot (1,0/0,85/0,25) adouci vers l'or Aubelia.
                EtatMarqueurQuete.DisponibleHistoire =>
                    new Color(0.98f, 0.80f, 0.42f),
                EtatMarqueurQuete.PretARendre =>
                    new Color(0.98f, 0.80f, 0.42f),
                // Godot secondaire (0,45/0,75/1,0) adouci (Sp Aubelia).
                EtatMarqueurQuete.DisponibleSecondaire =>
                    new Color(0.58f, 0.72f, 0.90f),
                // ? GRIS = en cours pas prête (Dave, WoW,
                // 2026-12-19) ; ? doré = prête à remettre.
                EtatMarqueurQuete.EnCours =>
                    new Color(0.84f, 0.82f, 0.78f),
                EtatMarqueurQuete.NiveauInsuffisant =>
                    new Color(0.62f, 0.56f, 0.48f),
                _ => new Color(1f, 0.96f, 0.88f),
            };

        // Plafond 0,80 dès ~10,7 m caméra, plancher 0,34 de très
        // près : tournée place 2026-12-16, les noms au premier plan
        // (Bram, marchand près caméra) remplissaient encore le bas
        // du cadre à l'ancien facteur 0,105/plafond 1,0, pendant que
        // l'aubergiste à ~25 m restait largement lisible.
        public static float FacteurEchelle(float distanceCamera)
            => Mathf.Clamp(distanceCamera * 0.075f, 0.34f, 0.8f);

        public static float AlphaDistance(float distanceJoueur,
                                          float pleinJusqua, float invisibleA)
            => Mathf.Clamp01((invisibleA - distanceJoueur)
                             / Mathf.Max(0.1f, invisibleA - pleinJusqua));

        /// <summary>Évite les plaques monde coupées par le bord écran.
        /// La largeur projetée tient compte du billboard et de sa taille
        /// réelle; les éléments restent au-dessus de leur PNJ, ils ne sont
        /// jamais déplacés artificiellement vers le bord.</summary>
        public static bool LibelleEntierDansEcran(Camera camera,
            Transform support, float largeurMonde,
            float hauteurMonde = 1.8f,
            float margeX = 0.025f, float margeY = 0.04f)
        {
            if (camera == null || support == null) return true;
            Vector3 centre = support.position;
            Vector3 gauche = camera.WorldToViewportPoint(
                centre - support.right * Mathf.Max(0.1f, largeurMonde) * 0.5f);
            Vector3 droite = camera.WorldToViewportPoint(
                centre + support.right * Mathf.Max(0.1f, largeurMonde) * 0.5f);
            float demiHauteur = Mathf.Max(0.1f, hauteurMonde) * 0.5f;
            Vector3 haut = camera.WorldToViewportPoint(
                centre + support.up * demiHauteur);
            Vector3 bas = camera.WorldToViewportPoint(
                centre - support.up * demiHauteur);
            return haut.z > 0f && bas.z > 0f
                && bas.y >= margeY && haut.y <= 1f - margeY
                && gauche.x >= margeX && droite.x <= 1f - margeX;
        }

        static readonly RaycastHit[] _touches = new RaycastHit[24];

        /// <summary>Vrai si un mur/cloison coupe la ligne caméra->cible.</summary>
        public static bool Occluse(Vector3 camera, Vector3 cible)
        {
            Vector3 vers = cible - camera;
            float dist = vers.magnitude;
            if (dist < 0.6f) return false;
            int n = Physics.RaycastNonAlloc(
                camera, vers / dist, _touches, dist - 0.45f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                // Caméra collée à un mur (cadrage intérieur) : un
                // contact à moins de 0,4 m est le mur derrière/à côté
                // de la caméra, pas un occluseur du libellé.
                if (_touches[i].distance < 0.4f) continue;
                if (EstMurOccluseur(_touches[i].collider.gameObject.name))
                    return true;
            }
            return false;
        }

        static bool EstMurOccluseur(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return false;
            // Insensible à la casse : les builders posent Mur*/Cloison*
            // mais aussi mur_*/paroi_* selon les tranches — un nom ne
            // doit jamais traverser une cloison pour une majuscule.
            string n = nom.ToLowerInvariant();
            // Exclusions nommées : linteau (ouverture de porte sous
            // lui), brume (effet de sort), ruiné/muret (bas, on voit
            // par-dessus), invisible (gate logique, pas un mur lu),
            // porte/battant (ouverture lue, layer Ignore Raycast).
            if (n.Contains("linteau") || n.Contains("brume")
                || n.Contains("ruiné") || n.Contains("ruine")
                || n.Contains("invisible") || n.Contains("battant")
                || n.StartsWith("muret"))
                return false;
            return n.StartsWith("mur") || n.StartsWith("cloison")
                || n.StartsWith("paroi") || n.Contains("_mur")
                || n.Contains("_cloison") || n.Contains("_paroi");
        }
    }
}
