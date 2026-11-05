using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Butonlara büyüme/basılma animasyonu ve tık sesi ekler.</summary>
    public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.06f;
        public float pressScale = 0.94f;
        Vector3 _base = Vector3.one;
        float _target = 1f;
        Button _btn;

        void Awake()
        {
            _base = transform.localScale;
            _btn = GetComponent<Button>();
            if (_btn != null) _btn.onClick.AddListener(AudioManager.Click);
        }

        void OnDisable()
        {
            _target = 1f;
            transform.localScale = _base;
        }

        bool Interactable => _btn == null || _btn.interactable;
        public void OnPointerEnter(PointerEventData e) { if (Interactable) _target = hoverScale; }
        public void OnPointerExit(PointerEventData e) { _target = 1f; }
        public void OnPointerDown(PointerEventData e) { if (Interactable) _target = pressScale; }
        public void OnPointerUp(PointerEventData e) { _target = 1f; }

        void Update()
        {
            float cur = transform.localScale.x / Mathf.Max(0.0001f, _base.x);
            float k = Mathf.Lerp(cur, _target, Time.unscaledDeltaTime * 14f);
            transform.localScale = _base * k;
        }
    }
}
