using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Duraklatma menüsü: devam, yeniden başlat, bölüm seçimi, ana menü ve hızlı ses ayarı.</summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public UIPanel panel;
        public Button resumeButton;
        public Button restartButton;
        public Button levelSelectButton;
        public Button menuButton;
        public Button musicButton;
        public Button sfxButton;
        public Image musicIcon;
        public Image sfxIcon;
        public Text infoText;

        LevelManager _lm;

        // Düğmeleri işlerine bağlar
        void Start()
        {
            _lm = LevelManager.Instance;
            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => _lm.Resume());
            if (restartButton != null)
                restartButton.onClick.AddListener(() => _lm.Restart());
            if (levelSelectButton != null)
                levelSelectButton.onClick.AddListener(() => _lm.GoToLevelSelect());
            if (menuButton != null)
                menuButton.onClick.AddListener(() => _lm.GoToMenu());
            if (musicButton != null)
                musicButton.onClick.AddListener(ToggleMusic);
            if (sfxButton != null)
                sfxButton.onClick.AddListener(ToggleSfx);
            if (panel != null)
                panel.HideImmediate();
        }

        // Menüyü açar ve o anki durumu yazar
        public void Show()
        {
            RefreshIcons();
            if (infoText != null && _lm != null && _lm.tank != null)
                infoText.text = Loc.F("Tanktaki su: {0}   •   Jeton: {1}   •   Yol: {2}",
                    Loc.Pct(Mathf.RoundToInt(_lm.tank.Water01 * 100f)), _lm.Coins,
                    Loc.Pct(Mathf.RoundToInt(_lm.Progress01 * 100f)));
            if (panel != null)
                panel.Show();
        }

        public void Hide()
        {
            if (panel != null)
                panel.Hide();
        }

        float _savedMusic = 0.75f, _savedSfx = 0.9f; // Ses yeniden açılınca dönülecek düzey

        // Müziği kapatır ya da eski düzeyine döndürür
        void ToggleMusic()
        {
            var d = SaveSystem.Data;
            if (d.musicVolume > 0.001f)
            {
                _savedMusic = d.musicVolume;
                d.musicVolume = 0f;
            }
            else
                d.musicVolume = _savedMusic > 0.001f ? _savedMusic : 0.75f;
            SaveSystem.Save();
            if (AudioManager.Instance != null)
                AudioManager.Instance.ApplyVolumes();
            RefreshIcons();
        }

        // Efektleri kapatır ya da eski düzeyine döndürür
        void ToggleSfx()
        {
            var d = SaveSystem.Data;
            if (d.sfxVolume > 0.001f)
            {
                _savedSfx = d.sfxVolume;
                d.sfxVolume = 0f;
            }
            else
                d.sfxVolume = _savedSfx > 0.001f ? _savedSfx : 0.9f;
            SaveSystem.Save();
            if (AudioManager.Instance != null)
                AudioManager.Instance.ApplyVolumes();
            RefreshIcons();
        }

        // Kapalı seslerin simgesini soluk gösterir
        void RefreshIcons()
        {
            var d = SaveSystem.Data;
            if (musicIcon != null)
                musicIcon.color = d.musicVolume > 0.001f ? Color.white : new Color(1, 1, 1, 0.3f);
            if (sfxIcon != null)
                sfxIcon.color = d.sfxVolume > 0.001f ? Color.white : new Color(1, 1, 1, 0.3f);
        }
    }
}
