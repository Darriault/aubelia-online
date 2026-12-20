using UnityEngine;
using UnityEngine.InputSystem;

public class MonstreAubelia : MonoBehaviour {
    // Idle vivant sans deformer l'art : petit rebond ancre au sol, squash pour le slime.
    public float rebond=0.08f; public bool squash=false;
    Vector3 depart; float phase;
    void Start(){ depart=transform.position; phase=Random.value*6.28f; }
    void Update(){ float t=Time.time*2.2f+phase;
        float saut=Mathf.Abs(Mathf.Sin(t))*rebond;
        transform.position=depart+Vector3.up*saut;
        if(squash){ float s=1f+Mathf.Sin(t*2f)*0.07f;
            transform.localScale=new Vector3(2f-s,s,1f); } }
}
