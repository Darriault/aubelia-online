using System;
using System.Collections;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.ArtP1VfxSons;

namespace Aubelia.PortComplet.Gameplay.T2Combat
{
    /// <summary>
    /// Présentateur VFX T2 : branche le runtime de sorts sur les strips
    /// dessinés existants (Resources/AubeliaPerso/fx : frappe_franche,
    /// enduction_de_braise, petit_soin, pluie_de_fleches_des_champs,
    /// braise, zone_disc, telegraph_ring). Aucun effet n'est dessiné par
    /// code (règle Dave) : ce composant pose l'art existant aux ancres du
    /// modèle validé —
    ///  - effet d'arme sur le lanceur (animation d'arme), impact centré
    ///    sur le torse du monstre, projectile parti de l'ancre arme ;
    ///  - nom du sort au-dessus de la tête + anneau d'incantation aux
    ///    pieds pendant l'incantation ;
    ///  - zone/aura : ellipse plate au sol (disques à plat, tri bas),
    ///    personnage centré dedans, bottes entièrement visibles par-dessus,
    ///    couches back (derrière, plus grand) / front (devant, plus petit),
    ///    rien qui monte le long du corps ;
    ///  - dash : traînée derrière, opposée à la direction, ellipse
    ///    horizontale jamais tournée ;
    ///  - télégraphe de zone : disque de portée + réticule séparés,
    ///    annulables (le runtime/extension décide, ici on affiche) ;
    ///  - dégâts agrégés par le runtime, contraste doux crème/doré/rouge
    ///    doux/vert doux, jamais noir dur sur blanc dur.
    /// Art P1 (15 déc. 2026) : strips Godot des classes de début
    /// portés (28 strips/300 frames, couches back/front), puis suite
    /// évolutions le même soir (garde-brume/lame/pisteur/fauconnier,
    /// 40 sorts avec géomancien/tisseur/veilleur/passeur via T3,
    /// 552 frames) joués par PresentateurStripsArtP1 ; la table
    /// StripPour ne sert plus que de filet de sécurité nommé, aucun
    /// sort actif/ultime ne l'emprunte. Le rouge doux
    /// est réservé aux télégraphes ennemis (bible Godot §2.4).
    /// </summary>
    public sealed class PresentateurVfxT2 : MonoBehaviour, IPresentateurVfxSorts
    {
        static readonly Color Creme = new Color(1f, 0.96f, 0.88f);
        static readonly Color Dore = new Color(1f, 0.82f, 0.42f);
        static readonly Color RougeDoux = new Color(0.96f, 0.55f, 0.45f);
        static readonly Color VertDoux = new Color(0.62f, 0.90f, 0.55f);
        static readonly Color TelegrapheEnnemi = new Color(0.92f, 0.42f, 0.38f, 0.55f);

        GameObject _telegraphePortee, _telegrapheReticule;

        /// <summary>Strip porté du sort, sinon repli nommé le plus proche.</summary>
        public static string StripPour(SortDef sort)
            => CatalogueStripsVfxAubelia.StripPour(sort, RepliStripPour(sort));

        static string RepliStripPour(SortDef sort)
        {
            switch (sort.slug)
            {
                // Impacts feu / braise sur le monstre (jamais sur la lame).
                case "enduction_de_braise":
                case "laceration_vive":
                case "pas_de_cendre":
                case "danse_des_braises":
                    return "enduction_de_braise";
                // Soins / lumière douce.
                case "petit_soin":
                case "bouclier_d_aube_pale":
                case "riposte_blanche":
                case "oeil_du_rapace":
                    return "petit_soin";
                // Zones de projectiles / nature au sol.
                case "pluie_de_fleches_des_champs":
                case "piege_de_ronce":
                case "collet_de_seve":
                case "spores_endormantes":
                case "appel_du_sous_bois":
                case "foret_qui_se_referme":
                case "chute_du_ciel":
                    return "pluie_de_fleches_des_champs";
                default:
                    return "frappe_franche";
            }
        }

