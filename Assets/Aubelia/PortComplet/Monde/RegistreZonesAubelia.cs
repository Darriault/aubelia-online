// Registre data-driven de TOUTES les zones Godot à porter dans Unity.
// Source auditée le 2026-12-15 : ~/workspace/mmorpg-3d-godot
// (scenes/*.tscn, scripts/town|abords|forest|zones_elementaires|mines.gd).
// Graphe Godot vérifié : ville -> Abords -> forêt -> Falaises (quête
// araignee_canopees) / Crypte / zones élémentaires ; raccourci forêt->ville.
// Élémentaires : ORDER hiver>foret_profonde>braise>brume>pierre>coeur,
// 12 branches rattachées par paires, gates element_env, niveaux 20-44.
// Mines : 1-50, boss-gate aux étages 10/20/30/40/50.
// Prontera (F6) reste une ville ALTERNATIVE séparée : ne remplace pas la
// ville F5 sans verdict de Dave en jeu.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Monde.T1; // plan ville intermédiaire

namespace Aubelia.PortComplet.Monde
{
    public static class RegistreZonesAubelia
    {
        static SortieZone S(string id, string cible, string spawn, string gate = "", string msg = "")
            => new SortieZone(id, cible, spawn, gate, msg);
        static AncrageZone A(string nom, TypeAncrage t, float x, float z, string note = "", float yaw = 0f)
            => new AncrageZone(nom, t, new Vector3(x, 0f, z), note, yaw);

        public static readonly ZoneAubelia[] Toutes = Build();

        public static ZoneAubelia ParId(string id)
        {
            foreach (var z in Toutes) if (z.Id == id) return z;
            return null;
        }

