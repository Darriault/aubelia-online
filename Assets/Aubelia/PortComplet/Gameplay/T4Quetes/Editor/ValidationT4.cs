// Menu éditeur T4 (PC de Dave) : auto-test logique + sauvegarde.
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T4Quetes.Editor
{
    public static class ValidationT4
    {
        [MenuItem("Aubelia/T4/Auto-test quêtes-villages-spécialisation-sauvegarde")]
        static void AutoTest() => Debug.Log(AutoTestT4.Executer());
    }
}
