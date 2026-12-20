using UnityEngine;

namespace Aubelia.Personnage
{
    public class BillboardYaw : MonoBehaviour
    {
        static Camera _cam; // PERF 2026-12-16 : Camera.main partagée (nameplates PNJ/points), rafraîchie si détruite
        void LateUpdate()
        {
            if (!_cam) _cam = Camera.main;
            var cam = _cam; if (!cam) return;
            var fwd = cam.transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(fwd.normalized);
        }
    }
}