        static ZoneAubelia[] Build()
        {
            var l = new List<ZoneAubelia>
            {
                new ZoneAubelia {
                    Id="ville", Nom="Ville d'Aubelia (F5)", Type=TypeZone.Ville, NiveauMin=1, NiveauMax=10,
                    Biome="place pavée, fontaine, maisons espacées avec cours", Element="", Village="",
                    SceneGodot="res://scenes/town.tscn",
                    TexturesSolGodot=new[]{"assets/sprites/vue34-batiments/ (sols peints ville HQ)"},
                    TexturesRouteGodot=new[]{"chemins beige clair larges organiques devant chaque porte"},
                    MusiqueCible="mus_ville_village-consort", AmbianceCible="amb_marche + amb_fontaine",
                    Sorties=new[]{ S("ville_vers_abords","abords","spawn_depuis_ville") },
                    Ancrages=new[]{
                        A("spawn_joueur",TypeAncrage.SpawnJoueur,0.5f,-4.5f,"aligné ConstruireSceneCorepunk.PositionSpawnJoueur"),
                        A("pnj_aubergiste",TypeAncrage.Pnj,PlanVilleVasteT1.PnjAubergiste.x,PlanVilleVasteT1.PnjAubergiste.y,"ancre de style, aligné DonneesAncragesT1 ville intermédiaire"),
                        A("pnj_forgeron",TypeAncrage.Pnj,11.6f,0.8f), A("pnj_marchand",TypeAncrage.Pnj,9.6f,3.6f),
                        A("pnj_maire",TypeAncrage.Pnj,PlanVilleVasteT1.PnjMaire.x,PlanVilleVasteT1.PnjMaire.y,"aligné DonneesAncragesT1 ville intermédiaire"), A("portail_abords",TypeAncrage.Portail,PlanVilleVasteT1.PorteSud.x,PlanVilleVasteT1.PorteSud.y,"porte sud forteresse, chemin continu sans rond ni teleporteur"),
                        A("poi_fontaine",TypeAncrage.PointInteret,-4.5f,3f,"fontaine physique existante"),
                    },
                    EtatUnity="existant partiel: Corepunk3D (5 bâtiments volumétriques + fontaine), à étendre",
                },
                new ZoneAubelia {
                    Id="ville_prontera", Nom="Prontera (F6, séparée)", Type=TypeZone.VilleAlternative, NiveauMin=1, NiveauMax=10,
                    Biome="grande ville Prontera repeinte, sols HQ", Element="", Village="",
                    SceneGodot="res://scenes/town_prontera.tscn",
                    TexturesSolGodot=new[]{"assets/sprites/prontera-3d/","assets/sprites/batiments-prontera/"},
                    TexturesRouteGodot=new[]{"avenues pavées larges"},
                    MusiqueCible="mus_ville_village-consort", AmbianceCible="amb_marche",
                    Sorties=new[]{ S("prontera_vers_abords","abords","spawn_depuis_ville") },
                    Ancrages=new[]{ A("spawn_joueur",TypeAncrage.SpawnJoueur,0f,-10f), A("portail_abords",TypeAncrage.Portail,0f,-18f) },
                    EtatUnity="a_construire (scène séparée, jamais remplacement F5 sans verdict Dave)",
                },
                new ZoneAubelia {
                    Id="abords", Nom="Abords de la ville", Type=TypeZone.Champ, NiveauMin=1, NiveauMax=6,
                    Biome="champs ouverts, packs espacés, centre dégagé (règle RO3)", Element="", Village="",
                    SceneGodot="res://scenes/abords.tscn",
                    TexturesSolGodot=new[]{"herbe vert-jaune saturée en grandes plaques"},
                    TexturesRouteGodot=new[]{"chemin de terre beige ville->forêt, lisible en miniature"},
                    MusiqueCible="mus_exploration_pippin", AmbianceCible="amb_oiseaux + amb_vent",
                    Sorties=new[]{ S("abords_vers_ville","ville","spawn_joueur"), S("abords_vers_foret","foret","spawn_depuis_abords") },
                    Ancrages=new[]{
                        A("spawn_depuis_ville",TypeAncrage.SpawnJoueur,0f,14f), A("spawn_depuis_foret",TypeAncrage.SpawnJoueur,0f,-14f),
                        A("monstres_slimes",TypeAncrage.Monstre,-8f,2f,"slimes de sève, pack espacé"),
                        A("monstres_lapins",TypeAncrage.Monstre,8f,-2f,"lapins des prés"),
                        A("monstres_scarabees",TypeAncrage.Monstre,6f,8f,"scarabées des champs"),
                        A("portail_ville",TypeAncrage.Portail,0f,16f), A("portail_foret",TypeAncrage.Portail,0f,-16f),
                    },
                    EtatUnity="a_construire (tranche 1 avec ville+forêt)",
                },
                new ZoneAubelia {
                    Id="foret", Nom="Forêt et rivière", Type=TypeZone.Foret, NiveauMin=5, NiveauMax=15,
                    Biome="forêt éclaircie pour combattre, rivière, cascade, vanne", Element="", Village="",
                    SceneGodot="res://scenes/forest.tscn",
                    TexturesSolGodot=new[]{"assets/sprites/vue34-nature/","assets/sprites/vegetation-lisse/"},
                    TexturesRouteGodot=new[]{"sentiers de terre larges, jamais coincé"},
                    MusiqueCible="mus_exploration_pippin", AmbianceCible="amb_riviere + amb_oiseaux",
                    Sorties=new[]{
                        S("foret_vers_abords","abords","spawn_depuis_foret"),
                        S("foret_vers_ville_raccourci","ville","spawn_joueur"),
                        S("foret_vers_falaises","falaises","spawn_gate","quete:araignee_canopees",
                          "Les toiles de l'araignée des canopées bloquent le passage des falaises."),
                        S("foret_vers_crypte","crypte","spawn_gate","","La clé de brume tourne toute seule… tu descends dans la Crypte."),
                        S("foret_vers_elementaire","elem_hiver","spawn_ouest"),
                    },
                    Ancrages=new[]{
                        A("spawn_depuis_abords",TypeAncrage.SpawnJoueur,0f,16f),
                        A("monstres_loups_berges",TypeAncrage.Monstre,-10f,-4f,"loups des berges + alpha"),
                        A("monstres_gobelins",TypeAncrage.Monstre,10f,4f,"gobelin guetteur/ramasseur"),
                        A("boss_araignee_canopees",TypeAncrage.Boss,0f,-12f,"gate Falaises"),
                        A("poi_riviere",TypeAncrage.PointInteret,-14f,0f,"eau physique: nage, courant"),
                        A("portail_abords",TypeAncrage.Portail,0f,18f), A("portail_falaises",TypeAncrage.Portail,12f,-16f),
                        A("portail_crypte",TypeAncrage.Portail,-12f,-16f), A("portail_elementaire",TypeAncrage.Portail,0f,-18f),
                    },
                    EtatUnity="existant partiel: nature Corepunk (arbres procéduraux = défaut à remplacer)",
                },
                new ZoneAubelia {
                    Id="falaises", Nom="Falaises de brume", Type=TypeZone.Champ, NiveauMin=12, NiveauMax=20,
                    Biome="falaises, brume, limites naturelles", Element="", Village="",
                    SceneGodot="res://scenes/falaises.tscn",
                    TexturesSolGodot=new[]{"assets/sprites/decorations-vague1/ + vague2/ (falaises volumétriques)"},
                    TexturesRouteGodot=new[]{"sentier de corniche"},
                    MusiqueCible="mus_exploration_pippin", AmbianceCible="amb_vent",
                    Sorties=new[]{ S("falaises_vers_foret","foret","spawn_depuis_abords") },
                    Ancrages=new[]{ A("spawn_gate",TypeAncrage.SpawnJoueur,0f,12f), A("portail_foret",TypeAncrage.Portail,0f,14f) },
                    EtatUnity="a_construire (tranche 2)",
                },
                new ZoneAubelia {
                    Id="crypte", Nom="Crypte", Type=TypeZone.Donjon, NiveauMin=12, NiveauMax=20,
                    Biome="donjon pierre, torches, brume", Element="ombre", Village="",
                    SceneGodot="res://scenes/crypte.tscn",
                    TexturesSolGodot=new[]{"assets/sprites/donjon-3d/"},
                    TexturesRouteGodot=new[]{"dalles de pierre humide"},
                    MusiqueCible="a_enregistrer (réel, jamais généré par code)", AmbianceCible="amb_vent + gouttes réelles",
                    Sorties=new[]{ S("crypte_vers_foret","foret","spawn_depuis_abords"), S("crypte_vers_mines","mines","spawn_etage_1") },
                    Ancrages=new[]{ A("spawn_gate",TypeAncrage.SpawnJoueur,0f,10f), A("portail_foret",TypeAncrage.Portail,0f,12f),
                                   A("portail_mines",TypeAncrage.Portail,0f,-12f) },
                    EtatUnity="a_construire (tranche 2)",
                },
                new ZoneAubelia {
                    Id="mines", Nom="Mines (étages 1-50)", Type=TypeZone.Mines, NiveauMin=10, NiveauMax=50,
                    Biome="galeries par tranche de 10, filons, boss-gate 10/20/30/40/50", Element="", Village="",
                    SceneGodot="res://scenes/mines.tscn (reconstruite par étage, GameData.mines_floor)",
                    TexturesSolGodot=new[]{"assets/sprites/mines-lisse/","assets/sprites/mines-var/"},
                    TexturesRouteGodot=new[]{"rails/planches, pierre de mine"},
                    MusiqueCible="a_enregistrer (réel)", AmbianceCible="gouttes + échos réels",
                    Sorties=new[]{ S("mines_vers_crypte","crypte","spawn_gate"),
                                   S("mines_etage_suivant","mines","spawn_etage_suivant","boss:tous_les_10_etages") },
                    Ancrages=new[]{ A("spawn_etage_1",TypeAncrage.SpawnJoueur,0f,10f),
                                   A("boss_tranche",TypeAncrage.Boss,0f,-10f,"étages 10/20/30/40/50"),
                                   A("portail_sortie",TypeAncrage.Portail,0f,12f) },
                    EtatUnity="a_construire (tranche 3, générateur par tranche, art en images)",
                },
            };

            // Intérieurs visitables (taverne multi-pièces etc.) — art Godot dédié.
            foreach (var (id, nom) in new[]{ ("interieur_auberge","Intérieur auberge"), ("interieur_taverne","Intérieur taverne"),
                    ("interieur_forge","Intérieur forge"), ("interieur_mairie","Intérieur mairie"),
                    ("interieur_maison","Intérieur maison"), ("interieur_musee","Intérieur musée") })
            {
                l.Add(new ZoneAubelia {
                    Id=id, Nom=nom, Type=TypeZone.Interieur, NiveauMin=0, NiveauMax=0,
                    Biome="intérieur visité, entrées/sorties par porte", Element="", Village="",
                    SceneGodot="scripts/interieur_sols.gd + assets/sprites/interieurs/mur_*",
                    TexturesSolGodot=new[]{"assets/sprites/interieurs/ (murs nord/sud/côté par bâtiment)"},
                    TexturesRouteGodot=new[]{"plancher bois"},
                    MusiqueCible="mus_auberge_teller-of-the-tales", AmbianceCible="amb_feu (foyer)",
                    Sorties=new[]{ S(id+"_vers_ville","ville","spawn_joueur") },
                    Ancrages=new[]{ A("spawn_porte",TypeAncrage.SpawnJoueur,0f,6f), A("portail_ville",TypeAncrage.Portail,0f,8f) },
                    EtatUnity="construit (2026-12-16, tournée Play et porte de sortie prouvées)",
                });
            }

            // 6 cartes élémentaires principales (données Godot exactes).
            AjouterElementaire(l,"elem_hiver","Val de Givre","Givreval",20,"eau","glace","town","sol_hiver","foret",null,"lac_miroir","crevasse_givre","elem_foret_profonde");
            AjouterElementaire(l,"elem_foret_profonde","Forêt profonde","Racinebasse",24,"nature","ronces","foret","sol_foret_profonde","elem_hiver",null,"clairiere_seve","nid_racines","elem_braise");
            AjouterElementaire(l,"elem_braise","Terres de braise","Cendrefour",28,"feu","brume","mines","sol_braise","elem_foret_profonde",null,"champs_cendre","fournaise_ancienne","elem_brume");
            AjouterElementaire(l,"elem_brume","Marais de brume","Voilebas",32,"ombre","rocher","foret","sol_brume","elem_braise",null,"tourbieres_voile","voile_perdu","elem_pierre");
            AjouterElementaire(l,"elem_pierre","Hautes-Pierres","Taillebasse",36,"terre","glace","mines","sol_pierre","elem_brume",null,"carriere_adamantite","tombe_tailleur","elem_coeur");
            AjouterElementaire(l,"elem_coeur","Cœur élémentaire","Seuil du Cœur",40,"lumiere","","mines","sol_coeur","elem_pierre",null,"jardins_aurore","sanctuaire_sept",null);

            // 12 branches (niveaux/gates Godot exacts; sols = repli teinté, défaut connu).
            AjouterBranche(l,"lac_miroir","Lac Miroir","Camp du Lac Miroir",22,"eau","","town","sol_hiver","elem_hiver");
            AjouterBranche(l,"crevasse_givre","Crevasse de Givre","Abri de la Crevasse",24,"eau","","town","sol_hiver","elem_hiver");
            AjouterBranche(l,"clairiere_seve","Clairière de Sève","Camp de la Sève",26,"nature","","foret","sol_foret_profonde","elem_foret_profonde");
            AjouterBranche(l,"nid_racines","Nid des Racines","Camp du Nid",28,"nature","ronces","foret","sol_foret_profonde","elem_foret_profonde");
            AjouterBranche(l,"champs_cendre","Champs de Cendre","Camp des Champs",30,"feu","","mines","sol_braise","elem_braise");
            AjouterBranche(l,"fournaise_ancienne","Fournaise Ancienne","Abri de la Fournaise",32,"feu","","mines","sol_braise","elem_braise");
            AjouterBranche(l,"tourbieres_voile","Tourbières du Voile","Camp des Tourbières",34,"ombre","","foret","sol_brume","elem_brume");
            AjouterBranche(l,"voile_perdu","Voile Perdu","Camp du Voile Perdu",36,"ombre","brume","foret","sol_brume","elem_brume");
            AjouterBranche(l,"carriere_adamantite","Carrière d'Adamantite","Camp de la Carrière",38,"terre","","mines","sol_pierre","elem_pierre");
            AjouterBranche(l,"tombe_tailleur","Tombe du Tailleur","Camp de la Tombe",40,"terre","","mines","sol_pierre","elem_pierre");
            AjouterBranche(l,"jardins_aurore","Jardins d'Aurore","Camp des Jardins",42,"lumiere","","mines","sol_coeur","elem_coeur");
            AjouterBranche(l,"sanctuaire_sept","Sanctuaire des Sept","Camp du Sanctuaire",44,"lumiere","","mines","sol_coeur","elem_coeur");

            return l.ToArray();
        }

