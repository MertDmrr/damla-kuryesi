using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Ana menü: Oyna, Garaj, Ayarlar, Rozetler, Nasıl Oynanır, GDD, Çıkış ve ilk açılış hikâyesi.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        public static MainMenuUI Instance { get; private set; }

        [Header("Butonlar")]
        public Button playButton;
        public Button garageButton;
        public GameObject garageAlert; // alınabilecek yükseltme varsa "!" rozeti
        public Button settingsButton;
        public Button gddButton;
        public Button badgesButton;
        public Button howToButton;
        public Button quitButton;
        public Button languageButton;
        public Text languageText;

        [Header("Paneller")]
        public GaragePanelUI garage;
        public SettingsPanel settings;
        public UIPanel gddPanel;
        public Button gddCloseButton;
        public UIPanel badgesPanel;
        public BadgeGridUI badgeGrid;
        public Button badgesCloseButton;
        public UIPanel howToPanel;
        public Button howToCloseButton;
        public UIPanel storyPanel;
        public Text storyText;
        public Text storyPageText;
        public Button storyNextButton;
        public Text storyNextLabel;

        [Header("Bilgi")]
        public BrandBarUI brandBar;
        public Text creditsText;
        public Text tipText;

        static readonly string[] Story = // Açılış hikâyesinin sayfaları
        {
            "Damla, dağlardaki kaynaklarının temiz suyunu yeni bir bölgeye ulaştırmak istiyor. Ama bu bölgede Damla'yı henüz kimse tanımıyor...",
            "Sen, Damla'nın bu bölgedeki ilk Damla Kuryesi'sin! Görevin: su kamyonetiyle engebeli yolları aşıp siparişleri müşterilere ulaştırmak.",
            "Kasadaki su gerçek fizikle çalkalanır. Hızlı sürersen taşar, yavaş kalırsan yakıtın biter. Dengeyi bul, damlası damlasına teslim et!",
            "Her başarılı teslimat müşteri memnuniyeti, rozetler ve Marka Bilinirliği kazandırır. Mahalle bakkalından Zirve Oteli'ne... Damla'yı bölgenin en sevilen suyu yap!"
        };

        static readonly string[] Tips = // Menüde rastgele görünen ipuçları
        {
            "İpucu: Tank en az %70 doluyken reklam panolarının önünden geç!",
            "İpucu: Havadayken GAZ burnu kaldırır, FREN indirir.",
            "İpucu: Garajdaki Tank Kapağı, sıçrayan suyu büyük ölçüde azaltır.",
            "İpucu: Dik inişlerde fren kullan; su öne yığılıp aracı devirebilir.",
            "İpucu: Her bölümün bir yan görevi var. Tamamlarsan +100 Damla!"
        };

        int _storyPage; // Hikâyede açık olan sayfa

        void Awake()
        {
            Instance = this;
        }

        // Düğmeleri işlerine bağlar, ilk açılışta hikâyeyi gösterir
        void Start()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicDuck(1f);
                AudioManager.Instance.PlayMusic(AudioManager.Instance.menuMusic);
            }

            if (playButton != null)
                playButton.onClick.AddListener(() => SceneLoader.Load(GameConstants.SceneLevelSelect));
            if (garage != null)
            {
                garage.Changed = Refresh;
                if (garageButton != null)
                    garageButton.onClick.AddListener(garage.Open);
            }
            if (settingsButton != null)
                settingsButton.onClick.AddListener(() => settings.Open());
            if (gddButton != null)
                gddButton.onClick.AddListener(() => gddPanel.Show());
            if (gddCloseButton != null)
                gddCloseButton.onClick.AddListener(() => gddPanel.Hide());
            if (badgesButton != null)
                badgesButton.onClick.AddListener(() =>
                {
                    badgeGrid.Refresh();
                    badgesPanel.Show();
                });
            if (badgesCloseButton != null)
                badgesCloseButton.onClick.AddListener(() => badgesPanel.Hide());
            if (howToButton != null)
                howToButton.onClick.AddListener(() => howToPanel.Show());
            if (howToCloseButton != null)
                howToCloseButton.onClick.AddListener(() => howToPanel.Hide());
            if (quitButton != null)
                quitButton.onClick.AddListener(Quit);
            if (languageButton != null)
                languageButton.onClick.AddListener(ToggleLanguage);
            if (languageText != null)
                languageText.text = Loc.English ? "Türkçe" : "English";
            if (storyNextButton != null)
                storyNextButton.onClick.AddListener(NextStory);

            foreach (var p in new[] { gddPanel, badgesPanel, howToPanel, storyPanel })
                if (p != null)
                    p.HideImmediate();
            if (settings != null && settings.panel != null)
                settings.panel.HideImmediate();

            if (creditsText != null)
                creditsText.text = GameConstants.Developer + "   |   v" + GameConstants.Version;
            if (tipText != null)
                tipText.text = Loc.T(Tips[Random.Range(0, Tips.Length)]);
            Refresh();

            if (!SaveSystem.Data.storySeen && storyPanel != null)
            {
                _storyPage = 0;
                ShowStoryPage();
                storyPanel.Show();
            }
        }

        /// <summary>Esc açık olan pencereyi kapatır (hikâye hariç).</summary>
        void Update()
        {
            if (!GameInput.PausePressed)
                return;
            foreach (var p in new[] { garage != null ? garage.panel : null, settings != null ? settings.panel : null, gddPanel,
                badgesPanel, howToPanel })
                if (p != null && p.IsOpen)
                {
                    p.Hide();
                    return;
                }
        }

        // Puanı ve garaj uyarısını yeniler
        public void Refresh()
        {
            if (brandBar != null)
                brandBar.Refresh();
            if (garageAlert != null)
                garageAlert.SetActive(UpgradeSystem.AnyAffordable());
            if (garage != null)
                garage.Refresh();
        }

        // Hikâyenin açık sayfasını yazar
        void ShowStoryPage()
        {
            if (storyText != null)
                storyText.text = Loc.T(Story[_storyPage]);
            if (storyPageText != null)
                storyPageText.text = (_storyPage + 1) + " / " + Story.Length;
            if (storyNextLabel != null)
                storyNextLabel.text = Loc.T(_storyPage < Story.Length - 1 ? "DEVAM" : "HAYDİ BAŞLAYALIM!");
        }

        // Sonraki sayfaya geçer, sonda hikâyeyi kapatır
        void NextStory()
        {
            _storyPage++;
            if (_storyPage >= Story.Length)
            {
                SaveSystem.Data.storySeen = true;
                SaveSystem.Save();
                storyPanel.Hide();
                return;
            }
            ShowStoryPage();
        }

        // Dili değiştirip menüyü yeniden açar
        void ToggleLanguage()
        {
            Loc.English = !Loc.English;
            SceneLoader.Reload();
        }

        // Oyundan çıkar
        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
            // Tarayıcılar bir sayfanın kendini kapatmasına izin vermez: tam ekrandan çık ve oyuncuya bilgi ver.
            if (Screen.fullScreen) Screen.fullScreen = false;
            if (tipText != null) tipText.text = Loc.T("Tarayıcıda oynarken oyundan çıkmak için sekmeyi kapatman yeterli. Oynadığın için teşekkürler!");
#else
            Application.Quit();
#endif
        }
    }
}
