using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Physique;
using Aubelia.Personnage;

namespace Aubelia.Fontaine
{
    /// <summary>
    /// Entree joueur pour tester la fontaine : WASD/fleches, Shift = course,
    /// Espace = saut (sur la margelle 0,85 m, puis DANS le bassin : eclaboussures,
    /// ondulations, son). Ne fait que donner l'intention au moteur physique.
    /// </summary>
    [RequireComponent(typeof(MoteurPhysiquePersonnage))]
    public class JoueurFontaineInput : MonoBehaviour
    {
        MoteurPhysiquePersonnage _moteur;
        DirectionalSpriteAnimator _anim;

        void Awake()
        {
            _moteur = GetComponent<MoteurPhysiquePersonnage>();
            _anim = GetComponent<DirectionalSpriteAnimator>();
        }

        void Update()
        {
            var dir = EntreesAubelia.DirectionRelativeCamera(
                                  EntreesAubelia.AxeX(), EntreesAubelia.AxeZ());
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            bool courir = EntreesAubelia.Enfoncee(Key.LeftShift) || EntreesAubelia.Enfoncee(Key.RightShift);
            _moteur.DefinirIntention(dir, courir,
                EntreesAubelia.Appuyee(Key.Space),
                monter: EntreesAubelia.Enfoncee(Key.Space),
                descendre: EntreesAubelia.Enfoncee(Key.LeftCtrl),
                sautRelache: EntreesAubelia.Relachee(Key.Space));
            if (_anim != null)
            {
                _anim.Moving = dir.sqrMagnitude > 0.01f;
                if (_anim.Moving) _anim.FaceTowards(dir);
                _anim.VitesseHorizontale = _moteur.VitesseHorizontale;
                _anim.VitesseVerticale = _moteur.Velocite.y;
                _anim.EnLAir = _moteur.Etat == EtatPersonnage.EnLAir;
                _anim.Nage = _moteur.Etat == EtatPersonnage.Nage;
                _anim.HauteurAuDessusSol = _moteur.HauteurAuDessusSol;
            }
        }
    }
}
