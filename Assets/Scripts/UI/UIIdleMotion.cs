using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Menü arka planındaki hafif sallanma / dönme hareketi.</summary>
    public class UIIdleMotion : MonoBehaviour
    {
        public float bobAmount = 6f; // Sallanma boyu
        public float bobSpeed = 2f; // Sallanma hızı
        public float spinSpeed; // Dönme hızı
        public float phase;
        Vector2 _base;
        RectTransform _rt;

        void Awake()
        {
            _rt = GetComponent<RectTransform>();
            if (_rt != null)
                _base = _rt.anchoredPosition;
        }

        // Nesneyi yavaşça sallar ve döndürür
        void Update()
        {
            float t = Time.unscaledTime;
            if (_rt != null && bobAmount != 0f)
                _rt.anchoredPosition = _base + Vector2.up * Mathf.Sin(t * bobSpeed + phase) * bobAmount;
            if (spinSpeed != 0f)
                transform.Rotate(0, 0, -spinSpeed * Time.unscaledDeltaTime);
        }
    }
}
