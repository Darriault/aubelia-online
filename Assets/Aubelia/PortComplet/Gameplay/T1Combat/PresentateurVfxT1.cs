using System;
using System.Collections;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.ArtP1VfxSons;

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    /// <summary>
    /// Présentateur VFX T1 : branche le runtime de sorts (CombatRuntime) sur
    /// les strips dessinés existants (Resources/AubeliaPerso/fx). Aucun effet
    /// n'est dessiné par code (règle Dave) : ce composant ne fait que poser
    /// l'art existant aux ancres du modèle validé —
    /// effet d'arme sur le lanceur, impact centré torse du monstre,
    /// projectile parti de l'arme, nom du sort au-dessus de la tête,
    /// anneau d'incantation aux pieds, zone = ellipse plate au sol bottes
    /// visibles, dash = traînée derrière. Contraste doux partout
    /// (crème/doré adouci/rouge doux/vert doux, jamais noir dur/blanc dur).
    /// Art P1 (15 déc. 2026) : les strips Godot des classes de début
    /// sont portés (CatalogueStripsVfxAubelia, 28 strips/300 frames,
    /// couches back/front), puis les 40 sorts d'évolutions le même
    /// soir (68 slugs/852 frames au total), joués par
    /// PresentateurStripsArtP1 aux ancres validées ; la table
    /// ci-dessous ne sert plus que de filet de sécurité nommé.
    /// </summary>
    public sealed class PresentateurVfxT1 : MonoBehaviour, IPresentateurVfxSorts
    {
        static readonly Color Creme = new Color(1f, 0.96f, 0.88f);
        static readonly Color Dore = new Color(1f, 0.82f, 0.42f);
        static readonly Color RougeDoux = new Color(0.96f, 0.55f, 0.45f);
        static readonly Color VertDoux = new Color(0.62f, 0.90f, 0.55f);

        GameObject _telegraphePortee, _telegrapheReticule;

        static string StripPour(SortDef sort)
            => CatalogueStripsVfxAubelia.StripPour(sort, RepliStripPour(sort));

        static string RepliStripPour(SortDef sort)
        {
            switch (sort.slug)
            {
                case "frappe_franche": return "frappe_franche";
                case "frappe_maladroite": return "frappe_franche";
                case "petit_soin": return "petit_soin";
                case "serment_du_premier_pas": return "petit_soin";
                case "provocation_du_chemin": return "enduction_de_braise";
                case "garde_levee": return "enduction_de_braise";
                case "pas_d_arme": return "frappe_franche";
                default: return "frappe_franche";
            }
        }

        // --- Télégraphes (zone) : portée et réticule séparés, annulables ---
        public void TelegraphePortee(IAncresCombat lanceur, SortDef sort, float rayon)
        {
            AnnulerTelegraphe();
            // porteeVisee du catalogue est en px Godot (150-200),
            // pas en metres : meme conversion que T2 (16 px = 1 m),
            // sinon disque de 300 m autour du lanceur.
            float rayonM = Mathf.Clamp(rayon / 16f, 3f, 14f);
            _telegraphePortee = SpellFx.GroundRing(lanceur.Racine, "zone_disc",
                rayonM * 2f, new Color(1f, 0.85f, 0.5f, 0.35f));
        }

        public void TelegrapheReticule(Vector3 pointSol, float rayon)
        {
            // Reticule deplace en continu pendant la visee :
            // detruire l'ancien, sinon anneaux empiles au sol.
            if (_telegrapheReticule) Destroy(_telegrapheReticule);
            var holder = new GameObject("TelegrapheReticuleT1");
            holder.transform.position = pointSol;
            SpellFx.GroundRing(holder.transform, "zone_disc",
                Mathf.Max(1f, rayon * 2f), new Color(1f, 0.85f, 0.5f, 0.75f));
            _telegrapheReticule = holder;
        }

        public void AnnulerTelegraphe()
        {
            if (_telegraphePortee) Destroy(_telegraphePortee);
            if (_telegrapheReticule) Destroy(_telegrapheReticule);
            _telegraphePortee = _telegrapheReticule = null;
        }

        // --- Incantation : nom au-dessus de la tête + anneau aux pieds ---
        public void DebutIncantation(IAncresCombat lanceur, SortDef sort)
        {
            // Son reel du sort sur le lanceur (Art P1 : SortParElement/
            // Arc via DirecteurAudioT5, repli carte directe hors T5 ;
            // ombre/neutre = silence assume, impact reel a cote).
            AudioSortsArtP1.JouerLancement(sort, lanceur.Racine.position);
            var nom = TexteFlottant(lanceur.DessusTete.position, sort.nom, Dore, 0.045f, 48);
            nom.transform.SetParent(lanceur.Racine, true);
            var anneau = SpellFx.GroundRing(lanceur.Racine, "zone_disc", 1.6f,
                new Color(1f, 0.85f, 0.5f, 0.85f));
            float duree = Mathf.Max(0.45f, sort.incantation + 0.15f);
            var anim = lanceur.Racine
                .GetComponentInChildren<DirectionalSpriteAnimator>();
            if (anim) anim.DefinirIncantationDuree(sort.incantation);
            Destroy(nom, duree);
            Destroy(anneau, duree);
        }

        // --- Fin d'incantation self/zone : geste de lancer à la
        // résolution seulement (séquence P0 : nom + anneau + clip
        // d'incantation pendant sort.incantation, effet ensuite).
        // target/front : EffetArme ci-dessous ; dash : TraineeDash.
        public void FinIncantation(IAncresCombat lanceur, SortDef sort)
        {
            var anim = lanceur.Racine
                .GetComponentInChildren<DirectionalSpriteAnimator>();
            if (anim) { anim.TerminerIncantation(); anim.JouerSort(); }
        }

        // --- Effet d'arme sur le lanceur (animation d'arme du sprite) ---
        public void EffetArme(IAncresCombat lanceur, SortDef sort)
        {
            var anim = lanceur.Racine.GetComponentInChildren<DirectionalSpriteAnimator>();
            if (anim)
            {
                anim.TerminerIncantation();
                // Front = geste d'arme/bouclier ; cible/zone/self =
                // vrai geste de sort UAL, plus un coup d'epee generique.
                if (sort.placement == "front") anim.PlayAttack(null);
                else anim.JouerSort();
            }
            // Front porté (garde levée, mur, poing) : strip devant le
            // lanceur, l'impact reste centré torse de la cible.
            if (sort.placement == "front" &&
                PresentateurStripsArtP1.PeutJouer(sort))
                PresentateurStripsArtP1.EffetFront(this, lanceur, sort);
        }

        // --- Projectile : départ à l'arme, arrivée au torse ---
        public void Projectile(IAncresCombat lanceur, IAncresCombat cible, SortDef sort, Action aImpact)
            => StartCoroutine(ProjectileRoutine(lanceur, cible, sort, aImpact));

        IEnumerator ProjectileRoutine(IAncresCombat lanceur, IAncresCombat cible, SortDef sort, Action aImpact)
        {
            var go = new GameObject("ProjectileT1");
            go.transform.position = lanceur.Arme.position;
            go.transform.localScale = Vector3.one * 0.55f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("AubeliaPerso/fx/braise");
            sr.sortingOrder = 21;
            go.AddComponent<BillboardYaw>();
            if (VfxStoreAubelia.CreerProjectile(go.transform, sort) != null)
                sr.enabled = false; // prefab Store choisi, meme trajet arme->torse
            while (cible != null && cible.Vivant)
            {
                var dest = cible.Torse.position;
                go.transform.position = Vector3.MoveTowards(
                    go.transform.position, dest, 14f * Time.deltaTime);
                if (Vector3.Distance(go.transform.position, dest) < 0.14f) break;
                yield return null;
            }
            Destroy(go);
            aImpact?.Invoke();
        }

        // --- Impact centré torse du monstre ---
        public void ImpactTorse(IAncresCombat cible, SortDef sort)
        {
            if (VfxStoreAubelia.EssayerImpact(cible, sort)) return;
            if (PresentateurStripsArtP1.PeutJouer(sort))
                PresentateurStripsArtP1.ImpactTorse(this, cible, sort);
            else
                StartCoroutine(StripRoutine(StripPour(sort),
                    () => cible.Torse.position, 1.5f));
        }

        // --- Buff/soin self : bas du corps, visage dégagé ---
        public void EffetSelf(IAncresCombat lanceur, SortDef sort)
        {
            if (VfxStoreAubelia.EssayerAura(lanceur, sort)) return;
            if (PresentateurStripsArtP1.PeutJouer(sort))
                PresentateurStripsArtP1.EffetSelf(this, lanceur, sort);
            else
                StartCoroutine(StripRoutine(StripPour(sort),
                    () => lanceur.Racine.position + Vector3.up * 0.75f, 1.3f));
        }

        // --- Zone/aura : ellipse plate au sol, bottes visibles ---
        // Le disque et l'anneau sont posés à plat (y = sol + 0,03) avec un
        // tri bas : le personnage reste debout PAR-DESSUS, jambes jamais
        // enterrées. Le vrai découpage back/front de l'art Godot reste à
        // porter avec les strips 3D (limite nommée dans la doc du lot).
        public void EllipseSol(Vector3 centreSol, SortDef sort, bool couchesBackFront)
        {
            // Strip porté : vraies couches back/front de l'art Godot,
            // bottes visibles, aucun disque de remplacement.
            if (PresentateurStripsArtP1.PeutJouer(sort))
            {
                PresentateurStripsArtP1.EllipseSol(this, centreSol, sort);
                return;
            }
            var holder = new GameObject("EllipseSolT1");
            holder.transform.position = new Vector3(centreSol.x, centreSol.y, centreSol.z);
            float diametre = sort.placement == "zone" ? 5.2f : 2.6f;
            SpellFx.GroundRing(holder.transform, "zone_disc", diametre,
                new Color(1f, 0.85f, 0.55f, 0.70f));
            if (couchesBackFront)
                SpellFx.GroundRing(holder.transform, "zone_disc", diametre * 0.62f,
                    new Color(1f, 0.90f, 0.66f, 0.65f));
            Destroy(holder, Mathf.Max(0.8f, sort.pixelDuree));
        }

        // --- Dash : traînée derrière, ellipse horizontale jamais tournée ---
        public void TraineeDash(IAncresCombat lanceur, Vector3 direction, SortDef sort)
        {
            var anim = lanceur.Racine
                .GetComponentInChildren<DirectionalSpriteAnimator>();
            if (anim) { anim.TerminerIncantation(); anim.JouerEsquive(); }
            if (PresentateurStripsArtP1.PeutJouer(sort))
            {
                PresentateurStripsArtP1.TraineeDash(this, lanceur,
                                                    direction, sort);
                return;
            }
            Vector3 dir = direction; dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = lanceur.Racine.forward;
            dir.Normalize();
            var holder = new GameObject("TraineeDashT1");
            holder.transform.position = lanceur.Pieds.position - dir * 0.9f;
            SpellFx.GroundRing(holder.transform, "zone_disc", 2.2f,
                new Color(0.95f, 0.88f, 0.72f, 0.65f));
            Destroy(holder, 0.7f);
        }

        // --- Nombres : dégâts agrégés par le runtime, contraste doux ---
        public void NombreDegats(IAncresCombat cible, int montant, bool critique, bool recuParJoueur)
        {
            var pos = cible.DessusTete.position + Vector3.up * 0.25f;
            var couleur = recuParJoueur ? RougeDoux : critique ? Dore : Creme;
            var go = TexteFlottant(pos, montant + (critique ? " !" : ""), couleur,
                critique ? 0.070f : 0.055f, critique ? 76 : 60);
            go.AddComponent<FloatAndFade>();
        }

        public void NombreSoin(IAncresCombat cible, int montant)
        {
            var go = TexteFlottant(cible.DessusTete.position + Vector3.up * 0.25f,
                "+" + montant, VertDoux, 0.055f, 60);
            go.AddComponent<FloatAndFade>();
        }

        IEnumerator StripRoutine(string strip, Func<Vector3> position, float echelle)
        {
            var frames = SpellFx.Strip(strip);
            if (frames.Length == 0) yield break;
            var go = new GameObject("FxT1_" + strip);
            go.transform.localScale = Vector3.one * echelle;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 20;
            go.AddComponent<BillboardYaw>();
            foreach (var f in frames)
            {
                go.transform.position = position();
                sr.sprite = f;
                yield return new WaitForSeconds(0.07f);
            }
            Destroy(go);
        }

        static GameObject TexteFlottant(Vector3 pos, string texte, Color couleur,
            float tailleCaractere, int taillePolice)
        {
            var go = new GameObject("TexteT1");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = texte;
            tm.fontSize = taillePolice;
            tm.characterSize = tailleCaractere;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.fontStyle = FontStyle.Bold;
            tm.color = couleur;
            go.AddComponent<BillboardYaw>();
            return go;
        }
    }
}
