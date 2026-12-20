// Aubelia Online — Art P1 VFX (15 dec. 2026).
// Joue les strips pixel Godot portes (CatalogueStripsVfxAubelia)
// aux ancres du modele valide Dave, sans aucun design par code :
// l'art est pose, jamais dessine, deforme ni recolore ici.
// - ImpactTorse : centre sur le torse du monstre (impactSlug du
//   catalogue quand il existe, ex. frappe_maladroite -> impact_novice) ;
// - marque_de_proie / provocation_marque : au-dessus de la tete ;
// - EllipseSol / EffetSelf avec couches : back (tri -2, derriere le
//   personnage) + front (tri +2, bord sud sous les semelles),
//   personnage centre dedans, bottes entierement visibles ;
// - EffetSelf sans couches : bas du corps, visage degage ;
// - EffetFront : bouclier/mur/poing devant le lanceur, a la distance
//   pixelForward du catalogue, jamais sur la cible ;
// - TraineeDash : strip derriere le lanceur, oppose a la direction,
//   ellipse horizontale jamais tournee (billboard yaw seulement).
// Echelle et cadence viennent du catalogue (pixelEchelle/pixelDuree
// valides en GIF Godot), converties par CatalogueStripsVfxAubelia.
using System;
using System.Collections;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay;

namespace Aubelia.PortComplet.ArtP1VfxSons
{
    public static class PresentateurStripsArtP1
    {
        public static bool PeutJouer(SortDef sort) =>
            sort != null && CatalogueStripsVfxAubelia.EstPorte(sort.slug);

        /// <summary>Impact centre torse du monstre (ou marque tete).</summary>
        public static void ImpactTorse(MonoBehaviour hote,
            IAncresCombat cible, SortDef sort)
        {
            // Marque en couches (marque_du_passeur) : lanterne
            // au-dessus de la tete + ombre au sol autour de la cible,
            // centre degage, bottes visibles (art Godot valide) —
            // ellipse back/front aux pieds de la cible, jamais un
            // strip unique centre torse qui enterrerait le monstre.
            if (CatalogueStripsVfxAubelia.ACouchesBackFront(sort.slug))
            {
                EllipseSol(hote, cible.Pieds.position, sort);
                return;
            }
            float marque = CatalogueStripsVfxAubelia.HauteurMarque(sort);
            if (marque > 0f)
            {
                Vector3 pieds = cible.Pieds.position;
                hote.StartCoroutine(Jouer(sort.slug,
                    () => new Vector3(cible.Racine.position.x,
                                      pieds.y + marque,
                                      cible.Racine.position.z),
                    CatalogueStripsVfxAubelia.EchelleUnity(sort),
                    CatalogueStripsVfxAubelia.DureeFrame(sort), 20));
                return;
            }
            string strip = CatalogueStripsVfxAubelia.EstPorte(sort.impactSlug)
                ? sort.impactSlug : sort.slug;
            hote.StartCoroutine(Jouer(strip, () => cible.Torse.position,
                CatalogueStripsVfxAubelia.EchelleUnity(sort),
                CatalogueStripsVfxAubelia.DureeFrame(sort), 20));
        }

        /// <summary>Impact d'attaque de base (combo/impact par classe).</summary>
        public static void ImpactAttaqueBase(MonoBehaviour hote,
            IAncresCombat cible, string stripImpact, float echelleGodot,
            float dureeGodot)
        {
            if (!CatalogueStripsVfxAubelia.EstPorte(stripImpact)) return;
            hote.StartCoroutine(Jouer(stripImpact,
                () => cible.Torse.position,
                echelleGodot * CatalogueStripsVfxAubelia.FacteurEchelle,
                dureeGodot / 6f, 20));
        }

        /// <summary>
        /// Self : ellipse back/front aux pieds si couches portees,
        /// sinon strip au bas du corps, visage toujours lisible.
        /// </summary>
        public static void EffetSelf(MonoBehaviour hote,
            IAncresCombat lanceur, SortDef sort)
        {
            if (CatalogueStripsVfxAubelia.ACouchesBackFront(sort.slug))
            {
                EllipseSol(hote, lanceur.Pieds.position, sort);
                return;
            }
            // Oeil du rapace : oeil dore au-dessus de la tete du
            // lanceur seulement, visage degage (y_off 112 Godot),
            // jamais colle au corps.
            if (sort.slug == "oeil_du_rapace")
            {
                hote.StartCoroutine(Jouer(sort.slug,
                    () => lanceur.DessusTete.position + Vector3.up * 0.3f,
                    CatalogueStripsVfxAubelia.EchelleUnity(sort),
                    CatalogueStripsVfxAubelia.DureeFrame(sort), 19));
                return;
            }
            hote.StartCoroutine(Jouer(sort.slug,
                () => lanceur.Racine.position + Vector3.up * 0.7f,
                CatalogueStripsVfxAubelia.EchelleUnity(sort),
                CatalogueStripsVfxAubelia.DureeFrame(sort), 19));
        }

