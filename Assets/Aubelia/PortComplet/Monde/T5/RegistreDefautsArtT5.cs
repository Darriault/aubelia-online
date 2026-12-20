// Aubelia Online — T5 Monde/Perf/Durcissement : registre
// priorisé des défauts d'art restants, consolidé des défauts
// nommés T1-T4 + fondations (SUIVI-JALONS, docs t1-t4).
// Règle Dave : aucun design par code — chaque correctif est
// une image/un modèle au niveau des références (Corepunk,
// Ragnarok/RO3, Drakantos, aubergiste ancre), comparé côte à
// côte et relu en zoom AVANT livraison ; le code ne fait que
// découper/aligner/ancrer/intégrer. Priorité = impact sur le
// verdict de Dave en Play, pas facilité.
namespace Aubelia.PortComplet.Monde.T5
{
    public sealed class DefautArtT5
    {
        public string Id;
        public int Priorite;      // 0 = bloque le verdict
        public string Defaut;
        public string Correctif;  // image / sculpture, jamais code
        public string PreuveExigee;
        public string LotProprietaire;
    }

    public static class RegistreDefautsArtT5
    {
        static DefautArtT5 D(string id, int p, string d,
            string c, string preuve, string lot) =>
            new DefautArtT5 { Id = id, Priorite = p, Defaut = d,
                Correctif = c, PreuveExigee = preuve,
                LotProprietaire = lot };

