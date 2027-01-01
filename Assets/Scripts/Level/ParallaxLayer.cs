using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>
    /// Arka plan katmanını kameraya göre farklı hızda kaydırır (derinlik hissi).
    /// factorX = 1 → kamerayla birlikte hareket eder (çok uzak), 0 → dünyaya sabit.
    /// </summary>
    [ExecuteAlways]
    public class ParallaxLayer : MonoBehaviour
    {
        public Transform cam;
        [Range(0f, 1f)] public float factorX = 0.8f;
        [Range(0f, 1f)] public float factorY = 0.9f;
        public float offsetY = -4f;
        public float baseX;
        public float driftSpeed; // bulutlar için

        float _drift;

        // Kamera hareket ettikten sonra katmanı kaydırır
        void LateUpdate()
        {
            if (cam == null)
            {
                var c = Camera.main;
                if (c == null)
                    return;
                cam = c.transform;
            }
            if (Application.isPlaying)
                _drift += driftSpeed * Time.deltaTime;
            Vector3 c3 = cam.position;
            transform.position = new Vector3(baseX + c3.x * factorX + _drift, c3.y * factorY + offsetY, transform.position.z);
        }
    }
}
