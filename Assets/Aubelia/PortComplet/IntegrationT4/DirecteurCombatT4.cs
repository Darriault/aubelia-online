// Aubelia Online — T4 Intégration (2026-12-15, local seulement).
// Packs, élite gardienne de gate, boss et ailes de donjon posés aux
// ancrages RÉELS du lot Monde T4 (DonneesMondeT4 : monstres_packN,
// monstres_elite, boss_<carte>, 384 ancrages, packs espacés >= 11 m,
// clairières plates centre dégagé), une carte chargée à la fois.
//
// Pourquoi pas BootstrapT4Combat.PoserMonstres : ses ancres
// (elem_monstres_a/b/c, elem_elite_gate, boss_zone) ne correspondent
// à aucun ancrage Monde : tous ses packs tomberaient sur ses
// positions de repli de test (couture entre lots, corrigée ici sans
// toucher le lot Combat : le builder pose BootstrapT4Combat avec
// PoserMonstres = faux, il ne sert qu'à greffer
// ExtensionSpecialisationT4 sur le joueur).
//
// Coutures corrigées ici :
//  - Niveaux : Godot ouvrait les cartes en 20-44, la chaîne quêtes
//    T4 reséquence l'Acte II en 35-50. Packs/élite posés au niveau
//    quête de la carte (niveauOverride du lot Combat, courbe Godot
//    _stats_for suivie). Boss : stats Godot exactes gardées
//    (Gardien du Cœur 46/16000 PV, Septième 50 — défaut d'équilibrage
//    nommé, décision Dave, pas corrigé en silence).
//  - Ids de quête : IdQuete aligné sur DefinitionsQuetesT4 zone par
//    zone (sanctuaire_sept : les ids *_sept du lot Combat deviennent
//    dryade_sanctuaire… de la chaîne, couture nommée par le lot
//    Combat). ZoneId de la définition = id carte Combat (hiver…),
//    exigé par BossElementaireT4 ; le pont traduit en zone quête.
//  - Butin : matériaux des sources Acte II de la zone
//    (MateriauxT4, paliers 4-6) + collectes de quête hors matériaux
//    (sève, herbe de brume, carapace), jamais le palier Monde 3-6
//    brut qui ne paierait pas les objectifs de la chaîne.
//  - Spécialisation : le passif dégâts/reçus de la branche choisie
//    est appliqué en équivalence à la pose (PV des monstres divisés
//    par le multiplicateur dégâts cible, dégâts des monstres
//    réduits de ReductionRecus) : les extensions T2/T3 fermées ne
//    lisent pas les hooks GestionSpecialisationT4. Soin, recharge
//    et rayon de zone restent non branchés (couture nommée).
//  - Donjons 2 terre + 2 feu : session du lot Combat posée aile par
//    aile aux ancrages packs de la branche d'ancrage, boss final à
//    l'ancrage boss (ou élite pour les branches farm promues),
//    scaling groupe appliqué, solo toujours possible.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.Gameplay.T4Combat;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.PortComplet.IntegrationT4
{
    [DefaultExecutionOrder(650)]
    public sealed class DirecteurCombatT4 : MonoBehaviour
    {
        [Tooltip("Carte Monde de la scène (hiver, lac_miroir…), " +
                 "posée par le builder.")]
        public string carteId = "hiver";

        readonly List<GameObject> _poses = new List<GameObject>();
        readonly List<GameObject> _posesDonjon = new List<GameObject>();
        public int Poses => _poses.Count;
        public int PosesDonjon => _posesDonjon.Count;

        /// <summary>Zone quête (elem_hiver / lac_miroir) d'une carte
        /// Monde (elem_hiver / branche_lac_miroir).</summary>
        public static string ZoneQuete(ZoneElementaireMondeT4 carte) =>
            carte.Branche ? carte.Id : carte.ZoneId;

        /// <summary>Niveau quête de la carte (reséquençage 35-50).</summary>
        public static int NiveauQuete(ZoneElementaireMondeT4 carte)
        {
            var z = DefinitionsQuetesT4.ZoneParId(ZoneQuete(carte));
            return z != null ? z.NiveauMin : carte.Niveau;
        }

        /// <summary>Id de quête du monstre d'index dans la zone
        /// (alignement Combat -> Quêtes, sanctuaire inclus).</summary>
        public static string IdQueteMonstre(ZoneElementaireMondeT4 carte,
                                           int index)
        {
            var z = DefinitionsQuetesT4.ZoneParId(ZoneQuete(carte));
            if (z == null || z.Monstres == null || z.Monstres.Length == 0)
                return "";
            int i = ((index % z.Monstres.Length) + z.Monstres.Length)
                    % z.Monstres.Length;
            return z.Monstres[i];
        }

        /// <summary>Collecte de quête hors matériaux de forge, par
        /// zone (objectifs Collecter de la chaîne sans source
        /// récolte/butin matériau).</summary>
        public static string CollecteQuete(string zoneQuete) =>
            zoneQuete switch
            {
                "elem_foret_profonde" => "seve",
                "clairiere_seve" => "seve",
                "elem_braise" => "carapace",
                "elem_brume" => "herbe_brume",
                _ => "",
            };

        /// <summary>Butin aligné quête : sources Acte II de la zone
        /// en rotation + collecte spéciale. Élites/boss gardent leur
        /// garanti du lot Combat (palier+1 / palier 6).</summary>
        static (string, float)[] ButinAligne(
            ZoneElementaireMondeT4 carte, int index)
        {
            var sources = MateriauxT4.SourcesZone(ZoneQuete(carte));
            var butin = new List<(string, float)>();
            if (sources.Count > 0)
            {
                butin.Add((sources[index % sources.Count].MateriauId,
                           0.35f));
                if (sources.Count > 1)
                    butin.Add((sources[(index + 1) % sources.Count]
                                   .MateriauId, 0.12f));
            }
            string collecte = CollecteQuete(ZoneQuete(carte));
            if (collecte.Length > 0) butin.Add((collecte, 0.45f));
            return butin.ToArray();
        }


        /// <summary>Index d'espèce du pack : famille nommée entre
        /// parenthèses dans la note de l'ancrage Monde, sinon
        /// rotation par pack (jamais par individu).</summary>
        static int IndexEspecePack(CarteElementaireDefT4 defCarte,
            AncrageT4 ancrage, int packIndex)
        {
            string note = ancrage.Note ?? "";
            int debut = note.IndexOf('(');
            int fin = debut >= 0 ? note.IndexOf(')', debut) : -1;
            if (debut >= 0 && fin > debut + 1)
            {
                string famille = note.Substring(
                    debut + 1, fin - debut - 1).Trim();
                for (int i = 0; i < defCarte.Monstres.Length; i++)
                    if (defCarte.Monstres[i].Famille == famille)
                        return i;
            }
            int n = defCarte.Monstres.Length;
            return ((packIndex % n) + n) % n;
        }

        Dictionary<string, Transform> Ancrages(
            ZoneElementaireMondeT4 carte)
        {
            var d = new Dictionary<string, Transform>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.ZoneId == carte.ZoneId) d[a.Nom] = a.transform;
            return d;
        }

        PresentateurVfxT2 Vfx(JoueurT1 joueur)
        {
            var vfx3 = joueur.GetComponent<PresentateurVfxT3>();
            if (vfx3 != null) return vfx3.T2;
            return joueur.GetComponent<PresentateurVfxT2>();
        }

        /// <summary>Passif de spécialisation en équivalence à la pose
        /// (voir en-tête) : dégâts de sorts cible + affinité
        /// d'accordage, dégâts reçus réduits.</summary>
        static void AppliquerSpecialisation(DefinitionMonstreT2 def,
                                            JoueurT1 joueur)
        {
            var ext = joueur.GetComponent<ExtensionSpecialisationT4>();
            if (ext == null || ext.Gestion.Branche == null) return;
            string element = "";
            var ext3 = joueur.GetComponent<ExtensionJoueurT3>();
            var ext2 = joueur.GetComponent<ExtensionJoueurT2>();
            if (ext3 != null && ext3.enabled) element = ext3.ElementCoupArme;
            else if (ext2 != null && ext2.enabled)
                element = ext2.ElementCoupArme;
            float mult = ext.Gestion.MultiplicateurDegats("target",
                                                          element);
            if (mult > 1.001f)
                def.PvMax = Mathf.Max(1,
                    Mathf.RoundToInt(def.PvMax / mult));
            def.Degats = ext.Gestion.AppliquerDegatsRecus(def.Degats);
        }

        GameObject PoserMonstre(DefinitionMonstreT2 def, Vector3 pos,
                                JoueurT1 joueur, string prefixe,
                                List<GameObject> liste)
        {
            var go = new GameObject(prefixe + "_" + def.IdEffectif);
            go.transform.SetParent(transform, false);
            go.transform.position = pos + Vector3.up * 0.1f;
            go.AddComponent<DirectionalSpriteAnimator>();
            go.AddComponent<MonstreT2>().Initialiser(def, joueur,
                                                     Vfx(joueur));
            liste.Add(go);
            return go;
        }

        /// <summary>Pose packs + élite + boss de la carte aux ancrages
        /// Monde. bossDejaVaincu : pas de réapparition (sauf contrat
        /// actif, décidé par le pont). Cartes donjon : le boss passe
        /// par la session donjon, pas par la pose libre.</summary>
        public void PoserCarte(JoueurT1 joueur, bool eprouve,
                               bool bossDejaVaincu)
        {
            RetirerCarte();
            if (joueur == null) return;
            var carte = DonneesMondeT4.ParId(carteId);
            var defCarte = CatalogueElementaireT4.Carte(carteId);
            if (carte == null || defCarte == null)
            {
                Debug.LogError("[T4/Intégration] Carte inconnue : "
                               + carteId);
                return;
            }
            var ancrages = Ancrages(carte);
            int niveau = NiveauQuete(carte);
            bool donjon = DonjonDeCarte(carteId) != null;
            int poses = 0, index = 0;

            // Packs : 3 par ancrage, UNE seule espèce par pack
            // (Dave 2026-12-17 : « animaux trop partout et
            // mêlangés »). Avant, l'index global cyclait les
            // familles à chaque individu : loup + loutre + slime
            // dans le même pack. L'espèce vient de la note de
            // l'ancrage (« Loup des neiges (loup)… »), donc chaque
            // territoire garde son habitat logique. Donjon Godot :
            // un pack sur deux en élites.
            int packIndex = 0;
            foreach (var a in carte.Ancrages)
            {
                if (a.Type != TypeAncrage.Monstre
                    || a.Nom == "monstres_elite") continue;
                if (!ancrages.TryGetValue(a.Nom, out var centre))
                {
                    Debug.LogError("[T4/Intégration] Ancrage pack "
                                   + "absent : " + a.Nom
                                   + " (relancer le builder T4).");
                    continue;
                }
                bool elite = carte.Cible == "donjon"
                             && packIndex % 2 == 1;
                int espece = IndexEspecePack(defCarte, a, packIndex);
                for (int i = 0; i < 3; i++, index++)
                {
                    var def = CatalogueElementaireT4.CreerMonstre(
                        defCarte, espece, elite, eprouve, niveau);
                    def.ButinChance = ButinAligne(carte, index);
                    AppliquerSpecialisation(def, joueur);
                    // Z1 : laisse courte, les territoires restent
                    // séparés (patrouille locale 3,5 m déjà).
                    if (carteId == "hiver")
                    {
                        def.RayonLaisse = 12f;
                        def.RayonAggro = Mathf.Min(
                            def.RayonAggro, 5.5f);
                    }
                    float angle = i * Mathf.PI * 2f / 3f;
                    var pos = centre.position + new Vector3(
                        Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.8f;
                    PoserMonstre(def, pos, joueur, "MonstreElementaire",
                                 _poses);
                    poses++;
                }
                packIndex++;
            }

            // Élite gardienne de la gate / de l'arène (niveau +2).
            if (ancrages.TryGetValue("monstres_elite", out var ancreElite))
            {
                var def = CatalogueElementaireT4.CreerEliteGate(
                    defCarte, eprouve, niveau);
                AppliquerSpecialisation(def, joueur);
                PoserMonstre(def, ancreElite.position, joueur,
                             "EliteGate", _poses);
                poses++;
            }
            else Debug.LogError("[T4/Intégration] Ancrage élite absent "
                                + "sur " + carteId + ".");

            // Boss de branche / Gardien du Cœur (stats Godot exactes).
            bool bossPose = false;
            if (!donjon && !string.IsNullOrEmpty(defCarte.BossNom)
                && !bossDejaVaincu)
            {
                string nomAncrage = null;
                foreach (var a in carte.Ancrages)
                    if (a.Type == TypeAncrage.Boss) nomAncrage = a.Nom;
                if (nomAncrage != null
                    && ancrages.TryGetValue(nomAncrage, out var ancreBoss))
                {
                    var def = CatalogueElementaireT4.CreerBoss(defCarte,
                                                               eprouve);
                    AppliquerSpecialisation(def, joueur);
                    var go = PoserMonstre(def, ancreBoss.position, joueur,
                                          "BossElementaire", _poses);
                    go.AddComponent<BossElementaireT4>()
                      .Initialiser(defCarte, joueur, Vfx(joueur), eprouve);
                    bossPose = true;
                    poses++;
                }
                else Debug.LogError("[T4/Intégration] Ancrage boss "
                                    + "absent sur " + carteId + ".");
            }
            else if (!string.IsNullOrEmpty(defCarte.BossNom)
                     && bossDejaVaincu && !donjon)
                Debug.Log("[T4/Intégration] " + defCarte.BossNom
                          + " déjà vaincu : arène vide.");

            if (!string.IsNullOrEmpty(defCarte.Gate))
                EvenementsCombatT4.PublierGate(new GateElementaireT4
                {
                    CarteId = defCarte.Id, GateId = defCarte.Gate,
                    AccordageRequis =
                        CatalogueElementaireT4.AccordageGate(defCarte),
                    ElementRequis = ElementGate(defCarte.Gate),
                    FlagGodot = defCarte.FlagGate, Ouverte = false,
                });
            EvenementsCombatT4.PublierCarte(new CarteElementaireT4
            {
                CarteId = defCarte.Id, NomCarte = defCarte.Nom,
                Village = defCarte.Village, ElementId = defCarte.Element,
                Niveau = niveau, PalierMateriaux = defCarte.Palier,
                Branche = defCarte.EstBranche,
                Cible = defCarte.Cible ?? "",
                NombreMonstres = poses, BossPose = bossPose,
                Eprouve = eprouve,
            });
            Debug.Log("[T4/Intégration] " + carte.Nom + " (niv. quête "
                      + niveau + ") : " + poses
                      + " monstre(s)/élite/boss aux ancrages Monde"
                      + (eprouve ? " (Éprouvé)" : "")
                      + (donjon ? ", boss via donjon" : "") + ".");
        }

        static string ElementGate(string gate) => gate switch
        {
            "glace" => "eau",
            "ronces" => "feu",
            "brume" => "ombre",
            "rocher" => "terre",
            _ => "neutre",
        };

        /// <summary>Donjon ancré sur cette carte, ou null.</summary>
        public static DonjonDefT4 DonjonDeCarte(string idCarte)
        {
            foreach (var d in CatalogueDonjonsT4.Donjons)
                if (d.CarteBossId == idCarte) return d;
            return null;
        }

        /// <summary>Pose une aile de donjon (3 monstres de la carte
        /// source, niveau quête de la branche d'ancrage, scaling
        /// groupe) aux ancrages packs de la branche. Retourne le
        /// nombre posé ; le pont suit les morts pour terminer
        /// l'aile.</summary>
        public int PoserAileDonjon(SessionDonjonT4 session, int aileIndex,
                                   JoueurT1 joueur, bool eprouve)
        {
            var carte = DonneesMondeT4.ParId(carteId);
            if (carte == null || session == null || !session.Ouverte)
                return 0;
            var aile = session.Donjon.Ailes[aileIndex];
            var carteSource = CatalogueElementaireT4.Carte(
                aile.CarteSourceId);
            var ancrages = Ancrages(carte);
            var packs = new List<string>();
            foreach (var a in carte.Ancrages)
                if (a.Type == TypeAncrage.Monstre
                    && a.Nom != "monstres_elite") packs.Add(a.Nom);
            if (packs.Count == 0) return 0;
            string ancrage = packs[Mathf.Min(aileIndex * 2,
                                             packs.Count - 1)];
            if (!ancrages.TryGetValue(ancrage, out var centre)) return 0;
            int niveau = NiveauQuete(carte);
            int poses = 0;
            for (int i = 0; i < 3; i++)
            {
                var def = CatalogueElementaireT4.CreerMonstre(
                    carteSource, aileIndex * 3 + i, i == 2, eprouve,
                    niveau);
                // Zone quête = branche d'ancrage (contrats), id de
                // quête de la carte source gardé.
                def.ZoneId = carteId;
                def.ButinChance = ButinAligne(carte, aileIndex * 3 + i);
                CatalogueDonjonsT4.AppliquerScalingGroupe(
                    def, session.TailleGroupe);
                AppliquerSpecialisation(def, joueur);
                float angle = i * Mathf.PI * 2f / 3f;
                var pos = centre.position + new Vector3(
                    Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 2.4f;
                PoserMonstre(def, pos, joueur,
                             "MonstreDonjon_" + aile.Id, _posesDonjon);
                poses++;
            }
            Debug.Log("[T4/Intégration] Donjon " + session.Donjon.Nom
                      + " — aile " + aile.Nom + " (" + aile.Element
                      + ") : " + poses + " monstre(s), groupe x"
                      + session.TailleGroupe + ". " + aile.Mecanique);
            return poses;
        }

        /// <summary>Boss final de donjon à l'ancrage boss (Tombe/
        /// Fournaise) ou élite (Carrière/Champs promus, répétable).</summary>
        public bool PoserBossDonjon(SessionDonjonT4 session,
                                    JoueurT1 joueur, bool eprouve)
        {
            var carte = DonneesMondeT4.ParId(carteId);
            if (carte == null || session == null || !session.Ouverte)
                return false;
            var ancrages = Ancrages(carte);
            string nomAncrage = "monstres_elite";
            foreach (var a in carte.Ancrages)
                if (a.Type == TypeAncrage.Boss) nomAncrage = a.Nom;
            if (!ancrages.TryGetValue(nomAncrage, out var ancre))
                return false;
            var def = session.CreerBossFinal(eprouve);
            def.ZoneId = carteId;
            AppliquerSpecialisation(def, joueur);
            var go = PoserMonstre(def, ancre.position, joueur,
                                  "BossDonjon", _posesDonjon);
            var carteBoss = CatalogueElementaireT4.Carte(
                session.Donjon.CarteBossId);
            if (carteBoss != null
                && !string.IsNullOrEmpty(carteBoss.BossNom))
                go.AddComponent<BossElementaireT4>()
                  .Initialiser(carteBoss, joueur, Vfx(joueur), eprouve);
            Debug.Log("[T4/Intégration] Donjon " + session.Donjon.Nom
                      + " : boss final " + def.NomAffiche + " posé.");
            return true;
        }

        public void RetirerDonjon()
        {
            foreach (var go in _posesDonjon)
                if (go != null) Destroy(go);
            _posesDonjon.Clear();
        }

        public void RetirerCarte()
        {
            foreach (var go in _poses)
                if (go != null) Destroy(go);
            _poses.Clear();
            RetirerDonjon();
            // Adds de boss invoqués sur la carte précédente.
            foreach (var m in FindObjectsByType<MonstreT2>(
                         FindObjectsSortMode.None))
                if (m.EstAddBoss) Destroy(m.gameObject);
        }
    }
}