        // --- Télégraphe joueur (zone) : portée + réticule séparés ---
        public void TelegraphePortee(IAncresCombat lanceur, SortDef sort, float rayon)
        {
            AnnulerTelegraphe();
            // porteeVisee du catalogue est en px Godot (150-200) : 16 px = 1 m.
            float rayonM = Mathf.Clamp(rayon / 16f, 3f, 14f);
            _telegraphePortee = SpellFx.GroundRing(lanceur.Racine, "zone_disc",
                rayonM * 2f, new Color(1f, 0.85f, 0.5f, 0.30f));
        }

        public void TelegrapheReticule(Vector3 pointSol, float rayon)
        {
            if (_telegrapheReticule) Destroy(_telegrapheReticule);
            _telegrapheReticule = new GameObject("TelegrapheReticuleT2");
            _telegrapheReticule.transform.position = pointSol;
            SpellFx.GroundRing(_telegrapheReticule.transform, "telegraph_ring",
                Mathf.Max(1f, rayon * 2f), new Color(1f, 0.85f, 0.5f, 0.85f));
            SpellFx.GroundRing(_telegrapheReticule.transform, "zone_disc",
                Mathf.Max(1f, rayon * 2f), new Color(1f, 0.85f, 0.5f, 0.35f));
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
            var nom = TexteFlottant(lanceur.DessusTete.position, sort.nom,
                Dore, 0.045f, 48);
            nom.transform.SetParent(lanceur.Racine, true);
            var anneau = SpellFx.GroundRing(lanceur.Racine, "telegraph_ring",
                1.7f, new Color(1f, 0.85f, 0.5f, 0.9f));
            float duree = Mathf.Max(0.5f, sort.incantation + 0.2f);
            var anim = lanceur.Racine
                .GetComponentInChildren<DirectionalSpriteAnimator>();
            if (anim) anim.DefinirIncantationDuree(sort.incantation);
            Destroy(nom, duree);
            Destroy(anneau, duree);
        }

