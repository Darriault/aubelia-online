// Menu éditeur T1 (PC de Dave) : auto-test logique + sauvegarde.
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Quetes.Editor
{
    public static class ValidationT1
    {
        [MenuItem("Aubelia/T1/Auto-test quêtes-interface-sauvegarde")]
        static void AutoTest() => Debug.Log(AutoTestT1.Executer());
    }
}
