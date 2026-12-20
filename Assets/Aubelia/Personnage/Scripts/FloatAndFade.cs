using UnityEngine;

namespace Aubelia.Personnage
{
    public class FloatAndFade : MonoBehaviour
    {
        float _t;
        TextMesh _tm; // PERF 2026-12-16 : cache, pas de GetComponent/frame
        void Awake() { _tm = GetComponent<TextMesh>(); }
        void Update()
        {
            _t += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * 0.9f;
            if (_tm && _t > 0.55f) { var c = _tm.color; c.a = Mathf.Max(0f, 1f - (_t - 0.55f) / 0.45f); _tm.color = c; }
            if (_t > 1.05f) Destroy(gameObject);
        }
    }
}