        /// <summary>Nom d'attaque spéciale ennemie (lecture du télégraphe).</summary>
        public void NomAttaqueEnnemie(IAncresCombat lanceur, string nom, float duree)
        {
            // Deux spéciales simultanées (boss Mines) : empiler les noms
            // au lieu de les superposer au même point.
            int deja = 0;
            foreach (Transform enfant in lanceur.Racine)
                if (enfant.name == "TexteT2") deja++;
            var go = TexteFlottant(
                lanceur.DessusTete.position + Vector3.up * (0.42f * deja),
                nom, RougeDoux, 0.045f, 48);
            go.transform.SetParent(lanceur.Racine, true);
            Destroy(go, Mathf.Max(0.5f, duree));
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

        // --- Effet d'arme sur le lanceur ---
        public void EffetArme(IAncresCombat lanceur, SortDef sort)
        {
            var anim = lanceur.Racine.GetComponentInChildren<DirectionalSpriteAnimator>();
            if (anim)
            {
                anim.TerminerIncantation();
                if (sort.placement == "front") anim.PlayAttack(null);
                else anim.JouerSort();
            }
            if (sort.placement == "front" &&
                PresentateurStripsArtP1.PeutJouer(sort))
                PresentateurStripsArtP1.EffetFront(this, lanceur, sort);
        }

        // --- Projectile : départ à l'arme, arrivée au torse ---
        public void Projectile(IAncresCombat lanceur, IAncresCombat cible,
            SortDef sort, Action aImpact)
            => StartCoroutine(ProjectileRoutine(lanceur, cible, sort, aImpact));

        IEnumerator ProjectileRoutine(IAncresCombat lanceur, IAncresCombat cible,
            SortDef sort, Action aImpact)
        {
            var go = new GameObject("ProjectileT2");
            go.transform.position = lanceur.Arme.position; // jamais du ciel
            go.transform.localScale = Vector3.one * 0.55f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("AubeliaPerso/fx/braise");
            sr.sortingOrder = 21;
            go.AddComponent<BillboardYaw>();
            if (VfxStoreAubelia.CreerProjectile(go.transform, sort) != null)
                sr.enabled = false; // prefab Store choisi, meme trajet arme->torse
            float garde = 0f;
            while (cible != null && cible.Vivant && garde < 3f)
            {
                garde += Time.deltaTime;
                var dest = cible.Torse.position; // centre du torse
                go.transform.position = Vector3.MoveTowards(
                    go.transform.position, dest, 16f * Time.deltaTime);
                if (Vector3.Distance(go.transform.position, dest) < 0.16f) break;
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

        /// <summary>Impact torse hors catalogue (accordage, brûlure, boss).</summary>
        public void ImpactTorseStrip(IAncresCombat cible, string strip)
            => StartCoroutine(StripRoutine(strip, () => cible.Torse.position, 1.4f));

        // --- Buff/soin self : bas du corps, visage dégagé ---
        public void EffetSelf(IAncresCombat lanceur, SortDef sort)
        {
            if (VfxStoreAubelia.EssayerAura(lanceur, sort)) return;
            if (PresentateurStripsArtP1.PeutJouer(sort))
                PresentateurStripsArtP1.EffetSelf(this, lanceur, sort);
            else
                StartCoroutine(StripRoutine(StripPour(sort),
                    () => lanceur.Racine.position + Vector3.up * 0.7f, 1.3f));
        }

        // --- Zone/aura : ellipse plate au sol, bottes visibles ---
        public void EllipseSol(Vector3 centreSol, SortDef sort, bool couchesBackFront)
        {
            if (PresentateurStripsArtP1.PeutJouer(sort))
            {
                PresentateurStripsArtP1.EllipseSol(this, centreSol, sort);
                return;
            }
            float rayon = RayonZonePour(sort);
            EllipseSolRayon(centreSol, rayon, couchesBackFront,
                Mathf.Max(0.9f, sort.pixelDuree));
        }

        /// <summary>Rayon de zone en mètres (px Godot / 16, borné lisible).</summary>
        public static float RayonZonePour(SortDef sort)
        {
            switch (sort.slug)
            {
                case "mur_de_brume": return 4.4f;          // 62+7 px Godot
                case "forteresse_blanche": return 7.6f;    // 112+10
                case "danse_des_braises": return 8.8f;     // burst 132+8
                case "piege_de_ronce": return 2.5f;        // 40
                case "pluie_de_fleches_des_champs": return 6.5f; // 96+8
                case "collet_de_seve": return 4.0f;        // 58+6
                case "spores_endormantes": return 4.9f;    // 72+7
                case "appel_du_sous_bois": return 3.4f;    // ligne 44 de large
                case "foret_qui_se_referme": return 8.0f;  // 118+10
                case "chute_du_ciel": return 7.6f;         // 112+10
                default: return sort.placement == "zone" ? 4f : 2.2f;
            }
        }

        public GameObject EllipseSolRayon(Vector3 centreSol, float rayon,
            bool couchesBackFront, float duree, Color? teinte = null)
        {
            var holder = new GameObject("EllipseSolT2");
            holder.transform.position =
                new Vector3(centreSol.x, centreSol.y + 0.03f, centreSol.z);
            Color c = teinte ?? new Color(1f, 0.85f, 0.55f, 0.65f);
            // Couche back : ellipse pleine à plat, tri bas — le personnage
            // reste debout PAR-DESSUS, bottes entièrement visibles.
            SpellFx.GroundRing(holder.transform, "zone_disc", rayon * 2f, c);
            if (couchesBackFront)
            {
                // Couche front : anneau plus petit et plus clair, toujours
                // au niveau du sol/des pieds, rien le long du corps.
                var front = SpellFx.GroundRing(holder.transform, "telegraph_ring",
                    rayon * 1.55f, new Color(c.r, c.g, c.b, 0.8f));
                front.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            }
            if (duree > 0f) Destroy(holder, duree);
            return holder;
        }

        /// <summary>
        /// Télégraphe ennemi au sol (rouge doux réservé) : ellipse plate
        /// horizontale, remplissage qui grandit avec le wind-up.
        /// Retourne le holder à détruire à la fin du télégraphe.
        /// </summary>
        public GameObject TelegrapheEnnemiSol(Vector3 centreSol, float rayon)
        {
            var holder = new GameObject("TelegrapheEnnemiT2");
            holder.transform.position =
                new Vector3(centreSol.x, centreSol.y + 0.035f, centreSol.z);
            // Remplissage doux (zone_disc est un anneau orne sans fond) :
            // la zone dangereuse se lit d'un coup d'oeil, bord net par-dessus.
            SpellFx.GroundRing(holder.transform, "particule_douce", rayon * 2f,
                new Color(0.92f, 0.42f, 0.38f, 0.38f));
            SpellFx.GroundRing(holder.transform, "zone_disc", rayon * 2f,
                new Color(0.96f, 0.55f, 0.45f, 0.9f));
            return holder;
        }

        /// <summary>Donut du Veilleur : anneau dangereux, centre sûr lisible.</summary>
        public GameObject AnneauDonutEnnemi(Vector3 centreSol, float rayonInterne,
            float rayonExterne)
        {
            var holder = new GameObject("AnneauBrumeVeilleurT2");
            holder.transform.position =
                new Vector3(centreSol.x, centreSol.y + 0.035f, centreSol.z);
            // Même rendu doux que les boss Mines : remplissage translucide
            // + bord lisible, plus l'anneau à pics zone_disc.
            SpellFx.GroundRing(holder.transform, "particule_douce",
                rayonExterne * 2f,
                new Color(TelegrapheEnnemi.r, TelegrapheEnnemi.g,
                    TelegrapheEnnemi.b, 0.24f));
            SpellFx.GroundRing(holder.transform, "zone_disc",
                rayonExterne * 2f,
                new Color(TelegrapheEnnemi.r, TelegrapheEnnemi.g,
                    TelegrapheEnnemi.b, 0.85f));
            // Centre sûr : disque crème translucide par-dessus, plus petit.
            var centre = SpellFx.GroundRing(holder.transform, "particule_douce",
                rayonInterne * 2f, new Color(1f, 0.96f, 0.88f, 0.45f));
            centre.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            SpellFx.GroundRing(holder.transform, "zone_disc",
                rayonInterne * 2f, new Color(1f, 0.96f, 0.88f, 0.9f));
            return holder;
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
            var holder = new GameObject("TraineeDashT2");
            holder.transform.position = lanceur.Pieds.position - dir * 0.95f;
            SpellFx.GroundRing(holder.transform, "zone_disc", 2.3f,
                new Color(0.95f, 0.88f, 0.72f, 0.65f));
            Destroy(holder, 0.7f);
        }

        // --- Nombres : agrégés par le runtime, contraste doux ---
        public void NombreDegats(IAncresCombat cible, int montant, bool critique,
            bool recuParJoueur)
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

        /// <summary>Texte d'état doux (Faiblesse !, Marqué, Endormi…), throttlé par l'appelant.</summary>
        public void TexteEtat(IAncresCombat cible, string texte)
        {
            var go = TexteFlottant(
                cible.DessusTete.position + Vector3.up * 0.55f, texte,
                Dore, 0.045f, 48);
            go.AddComponent<FloatAndFade>();
        }

        IEnumerator StripRoutine(string strip, Func<Vector3> position, float echelle)
        {
            var frames = SpellFx.Strip(strip);
            if (frames.Length == 0) yield break;
            var go = new GameObject("FxT2_" + strip);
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
            var go = new GameObject("TexteT2");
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