        public static readonly DefautArtT5[] Tous =
        {
            D("perso-3d-sculpture", 0,
              "Personnages 3D sous le niveau des sprites : " +
              "silhouette élancée 6,2 têtes (sprites 3,4-5,0), " +
              "visage texture illisible en zoom, mains sans " +
              "doigts, pièces de kit extrudées minces de " +
              "profil, frange magenta Braise, sphère ventre",
              "Sculpture Blender/ZBrush ou image->3D aux " +
              "designs Godot, ancre aubergiste d'abord ; " +
              "repli sprites assumé si Dave tranche ainsi",
              "Planche sprite vs 3D 4 directions + zoom " +
              "visages, verdict Dave avant série PNJ/monstres",
              "Personnages"),
            D("pnj-corps", 0,
              "PNJ sans corps sauf l'aubergiste (7 PNJ T1, " +
              "donneurs T2-T4 en ancrages/repli)",
              "Corps au style aubergiste pour chaque PNJ " +
              "nommé, bulles de dialogue, près des maisons",
              "Planche PNJ vs ancre, zoom visage par PNJ",
              "Personnages/Combat"),
            D("arbres-volumetriques", 1,
              "Arbres en images croisées teintées / feuillage " +
              "procédural « bulles lime » : pas de modèles 3D " +
              "au niveau Corepunk (défaut prototype hérité)",
              "Arbres volumétriques en modèles/images : " +
              "troncs, canopées en masses, ombres de contact, " +
              "palette olive verrouillée",
              "Comparaison côte à côte Corepunk + capture " +
              "forêt/ville, saturation mesurée",
              "Monde"),
            D("sols-branches", 2,
              "Art P1 livré : 12 sols de branches dédiés en " +
              "images peintes tuilables (SolsBranches/). " +
              "Reste : motif répété visible au tuilage sur " +
              "les branches à motif fort (crevasse, " +
              "carrière, sanctuaire), à juger en Play",
              "Si Dave le voit en Play : variantes de tuile " +
              "par branche générées en images, splat renforcé",
              "Capture Play par branche, zoom sol, " +
              "comparaison planche Art P1",
              "Monde"),
            D("maisons-elementaires", 2,
              "Art P1 livré : volumes Corepunk retexturés " +
              "mur/toit dédiés par élément + designs 3/4. " +
              "Reste : silhouettes génériques (même volume " +
              "partout), fondation/cheminée en texture mur",
              "Maison/auberge/forge sculptées par village " +
              "si Dave veut des silhouettes propres",
              "Capture Play village par élément vs planche " +
              "Art P1, chemin devant chaque porte",
              "Monde"),
            D("vfx-strips-3d", 1,
              "142 strips VFX Godot validés non portés en " +
              "3D/particules au même niveau ; présentateurs " +
              "au placement correct mais art de repli",
              "Effets refaits en images/particules au niveau " +
              "des strips, placement Torebia/RO3 inchangé",
              "GIF monstre cible visible par sort, planche " +
              "4 directions au pic, frame par frame",
              "Combat"),
            D("boss-monstres-art", 1,
              "Monstres/boss art de repli ou reséquencé " +
              "(35-50), boss élémentaires et Mines en " +
              "silhouettes existantes",
              "Bestiaire/boss en images/modèles au style " +
              "ancre, télégraphes lisibles",
              "Planche bestiaire/boss vs références, GIF boss",
              "Combat/Personnages"),
            D("interieurs-scenes", 2,
              "Art P2 livré : intérieurs auberge (salle + " +
              "chambre) et forge (atelier + réserve) en " +
              "scènes séparées, designs images, battant " +
              "physique, PNJ/ancrages, portails ville. " +
              "Reste : taverne/mairie/maison/musée, " +
              "chargement de scène à l'intégration",
              "Même méthode images pour les autres " +
              "bâtiments si Dave le demande",
              "Play caméra basse, traversée GIF porte -> " +
              "intérieur, captures vs planches Art P2",
              "Monde"),
            D("supports-mines", 2,
              "Art P2 livré : voie ballastée image + rails " +
              "en profil, wagonnet ouvert chargé sur roues " +
              "image, échelle image + relief + poulie, cage " +
              "image 4 faces + contrepoids, levier/coffre. " +
              "Reste : voie en pente réelle (couloirs plats), " +
              "filons/cristaux en rocher teinté",
              "Pente de voie si Dave la veut en Play ; " +
              "filons sculptés en images/modèles",
              "Planche Art P2 supports, capture Play Mines, " +
              "GIF wagonnet/échelle",
              "Monde/Physique"),
            D("sols-patchs-principales", 2,
              "Patchs des 6 sols principaux découpés d'une " +
              "carte peinte : motif répété au tuilage " +
              "(surtout pierre), netteté limitée au zoom",
              "Vrai sol tuile HQ par élément si Dave le " +
              "demande, généré en image",
              "Planche sols zoom, comparaison RO3",
              "Monde"),
            D("gate-volume", 2,
              "Art P2 livré : frames dessinées en 3 couches " +
              "en profondeur + masses rocher/buisson " +
              "volumétriques, limites naturelles visibles " +
              "le long des barrières, retirées à " +
              "l'ouverture. Reste : orientation face sud " +
              "héritée des frames Godot",
              "Frames 4 directions si Dave voit la carte " +
              "de profil en caméra basse",
              "GIF gate refus/ouverture, lecture en caméra " +
              "basse vs planche Art P2 gates",
              "Monde"),
            D("interface-art", 2,
              "Art d'interface à finir en images (pas de " +
              "rectangles de code), icônes d'équipement à " +
              "aligner sur pièces portées simplifiées",
              "Fenêtres Flyff/WoW obsidienne/or en images, " +
              "icônes même famille que kits portés",
              "Captures zoom lisibilité, contraste doux, " +
              "pièce par pièce",
              "Interface"),
            D("eau-pont-glace", 3,
              "Eau statique par endroits, pont de glace sans " +
              "art, gates 6/7 sans support Monde (T2)",
              "Eau/glace en images + physique réelle déjà " +
              "branchée",
              "GIF nage/glisse, bottes visibles",
              "Monde/Physique"),
            D("cinematique-finale", 3,
              "Cinématique d'ouverture à refaire avec assets " +
              "finaux et sons réels (audio actuel à remplacer)",
              "Cinématique épique fondus doux, personnages/" +
              "boss finaux, sons réels seulement",
              "Vidéo complète relue, comparaison cible",
              "Menus/Personnages"),
        };
    }
}
