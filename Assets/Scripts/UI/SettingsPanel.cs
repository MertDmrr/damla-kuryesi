using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Ayarlar: müzik / efekt sesi, pedallar, ipuçları, tam ekran, grafik kalitesi, ilerlemeyi sıfırlama.</summary>
    public class SettingsPanel : MonoBehaviour
    {
        public UIPanel panel;
        public Slider musicSlider;
        public Slider sfxSlider;
        public Toggle pedalsToggle;
        public Toggle hintsToggle;
        public Toggle fullscreenToggle;
        public Button qualityButton;
        public Text qualityText;
        public Button resetButton;
        public Text resetText;
        public Button closeButton;

        bool _resetArmed;
        bool _loading;

        void Start()
        {
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => { if (_loading) return; SaveSystem.Data.musicVolume = v; Apply(); });
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => { if (_loading) return; SaveSystem.Data.sfxVolume = v; Apply(); });
            if (pedalsToggle != null) pedalsToggle.onValueChanged.AddListener(v => { if (_loading) return; SaveSystem.Data.showPedals = v; Apply(); });
            if (hintsToggle != null) hintsToggle.onValueChanged.AddListener(v => { if (_loading) return; SaveSystem.Data.showHints = v; Apply(); });
            if (fullscreenToggle != null)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                fullscreenToggle.transform.parent.gameObject.SetActive(false);
#endif
                fullscreenToggle.onValueChanged.AddListener(v =>
                {
                    if (_loading) return;
                    SaveSystem.Data.fullscreen = v;
                    Screen.fullScreen = v;
                    Apply();
                });
            }
            if (qualityButton != null) qualityButton.onClick.AddListener(CycleQuality);
            if (resetButton != null) resetButton.onClick.AddListener(OnReset);
            if (closeButton != null) closeButton.onClick.AddListener(() => panel.Hide());
        }

        public void Open()
        {
            _loading = true;
            var d = SaveSystem.Data;
            if (musicSlider != null) musicSlider.value = d.musicVolume;
            if (sfxSlider != null) sfxSlider.value = d.sfxVolume;
            if (pedalsToggle != null) pedalsToggle.isOn = d.showPedals;
            if (hintsToggle != null) hintsToggle.isOn = d.showHints;
            if (fullscreenToggle != null) fullscreenToggle.isOn = d.fullscreen;
            _loading = false;
            _resetArmed = false;
            if (resetText != null) resetText.text = "İlerlemeyi Sıfırla";
            RefreshQuality();
            if (panel != null) panel.Show();
        }

        void Apply()
        {
            SaveSystem.Save();
            if (AudioManager.Instance != null) AudioManager.Instance.ApplyVolumes();
        }

        void CycleQuality()
        {
            int n = QualitySettings.names.Length;
            if (n == 0) return;
            int q = (QualitySettings.GetQualityLevel() + 1) % n;
            QualitySettings.SetQualityLevel(q, true);
            SaveSystem.Data.quality = q;
            Apply();
            RefreshQuality();
        }

        void RefreshQuality()
        {
            if (qualityText == null) return;
            int n = QualitySettings.names.Length;
            qualityText.text = n > 0 ? "Grafik: " + TurkishQuality(QualitySettings.names[QualitySettings.GetQualityLevel()]) : "Grafik";
        }

        static string TurkishQuality(string n)
        {
            switch (n)
            {
                case "Very Low": return "Çok Düşük";
                case "Low": return "Düşük";
                case "Medium": return "Orta";
                case "High": return "Yüksek";
                case "Very High": return "Çok Yüksek";
                case "Ultra": return "Ultra";
                default: return n;
            }
        }

        void OnReset()
        {
            if (!_resetArmed)
            {
                _resetArmed = true;
                if (resetText != null) resetText.text = "Emin misin? Tekrar bas";
                return;
            }
            SaveSystem.ResetProgress();
            _resetArmed = false;
            if (resetText != null) resetText.text = "Sıfırlandı";
            var menu = FindMenu();
            if (menu != null) menu.Refresh();
        }

        static MainMenuUI FindMenu()
        {
            return MainMenuUI.Instance;
        }
    }
}
