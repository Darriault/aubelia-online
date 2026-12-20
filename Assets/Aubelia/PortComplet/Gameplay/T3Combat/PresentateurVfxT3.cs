using System;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.ArtP1VfxSons;

namespace Aubelia.PortComplet.Gameplay.T3Combat
{
    /// <summary>
    /// Présentateur VFX des sorts T3 (Runiste/Géomancien/Tisseur/
    /// Pèlerin/Veilleur/Passeur) : délègue au PresentateurVfxT2
    /// existant (nom d'incantation au-dessus de la tête, anneau aux
    /// pieds, effet d'arme sur le lanceur, projectile parti de
    /// l'arme, impact centré torse, ellipse plate au sol back/front
    /// bottes visibles, dash traînée derrière, télégraphes portée/
    /// réticule séparés, dégâts agrégés contraste doux) et ne change
    /// que la table de strips de repli et les rayons de zone, repris
    /// de player.gd (px Godot / 16 = mètres). Aucun design par code.
    /// Art P1 (15 déc. 2026) : runiste/pèlerin de base portés avec
    /// leurs couches back/front (PresentateurStripsArtP1 via T2),
    /// puis suite évolutions le même soir : géomancien/tisseur/
    /// veilleur/passeur portés aussi (20 sorts, couches comprises),
    /// aucun repli pour un sort actif/ultime.
    /// </summary>
    public sealed class PresentateurVfxT3 : MonoBehaviour, IPresentateurVfxSorts
    {
        PresentateurVfxT2 _t2;

        void Awake()
        {
            _t2 = GetComponent<PresentateurVfxT2>();
            if (_t2 == null) _t2 = gameObject.AddComponent<PresentateurVfxT2>();
        }

        public PresentateurVfxT2 T2 => _t2;

        /// <summary>Strip porté du sort, sinon repli nommé le plus proche.</summary>
        public static string StripPour(SortDef sort)
            => CatalogueStripsVfxAubelia.StripPour(sort, RepliStripPour(sort));

        static string RepliStripPour(SortDef sort)
        {
            switch (sort.slug)
            {
                // Soins / lumière / boucliers : visage dégagé, bas du corps.
                case "lumiere_douce":
                case "benediction_du_chemin":
                case "cercle_de_repos":
                case "renvoi_des_maux":
                case "aube_partagee":
                case "rayon_d_aube":
                case "egide_solaire":
                case "croix_de_lumiere":
                case "reveil":
                case "lever_du_jour":
                case "cercle_de_garde":
                    return "petit_soin";
                // Zones au sol (ellipse back/front du présentateur).
                case "grande_inscription":
                case "piliers_de_pierre":
                case "pluie_de_rocs":
                case "faille_lente":
                case "eveil_de_la_montagne":
                case "vortex_de_rosee":
                case "double_inscription":
                case "silence_tisse":
                case "choeur_des_echos":
                case "voile_de_silence":
                    return "pluie_de_fleches_des_champs";
                // Impacts feu/ombre sur le monstre touché, jamais sur la lame.
                case "detonation_de_rune":
                case "lame_de_brume":
                case "pas_d_ombre":
                case "marque_du_passeur":
                case "traversee_des_ombres":
                    return "enduction_de_braise";
                // Éclat runique, mur, tonnerre, peau de cristal.
                default:
                    return "frappe_franche";
            }
        }

        /// <summary>Rayon de zone en mètres (player.gd, px / 16, borné lisible).</summary>
        public static float RayonZonePour(SortDef sort, int niveauSort)
        {
            int lv = Mathf.Max(1, niveauSort);
            switch (sort.slug)
            {
                case "cercle_de_garde": return 56f / 16f;
                case "mur_elementaire": return (118f + 14f * lv) / 16f / 2f;
                case "grande_inscription": return (112f + 10f * lv) / 16f;
                case "piliers_de_pierre": return 24f / 16f;
                case "pluie_de_rocs": return (100f + 9f * lv) / 16f;
                case "faille_lente": return (160f + 16f * lv) / 16f / 2f;
                case "eveil_de_la_montagne": return (128f + 10f * lv) / 16f;
                case "vortex_de_rosee": return (96f + 9f * lv) / 16f;
                case "double_inscription": return 46f / 16f;
                case "silence_tisse": return (88f + 8f * lv) / 16f;
                case "choeur_des_echos": return 110f / 16f;
                case "cercle_de_repos": return (78f + 7f * lv) / 16f;
                case "aube_partagee": return 110f / 16f;
                case "croix_de_lumiere": return (92f + 8f * lv) / 16f;
                case "lever_du_jour": return (124f + 10f * lv) / 16f;
                case "voile_de_silence": return (86f + 8f * lv) / 16f;
                default: return PresentateurVfxT2.RayonZonePour(sort);
            }
        }

