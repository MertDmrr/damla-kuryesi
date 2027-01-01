using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Küçük yardımcı animasyonlar.</summary>
    public static class UITween
    {
        // Nesneyi küçükten büyüğe getirir
        public static IEnumerator Pop(Transform t, float from = 0.4f, float to = 1f, float dur = 0.25f)
        {
            if (t == null)
                yield break;
            for (float x = 0; x < dur; x += Time.unscaledDeltaTime)
            {
                float k = x / dur;
                float s = Mathf.LerpUnclamped(from, to, 1f + 2.2f * Mathf.Pow(k - 1f, 3) + 1.2f * Mathf.Pow(k - 1f, 2));
                t.localScale = Vector3.one * s;
                yield return null;
            }
            t.localScale = Vector3.one * to;
        }

        // Sayıyı sıfırdan hedefe sayarak yazar
        public static IEnumerator CountUp(Text text, int target, float dur, string prefix = "", string suffix = "")
        {
            if (text == null)
                yield break;
            for (float x = 0; x < dur; x += Time.unscaledDeltaTime)
            {
                text.text = prefix + Mathf.RoundToInt(Mathf.Lerp(0, target, x / dur)) + suffix;
                yield return null;
            }
            text.text = prefix + target + suffix;
        }
    }
}
