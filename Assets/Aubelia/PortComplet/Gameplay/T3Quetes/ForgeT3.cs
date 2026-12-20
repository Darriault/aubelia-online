// Forge T3 — présentation complète par-dessus ForgeAubelia existante
// (formules Godot inchangées, hors lot) : table +1..+10 par pièce
// (chances, coûts matériaux/or, échec doux, lueur par palier), coût
// attendu probabiliste, accordages visibles (couleur de lueur réelle,
// élément, prix), progression des 6 kits cohérents 20->35. Logique pure.
// Lueurs = images existantes Resources/AubeliaForge/lueur_<couleur>.png,
// icônes = AubeliaItems/<id>.png : aucun design par code.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.InterfaceEquipement;

namespace Aubelia.PortComplet.Gameplay.T3Quetes
{
    public sealed class LigneForgeT3
    {
        public int Cible;            // +1..+10
        public int Chance;           // % de réussite
        public string MateriauId, MateriauNom, Famille, Source;
        public int Nombre, Or, Palier;
        public float AlphaLueur, EchelleLueur;
        public string PalierLueur;   // libellé visuel du palier de +
        public double TentativesAttendues => 100.0 / Chance;
    }

    public sealed class AccordageVisibleT3
    {
        public string Id, Nom, Element, Description;
        public string MateriauId, MateriauNom;
        public int Nombre, Or;
        public string LueurResources;  // AubeliaForge/lueur_<id>
        public bool Actif;
        public bool Disponible;        // débloqué + palier lame >= 2
        public string RaisonIndisponible = "";
    }

    public sealed class ResumeKitT3
    {
        public string KitId, KitNom, Matiere, Accent;
        public int PiecesPortees, PiecesPossedees, PiecesTotal;
        public int PlusMin, PlusMax;
        public double PlusMoyen;
        public List<string> Manquantes = new List<string>(); // ids non possédés
        public long OrAttenduProchainPalier;  // +1 sur chaque pièce possédée
        public long OrAttenduPlus10;          // tout le kit à +10 (attendu)
        public bool CompletPorte => PiecesPortees >= PiecesTotal;
    }

    public static class ForgeT3
    {
        /// <summary>Libellé visuel du palier de lueur (lecture joueur) :
        /// la lueur dessinée grandit à chaque +1 (alpha/échelle Godot).</summary>
        public static string PalierLueur(int plus) => plus switch
        {
            <= 0 => "aucune lueur",
            <= 3 => "lueur discrète",
            <= 6 => "lueur nette",
            <= 9 => "lueur vive",
            _ => "lueur éclatante (+10)",
        };

        /// <summary>Table complète +1..+10 d'une pièce, formules
        /// ForgeAubelia.CoutProchainPlus appliquées à chaque cible
        /// (vérifiée contre CoutProchainPlus dans l'auto-test).</summary>
        public static List<LigneForgeT3> TableComplete(string itemId)
        {
            var lignes = new List<LigneForgeT3>();
            var d = CatalogueItems.Def(itemId);
            if (d == null || !d.EstEquipement) return lignes;
            string famille = ForgeAubelia.FamilleMateriau(itemId);
            int palier = ForgeAubelia.PalierMateriau(d.Niveau);
            var materiau = MateriauxT3.ParFamillePalier(famille, palier);
            for (int cible = 1; cible <= ForgeAubelia.PlusMax; cible++)
            {
                int or = (int)Math.Round((20 + cible * cible * 6) *
                            (1.0 + d.Rarete * 0.6) * (1.0 + (palier - 1) * 0.35));
                lignes.Add(new LigneForgeT3
                {
                    Cible = cible,
                    Chance = ForgeAubelia.Chances[cible - 1],
                    MateriauId = materiau.Id, MateriauNom = materiau.Nom,
                    Famille = famille, Palier = palier,
                    Source = materiau.Source,
                    Nombre = 1 + (cible - 1) / 3 + d.Rarete,
                    Or = or,
                    AlphaLueur = ForgeAubelia.AlphaLueur(cible),
                    EchelleLueur = ForgeAubelia.EchelleLueur(cible),
                    PalierLueur = PalierLueur(cible),
                });
            }
            return lignes;
        }

        /// <summary>Coût attendu (or, matériaux) pour amener une pièce de
        /// son + actuel à la cible, échecs doux inclus : chaque tentative
        /// consomme le coût, réussite géométrique (1/chance).</summary>
        public static (long or, double materiaux) CoutAttendu(
            string itemId, int plusActuel, int cible = ForgeAubelia.PlusMax)
        {
            double or = 0, materiaux = 0;
            foreach (var l in TableComplete(itemId))
            {
                if (l.Cible <= plusActuel || l.Cible > cible) continue;
                or += l.Or * l.TentativesAttendues;
                materiaux += l.Nombre * l.TentativesAttendues;
            }
            return ((long)Math.Round(or), materiaux);
        }

        /// <summary>Tentative d'amélioration avec message T3 en noms
        /// d'affichage (le tirage reste ForgeAubelia, échec doux :
        /// pièce intacte, jamais de recul ni de destruction).</summary>
        public static string TenterAmelioration(ForgeAubelia forge,
            EtatInventaireEquipement etat, string itemId, double tirage = -1)
        {
            var cout = forge.CoutProchainPlus(itemId);
            string message = forge.TenterAmelioration(itemId, tirage);
            if (cout != null)
                message = message.Replace(cout.Materiau,
                                          MateriauxT3.NomAffiche(cout.Materiau));
            return message;
        }

