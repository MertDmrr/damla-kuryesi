using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Butonlara büyüme/basılma animasyonu ve tık sesi ekler.</summary>
    public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.06f; // Fare üzerindeyken boyu
        public float pressScale = 0.94f; // Basılıyken boyu
        Vector3 _base = Vector3.one;
        float _target = 1f;
        Button _btn;

        void Awake()
        {
            _base = transform.localScale;
            _btn = GetComponent<Button>();
            if (_btn != null)
                _btn.onClick.AddListener(AudioManager.Click);
        }

        // Düğme kapanınca normal boyuna döner
        void OnDisable()
        {
            _target = 1f;
            transform.localScale = _base;
        }

        bool Interactable => _btn == null || _btn.interactable;

        // Fare üzerine gelince büyür
        public void OnPointerEnter(PointerEventData e)
        {
            if (Interactable)
                _target = hoverScale;
        }

        // Fare gidince normale döner
        public void OnPointerExit(PointerEventData e)
        {
            _target = 1f;
        }

        // Basılınca küçülür
        public void OnPointerDown(PointerEventData e)
        {
            if (Interactable)
                _target = pressScale;
        }

        // Bırakılınca normale döner
        public void OnPointerUp(PointerEventData e)
        {
            _target = 1f;
        }

        // Boyunu hedefe yumuşakça yaklaştırır
        void Update()
        {
            float cur = transform.localScale.x / Mathf.Max(0.0001f, _base.x);
            float k = Mathf.Lerp(cur, _target, Time.unscaledDeltaTime * 14f);
            transform.localScale = _base * k;
        }
    }
}