        static void AjouterElementaire(List<ZoneAubelia> l, string id, string nom, string village, int niveau,
            string element, string gate, string ambient, string sol, string precedent, string _,
            string branche1, string branche2, string suivant)
        {
            var sorties = new List<SortieZone> {
                S(id+"_retour", precedent, precedent == "foret" ? "spawn_depuis_abords" : "spawn_est"),
                S(id+"_vers_"+branche1, "branche_"+branche1, "spawn_ouest"),
                S(id+"_vers_"+branche2, "branche_"+branche2, "spawn_ouest"),
            };
            if (suivant != null) sorties.Add(S(id+"_vers_suivant", suivant, "spawn_ouest", gate,
                "Gate élémentaire (" + gate + ") : accordage requis, comme Godot element_env."));
            l.Add(new ZoneAubelia {
                Id=id, Nom=nom, Type=TypeZone.Elementaire, NiveauMin=niveau, NiveauMax=niveau+4,
                Biome="carte élémentaire " + element + ", village " + village, Element=element, Village=village,
                SceneGodot="res://scenes/zones_elementaires.tscn (zone_id=" + id.Replace("elem_","") + ")",
                TexturesSolGodot=new[]{ "assets/sprites/zones-elementaires/"+sol+".png",
                                        "assets/sprites/zones-elementaires/"+sol+"_ext.png",
                                        "assets/sprites/zones-elementaires/village_"+sol.Replace("sol_","")+".png" },
                TexturesRouteGodot=new[]{"route du village " + village},
                MusiqueCible="a_enregistrer (réel)", AmbianceCible="ambient Godot: " + ambient,
                Sorties=sorties.ToArray(),
                Ancrages=new[]{ A("spawn_ouest",TypeAncrage.SpawnJoueur,-16f,0f), A("spawn_est",TypeAncrage.SpawnJoueur,16f,0f),
                                A("pnj_village",TypeAncrage.Pnj,0f,6f,village),
                                A("portail_retour",TypeAncrage.Portail,-18f,0f), A("portail_suivant",TypeAncrage.Portail,18f,0f),
                                A("boss_zone",TypeAncrage.Boss,10f,-8f) },
                EtatUnity="a_construire (tranche 4, sols Godot dédiés existent)",
            });
        }

