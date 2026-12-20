using UnityEngine;
using UnityEngine.InputSystem;

public class CameraAubelia : MonoBehaviour {
    public Transform cible; public float distance=42f;
    // Caméra validée par Dave : FOV 20°, inclinaison 43°.
    void Start(){ var cam=GetComponent<Camera>(); cam.fieldOfView=20f; cam.nearClipPlane=0.3f; cam.farClipPlane=220f; }
    void LateUpdate(){ if(!cible) return;
        var rot=Quaternion.Euler(43f,0f,0f);
        transform.position=cible.position+rot*new Vector3(0,0,-distance)+Vector3.up*1.2f;
        transform.rotation=rot; }
}
