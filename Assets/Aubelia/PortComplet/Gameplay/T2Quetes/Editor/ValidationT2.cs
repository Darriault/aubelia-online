// Menu éditeur T2 (PC de Dave) : auto-test logique + sauvegarde.
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T2Quetes.Editor
{
    public static class ValidationT2
    {
        [MenuItem("Aubelia/T2/Auto-test quêtes-interface-sauvegarde")]
        static void AutoTest() => Debug.Log(AutoTestT2.Executer());
    }
}
