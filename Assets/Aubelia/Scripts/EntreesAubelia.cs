using UnityEngine;
using UnityEngine.InputSystem;

// Entrees Aubelia — nouveau Input System seulement (le projet n'active pas
// l'ancien Input : Input.GetAxisRaw/GetKey ne repondent pas en Play, c'etait
// le « mouvement de camera pas fonctionnel » du 2026-12-15).
public static class EntreesAubelia {
    static Keyboard Kb => Keyboard.current;
    static Mouse Ms => Mouse.current;
    public static float AxeX() { // A/D + fleches
        if (Kb == null) return 0f;
        float x = 0f;
        if (Kb.aKey.isPressed || Kb.leftArrowKey.isPressed) x -= 1f;
        if (Kb.dKey.isPressed || Kb.rightArrowKey.isPressed) x += 1f;
        return x;
    }
    public static float AxeZ() { // W/S + fleches
        if (Kb == null) return 0f;
        float z = 0f;
        if (Kb.sKey.isPressed || Kb.downArrowKey.isPressed) z -= 1f;
        if (Kb.wKey.isPressed || Kb.upArrowKey.isPressed) z += 1f;
        return z;
    }
    public static bool Enfoncee(Key k) => Kb != null && Kb[k].isPressed;
    public static bool Appuyee(Key k) => Kb != null && Kb[k].wasPressedThisFrame;
    public static bool Relachee(Key k) => Kb != null && Kb[k].wasReleasedThisFrame;
    public static bool ClicGaucheAppuye() => Ms != null && Ms.leftButton.wasPressedThisFrame;
    public static Vector2 PositionSouris() => Ms != null ? Ms.position.ReadValue() : Vector2.zero;
    // Direction de deplacement tournee selon le yaw de la camera : W avance
    // toujours « vers le haut de l'ecran », meme apres rotation camera.
    public static Vector3 DirectionRelativeCamera(float x, float z) {
        var cam = Camera.main;
        if (cam == null) return new Vector3(x, 0f, z);
        var avant = cam.transform.forward; avant.y = 0f;
        if (avant.sqrMagnitude < 0.001f) return new Vector3(x, 0f, z);
        avant.Normalize();
        var droite = new Vector3(avant.z, 0f, -avant.x);
        return droite * x + avant * z;
    }
}
