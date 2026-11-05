using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Sahneler arasında su damlası temalı yumuşak geçiş (fade) yapar.</summary>
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        public CanvasGroup fadeGroup;
        public RectTransform loadingIcon;
        public float fadeDuration = 0.3f;

        bool _busy;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (fadeGroup != null)
            {
                fadeGroup.alpha = 1f;
                fadeGroup.blocksRaycasts = false;
                StartCoroutine(Fade(1f, 0f));
            }
        }

        void Update()
        {
            if (loadingIcon != null && fadeGroup != null && fadeGroup.alpha > 0.01f)
                loadingIcon.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 6f) * 12f);
        }

        public static void Load(string sceneName)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameInput.ResetPedals();
            if (Instance == null) { SceneManager.LoadScene(sceneName); return; }
            Instance.StartLoad(sceneName);
        }

        public static void Reload() => Load(SceneManager.GetActiveScene().name);

        void StartLoad(string sceneName)
        {
            if (_busy) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            _busy = true;
            if (fadeGroup != null) fadeGroup.blocksRaycasts = true;
            yield return Fade(0f, 1f);
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;
            Time.timeScale = 1f;
            yield return null;
            yield return Fade(1f, 0f);
            if (fadeGroup != null) fadeGroup.blocksRaycasts = false;
            _busy = false;
        }

        IEnumerator Fade(float from, float to)
        {
            if (fadeGroup == null) yield break;
            for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
            {
                fadeGroup.alpha = Mathf.Lerp(from, to, t / fadeDuration);
                yield return null;
            }
            fadeGroup.alpha = to;
        }
    }
}