        // --- Délégations T2 (contrat IPresentateurVfxSorts) ---
        public void TelegraphePortee(IAncresCombat lanceur, SortDef sort, float rayon)
            => _t2.TelegraphePortee(lanceur, sort, rayon);
        public void TelegrapheReticule(Vector3 pointSol, float rayon)
            => _t2.TelegrapheReticule(pointSol, rayon);
        public void AnnulerTelegraphe() => _t2.AnnulerTelegraphe();
        public void DebutIncantation(IAncresCombat lanceur, SortDef sort)
            => _t2.DebutIncantation(lanceur, sort);
        public void FinIncantation(IAncresCombat lanceur, SortDef sort)
            => _t2.FinIncantation(lanceur, sort);
        public void EffetArme(IAncresCombat lanceur, SortDef sort)
            => _t2.EffetArme(lanceur, sort);
        public void Projectile(IAncresCombat lanceur, IAncresCombat cible,
            SortDef sort, Action aImpact)
            => _t2.Projectile(lanceur, cible, sort, aImpact);
        public void ImpactTorse(IAncresCombat cible, SortDef sort)
            => _t2.ImpactTorse(cible, sort);
        // Buff/soin self : bas du corps, visage toujours lisible (T2).
        public void EffetSelf(IAncresCombat lanceur, SortDef sort)
            => _t2.EffetSelf(lanceur, sort);
        public void EllipseSol(Vector3 centreSol, SortDef sort, bool couchesBackFront)
        {
            if (PresentateurStripsArtP1.PeutJouer(sort))
                _t2.EllipseSol(centreSol, sort, couchesBackFront);
            else
                _t2.EllipseSolRayon(centreSol, RayonZonePour(sort, 1),
                    couchesBackFront, Mathf.Max(0.9f, sort.pixelDuree));
        }
        public void TraineeDash(IAncresCombat lanceur, Vector3 direction, SortDef sort)
            => _t2.TraineeDash(lanceur, direction, sort);
        public void NombreDegats(IAncresCombat cible, int montant, bool critique,
            bool recuParJoueur)
            => _t2.NombreDegats(cible, montant, critique, recuParJoueur);
        public void NombreSoin(IAncresCombat cible, int montant)
            => _t2.NombreSoin(cible, montant);
        public void TexteEtat(IAncresCombat cible, string texte)
            => _t2.TexteEtat(cible, texte);

        // --- Boss Mines : télégraphes/repères lisibles (2026-12-16) ---
        // Le donut T2 (AnneauDonutEnnemi) pose le sprite zone_disc
        // orné à pics teinté rouge plein : en capture e50 il écrase
        // l'arène et se lit comme un motif graphique, pas comme une
        // zone de danger. Ici, mêmes sprites existants que le
        // télégraphe ennemi T2 (particule_douce + telegraph_ring),
        // en ellipse plate au sol, rouge doux translucide, bord net,
        // centre sûr crème : bottes visibles, rien le long du corps,
        // aucun design par code (échelle/ancrage/recoloration).

        /// <summary>Anneau de rocs du boss : danger entre les deux
        /// anneaux, centre sûr crème lisible. Holder à détruire.</summary>
        public GameObject TelegrapheAnneauBoss(Vector3 centreSol,
            float rayonInterne, float rayonExterne)
        {
            var holder = new GameObject("TelegrapheAnneauBossT3");
            holder.transform.position =
                new Vector3(centreSol.x, centreSol.y + 0.035f, centreSol.z);
            var rouge = new Color(0.92f, 0.42f, 0.38f, 0.24f);
            var rougeBord = new Color(0.96f, 0.55f, 0.45f, 0.85f);
            var creme = new Color(1f, 0.96f, 0.88f, 0.14f);
            var cremeBord = new Color(1f, 0.96f, 0.88f, 0.9f);
            PoserDisqueSol(holder.transform, "particule_douce",
                rayonExterne * 2f, rouge, 0f);
            PoserDisqueSol(holder.transform, "zone_disc",
                rayonExterne * 2f, rougeBord, 0.006f);
            PoserDisqueSol(holder.transform, "particule_douce",
                rayonInterne * 2f, creme, 0.012f);
            PoserDisqueSol(holder.transform, "zone_disc",
                rayonInterne * 2f, cremeBord, 0.018f);
            return holder;
        }

        /// <summary>Repères de bordure d'arène boss : petits disques
        /// dorés doux posés à plat sur le pourtour seulement, centre
        /// entièrement dégagé pour kiter/placer les zones (RO3).
        /// Aucun remplissage, aucune fausse limite physique.</summary>
        public GameObject ReperesBordureArene(Vector3 centreSol, float rayon)
        {
            var holder = new GameObject("ReperesBordureAreneT3");
            holder.transform.position =
                new Vector3(centreSol.x, centreSol.y + 0.03f, centreSol.z);
            var dore = new Color(1f, 0.82f, 0.42f, 0.38f);
            var doreBord = new Color(1f, 0.82f, 0.42f, 0.45f);
            const int nombre = 10;
            for (int i = 0; i < nombre; i++)
            {
                float angle = i * Mathf.PI * 2f / nombre;
                var pos = new Vector3(Mathf.Cos(angle) * rayon, 0f,
                                      Mathf.Sin(angle) * rayon);
                var disque = PoserDisqueSol(holder.transform,
                    "particule_douce", 1.7f, dore, 0f);
                disque.transform.localPosition += pos;
                var anneau = PoserDisqueSol(holder.transform,
                    "zone_disc", 1.7f, doreBord, 0.006f);
                anneau.transform.localPosition += pos;
            }
            return holder;
        }

        static GameObject PoserDisqueSol(Transform parent, string sprite,
            float diametre, Color teinte, float decalageY)
        {
            var go = SpellFx.GroundRing(parent, sprite, diametre, teinte);
            var p = go.transform.localPosition;
            go.transform.localPosition =
                new Vector3(p.x, p.y + decalageY, p.z);
            return go;
        }
    }
}
