// Capture Play prototype sculpte v2: idle face, attaque heroine (epee en
// main), marche heros. Noms de fichiers uniques anti-cache (regle Dave).
using System;
using System.Collections;
using System.IO;
using UnityEngine;

public class CaptureSculptes : MonoBehaviour
{
    string Horodatage()
    {
        return DateTime.Now.ToString("yyyyMMdd-HHmmss");
    }

    void Capturer(string nom)
    {
        string dir = Path.Combine(Application.dataPath, "..", "Captures");
        Directory.CreateDirectory(dir);
        string fichier = Path.Combine(dir, nom + "-" + Horodatage() + ".png");
        ScreenCapture.CaptureScreenshot(fichier);
        Debug.Log("[Aubelia] capture sculptee " + fichier);
    }

    IEnumerator Start()
    {
        var heros = GameObject.Find("JoueurSculpte");
        var heroine = GameObject.Find("JoueuseSculptee");
        yield return new WaitForSeconds(0.8f);
        Capturer("personnages-sculptes-v2-idle");
        yield return new WaitForSeconds(0.4f);
        if (heroine != null) heroine.GetComponent<Animator>().SetTrigger("Attaque");
        yield return new WaitForSeconds(0.75f); // ~mi-frappe Sword_Attack (1,53 s)
        Capturer("personnages-sculptes-v2-attaque");
        yield return new WaitForSeconds(1.2f);
        if (heros != null) heros.GetComponent<Animator>().SetFloat("Vitesse", 1f);
        yield return new WaitForSeconds(1.1f); // Walk_Loop en cours, pas de depart
        Capturer("personnages-sculptes-v2-marche");
        Debug.Log("[Aubelia] captures sculptees v2 terminees");
    }
}
