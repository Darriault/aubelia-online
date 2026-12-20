using UnityEngine;
using UnityEngine.InputSystem;

public class JoueurAubelia : MonoBehaviour {
    public float vitesse=6f;
    void Update(){ var m=EntreesAubelia.DirectionRelativeCamera(EntreesAubelia.AxeX(),EntreesAubelia.AxeZ());
        if(m.sqrMagnitude>1) m.Normalize();
        transform.position+=m*vitesse*Time.deltaTime;
        var p=transform.position; p.x=Mathf.Clamp(p.x,-38,38); p.z=Mathf.Clamp(p.z,-38,38); transform.position=p; }
}
