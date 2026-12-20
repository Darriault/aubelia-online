using UnityEngine;
using UnityEngine.InputSystem;

// Intégration seulement (règle Dave : aucun design par code).
// Les visuels sont les images existantes d'Aubelia, posées debout à la verticale.
public class BillboardVertical : MonoBehaviour {
    static Camera _cam; // PERF 2026-12-16 : Camera.main partagée, rafraîchie si détruite (changement de scène)
    // Garde le sprite vertical (planté dans le sol), tourné vers la caméra en yaw seulement :
    // jamais penché, jamais déformé par l'angle du sol.
    void LateUpdate(){ if(!_cam) _cam=Camera.main; var c=_cam; if(!c) return;
        var d=transform.position-c.transform.position; d.y=0;
        if(d.sqrMagnitude>0.001f) transform.rotation=Quaternion.LookRotation(d); }
}
