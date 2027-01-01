using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Ekrandaki GAZ / FREN pedalı (dokunmatik ve fare ile basılı tutma).</summary>
    public class PedalButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool isGas = true;
        public Image image;
        Vector3 _base;

        void Awake()
        {
            _base = transform.localScale;
            if (image == null)
                image = GetComponent<Image>();
        }

        // Pedalın basılı olup olmadığını bildirir, basılınca küçültür
        void Set(float v)
        {
            if (isGas)
                GameInput.PedalGas = v;
            else
                GameInput.PedalBrake = v;
            transform.localScale = _base * (v > 0 ? 0.92f : 1f);
            if (image != null)
                image.color = v > 0 ? new Color(0.85f, 0.85f, 0.85f, 1f) : Color.white;
        }

        // Parmak değince basılır, kalkınca ya da kayınca bırakılır
        public void OnPointerDown(PointerEventData e) => Set(1f);

        public void OnPointerUp(PointerEventData e) => Set(0f);

        public void OnPointerExit(PointerEventData e) => Set(0f);

        void OnDisable() => Set(0f);
    }
}
