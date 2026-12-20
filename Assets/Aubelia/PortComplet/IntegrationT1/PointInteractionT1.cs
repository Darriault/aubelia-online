// Aubelia Online — T1 Intégration (2026-12-15).
// Objet de quête ramassable/interactif posé par le builder sur un prop
// EXISTANT (caisse/tonneau/rocher PolyHaven) : touche E à proximité ->
// EvenementsT1.SignalerObjetQuete (carnet de Noé, éclats, registre) ou
// SignalerLoot (objets déplacés du marché). Visible seulement quand la
// quête associée est active (DirecteurQuetesT1 bascule l'objet) : pas de
// ramassage hors quête, pas de chemin inutile. Libellé crème doux sur
// fond charbon chaud + contour brun fin, échelle écran contenue, fondu
// 6->11 m et occlusion murs/cloisons (VisibiliteNomMonde, tranche
// noms/minimap 2026-12-16 : avant, libellé toujours visible, y compris
// à travers les murs et géant de près). Aucun design nouveau.
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.UI;

namespace Aubelia.PortComplet.IntegrationT1
{
    public sealed class PointInteractionT1 : MonoBehaviour
    {
        [Tooltip("Id de la quête qui rend ce point actif, ex. q04_pas_sans_pieds.")]
        public string queteId = "";
        [Tooltip("cibleId de l'objectif Collecter, ex. carnet_noe.")]
        public string cibleId = "";
        public string libelle = "Ramasser";
        [Tooltip("Vrai = objet d'histoire (SignalerObjetQuete), faux = loot sac.")]
        public bool objetQuete = true;
        public float portee = 2.6f;

        JoueurT1 _joueur;
        bool _ramasse;
        public bool Ramasse => _ramasse;

        GameObject _holder;
        TextMesh _texte, _marqueur;
        string _libelleAffiche = "";
        MeshRenderer _fond, _contour;
        Material _matFond, _matContour; // PERF 2026-12-16 : refs cachées
        float _echelle = 1f, _alphaOcclusion = 1f, _cibleOcclusion = 1f;
        float _prochainTestOcclusion;
        static readonly Color Creme = new Color(1f, 0.96f, 0.88f);

        /// <summary>Renomme l'objet en jeu (quête boulangère
        /// q02, Dave 2026-12-19 : les trois objets doivent être
        /// nommés, pas « Objet déplacé »). Reconstruit le
        /// libellé à la bonne taille, scène non régénérée.</summary>
        public void DefinirLibelle(string nouveau)
        {
            if (string.IsNullOrEmpty(nouveau) || nouveau == libelle)
                return;
            libelle = nouveau;
            if (_holder != null) ConstruireLibelle();
        }

        void Awake()
        {
            _holder = new GameObject("LibelleInteractionT1");
            _holder.transform.SetParent(transform, false);
            _holder.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            _holder.AddComponent<BillboardYaw>();
            _prochainTestOcclusion =
                Time.time + (GetInstanceID() & 7) * 0.015f;
            ConstruireLibelle();
        }

        void ConstruireLibelle()
        {
            for (int i = _holder.transform.childCount - 1; i >= 0; i--)
                Destroy(_holder.transform.GetChild(i).gameObject);
            _libelleAffiche = libelle;
            // Contenu (2026-12-17) : retour a la ligne borne,
            // fond dimensionne sur la plus longue ligne — avant,
            // largeur clampee a 2,6 u, le texte sortait du fond.
            string texte = UiFactory.PromptContenu(
                libelle + "  [E]", 30, out int lignes,
                out int plusLongue);
            float largeur = Mathf.Max(0.9f,
                plusLongue * 0.11f + 0.3f);
            float hauteur = 0.36f * lignes;
            _contour = Quad(_holder.transform, "ContourLibelleT1",
                new Vector3(0f, 0f, 0.035f),
                new Vector3(largeur + 0.06f, hauteur + 0.06f, 1f),
                new Color(0.45f, 0.33f, 0.18f, 0.55f), 10);
            _fond = Quad(_holder.transform, "FondLibelleT1",
                new Vector3(0f, 0f, 0.02f),
                new Vector3(largeur, hauteur, 1f),
                new Color(0.16f, 0.12f, 0.09f, 0.78f), 11);
            _matFond = _fond.material; _matContour = _contour.material;
            var go = new GameObject("TexteLibelleT1");
            go.transform.SetParent(_holder.transform, false);
            _texte = go.AddComponent<TextMesh>();
            _texte.text = texte;
            _texte.fontSize = 44;
            _texte.characterSize = 0.04f;
            _texte.anchor = TextAnchor.MiddleCenter;
            _texte.alignment = TextAlignment.Center;
            _texte.lineSpacing = 0.95f;
            _texte.fontStyle = FontStyle.Bold;
            _texte.color = Creme;
            go.GetComponent<MeshRenderer>().sortingOrder = 12;
            // Repère ◆ doré au-dessus de l'objet de quête,
            // visible de loin sans cadre (Dave, 2026-12-19 :
            // trouver les objets, pas seulement les PNJ).
            var mq = new GameObject("MarqueurObjetQuete");
            mq.transform.SetParent(_holder.transform, false);
            mq.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            _marqueur = mq.AddComponent<TextMesh>();
            _marqueur.text = "◆";
            _marqueur.fontSize = 64;
            _marqueur.characterSize = 0.045f;
            _marqueur.anchor = TextAnchor.MiddleCenter;
            _marqueur.alignment = TextAlignment.Center;
            _marqueur.fontStyle = FontStyle.Bold;
            _marqueur.color = new Color(0.89f, 0.75f, 0.47f);
            mq.GetComponent<MeshRenderer>().sortingOrder = 13;
        }