        /// <summary>
        /// Zone/aura au sol : couches back/front de l'art Godot quand
        /// elles existent (bottes visibles), sinon strip unique centre
        /// sur le point vise, jamais tourne en plan.
        /// </summary>
        public static void EllipseSol(MonoBehaviour hote,
            Vector3 centreSol, SortDef sort)
        {
            float hauteur =
                CatalogueStripsVfxAubelia.HauteurCentreEllipse(sort);
            Vector3 centre = new Vector3(centreSol.x,
                                         centreSol.y + hauteur,
                                         centreSol.z);
            float echelle = CatalogueStripsVfxAubelia.EchelleUnity(sort);
            float frame = CatalogueStripsVfxAubelia.DureeFrame(sort);
            if (CatalogueStripsVfxAubelia.ACouchesBackFront(sort.slug))
            {
                // Back derriere le personnage (tri -2 comme Godot),
                // front devant sous les semelles (tri +2).
                hote.StartCoroutine(Jouer(sort.slug + "_back",
                    () => centre, echelle, frame, -2));
                hote.StartCoroutine(Jouer(sort.slug + "_front",
                    () => centre, echelle, frame, 2));
            }
            else
            {
                hote.StartCoroutine(Jouer(sort.slug, () => centre,
                                          echelle, frame, 19));
            }
        }

        /// <summary>
        /// Front : effet d'arme/bouclier/mur devant le lanceur
        /// (pixelForward px Godot convertis), hauteur torse.
        /// </summary>
        public static void EffetFront(MonoBehaviour hote,
            IAncresCombat lanceur, SortDef sort)
        {
            float avance = Mathf.Max(0.35f, sort.pixelForward *
                CatalogueStripsVfxAubelia.MetresParPixelGodot);
            hote.StartCoroutine(Jouer(sort.slug, () =>
            {
                Vector3 dir = lanceur.Racine.forward;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
                dir.Normalize();
                return lanceur.Torse.position + dir * avance;
            }, CatalogueStripsVfxAubelia.EchelleUnity(sort),
               CatalogueStripsVfxAubelia.DureeFrame(sort), 19));
        }

        /// <summary>Dash : trainee derriere, opposee a la direction.</summary>
        public static void TraineeDash(MonoBehaviour hote,
            IAncresCombat lanceur, Vector3 direction, SortDef sort)
        {
            Vector3 dir = direction;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = lanceur.Racine.forward;
            dir.Normalize();
            float recul = Mathf.Max(0.5f, Mathf.Abs(sort.pixelForward) *
                CatalogueStripsVfxAubelia.MetresParPixelGodot);
            float hauteur = sort.pixelSplit > 0f
                ? CatalogueStripsVfxAubelia.HauteurCentreEllipse(sort)
                : 0.55f;
            Vector3 centre = lanceur.Pieds.position - dir * recul
                             + Vector3.up * hauteur;
            int tri = sort.derriere ? -2 : 19;
            if (CatalogueStripsVfxAubelia.ACouchesBackFront(sort.slug))
            {
                hote.StartCoroutine(Jouer(sort.slug + "_back",
                    () => centre,
                    CatalogueStripsVfxAubelia.EchelleUnity(sort),
                    CatalogueStripsVfxAubelia.DureeFrame(sort), -2));
                hote.StartCoroutine(Jouer(sort.slug + "_front",
                    () => centre,
                    CatalogueStripsVfxAubelia.EchelleUnity(sort),
                    CatalogueStripsVfxAubelia.DureeFrame(sort), 2));
            }
            else
            {
                hote.StartCoroutine(Jouer(sort.slug, () => centre,
                    CatalogueStripsVfxAubelia.EchelleUnity(sort),
                    CatalogueStripsVfxAubelia.DureeFrame(sort), tri));
            }
        }

        static IEnumerator Jouer(string strip, Func<Vector3> position,
            float echelle, float dureeFrame, int tri)
        {
            var frames = SpellFx.Strip(strip);
            if (frames.Length == 0) yield break;
            var go = new GameObject("FxArtP1_" + strip);
            go.transform.localScale = Vector3.one * echelle;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = tri;
            go.AddComponent<BillboardYaw>();
            foreach (var f in frames)
            {
                go.transform.position = position();
                sr.sprite = f;
                yield return new WaitForSeconds(dureeFrame);
            }
            UnityEngine.Object.Destroy(go);
        }
    }
}
