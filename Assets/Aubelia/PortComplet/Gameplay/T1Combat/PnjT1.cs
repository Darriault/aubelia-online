using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Personnage;
using Aubelia.Personnage3D.Sculpte;

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    /// <summary>
    /// PNJ ville T1 : identité stable (id du registre), nom en fondu selon
    /// la distance, bulle de dialogue (hook pour le lot Quêtes), marqueur
    /// de quête (! / ?) piloté de l'extérieur, interaction touche E à
    /// portée -> EvenementsCombatT1.InteractionPnjDemandee. Le PNJ se
    /// tourne vers le joueur proche (sprite directionnel, repli assumé).
    /// Aucun dialogue n'est écrit ici : le lot Quêtes fournit les textes
    /// (règle Dave : 2 lignes à l'ouverture, 1 ligne à la fin, 110 car.).
    /// </summary>
    [RequireComponent(typeof(DirectionalSpriteAnimator))]
    public sealed class PnjT1 : MonoBehaviour
    {
        public string Id { get; private set; }
        public string NomAffiche { get; private set; }
        public string Role { get; private set; }
        public string AncrageMonde { get; private set; }
        public float PorteeInteraction = 2.6f;

        static readonly Dictionary<string, PnjT1> _parId = new Dictionary<string, PnjT1>();
        public static PnjT1 ParId(string id)
            => id != null && _parId.TryGetValue(id, out var p) ? p : null;
        public static IEnumerable<PnjT1> Tous => _parId.Values;

        DirectionalSpriteAnimator _anim;
        JoueurT1 _joueur;
        TextMesh _nom, _role, _nomOmbre, _roleOmbre, _marqueur,
            _pointQuete, _pointQueteOmbre, _bulleTexte, _prompt;
        MeshRenderer _fondNom, _contourNom, _fondBulle;
        MeshRenderer _marqueurPeint, _fondPrompt, _contourPrompt;
        Material _matFondNom, _matContourNom, _matFondBulle; // PERF 2026-12-16 : refs cachées, pas de .material/frame
        Material _matMarqueur, _matFondPrompt, _matContourPrompt;
        GameObject _holder, _bulle;
        EtatMarqueurQuete _etatMarqueur = EtatMarqueurQuete.Aucun;
        // Contributions par tranche (2026-12-20) : les ponts
        // T1/T2/T3/T4 parcourent tous les PNJ de la scène. Sans
        // arbitrage, le dernier pont à rafraîchir posait « Aucun »
        // par-dessus le marqueur d'une autre tranche (capture
        // Dave : Bram sans repère pendant « Parler à Bram »).
        // Chaque source met à jour SA contribution seulement ;
        // l'état affiché est la plus prioritaire.
        readonly Dictionary<string, EtatMarqueurQuete>
            _contributionsMarqueur =
                new Dictionary<string, EtatMarqueurQuete>();
        float _finBulle, _debutBulle, _phaseMarqueur;
        bool _initialise;
        // Lisibilité noms (2026-12-16) : échelle écran contenue,
        // occlusion murs/cloisons lissée (test raycast throttlé,
        // décalé par instance pour ne pas tester tous les PNJ la
        // même frame).
        float _echelle = 1f, _alphaOcclusion = 1f, _cibleOcclusion = 1f;
        float _prochainTestOcclusion;
        float _largeurPlaqueNom = 1.2f;
        Vector3 _directionPoste = Vector3.back; // yaw du poste

        static readonly Color Creme = new Color(1f, 0.96f, 0.88f);
        static readonly Color Dore = new Color(1f, 0.82f, 0.42f);

        public void Initialiser(DefinitionPnjT1 definition, JoueurT1 joueur)
        {
            Id = definition.Id;
            NomAffiche = definition.NomAffiche;
            Role = definition.Role;
            AncrageMonde = definition.AncrageMonde;
            _joueur = joueur;
            _anim = GetComponent<DirectionalSpriteAnimator>();
            // V11 : direction du poste = facing posé par
            // l'appelant avant Initialiser (ancrage Monde T4 ;
            // défaut Face ailleurs — la rotation du transform
            // vaut identité chez la plupart des appelants).
            _directionPoste = _anim.Facing switch
            {
                Facing.Dos => Vector3.forward,
                Facing.ProfilEst => Vector3.right,
                Facing.ProfilOuest => Vector3.left,
                _ => Vector3.back,
            };
            // Art P0 : corps sprite directionnel (ancre aubergiste) pour
            // les donneurs T1/T2 ; DossierSprite vide = défaut nommé
            // (stèle-objet, ombre), nom/bulle/interaction fonctionnent.
            if (!string.IsNullOrEmpty(definition.DossierSprite))
                _anim.Init(definition.DossierSprite, definition.Hauteur);
            _anim.DecalageVerticalSprite =
                definition.DecalagePiedsSprite;
            // Corps physique statique : on ne traverse plus les PNJ.
            // Capsule aux proportions adultes, aucun Rigidbody.
            if (GetComponent<CapsuleCollider>() == null)
            {
                var capsule = gameObject.AddComponent<CapsuleCollider>();
                capsule.radius = 0.32f;
                capsule.height = Mathf.Max(1.2f, definition.Hauteur);
                capsule.center = new Vector3(
                    0f, capsule.height * 0.5f, 0f);
            }
            ConstruireSurTete(definition.Hauteur);
            // Bascule sculptee progressive (volet B 2026-12-16) :
            // aubergiste sculpte des que son prefab est prepare, autres
            // PNJ ville/des tranches suivantes des qu'un prefab
            // Resources/AubeliaSculpte/Pnj_<id> existe ; repli sprite
            // automatique sinon. Nom/bulle/marqueur/interaction et
            // ombre de contact inchanges (seul l'enfant Sprite est
            // masque quand le modele 3D est affiche).
            gameObject.AddComponent<PresentationSculptee>()
                .Configurer(definition.Id, definition.Hauteur,
                            OrientationSculptee.SuivreFacingSprite,
                            definition.DossierSprite,
                            definition.AncrageMonde);
            _parId[Id] = this;
            _initialise = true;
        }

        void ConstruireSurTete(float hauteur)
        {
            var holder = new GameObject("SurTetePnjT1");
            _holder = holder;
            _prochainTestOcclusion =
                Time.time + (GetInstanceID() & 7) * 0.015f;
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = new Vector3(0f, hauteur + 0.34f, 0f);
            holder.AddComponent<BillboardYaw>();

            // Lisibilité (T4 2026-12-16 puis tranche noms/minimap
            // intérieurs 2026-12-16) : fond charbon chaud translucide
            // + contour brun fin derrière le nom crème doux
            // (contraste doux, jamais noir dur sur blanc dur, lisible
            // sur pavés clairs comme sur terre sombre), texte 56/0,05
            // mais échelle écran contenue de près et occlusion
            // murs/cloisons dans Update (VisibiliteNomMonde) : le nom
            // ne traverse plus les cloisons de taverne/auberge et ne
            // remplit plus l'écran quand le PNJ est près caméra.
            // Fondus : nom plein 11 m -> invisible 18 m, marqueur
            // quête plein 18 m -> 28 m (repérage donneur en place,
            // sans noms fantômes à travers les pièces).
            // Nom façon WoW (Dave, 2026-12-19) : texte discret
            // avec ombre douce, SANS gros cadre/plaque derrière.
            bool aRole = !string.IsNullOrWhiteSpace(Role);
            float largeurBrute =
                Mathf.Max(NomAffiche != null ? NomAffiche.Length : 0,
                          aRole ? Role.Length * 0.72f : 0f) * 0.13f
                + 0.32f;
            float facteurNom = Mathf.Min(1f, 3.4f / largeurBrute);
            float largeurNom = Mathf.Clamp(largeurBrute, 1.0f, 3.4f);
            _largeurPlaqueNom = largeurNom + 0.08f;
            _fondNom = null; _contourNom = null;
            _matFondNom = null; _matContourNom = null;

            // Marqueur peint !/? (audit A 2026-12-17, asset image
            // genere dans la gamme or/brun du kit Godot, jamais du
            // texte brut quand l'asset est present) : quad texture
            // au-dessus du nom, teinte par etat (or = pret/histoire,
            // bleu doux = secondaire, creme pale = en cours,
            // gris-brun = niveau insuffisant), balancement doux.
            // Repli TextMesh si la texture manque.
            _phaseMarqueur = (GetInstanceID() & 63) * 0.1f;
            var mq = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(mq.GetComponent<Collider>());
            mq.name = "MarqueurPeintPnjT1";
            mq.transform.SetParent(holder.transform, false);
            mq.transform.localPosition = new Vector3(0f, 0.86f, 0f);
            mq.transform.localScale = new Vector3(0.27f, 0.72f, 1f);
            _marqueurPeint = mq.GetComponent<MeshRenderer>();
            _matMarqueur = new Material(Shader.Find("Sprites/Default"));
            _marqueurPeint.material = _matMarqueur;
            _marqueurPeint.sortingOrder = 13;
            mq.SetActive(false);
            _marqueur = Texte(holder.transform, new Vector3(0f, 0.72f, 0f), "", Dore, 0.082f, 80);
            // Point de quête ◆ comme les objets (Dave,
            // 2026-12-20 : « afficher les personnages de quête
            // comme les items avec des points sur la tête ») :
            // repère immédiat au-dessus du nom, !/? juste
            // au-dessus pour l'état. Ombre brune décalée pour
            // rester lisible sur sol clair comme sur pierre.
            _pointQueteOmbre = Texte(holder.transform,
                new Vector3(0.018f, 0.428f, 0.012f), "◆",
                new Color(0.16f, 0.11f, 0.07f, 0.85f), 0.052f, 72);
            _pointQueteOmbre.GetComponent<MeshRenderer>()
                .sortingOrder = 12;
            _pointQuete = Texte(holder.transform,
                new Vector3(0f, 0.45f, 0f), "◆", Dore, 0.052f, 72);
            _pointQuete.GetComponent<MeshRenderer>()
                .sortingOrder = 13;
            _pointQuete.gameObject.SetActive(false);
            _pointQueteOmbre.gameObject.SetActive(false);
            var ombreNom = new Color(0.16f, 0.11f, 0.07f, 0.85f);
            _nomOmbre = Texte(holder.transform,
                new Vector3(0.02f, (aRole ? 0.08f : 0f) - 0.02f, 0.012f),
                NomAffiche, ombreNom, 0.044f * facteurNom, 56);
            _nomOmbre.GetComponent<MeshRenderer>().sortingOrder = 11;
            _nom = Texte(holder.transform,
                new Vector3(0f, aRole ? 0.08f : 0f, 0f), NomAffiche, Creme,
                0.044f * facteurNom, 56);
            // Sous-titre role (WoW/ESO : fonction lisible de pres,
            // fondu plus court que le nom pour ne pas charger la place).
            _roleOmbre = Texte(holder.transform,
                new Vector3(0.016f, -0.30f, 0.012f),
                aRole ? Role : "", ombreNom,
                0.030f * facteurNom, 40);
            _roleOmbre.GetComponent<MeshRenderer>().sortingOrder = 11;
            _roleOmbre.gameObject.SetActive(false);
            _role = Texte(holder.transform, new Vector3(0f, -0.28f, 0f),
                aRole ? Role : "", new Color(0.86f, 0.78f, 0.62f),
                0.030f * facteurNom, 40);
            _role.gameObject.SetActive(false);

            // Prompt d'interaction (Godot get_prompt « Parler a X ») :
            // seulement a portee E et pour le PNJ le plus proche,
            // sous le nom, meme fond/contour que le libelle.
            string textePrompt = "Parler à " + NomAffiche + "  [E]";
            float largeurPromptBrute =
                textePrompt.Length * 0.085f + 0.3f;
            float facteurPrompt =
                Mathf.Min(1f, 3.6f / largeurPromptBrute);
            float largeurPrompt = Mathf.Clamp(
                largeurPromptBrute, 1.2f, 3.6f);
            _contourPrompt = QuadSurTete(holder.transform, "ContourPromptPnjT1",
                new Vector3(0f, aRole ? -0.78f : -0.52f, 0.035f),
                new Vector3(largeurPrompt + 0.06f, 0.40f, 1f),
                new Color(0.45f, 0.33f, 0.18f, 0.55f), 10, out _matContourPrompt);
            _fondPrompt = QuadSurTete(holder.transform, "FondPromptPnjT1",
                new Vector3(0f, aRole ? -0.78f : -0.52f, 0.02f),
                new Vector3(largeurPrompt, 0.34f, 1f),
                new Color(0.16f, 0.12f, 0.09f, 0.82f), 11, out _matFondPrompt);
            _prompt = Texte(holder.transform,
                new Vector3(0f, aRole ? -0.78f : -0.52f, 0f),
                textePrompt, Dore, 0.038f * facteurPrompt, 44);
            _prompt.gameObject.SetActive(false);
            _fondPrompt.gameObject.SetActive(false);
            _contourPrompt.gameObject.SetActive(false);

            // Bulle : fond charbon chaud translucide + texte crème doux.
            _bulle = new GameObject("BulleDialogueT1");
            _bulle.transform.SetParent(holder.transform, false);
            _bulle.transform.localPosition = new Vector3(0f, 1.52f, 0f); // au-dessus du marqueur peint
            var fond = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(fond.GetComponent<Collider>());
            fond.transform.SetParent(_bulle.transform, false);
            fond.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            fond.transform.localScale = new Vector3(2.6f, 0.62f, 1f);
            var mat = new Material(Shader.Find("Sprites/Default"))
            { color = new Color(0.16f, 0.12f, 0.09f, 0.86f) };
            _fondBulle = fond.GetComponent<MeshRenderer>();
            _matFondBulle = mat;
            _fondBulle.material = mat;
            _fondBulle.sortingOrder = 11;
            _bulleTexte = Texte(_bulle.transform, Vector3.zero, "", Creme, 0.034f, 40);
            _bulle.SetActive(false);
            // Marqueur defini avant la construction (rare) : reapplique.
            if (_etatMarqueur != EtatMarqueurQuete.Aucun)
                DefinirMarqueur(_etatMarqueur);
        }

        static TextMesh Texte(Transform parent, Vector3 local, string texte,
            Color couleur, float tailleCaractere, int taillePolice)
        {
            var go = new GameObject("TextePnjT1");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var tm = go.AddComponent<TextMesh>();
            tm.text = texte;
            tm.fontSize = taillePolice;
            tm.characterSize = tailleCaractere;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = couleur;
            // Nom/marqueur/bulle après sprite (10) et sols transparents.
            go.GetComponent<MeshRenderer>().sortingOrder = 12;
            return tm;
        }

        static MeshRenderer QuadSurTete(Transform parent, string nom,
            Vector3 local, Vector3 echelle, Color couleur, int ordre,
            out Material mat)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.name = nom;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = local;
            quad.transform.localScale = echelle;
            mat = new Material(Shader.Find("Sprites/Default"))
            { color = couleur };
            var rendu = quad.GetComponent<MeshRenderer>();
            rendu.material = mat;
            rendu.sortingOrder = ordre;
            return rendu;
        }

        /// <summary>Hook lot Quêtes : afficher une réplique courte
        /// au-dessus du PNJ. Enveloppee a ~36 caracteres/ligne, 2
        /// lignes max (jamais un mur au-dessus de la tete), duree
        /// selon la longueur si non imposee, fondu entree/sortie.</summary>
        public void AfficherBulle(string texte, float duree = 0f)
        {
            if (!_initialise || string.IsNullOrWhiteSpace(texte)) return;
            string enveloppe = Envelopper(texte.Trim(), 36, 2);
            _bulleTexte.text = enveloppe;
            int lignes = 1;
            int plusLongue = 0;
            foreach (var l in enveloppe.Split('\n'))
            { plusLongue = Mathf.Max(plusLongue, l.Length); }
            lignes = enveloppe.Split('\n').Length;
            if (_fondBulle != null)
            {
                float largeur = Mathf.Clamp(
                    plusLongue * 0.055f + 0.5f, 1.6f, 3.4f);
                _fondBulle.transform.localScale =
                    new Vector3(largeur, lignes > 1 ? 0.92f : 0.62f, 1f);
            }
            _bulle.SetActive(true);
            _debutBulle = Time.time;
            _finBulle = Time.time + (duree > 0f ? duree
                : Mathf.Clamp(2.2f + texte.Length * 0.045f, 3f, 6.5f));
        }

        static string Envelopper(string texte, int maxParLigne, int maxLignes)
        {
            var lignes = new List<string>();
            string courante = "";
            foreach (var mot in texte.Split(' '))
            {
                if (courante.Length > 0
                    && courante.Length + 1 + mot.Length > maxParLigne)
                {
                    lignes.Add(courante);
                    courante = mot;
                    if (lignes.Count == maxLignes) break;
                }
                else courante = courante.Length == 0 ? mot
                    : courante + " " + mot;
            }
            if (lignes.Count < maxLignes && courante.Length > 0)
                lignes.Add(courante);
            return string.Join("\n", lignes);
        }

        public void MasquerBulle() { if (_bulle) _bulle.SetActive(false); }

        /// <summary>Hook lot Quêtes (compat) : "!" / "?" / "".
        /// "?" seul = en cours (creme pale) ; preferer l'etat type.</summary>
        public void DefinirMarqueur(string marqueur)
            => DefinirMarqueur(marqueur == "!"
                ? EtatMarqueurQuete.DisponibleHistoire
                : marqueur == "?" ? EtatMarqueurQuete.EnCours
                : EtatMarqueurQuete.Aucun);

        /// <summary>Marqueur type, semantique Godot/WoW (voir
        /// EtatMarqueurQuete) : asset peint teinte par etat, repli
        /// texte colore si la texture est absente. Appel direct
        /// (QA) = contribution « direct ».</summary>
        public void DefinirMarqueur(EtatMarqueurQuete etat)
            => DefinirMarqueur(etat, "direct");

        /// <summary>Contribution d'une tranche au marqueur.
        /// Priorité WoW : ? doré prête &gt; ! nouvelle &gt;
        /// ? gris en cours &gt; ! niveau insuffisant &gt; aucun.
        /// Une tranche qui n'a rien pour ce PNJ retire seulement
        /// sa propre contribution.</summary>
        public void DefinirMarqueur(EtatMarqueurQuete etat,
                                    string source)
        {
            _contributionsMarqueur[
                string.IsNullOrEmpty(source) ? "direct" : source]
                = etat;
            etat = EtatMarqueurQuete.Aucun;
            foreach (var contribution
                     in _contributionsMarqueur.Values)
                if (PrioriteMarqueur(contribution)
                    > PrioriteMarqueur(etat))
                    etat = contribution;
            _etatMarqueur = etat;
            if (_marqueur == null) return;
            string symbole = VisibiliteNomMonde.SymboleMarqueur(etat);
            var tex = symbole.Length == 0 ? null
                : Resources.Load<Texture2D>("AubeliaUiPeint/"
                    + (symbole == "!" ? "marqueur_exclamation"
                                      : "marqueur_interrogation"));
            if (tex != null && _marqueurPeint != null)
            {
                _matMarqueur.mainTexture = tex;
                // Aspect reel des assets (120x320 / 226x320).
                float aspect = symbole == "!" ? 0.375f : 0.706f;
                _marqueurPeint.transform.localScale =
                    new Vector3(0.72f * aspect, 0.72f, 1f);
                _marqueurPeint.gameObject.SetActive(true);
                _marqueur.text = "";
            }
            else
            {
                if (_marqueurPeint != null)
                    _marqueurPeint.gameObject.SetActive(false);
                _marqueur.text = symbole;
            }
        }

        static int PrioriteMarqueur(EtatMarqueurQuete etat)
            => etat switch
            {
                EtatMarqueurQuete.PretARendre => 50,
                EtatMarqueurQuete.DisponibleHistoire => 40,
                EtatMarqueurQuete.DisponibleSecondaire => 35,
                EtatMarqueurQuete.EnCours => 30,
                EtatMarqueurQuete.NiveauInsuffisant => 20,
                _ => 0,
            };

        // Couleur du point ◆ : doré = à prendre / à rendre,
        // crème-gris clair = en cours (lisible, pas le gris
        // éteint qui disparaissait sur la pierre), brun-gris =
        // niveau insuffisant.
        static Color CouleurPointQuete(EtatMarqueurQuete etat)
            => etat switch
            {
                EtatMarqueurQuete.EnCours =>
                    new Color(0.84f, 0.82f, 0.78f),
                EtatMarqueurQuete.NiveauInsuffisant =>
                    new Color(0.66f, 0.60f, 0.52f),
                EtatMarqueurQuete.DisponibleSecondaire =>
                    new Color(0.62f, 0.76f, 0.94f),
                _ => Dore,
            };

        // Teinte de l'asset or par etat (multiplication) : bleu et
        // gris demandent un coup de pouce >1 sur le canal dominant,
        // sinon l'or teinte vire au brun sale.
        static Color TeinteMarqueurPeint(EtatMarqueurQuete etat)
            => etat switch
            {
                EtatMarqueurQuete.DisponibleSecondaire =>
                    new Color(0.45f, 0.72f, 1.45f),
                // ? gris = en cours pas prête (Dave, WoW).
                EtatMarqueurQuete.EnCours =>
                    new Color(0.84f, 0.83f, 0.80f),
                EtatMarqueurQuete.NiveauInsuffisant =>
                    new Color(0.52f, 0.50f, 0.47f),
                _ => Color.white,
            };

        void Update()
        {
            if (!_initialise || _joueur == null) return;
            if (_bulle.activeSelf && Time.time >= _finBulle) MasquerBulle();
            Vector3 versJoueur = _joueur.transform.position - transform.position;
            versJoueur.y = 0f;
            float dist = versJoueur.magnitude;

            // Échelle écran contenue + occlusion murs/cloisons
            // (VisibiliteNomMonde) : test raycast throttlé 0,12 s,
            // alpha lissée pour éviter le clignotement aux ouvertures.
            var cam = Camera.main;
            bool plaqueDansEcran = cam == null || VisibiliteNomMonde
                .LibelleEntierDansEcran(cam, _holder.transform,
                    _largeurPlaqueNom * _echelle,
                    1.8f * _echelle, 0.018f, 0.035f);
            if (cam != null)
            {
                float distCam = Vector3.Distance(
                    cam.transform.position, _holder.transform.position);
                float cibleEchelle =
                    VisibiliteNomMonde.FacteurEchelle(distCam);
                _echelle = Mathf.Lerp(_echelle, cibleEchelle,
                                      Time.deltaTime * 8f);
                _holder.transform.localScale =
                    Vector3.one * _echelle;
                if (Time.time >= _prochainTestOcclusion)
                {
                    _prochainTestOcclusion = Time.time + 0.12f;
                    _cibleOcclusion = VisibiliteNomMonde.Occluse(
                        cam.transform.position,
                        _holder.transform.position) ? 0f : 1f;
                }
            }
            _alphaOcclusion = Mathf.MoveTowards(
                _alphaOcclusion, _cibleOcclusion, Time.deltaTime * 6f);

            // Nom : plein jusqu'à 11 m joueur, fondu 11->18 m, fois
            // occlusion (fond + contour suivent la même alpha).
            float alphaNom = VisibiliteNomMonde.AlphaDistance(dist, 11f, 18f)
                             * _alphaOcclusion
                             * (plaqueDansEcran ? 1f : 0f);
            var c = Creme;
            c.a = alphaNom;
            _nom.color = c;
            if (_nom.gameObject.activeSelf != (alphaNom > 0.02f)) _nom.gameObject.SetActive(alphaNom > 0.02f); // PERF 2026-12-16
            if (_nomOmbre != null)
            {
                var oc = _nomOmbre.color;
                oc.a = 0.85f * alphaNom;
                _nomOmbre.color = oc;
                if (_nomOmbre.gameObject.activeSelf != (alphaNom > 0.02f))
                    _nomOmbre.gameObject.SetActive(alphaNom > 0.02f);
            }
            if (_fondNom != null)
            {
                var f = _matFondNom.color;
                f.a = 0.78f * alphaNom;
                _matFondNom.color = f;
                if (_fondNom.gameObject.activeSelf != (alphaNom > 0.02f)) _fondNom.gameObject.SetActive(alphaNom > 0.02f); // PERF 2026-12-16
            }
            if (_contourNom != null)
            {
                var f = _matContourNom.color;
                f.a = 0.55f * alphaNom;
                _matContourNom.color = f;
                if (_contourNom.gameObject.activeSelf != (alphaNom > 0.02f)) _contourNom.gameObject.SetActive(alphaNom > 0.02f); // PERF 2026-12-16
            }
            // Role : plein jusqu'a 6 m, fondu 6->10 m (plus court
            // que le nom), meme occlusion.
            if (_role != null && _role.text.Length > 0)
            {
                float aRole = VisibiliteNomMonde.AlphaDistance(dist, 6f, 10f)
                              * _alphaOcclusion
                              * (plaqueDansEcran ? 1f : 0f);
                var rc = new Color(0.86f, 0.78f, 0.62f, aRole);
                _role.color = rc;
                if (_role.gameObject.activeSelf != (aRole > 0.02f))
                    _role.gameObject.SetActive(aRole > 0.02f);
                if (_roleOmbre != null)
                {
                    var oc = _roleOmbre.color;
                    oc.a = 0.85f * aRole;
                    _roleOmbre.color = oc;
                    if (_roleOmbre.gameObject.activeSelf != (aRole > 0.02f))
                        _roleOmbre.gameObject.SetActive(aRole > 0.02f);
                }
            }
            // Marqueur quete peint (repli texte) : plein 18 m, fondu
            // 18->28 m, occlus comme le nom (pas de « ! » a travers
            // une cloison), balancement doux au-dessus du nom —
            // jamais colle au corps, phase decalee par PNJ.
            float alphaMarqueur =
                VisibiliteNomMonde.AlphaDistance(dist, 18f, 28f)
                * _alphaOcclusion
                * (plaqueDansEcran ? 1f : 0f);
            float bob = Mathf.Sin(Time.time * 2.2f + _phaseMarqueur)
                        * 0.045f;
            if (_marqueurPeint != null
                && _marqueurPeint.gameObject.activeSelf)
            {
                var t = TeinteMarqueurPeint(_etatMarqueur);
                t.a = alphaMarqueur;
                _matMarqueur.color = t;
                var pos = _marqueurPeint.transform.localPosition;
                pos.y = 0.86f + bob;
                _marqueurPeint.transform.localPosition = pos;
                _marqueurPeint.enabled = alphaMarqueur > 0.02f;
            }
            var m = VisibiliteNomMonde.CouleurMarqueur(_etatMarqueur);
            m.a = alphaMarqueur;
            _marqueur.color = m;
            _marqueur.gameObject.SetActive(
                _marqueur.text.Length > 0 && m.a > 0.02f);
            var posTexte = _marqueur.transform.localPosition;
            posTexte.y = 0.72f + bob;
            _marqueur.transform.localPosition = posTexte;
            // Point ◆ : même portée de repérage que les objets
            // de quête (plein 20 m, fondu 20->38 m), pulsation
            // douce, jamais à travers un mur. C'est lui qui dit
            // « personnage de quête » de loin ; !/? dit l'état.
            if (_pointQuete != null)
            {
                float alphaPoint =
                    _etatMarqueur == EtatMarqueurQuete.Aucun ? 0f
                    : VisibiliteNomMonde.AlphaDistance(
                          dist, 20f, 38f)
                      * _alphaOcclusion
                      * (plaqueDansEcran ? 1f : 0f);
                bool pointVisible = alphaPoint > 0.02f;
                if (_pointQuete.gameObject.activeSelf
                    != pointVisible)
                {
                    _pointQuete.gameObject.SetActive(pointVisible);
                    _pointQueteOmbre.gameObject
                        .SetActive(pointVisible);
                }
                if (pointVisible)
                {
                    var pc = CouleurPointQuete(_etatMarqueur);
                    pc.a = alphaPoint;
                    _pointQuete.color = pc;
                    var po = _pointQueteOmbre.color;
                    po.a = 0.85f * alphaPoint;
                    _pointQueteOmbre.color = po;
                    float pulse = 1f + 0.14f * Mathf.Sin(
                        Time.time * 3.2f + _phaseMarqueur);
                    _pointQuete.transform.localScale =
                        Vector3.one * pulse;
                    _pointQueteOmbre.transform.localScale =
                        Vector3.one * pulse;
                    var posPoint =
                        _pointQuete.transform.localPosition;
                    posPoint.y = 0.45f + bob * 0.6f;
                    _pointQuete.transform.localPosition = posPoint;
                    var posOmbre =
                        _pointQueteOmbre.transform.localPosition;
                    posOmbre.y = 0.428f + bob * 0.6f;
                    _pointQueteOmbre.transform.localPosition =
                        posOmbre;
                }
            }
            // Prompt « Parler a X [E] » : a portee, PNJ le plus
            // proche seulement (deux prompts ne se chevauchent pas),
            // occlus comme le nom, masque pendant une bulle.
            bool promptVisible = dist <= PorteeInteraction + 0.6f
                && _alphaOcclusion > 0.5f && !_bulle.activeSelf
                && plaqueDansEcran && EstPlusProche(dist);
            if (_prompt != null)
            {
                if (_prompt.gameObject.activeSelf != promptVisible)
                {
                    _prompt.gameObject.SetActive(promptVisible);
                    _fondPrompt.gameObject.SetActive(promptVisible);
                    _contourPrompt.gameObject.SetActive(promptVisible);
                }
            }
            // Bulle de dialogue : meme occlusion (replique proche,
            // mais jamais lue a travers un mur), fondu 0,25 s a
            // l'entree et a la sortie.
            if (_bulle.activeSelf)
            {
                float fondu = Mathf.Clamp01(Mathf.Min(
                    (Time.time - _debutBulle) / 0.25f,
                    (_finBulle - Time.time) / 0.25f));
                var b = Creme;
                b.a = _alphaOcclusion * fondu;
                _bulleTexte.color = b;
                if (_fondBulle != null)
                {
                    var f = _matFondBulle.color;
                    f.a = 0.86f * _alphaOcclusion * fondu;
                    _matFondBulle.color = f;
                }
            }
            if (dist < 5f && versJoueur.sqrMagnitude > 0.01f)
                _anim.FaceTowards(versJoueur);
            else if (dist > 6f)
                // V11 : joueur parti, retour au yaw du poste
                // (avant, le PNJ restait tourné vers le dernier
                // passage du joueur, dos à son étal/brasero).
                // Hystérésis 5-6 m : pas de flip-flop à la limite.
                _anim.FaceTowards(_directionPoste);
            if (dist <= PorteeInteraction && EntreesAubelia.Appuyee(Key.E))
                EvenementsCombatT1.PublierInteractionPnj(this);
        }

        bool EstPlusProche(float maDistance)
        {
            if (_joueur == null) return false;
            foreach (var autre in _parId.Values)
            {
                if (autre == this || autre == null) continue;
                float d = Vector3.Distance(autre.transform.position,
                                           _joueur.transform.position);
                if (d < maDistance - 0.01f
                    && d <= autre.PorteeInteraction + 0.6f)
                    return false;
            }
            return true;
        }

        void OnDestroy()
        {
            if (Id != null && _parId.TryGetValue(Id, out var p) && p == this)
                _parId.Remove(Id);
        }
    }
}
