// Menu éditeur T3 (PC de Dave) : auto-test logique + sauvegarde.
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T3Quetes.Editor
{
    public static class ValidationT3
    {
        [MenuItem("Aubelia/T3/Auto-test quêtes-économie-forge-sauvegarde")]
        static void AutoTest() => Debug.Log(AutoTestT3.Executer());
    }
}
