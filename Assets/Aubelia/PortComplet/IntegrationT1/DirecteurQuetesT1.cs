// Aubelia Online — T1 Intégration (2026-12-15).
// Rend la chaîne q01-q10 réellement jouable dans la scène ville->Abords :
//  - PNJ donneurs absents du RegistrePnjT1 combat (maîtres Chasseur/
//    Runiste/Pèlerin, Bram au camp, Noé au pont, stèle de Brume,
//    collecteur, ombre du joueur) posés aux ancrages d'intégration ;
//  - monstres de quête posés quand la quête devient active, en nombre
//    égal à l'objectif restant (slimes d'ombre à la fontaine, ombre de
//    Bram, épreuve du maître, scarabées des Mines, pas poursuivants,
//    gardien, collecteurs, ombre du Receveur), retirés à la fin de la
//    quête. Définitions clonées des monstres existants (slime/gobelin) :
//    l'art dédié (scarabée, ombres, gardien) reste à produire au style
//    aubergiste — défaut nommé, jamais un sprite d'un autre personnage
//    présenté comme final ;
//  - objets de quête (PointInteractionT1 posés par le builder) visibles
//    seulement pendant leur quête.
// q04 gobelin_bottes : les gobelins ambiants des Abords comptent via le
// pont (mapping famille -> cibleId), plus 4 gobelins de quête niveau 4
// au camp gobelin pour ne pas exiger le pack niveau 6 dès le niveau 4.
// Unity absent de la VM : aucun Play prétendu.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.IntegrationT1
{
    [DefaultExecutionOrder(600)]
    public sealed class DirecteurQuetesT1 : MonoBehaviour
    {
        AssembleurT1 _assembleur;
        JoueurT1 _joueur;
        bool _pnjPoses;
        string _quetePosee = "";
        readonly List<GameObject> _monstresQuete = new List<GameObject>();
        float _timer;

        void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.5f;
            if (_assembleur == null)
                _assembleur = FindFirstObjectByType<AssembleurT1>();
            if (_joueur == null)
                _joueur = FindFirstObjectByType<JoueurT1>();
            if (_assembleur == null || _assembleur.Coordinateur == null ||
                _joueur == null)
                return;
            if (!_pnjPoses) { PoserPnjSupplementaires(); _pnjPoses = true; }
            SynchroniserQueteActive();
        }

        // ---- PNJ donneurs q05-q10 absents du lot Combat ----
        void PoserPnjSupplementaires()
        {
            PoserPnj("maitre_chasseur", "Maître Chasseur", "Camp des maîtres",
                     "pnj_maitre_chasseur");
            PoserPnj("maitre_runiste", "Maître Runiste", "Camp des maîtres",
                     "pnj_maitre_runiste");
            PoserPnj("maitre_pelerin", "Maître Pèlerin", "Camp des maîtres",
                     "pnj_maitre_pelerin");
            PoserPnj("bram_camp", "Bram, le forgeron", "Enclume de campagne",
                     "pnj_bram_camp");
            PoserPnj("noe_pont", "Noé, l'apprenti", "Pont de la rivière",
                     "pnj_noe_pont");
            PoserPnj("stele_brume", "La stèle de Brume", "Stèles des falaises",
                     "interactable_stele_brume");
            PoserPnj("collecteur", "Le collecteur", "Stèles des falaises",
                     "pnj_collecteur");
            PoserPnj("ombre_joueur", "Ton ombre", "Lisière de la forêt",
                     "interactable_ombre_joueur");
            // Nettoyage placements 2026-12-16 : ancrages réservés sans
            // aucun poseur (garde porte sud, fermière des Abords) —
            // la tournée QA et les alias sculptés les attendaient déjà.
            // PNJ d'ambiance à leur poste, aucune quête attachée.
            PoserPnj("pnj_garde_porte_sud", "Le garde", "Porte sud",
                     "pnj_garde_porte_sud", "ville");
            PoserPnj("pnj_fermiere", "La fermière", "Champs des Abords",
                     "pnj_fermiere");
        }

        void PoserPnj(string id, string nom, string role, string ancrage,
                      string zone = "abords")
        {
            if (PnjT1.ParId(id) != null) return;
            var go = new GameObject("PNJ_" + id);
            go.transform.position = AuSol(
                AncragesIntegrationT1.Position(ancrage, Vector3.zero));
            go.AddComponent<DirectionalSpriteAnimator>();
            go.AddComponent<PnjT1>().Initialiser(new DefinitionPnjT1
            {
                Id = id, NomAffiche = nom, Role = role,
                AncrageMonde = ancrage, ZoneId = zone,
                PositionRepli = go.transform.position,
                // Art P0 : corps importés/générés ; stèle (objet) reste
                // sans corps. Ombre du joueur (suite) : recolor du
                // sprite joueur validé, proportions adultes identiques,
                // gars ou fille selon le modèle choisi.
                DossierSprite = id switch
                {
                    "maitre_chasseur" => "maitre_chasseur",
                    "maitre_runiste" => "maitre_runiste",
                    "maitre_pelerin" => "maitre_pelerin",
                    "bram_camp" => "forgeron",
                    "noe_pont" => "noe",
                    "collecteur" => "collecteur",
                    // Corps existants, même style adulte (alias sculptés
                    // pnj_garde_porte_sud/pnj_fermiere déjà prévus).
                    "pnj_garde_porte_sud" => "maitre_ecuyer",
                    "pnj_fermiere" => "habitante",
                    "ombre_joueur" => _joueur != null
                        && _joueur.DossierSpriteJoueur == "joueur_fille"
                        ? "ombre_joueuse" : "ombre_joueur",
                    _ => "",
                },
            }, _joueur);
        }

        // ---- Monstres + objets de la quête active ----
        void SynchroniserQueteActive()
        {
            var assembleur = _assembleur;
            var coordinateur = assembleur != null
                ? assembleur.Coordinateur : null;
            var chaine = coordinateur != null ? coordinateur.Chaine : null;
            if (chaine == null) return;
            var q = chaine.Courante;
            string cle = q != null && chaine.Active ? q.id : "";
            // Objets de quête : visibles seulement pendant leur quête.
            foreach (var point in FindObjectsByType<PointInteractionT1>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // q02 boulangère (Dave, 2026-12-19 : « je ne sais
                // meme pas c'est quoi les 3 objets a trouvé ») :
                // chaque objet porte son vrai nom, assorti au
                // prop posé (caisse/tonneau/caisse du marché) et
                // au dialogue. Scène non régénérée : renommage
                // runtime avant activation.
                if (point.queteId == "q02_objets_deplaces")
                {
                    var pos = point.transform.position;
                    string nom =
                        Vector2.Distance(new Vector2(pos.x, pos.z),
                                         new Vector2(37f, -4f)) < 4f
                            ? "Caisse de pains"
                        : Vector2.Distance(new Vector2(pos.x, pos.z),
                                           new Vector2(40f, -12f)) < 4f
                            ? "Tonneau de farine"
                            : "Caisse de vaisselle du marché";
                    point.DefinirLibelle(nom);
                }
                bool actif = cle.Length > 0 && point.queteId == cle &&
                             !point.Ramasse;
                if (point.gameObject.activeSelf != actif)
                    point.gameObject.SetActive(actif);
            }
            if (cle == _quetePosee) return;
            _quetePosee = cle;
            foreach (var go in _monstresQuete)
                if (go != null) Destroy(go);
            _monstresQuete.Clear();
            if (cle.Length == 0) return;
            PoserMonstresQuete(q, chaine);
        }

        void PoserMonstresQuete(Aubelia.Quetes.QuestData q,
                                ChaineQuetesT1 chaine)
        {
            // (cibleId, modèle, nom, niveau, PV, dégâts, xp, ancrage, zone)
            // Équilibrage packs (Dave, 2026-12-20) : les cibles
            // en nombre (q04 x4, q06 x5, q07 x4, q09 x5) sont
            // plus légères par individu ; la difficulté vient
            // du groupe, pas de quatre murs de PV qui frappent
            // ensemble. Les cibles uniques gardent leur poids.
            var table = new Dictionary<string,
                (DefinitionMonstreT1 modele, string nom, int niveau, int pv,
                 int degats, int xp, string ancrage, string zone)>
            {
                ["slime_ombre"] = (CatalogueMonstresT1.Slime, "Slime d'ombre",
                    1, 45, 3, 5, "poi_fontaine", "ville"),
                ["ombre_forgeron"] = (CatalogueMonstresT1.Gobelin,
                    "Ombre de Bram", 3, 110, 6, 15, "pnj_forgeron", "ville"),
                ["gobelin_bottes"] = (CatalogueMonstresT1.Gobelin,
                    "Gobelin aux bottes", 4, 72, 4, 18,
                    "monstres_gobelins", "abords"),
                ["epreuve_maitre"] = (CatalogueMonstresT1.Gobelin,
                    "Épreuve du maître", 5, 130, 7, 25,
                    "poi_camp_maitres", "abords"),
                ["scarabee_eclat"] = (CatalogueMonstresT1.Slime,
                    "Scarabée gardien", 6, 68, 5, 20,
                    "poi_entree_mines", "abords"),
                ["pas_poursuivant"] = (CatalogueMonstresT1.Slime,
                    "Pas poursuivant", 7, 78, 6, 24,
                    "poi_pont_riviere", "abords"),
                ["gardien_desaccorde"] = (CatalogueMonstresT1.Gobelin,
                    "Gardien désaccordé", 8, 240, 11, 40,
                    "poi_steles_falaises", "abords"),
                ["collecteur_minutes"] = (CatalogueMonstresT1.Gobelin,
                    "Collecteur de minutes", 9, 132, 7, 35,
                    "poi_lisiere_foret", "abords"),
                ["ombre_receveur"] = (CatalogueMonstresT1.Gobelin,
                    "Ombre du Receveur", 10, 320, 13, 60,
                    "poi_entree_crypte", "abords"),
            };
            var objectifs = chaine.Objectifs(q);
            for (int i = 0; i < objectifs.Count; i++)
            {
                var obj = objectifs[i];
                if (obj.Type != TypeObjectifT1.Tuer) continue;
                if (!table.TryGetValue(obj.CibleId, out var spec)) continue;
                int restant = obj.Quantite - chaine.ProgressionDe(i);
                var centre = AncragesIntegrationT1.Position(spec.ancrage,
                                                            Vector3.zero);
                for (int n = 0; n < restant; n++)
                {
                    float angle = n * Mathf.PI * 2f / Mathf.Max(1, restant)
                                  + 0.45f;
                    // Anneau large (Dave, 2026-12-20) : à 3,2 m
                    // tout le pack aggro d'un coup. À 5,6 m pour
                    // 4-5 cibles, on peut en attirer une ou deux
                    // depuis le bord sans réveiller l'autre côté.
                    float rayon = restant <= 1 ? 1.8f
                        : restant == 2 ? 3.4f
                        : restant == 3 ? 4.4f : 5.6f;
                    var pos = centre + new Vector3(Mathf.Cos(angle), 0f,
                                                   Mathf.Sin(angle)) * rayon;
                    PoserMonstre(Cloner(spec.modele, obj.CibleId, spec.nom,
                                        spec.niveau, spec.pv, spec.degats,
                                        spec.xp), AuSol(pos), spec.zone);
                }
            }
        }

        static DefinitionMonstreT1 Cloner(DefinitionMonstreT1 modele, string id,
            string nom, int niveau, int pv, int degats, int xp)
        {
            return new DefinitionMonstreT1
            {
                Id = id, NomAffiche = nom, Niveau = niveau, PvMax = pv,
                Degats = degats, Experience = xp,
                Comportement = modele.Comportement,
                VitesseMarche = modele.VitesseMarche,
                VitessePoursuite = modele.VitessePoursuite,
                // Aggro de quête contenu (5,2 m) et cadence
                // plancher 2,0 s : lisible, esquivable, jamais
                // la salve synchronisée du pack entier.
                RayonAggro = Mathf.Min(modele.RayonAggro, 5.2f),
                RayonLaisse = 18f,
                PorteeAttaque = modele.PorteeAttaque,
                DelaiAttaque = Mathf.Max(modele.DelaiAttaque, 2.0f),
                Hauteur = modele.Hauteur,
                HauteurCorpsPx = modele.HauteurCorpsPx,
                DossierSprite = modele.DossierSprite,
                Element = modele.Element,
                OrMin = modele.OrMin, OrMax = modele.OrMax,
                ButinChance = modele.ButinChance,
            };
        }

        void PoserMonstre(DefinitionMonstreT1 def, Vector3 position,
                          string zone)
        {
            var go = new GameObject("MonstreQuete_" + def.Id);
            go.transform.position = position + Vector3.up * 0.1f;
            go.AddComponent<DirectionalSpriteAnimator>();
            var monstre = go.AddComponent<MonstreT1>();
            monstre.ZoneId = zone;
            monstre.DelaiReapparition = 3600f; // quête : pas de respawn T1
            monstre.Initialiser(def, _joueur);
            monstre.DefinirMarqueurQuete(true); // point ◆ doré
            _monstresQuete.Add(go);
        }

        // Pose au sol réel (terrain ville/Abords), repli y du point.
        static Vector3 AuSol(Vector3 p)
        {
            var ray = new Ray(new Vector3(p.x, 60f, p.z), Vector3.down);
            foreach (var hit in Physics.RaycastAll(ray, 120f))
                if (hit.collider is TerrainCollider)
                    return new Vector3(p.x, hit.point.y, p.z);
            return p;
        }
    }
}
