using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Bölüm seçim ekranı + Garaj kısayolu (yükseltmeler).</summary>
    public class LevelSelectUI : MonoBehaviour
    {
        public LevelCardUI[] cards;
        public Button backButton;
        public Button garageButton;
        public GameObject garageAlert;
        public GaragePanelUI garage;
        public BrandBarUI brandBar;

        void Start()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicDuck(1f);
                AudioManager.Instance.PlayMusic(AudioManager.Instance.menuMusic);
            }
            foreach (var c in cards)
            {
                if (c == null)
                    continue;
                int lv = c.levelNumber;
                if (c.button != null)
                    c.button.onClick.AddListener(() => Play(lv));
            }
            if (backButton != null)
                backButton.onClick.AddListener(() => SceneLoader.Load(GameConstants.SceneMainMenu));
            if (garage != null)
            {
                garage.Changed = RefreshAll;
                if (garageButton != null)
                    garageButton.onClick.AddListener(garage.Open);
            }
            RefreshAll();
        }

        // Kilidi açık bölümü başlatır
        void Play(int level)
        {
            if (level > SaveSystem.Data.unlockedLevel)
                return;
            GameSession.SelectedLevel = level;
            SceneLoader.Load(GameConstants.LevelScene(level));
        }

        // Kartları, puanı ve garaj uyarısını yeniler
        void RefreshAll()
        {
            foreach (var c in cards)
                if (c != null)
                    c.Refresh();
            if (garage != null)
                garage.Refresh();
            if (garageAlert != null)
                garageAlert.SetActive(UpgradeSystem.AnyAffordable());
            if (brandBar != null)
                brandBar.Refresh();
        }
    }
}
