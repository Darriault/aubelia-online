using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    /// <summary>
    /// Pose la boucle T1 personnages/combat dans une scène ville+Abords :
    /// joueur au spawn, PNJ donneurs à leurs ancrages, packs slimes/lapins/
    /// gobelins espacés (centre dégagé, règle RO3). Ne construit ni le
    /// monde ni l'interface (lots Monde/UI) : il lit les PointAncrageMonde
    /// en scène et retombe sur les positions documentées du registre
    /// seulement si l'ancrage est absent. À poser une fois dans la scène
    /// T1 ; la caméra basse existante (CameraRig) suit le joueur.
    /// </summary>
    public sealed class BootstrapT1Combat : MonoBehaviour
    {
        [Header("Joueur")]
        public int NiveauDepart = 1;
        public string ClasseDepart = "sans_classe";
        public GameObject Racine3DJoueur;   // optionnel : modèle 3D (verdict Dave)
        public bool Presentation3DJoueur;

        [Header("Contenu")]
        public bool PoserPnj = true;
        public bool PoserMonstres = true;
        public int NombreSlimes = 5;        // quête premiers_slimes x5
        public int NombreLapins = 4;
        public int NombreGobelins = 4;      // quête bois_gobelins x6 (respawn)

        [Header("Secours scène vide (test isolé seulement)")]
        public bool SolDeSecours;

        public JoueurT1 Joueur { get; private set; }

        void Start()
        {
            if (SolDeSecours) ConstruireSolDeSecours();
            Joueur = PoserJoueur();
            if (PoserPnj) PoserTousPnj();
            if (PoserMonstres) PoserTousMonstres();
            var rig = FindFirstObjectByType<CameraRig>();
            if (rig)
            {
                // Cible au torse (pas aux pieds : tout le décor remontait
                // dans le cadre, jet de fontaine coupé au spawn) + yaw
                // d'apparition vers la fontaine (cadrage 2026-12-15).
                var cible = new GameObject("Cible caméra (torse)");
                cible.transform.SetParent(Joueur.transform, false);
                cible.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                rig.target = cible.transform;
                // Le yaw fontaine (-18°) est propre à la ville. Dans
                // une carte testée directement (ex. T4ValDeGivre),
                // cadrer derrière le spawn local : sinon la caméra
                // regarde ailleurs que le chemin d'arrivée.
                rig.CadrerYawInitial(
                    SceneManager.GetActiveScene().name
                        == "T1VilleAbords"
                        ? -18f
                        : Joueur.transform.eulerAngles.y);
            }
        }

        static Vector3 PositionAncrage(string nom, Vector3 repli)
        {
            foreach (var a in FindObjectsByType<PointAncrageMonde>(FindObjectsSortMode.None))
                if (a.Nom == nom) return a.transform.position;
            return repli;
        }

        // Spawn local de la scène. Correctif pilote Z1
        // (2026-12-17) : le filtre « ville seulement » du départ
        // en ville ignorait l'alias spawn_joueur des cartes T4
        // (ZoneId elem_hiver), donc le joueur naissait aux
        // coordonnées de la ville DANS Val de Givre, invisible /
        // coincé, avant que le pont T4 ne le replace. En ville,
        // seul l'ancrage ville (ou sans zone) fait foi ; dans
        // toute autre scène, l'alias spawn_joueur de CETTE scène
        // fait foi (posé par PoseSystemesT2/T3/T4 = spawn_ouest).
        static Transform AncrageSpawnJoueur()
        {
            Transform sansZone = null;
            Transform autreZone = null;
            foreach (var a in FindObjectsByType<PointAncrageMonde>(FindObjectsSortMode.None))
            {
                if (a.Nom != "spawn_joueur") continue;
                if (a.ZoneId == "ville") return a.transform;
                if (string.IsNullOrEmpty(a.ZoneId))
                { if (sansZone == null) sansZone = a.transform; }
                else if (autreZone == null) autreZone = a.transform;
            }
            if (SceneManager.GetActiveScene().name
                    == "T1VilleAbords")
                return sansZone;
            return autreZone != null ? autreZone : sansZone;
        }

        JoueurT1 PoserJoueur()
        {
            var go = new GameObject("JoueurT1");
            // Naissance ville en T1 (Dave, 2026-12-17) ; alias
            // spawn_joueur local dans les autres scènes (pilote
            // Z1 : jamais les coordonnées ville dans Val de
            // Givre). Repli coordonnées de naissance seulement
            // si la scène n'a aucun ancrage spawn_joueur.
            var spawn = AncrageSpawnJoueur();
            go.transform.position = (spawn != null
                    ? spawn.position
                    : new Vector3(
                        Aubelia.PortComplet.Gameplay.T1Quetes
                            .EtatJoueurT1.PosNaissanceX,
                        Aubelia.PortComplet.Gameplay.T1Quetes
                            .EtatJoueurT1.PosNaissanceY,
                        Aubelia.PortComplet.Gameplay.T1Quetes
                            .EtatJoueurT1.PosNaissanceZ))
                + Vector3.up * 0.2f;
            if (spawn != null)
                go.transform.rotation = Quaternion.Euler(
                    0f, spawn.eulerAngles.y, 0f);
            var anim = go.AddComponent<DirectionalSpriteAnimator>();
            anim.Init("joueur", 1.8f);
            var joueur = go.AddComponent<JoueurT1>();
            joueur.Niveau = NiveauDepart;
            joueur.ClasseId = ClasseDepart;
            joueur.PointReapparition = go.transform.position;
            if (Racine3DJoueur)
            {
                var racine = Instantiate(Racine3DJoueur, go.transform, false);
                joueur.Racine3D = racine;
                joueur.AppliquerPresentation(Presentation3DJoueur);
            }
            joueur.DefinirProgression(NiveauDepart, ClasseDepart);
            return joueur;
        }

        void PoserTousPnj()
        {
            foreach (var def in RegistrePnjT1.Tous)
            {
                var go = new GameObject("PNJ_" + def.Id);
                go.transform.position = PositionAncrage(def.AncrageMonde, def.PositionRepli);
                go.AddComponent<DirectionalSpriteAnimator>();
                go.AddComponent<PnjT1>().Initialiser(def, Joueur);
            }
        }

        void PoserTousMonstres()
        {
            // Ancrages Monde T1 (DonneesAncragesT1, Abords contigus) ;
            // replis = mêmes positions monde si l'ancrage est absent
            // (alignés par l'intégration T1, 2026-12-15).
            PoserPack(CatalogueMonstresT1.Slime, NombreSlimes,
                PositionAncrage("monstres_slimes", new Vector3(-20f, 0f, -93f)),
                4.2f);
            PoserPack(CatalogueMonstresT1.Lapin, NombreLapins,
                PositionAncrage("monstres_lapins", new Vector3(19f, 0f, -99f)),
                4.2f);
            // Gobelins ambiants niveau 6 décalés du camp de
            // quête q04 (Dave, 2026-12-20) : même ancrage =
            // 4 gobelins de quête + 2 ambiants qui aggro tous
            // ensemble. Décalage ~15 m sud-est : territoire
            // voisin, hors aggro du camp, toujours aux Abords.
            PoserPack(CatalogueMonstresT1.Gobelin, NombreGobelins,
                PositionAncrage("monstres_gobelins", new Vector3(24f, 0f, -127f))
                + new Vector3(13f, 0f, -7f),
                4.6f);
        }

        void PoserPack(DefinitionMonstreT1 def, int nombre, Vector3 centre,
                       float rayon = 4.2f)
        {
            for (int i = 0; i < nombre; i++)
            {
                // Pack espacé en anneau large, jamais empilé :
                // on attire un bord du pack sans réveiller tout
                // le groupe d'un coup (lisibilité RO3 + aggro).
                float angle = i * Mathf.PI * 2f / Mathf.Max(1, nombre)
                              + 0.45f;
                var pos = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle))
                          * (nombre > 1 ? rayon : 0f);
                var go = new GameObject("Monstre_" + def.Id + "_" + (i + 1));
                go.transform.position = pos + Vector3.up * 0.1f;
                go.AddComponent<DirectionalSpriteAnimator>();
                go.AddComponent<MonstreT1>().Initialiser(def, Joueur);
            }
        }

        void ConstruireSolDeSecours()
        {
            var sol = new GameObject("SolSecoursT1");
            var col = sol.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, -0.5f, 0f);
            col.size = new Vector3(80f, 1f, 80f);
            sol.AddComponent<Aubelia.Physique.SurfaceAuSol>().type =
                Aubelia.Physique.TypeSurface.Herbe;
        }
    }
}