        static void AjouterBranche(List<ZoneAubelia> l, string id, string nom, string village, int niveau,
            string element, string gate, string ambient, string solRepli, string parent)
        {
            l.Add(new ZoneAubelia {
                Id="branche_"+id, Nom=nom, Type=TypeZone.Branche, NiveauMin=niveau, NiveauMax=niveau+3,
                Biome="branche " + element + ", camp " + village, Element=element, Village=village,
                SceneGodot="res://scenes/zones_elementaires.tscn (zone_id=" + id + ")",
                TexturesSolGodot=new[]{ "REPLI TEINTÉ Godot: assets/sprites/zones-elementaires/"+solRepli+".png (défaut: art dédié à générer)" },
                TexturesRouteGodot=new[]{"sentier de camp"},
                MusiqueCible="a_enregistrer (réel)", AmbianceCible="ambient Godot: " + ambient,
                Sorties=new[]{ S("branche_"+id+"_retour", parent, "spawn_est", gate) },
                Ancrages=new[]{ A("spawn_ouest",TypeAncrage.SpawnJoueur,-12f,0f),
                                A("pnj_camp",TypeAncrage.Pnj,0f,5f,village), A("portail_retour",TypeAncrage.Portail,-14f,0f) },
                EtatUnity="a_construire (tranche 4; générer sol dédié, ne pas porter la teinte)",
            });
        }
    }
}
