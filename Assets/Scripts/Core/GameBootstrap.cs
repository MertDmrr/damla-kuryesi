using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>
    /// Oyunun kalıcı sistemlerini (ses, sahne geçişi) taşıyan kök nesne.
    /// Her sahnede bulunur; ilk yüklenen kalır, sonrakiler kendini yok eder.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameBootstrap : MonoBehaviour
    {
        static GameBootstrap _instance;

        // Açılışta fizik hassasiyetini, kare hızını ve kayıtlı ayarları uygular
        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Loc.Watch();

            // Fizik: su damlaları için daha sık ve hassas adım
            Time.fixedDeltaTime = 1f / 60f;
            Physics2D.velocityIterations = 10;
            Physics2D.positionIterations = 4;
#if !UNITY_WEBGL || UNITY_EDITOR
            Application.targetFrameRate = 60;
#endif
            var d = SaveSystem.Data;
            if (d.quality >= 0 && d.quality < QualitySettings.names.Length)
                QualitySettings.SetQualityLevel(d.quality, true);
#if !UNITY_WEBGL && !UNITY_EDITOR
            Screen.fullScreen = d.fullscreen;
#endif
        }
    }
}