        /// <summary>Les 4 accordages rendus visibles : couleur de lueur
        /// réelle sur la lame, élément, prix, état actif/disponible.</summary>
        public static List<AccordageVisibleT3> AccordagesVisibles(
            ForgeAubelia forge)
        {
            var liste = new List<AccordageVisibleT3>();
            foreach (var kv in ForgeAubelia.Accordages)
            {
                var a = kv.Value;
                var v = new AccordageVisibleT3
                {
                    Id = a.Id, Nom = a.Nom, Element = a.Element,
                    Description = a.Description,
                    MateriauId = a.Materiau,
                    MateriauNom = MateriauxT3.NomAffiche(a.Materiau),
                    Nombre = a.Nombre, Or = a.Or,
                    LueurResources = "AubeliaForge/lueur_" + a.Id,
                    Actif = forge.AccordageActuel == a.Id,
                };
                if (!forge.AccordageDebloque)
                    v.RaisonIndisponible =
                        "Accordages verrouillés (quête de Bram, niveau 8).";
                else if (forge.PalierLame < ForgeAubelia.PalierMinAccordage)
                    v.RaisonIndisponible =
                        $"Lame au palier {forge.PalierLame} : il faut le " +
                        $"palier {ForgeAubelia.PalierMinAccordage} pour accorder.";
                v.Disponible = v.RaisonIndisponible.Length == 0;
                liste.Add(v);
            }
            liste.Sort((x, y) => string.Compare(x.Id, y.Id,
                                                StringComparison.Ordinal));
            return liste;
        }

        public static string TenterAccordage(ForgeAubelia forge,
                                             string accordageId)
        {
            string message = forge.TenterAccordage(accordageId);
            if (ForgeAubelia.Accordages.TryGetValue(accordageId ?? "", out var a))
                message = message.Replace(a.Materiau,
                                          MateriauxT3.NomAffiche(a.Materiau));
            return message;
        }

        // ---- Kits cohérents : progression 20->35 ----
        // Catalogue existant : 6 kits × 11 pièces, niveaux 1-17. Aucune
        // pièce nouvelle inventée : la progression 20-35 = compléter UN
        // kit cohérent (même matière/deux tons/un accent, règle Dave),
        // monter ses + (lueur), accorder la lame. Un kit 20-35 nouveau
        // demanderait des images de Dave (limite nommée).
        public static ResumeKitT3 ResumeKit(string kitId,
            EtatInventaireEquipement etat, ForgeAubelia forge)
        {
            KitDef def = null;
            foreach (var k in CatalogueItems.Kits) if (k.Id == kitId) def = k;
            var r = new ResumeKitT3
            {
                KitId = kitId,
                KitNom = def != null ? def.Nom : kitId,
                Matiere = def != null ? def.Matiere : "",
                Accent = def != null ? def.Accent : "",
                PlusMin = ForgeAubelia.PlusMax, PlusMax = 0,
            };
            double sommePlus = 0, orProchain = 0, orPlus10 = 0;
            foreach (var piece in CatalogueItems.DuKit(kitId))
            {
                r.PiecesTotal++;
                bool portee = etat.Porte(piece.Id);
                bool possedee = portee || etat.Compte(piece.Id) > 0;
                if (portee) r.PiecesPortees++;
                if (!possedee) { r.Manquantes.Add(piece.Id); continue; }
                r.PiecesPossedees++;
                int plus = etat.Plus(piece.Id);
                r.PlusMin = Math.Min(r.PlusMin, plus);
                r.PlusMax = Math.Max(r.PlusMax, plus);
                sommePlus += plus;
                orPlus10 += CoutAttendu(piece.Id, plus).or;
                if (plus < ForgeAubelia.PlusMax)
                {
                    var ligne = TableComplete(piece.Id)[plus]; // cible +1
                    orProchain += ligne.Or * ligne.TentativesAttendues;
                }
            }
            if (r.PiecesPossedees == 0) r.PlusMin = 0;
            r.PlusMoyen = r.PiecesPossedees > 0
                ? sommePlus / r.PiecesPossedees : 0;
            r.OrAttenduProchainPalier = (long)Math.Round(orProchain);
            r.OrAttenduPlus10 = (long)Math.Round(orPlus10);
            return r;
        }

        public static List<ResumeKitT3> TousKits(
            EtatInventaireEquipement etat, ForgeAubelia forge)
        {
            var liste = new List<ResumeKitT3>();
            foreach (var k in CatalogueItems.Kits)
                liste.Add(ResumeKit(k.Id, etat, forge));
            return liste;
        }

        /// <summary>Kit porté dominant (cohérence visuelle) + conseil
        /// court : compléter le kit plutôt que mélanger les matières.</summary>
        public static string ConseilKit(EtatInventaireEquipement etat,
                                        ForgeAubelia forge)
        {
            ResumeKitT3 meilleur = null;
            foreach (var r in TousKits(etat, forge))
                if (meilleur == null || r.PiecesPortees > meilleur.PiecesPortees)
                    meilleur = r;
            if (meilleur == null || meilleur.PiecesPortees == 0)
                return "Équipe un kit complet cohérent (même matière, " +
                       "deux tons, un accent) plutôt qu'un mélange.";
            if (meilleur.CompletPorte)
                return $"Kit {meilleur.KitNom} complet porté " +
                       $"(+ moyen {meilleur.PlusMoyen:0.0}) : monte les + " +
                       "de façon égale, la lueur grandira en ensemble.";
            return $"Kit {meilleur.KitNom} : {meilleur.PiecesPortees}/" +
                   $"{meilleur.PiecesTotal} pièces portées, " +
                   $"{meilleur.Manquantes.Count} manquante(s) — complète " +
                   "le kit avant de mélanger les matières.";
        }
    }
}
