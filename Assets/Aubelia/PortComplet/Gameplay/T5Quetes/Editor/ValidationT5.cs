// Menu éditeur T5 (PC de Dave) : auto-test éveil/contrats/création/
// accessibilité/sauvegarde v5.
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T5Quetes.Editor
{
    public static class ValidationT5
    {
        [MenuItem("Aubelia/T5/Auto-test éveil-contrats-création-accessibilité-sauvegarde")]
        static void AutoTest() => Debug.Log(AutoTestT5.Executer());
    }
}