        static MeshRenderer Quad(Transform parent, string nom,
            Vector3 local, Vector3 echelle, Color couleur, int ordre)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.name = nom;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = local;
            quad.transform.localScale = echelle;
            var rendu = quad.GetComponent<MeshRenderer>();
            rendu.material = new Material(Shader.Find("Sprites/Default"))
            { color = couleur };
            rendu.sortingOrder = ordre;
            return rendu;
        }

        void Update()
        {
            if (_ramasse) return;
            if (_joueur == null) _joueur = FindFirstObjectByType<JoueurT1>();
            if (_joueur == null) return;
            float dist = Vector3.Distance(transform.position,
                                          _joueur.transform.position);
            // Même lisibilité que les noms PNJ : échelle contenue
            // de près, fondu 6->11 m, occlusion murs/cloisons.
            var cam = Camera.main;
            if (cam != null && _holder != null)
            {
                float distCam = Vector3.Distance(
                    cam.transform.position, _holder.transform.position);
                _echelle = Mathf.Lerp(_echelle,
                    VisibiliteNomMonde.FacteurEchelle(distCam),
                    Time.deltaTime * 8f);
                _holder.transform.localScale = Vector3.one * _echelle;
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
            // Fenetre systeme ouverte (inventaire...) : prompt
            // masque net, jamais coupe en deux par la fenetre
            // (capture Dave 2026-12-17 19 h 05), E inactive.
            bool fenetre = UiFactory.FenetreSystemeOuverteCachee();
            float alpha = fenetre ? 0f
                : VisibiliteNomMonde.AlphaDistance(dist, 6f, 11f)
                  * _alphaOcclusion;
            if (_texte != null)
            {
                var c = Creme;
                c.a = alpha;
                _texte.color = c;
                if (_texte.gameObject.activeSelf != (alpha > 0.02f)) _texte.gameObject.SetActive(alpha > 0.02f); // PERF 2026-12-16
            }
            if (_fond != null)
            {
                var f = _matFond.color;
                f.a = 0.78f * alpha;
                _matFond.color = f;
                if (_fond.gameObject.activeSelf != (alpha > 0.02f)) _fond.gameObject.SetActive(alpha > 0.02f); // PERF 2026-12-16
            }
            if (_contour != null)
            {
                var f = _matContour.color;
                f.a = 0.55f * alpha;
                _matContour.color = f;
                if (_contour.gameObject.activeSelf != (alpha > 0.02f)) _contour.gameObject.SetActive(alpha > 0.02f); // PERF 2026-12-16
            }
            if (_marqueur != null)
            {
                float alphaMq = fenetre ? 0f
                    : VisibiliteNomMonde.AlphaDistance(dist, 20f, 38f)
                      * _alphaOcclusion;
                var cm = _marqueur.color;
                cm.a = alphaMq;
                _marqueur.color = cm;
                float pulse = 1f + 0.12f *
                    Mathf.Sin(Time.time * 3.2f);
                _marqueur.transform.localScale =
                    Vector3.one * pulse;
                if (_marqueur.gameObject.activeSelf != (alphaMq > 0.02f))
                    _marqueur.gameObject.SetActive(alphaMq > 0.02f);
            }
            if (!fenetre && dist <= portee &&
                EntreesAubelia.Appuyee(Key.E))
            {
                _ramasse = true;
                if (objetQuete) EvenementsT1.SignalerObjetQuete(cibleId);
                else EvenementsT1.SignalerLoot(cibleId, 1, "");
                gameObject.SetActive(false);
            }
        }
    }
}
