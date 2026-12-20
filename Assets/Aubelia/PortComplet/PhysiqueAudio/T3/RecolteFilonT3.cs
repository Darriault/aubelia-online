// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Filon de minerai / cristal recoltable : coups de pioche reels
// (points de vie du filon, recul d'eclats), eclats-butin ejectes en
// Rigidbody physiques depuis des prefabs de scene (ils roulent,
// glissent sur cristal lisse, tombent dans la lave et brulent :
// physique reelle, ramassage par le lot inventaire sur evenement).
// Materiau selon l'etage, ids exacts de ForgeAubelia. Repousse lente
// (le filon n'est pas une fontaine a minerai). Son pioche metal =
// silencieux nomme ; impact roche = cbt_impact_lourd reel en repli
// nomme (impact generique Kenney, pas un son d'epee deguise) ;
// eclat de cristal = silencieux nomme.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    public enum TypeFilonT3 { Minerai, Cristal }

    public class RecolteFilonT3 : MonoBehaviour
    {
        [Header("Filon pose en scene (modele/art Monde)")]
        public TypeFilonT3 type = TypeFilonT3.Minerai;
        [Tooltip("Etage du filon (materiau par palier, sources forge).")]
        public int etage = 4;
        [Tooltip("Id materiau force ; vide = deduit de l'etage/tranche.")]
        public string materiauForce = "";
        [Tooltip("Coups de pioche pour epuiser le filon.")]
        public int coupsPourEpuiser = 5;
        [Tooltip("Eclats ejectes par coup reussi (butin physique).")]
        public int eclatsParCoup = 1;
        [Tooltip("Prefab d'eclat de scene (Rigidbody + butin inventaire).")]
        public GameObject prefabEclat;
        [Tooltip("Point d'ejection des eclats (face du filon).")]
        public Transform pointEjection;
        public float forceEjection = 2.2f;
        [Tooltip("Repousse du filon epuise (s, lente et logique).")]
        public float delaiRepousse = 600f;
        public GameObject[] visuelsPlein;
        public GameObject[] visuelsEpuise;

        int _coupsRestants;
        float _timerRepousse;
        public bool Epuise => _coupsRestants <= 0;
        public int CoupsRestants => _coupsRestants;
        public string Materiau => !string.IsNullOrEmpty(materiauForce)
            ? materiauForce : MateriauPourEtage(type, etage);
        /// <summary>(filon, materiau, eclats ejectes) a chaque coup.</summary>
        public event Action<RecolteFilonT3, string, int> CoupReussi;
        public event Action<RecolteFilonT3> FilonEpuise;
        public event Action<RecolteFilonT3> FilonRepousse;

        void Awake()
        {
            _coupsRestants = Mathf.Max(1, coupsPourEpuiser);
            BasculerVisuels();
        }

        void Update()
        {
            if (!Epuise) return;
            _timerRepousse -= Time.deltaTime;
            if (_timerRepousse <= 0f)
            {
                _coupsRestants = Mathf.Max(1, coupsPourEpuiser);
                BasculerVisuels();
                FilonRepousse?.Invoke(this);
            }
        }

        /// <summary>Coup de pioche (interaction lot gameplay, portee et
        /// outil verifies par lui). Retourne les eclats ejectes.</summary>
        public int Frapper(Vector3 directionCoup)
        {
            if (Epuise) return 0;
            _coupsRestants--;
            int ejectes = 0;
            if (prefabEclat != null)
            {
                Vector3 origine = pointEjection != null
                    ? pointEjection.position : transform.position + Vector3.up;
                for (int i = 0; i < eclatsParCoup; i++)
                {
                    var eclat = Instantiate(prefabEclat, origine,
                        Quaternion.identity);
                    var rb = eclat.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        Vector3 dir = (directionCoup.sqrMagnitude > 0.01f
                            ? -directionCoup.normalized : transform.forward)
                            + Vector3.up * 0.8f
                            + UnityEngine.Random.insideUnitSphere * 0.25f;
                        rb.linearVelocity = dir.normalized * forceEjection;
                        rb.angularVelocity =
                            UnityEngine.Random.insideUnitSphere * 4f;
                    }
                    ejectes++;
                }
            }
            CoupReussi?.Invoke(this, Materiau, ejectes);
            if (Epuise)
            {
                _timerRepousse = delaiRepousse;
                BasculerVisuels();
                FilonEpuise?.Invoke(this);
            }
            return ejectes;
        }

        void BasculerVisuels()
        {
            if (visuelsPlein != null)
                foreach (var v in visuelsPlein)
                    if (v != null) v.SetActive(!Epuise);
            if (visuelsEpuise != null)
                foreach (var v in visuelsEpuise)
                    if (v != null) v.SetActive(Epuise);
        }

        /// <summary>Materiau par etage, sources ForgeAubelia exactes :
        /// fer 4, acier noir 6-7, argent lunaire 8-9, orichalque 10,
        /// adamantite 21-30, coeur de montagne 31-50 ; cristal eclat
        /// 8-9, brume/azur profonds, royal gardien, astral/coeur profonds.</summary>
        public static string MateriauPourEtage(TypeFilonT3 type, int etage)
        {
            if (type == TypeFilonT3.Minerai)
            {
                if (etage >= 31) return "coeur_montagne";
                if (etage >= 21) return "minerai_adamantite";
                if (etage >= 10) return "minerai_orichalque";
                if (etage >= 8) return "minerai_argent_lunaire";
                if (etage >= 6) return "minerai_acier_noir";
                return "minerai_fer";
            }
            if (etage >= 41) return "coeur_etoile";
            if (etage >= 21) return "cristal_astral";
            if (etage >= 11) return "cristal_brume";
            if (etage >= 10) return "cristal_royal";
            if (etage >= 8) return "cristal_azur";
            return "eclat_cristal";
        }

        public List<string> Verifier()
        {
            var problemes = new List<string>();
            if (!EtagesMinesT3.EtageValide(etage))
                problemes.Add(name + " : etage " + etage + " hors 1-50.");
            if (prefabEclat == null)
                problemes.Add(name + " : prefab d'eclat absent (butin " +
                    "physique requis, pose par la scene).");
            else if (prefabEclat.GetComponent<Rigidbody>() == null)
                problemes.Add(name + " : eclat sans Rigidbody (pas de " +
                    "physique de butin).");
            if (coupsPourEpuiser < 1 || coupsPourEpuiser > 20)
                problemes.Add(name + " : coups hors 1-20.");
            if (delaiRepousse < 120f)
                problemes.Add(name + " : repousse < 2 min, fontaine a minerai.");
            return problemes;
        }
    }
}
