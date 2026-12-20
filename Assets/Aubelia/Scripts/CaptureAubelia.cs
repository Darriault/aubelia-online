using UnityEngine;
using UnityEngine.InputSystem;

public class CaptureAubelia : MonoBehaviour {
    // F9 : capture PNG 1920x1080 dans Captures/ (nom unique anti-cache).
    void Update(){ if(EntreesAubelia.Appuyee(Key.F9)){
        System.IO.Directory.CreateDirectory("Captures");
        ScreenCapture.CaptureScreenshot("Captures/place-fontaine-unity-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png",2);
        Debug.Log("Capture sauvegardée dans Captures/"); } }
}
