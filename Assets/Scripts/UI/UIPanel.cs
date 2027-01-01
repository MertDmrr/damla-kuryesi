using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Açılır pencere: yumuşak ölçek + saydamlık animasyonu (zaman ölçeğinden bağımsız).</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanel : MonoBehaviour
    {
        public RectTransform window;
        CanvasGroup _cg;
        Coroutine _co;

        CanvasGroup CG => _cg != null ? _cg : (_cg = GetComponent<CanvasGroup>());
        public bool IsOpen => gameObject.activeSelf;

        // Pencereyi açar
        public void Show()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (_co != null)
                StopCoroutine(_co);
            _co = StartCoroutine(Anim(true));
        }

        // Pencereyi kapatır
        public void Hide()
        {
            if (!gameObject.activeInHierarchy)
                return;
            if (_co != null)
                StopCoroutine(_co);
            _co = StartCoroutine(Anim(false));
        }

        // Beklemeden kapatır
        public void HideImmediate()
        {
            gameObject.SetActive(false);
        }

        // Açılırken büyür, kapanırken solar
        IEnumerator Anim(bool open)
        {
            float d = 0.18f;
            CG.blocksRaycasts = open;
            for (float t = 0; t < d; t += Time.unscaledDeltaTime)
            {
                float k = t / d;
                float e = 1f - (1f - k) * (1f - k);
                CG.alpha = open ? e : 1f - k;
                if (window != null)
                    window.localScale = Vector3.one * (open ? Mathf.Lerp(0.85f, 1f, e) : Mathf.Lerp(1f, 0.9f, k));
                yield return null;
            }
            CG.alpha = open ? 1f : 0f;
            if (window != null)
                window.localScale = Vector3.one;
            if (!open)
                gameObject.SetActive(false);
        }
    }
}
