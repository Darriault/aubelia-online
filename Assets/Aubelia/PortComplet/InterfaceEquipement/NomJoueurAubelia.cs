// Nom d'affichage joueur unique (audit interface 2026-12-16 : les ids
// bruts "minerai_argent_lunaire" / "potion_sante" s'affichaient tels
// quels dans l'inventaire et la forge T1). Un seul point de nommage :
// catalogue equipement, materiaux T3 + annexes (MateriauxT3.NomAffiche,
// deja corrige cote T3), et pour un id inconnu une forme lisible
// (underscores retires, capitale) plutot que l'id technique — jamais
// un nom de contenu invente, juste l'id rendu lisible.
using Aubelia.PortComplet.Gameplay.T3Quetes;

namespace Aubelia.PortComplet.InterfaceEquipement
{
    public static class NomJoueurAubelia
    {
        public static string Nom(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string nom = MateriauxT3.NomAffiche(id);
            if (nom != id) return nom;
            // Id inconnu des catalogues : "objet_de_quete" -> "Objet de
            // quete" (lisible, pas d'id brut a l'ecran).
            string lisible = id.Replace('_', ' ').Trim();
            if (lisible.Length == 0) return id;
            return char.ToUpperInvariant(lisible[0]) + lisible.Substring(1);
        }
    }
}
