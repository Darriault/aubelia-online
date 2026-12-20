// Aubelia Online — Port complet, lot Physique/Elements/Son.
// Persistance des flags de portes elementaires, sans toucher a la
// sauvegarde : Godot ecrit GameData.flags[flag]=true puis SaveManager.
// save_game() a l'ouverture (element_env.gd). Ici, la porte ecrit dans un
// registre injecte ; le lot sauvegarde/joueur branche son propre registre
// (ou ecoute FlagChange pour sauvegarder immediatement, comme Godot).
// Le registre de session par defaut n'est PAS persistant entre lancements :
// il sert aux scenes de test, et son instantane s'exporte/importe en
// liste de chaines (format neutre, serialisable par n'importe quel save).
using System;
using System.Collections.Generic;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    public interface IRegistreFlagsAubelia
    {
        bool Lire(string flag);
        void Ecrire(string flag, bool valeur);
        /// <summary>Declenche a chaque changement reel (point de sauvegarde).</summary>
        event Action<string, bool> FlagChange;
    }

    /// <summary>Instantane serialisable : flags vrais seulement, tries.</summary>
    [Serializable]
    public sealed class InstantaneFlagsAubelia
    {
        public List<string> FlagsVrais = new List<string>();
    }

    public sealed class RegistreFlagsSessionAubelia : IRegistreFlagsAubelia
    {
        readonly HashSet<string> _vrais = new HashSet<string>();

        public event Action<string, bool> FlagChange;

        public bool Lire(string flag)
            => !string.IsNullOrEmpty(flag) && _vrais.Contains(flag);

        public void Ecrire(string flag, bool valeur)
        {
            if (string.IsNullOrEmpty(flag)) return;
            bool change = valeur ? _vrais.Add(flag) : _vrais.Remove(flag);
            if (change) FlagChange?.Invoke(flag, valeur);
        }

        public InstantaneFlagsAubelia Exporter()
        {
            var liste = new List<string>(_vrais);
            liste.Sort(StringComparer.Ordinal);
            return new InstantaneFlagsAubelia { FlagsVrais = liste };
        }

        /// <summary>Remplace l'etat par l'instantane (chargement de partie).</summary>
        public void Importer(InstantaneFlagsAubelia instantane)
        {
            _vrais.Clear();
            if (instantane?.FlagsVrais == null) return;
            foreach (var flag in instantane.FlagsVrais)
                if (!string.IsNullOrEmpty(flag)) _vrais.Add(flag);
        }

        public int NombreFlagsVrais => _vrais.Count;
    }

    /// <summary>
    /// Point d'acces session partage par les portes sans registre injecte.
    /// Le lot sauvegarde remplace <see cref="Courant"/> par son adaptateur
    /// avant de construire les scenes ; les portes deja posees gardent la
    /// reference recue a leur Configurer()/Awake().
    /// </summary>
    public static class RegistreFlagsPhysiqueAudio
    {
        public static IRegistreFlagsAubelia Courant { get; set; }
            = new RegistreFlagsSessionAubelia();
    }
}
