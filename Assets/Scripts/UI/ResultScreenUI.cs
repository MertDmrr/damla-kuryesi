using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>
    /// Bölüm sonu ekranı: başarı/başarısızlık, teslim edilen su oranı, müşteri memnuniyeti (yıldız + yorum),
    /// puan dökümü, ödüller, yeni rozetler ve rakip kurye sıralaması.
    /// </summary>
    public class ResultScreenUI : MonoBehaviour
    {
        public UIPanel panel;
        public Image headerImage;
        public Text titleText;
        public Text reasonText;

        [Header("Müşteri")]
        public Image mascotImage;
        public Sprite mascotHappy, mascotOk, mascotSad;
        public Text quoteText;
        public Text customerText;

        [Header("Su")]
        public Image waterRadial;
        public Text waterPercentText;

        [Header("Yıldızlar")]
        public Image[] stars = new Image[3];
        public Color starOn = new Color(1f, 0.8f, 0.2f);
        public Color starOff = new Color(0.81f, 0.85f, 0.88f, 1f);

        [Header("Puan")]
        public Text breakdownLabels;
        public Text breakdownValues;
        public Text totalText;
        public Text bestText;
        public Text rewardText;

        [Header("Rozet ve Sıralama")]
        public RectTransform badgeRow;
        public Sprite[] badgeSprites;
        public Text badgeHeader;
        public Text leaderboardText;

        [Header("Butonlar")]
        public Button retryButton;
        public Button nextButton;
        public Button levelSelectButton;
        public Button menuButton;

        static readonly Color SuccessColor = new Color(0.18f, 0.72f, 0.45f);
        static readonly Color FailColor = new Color(0.91f, 0.31f, 0.22f);

        // Düğmeleri işlerine bağlar
        void Start()
        {
            var lm = LevelManager.Instance;
            if (retryButton != null)
                retryButton.onClick.AddListener(() => lm.Restart());
            if (nextButton != null)
                nextButton.onClick.AddListener(() => lm.NextLevel());
            if (levelSelectButton != null)
                levelSelectButton.onClick.AddListener(() => lm.GoToLevelSelect());
            if (menuButton != null)
                menuButton.onClick.AddListener(() => lm.GoToMenu());
            if (panel != null)
                panel.HideImmediate();
        }

        // SONUCU YAZMA
        // Bu kısımdaki kodlar ekrandaki yazıları ve rozetleri doldurur
        public void Show(RunResult r, LevelData d)
        {
            if (panel != null)
                panel.Show();
            if (headerImage != null)
                headerImage.color = r.success ? SuccessColor : FailColor;
            if (titleText != null)
                titleText.text = Loc.T(r.success ? "TESLİMAT TAMAMLANDI!" : "TESLİMAT BAŞARISIZ");
            if (reasonText != null)
            {
                reasonText.text = r.success
                    ? Loc.F("{0} siparişini teslim aldı  •  Süre {1}", Loc.T(d.customerName), FormatTime(r.time))
                    : ReasonText(r.reason, d) + "  •  " + DistanceText(r);
            }
            if (customerText != null)
                customerText.text = Loc.T(d.customerName);

            int mood = !r.success ? 0 : (r.stars >= 3 ? 2 : r.stars == 2 ? 1 : 0);
            if (mascotImage != null)
                mascotImage.sprite = mood == 2 ? mascotHappy : mood == 1 ? mascotOk : mascotSad;
            if (quoteText != null)
                quoteText.text = Loc.T(Quote(r));

            if (nextButton != null)
                nextButton.gameObject.SetActive(r.success && d.levelNumber < GameConstants.LevelCount);

            // Puan dökümü
            if (breakdownLabels != null)
                breakdownLabels.text = Loc.F("Teslim edilen su\nZaman bonusu\nDamla Jetonu ({0}/{1})\nReklam panosu ({2}/{3})\nUsta iniş ({4})\nYan görev{5}",
                    r.coins, r.coinTotal, r.billboardsLit, r.billboardTotal, r.perfectLandings,
                    r.missionDone ? Loc.T(" (tamam)") : "");
            if (breakdownValues != null)
                breakdownValues.text = r.waterScore + "\n" + r.timeBonus + "\n" + r.coinScore + "\n" + r.brandScore + "\n" +
                    r.landingScore + "\n" + r.missionScore;
            if (bestText != null)
                bestText.text = r.newBest ? Loc.T("YENİ REKOR!") : Loc.F("En iyi: {0}", Mathf.Max(r.prevBest, r.total));
            if (rewardText != null)
            {
                string brand = Loc.T(BrandSystem.Titles[r.brandLevelAfter]);
                rewardText.text = Loc.F("+{0} Damla Puanı    +{1} Marka", r.damlaEarned, r.brandEarned) + "\n" +
                    Loc.F(r.brandLevelAfter > r.brandLevelBefore ? "Marka seviyesi yükseldi: {0}!" : "Marka: {0}", brand);
            }

            // Sıralama
            if (leaderboardText != null)
            {
                var list = RivalBoard.Build(d.levelNumber, Mathf.Max(r.total, SaveSystem.Data.bestScore[d.levelNumber - 1]));
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < list.Count; i++)
                {
                    bool me = list[i].Key == "SEN";
                    string line = (i + 1) + ". " + Loc.T(list[i].Key) + "  " + list[i].Value;
                    sb.AppendLine(me ? "<color=#FF9F1C><b>" + line + "</b></color>" : line);
                }
                leaderboardText.text = sb.ToString().TrimEnd();
            }

            // Rozetler
            if (badgeRow != null)
            {
                for (int i = badgeRow.childCount - 1; i >= 0; i--)
                    Destroy(badgeRow.GetChild(i).gameObject);
                foreach (var id in r.newBadges)
                {
                    int idx = Badges.IndexOf(id);
                    var go = new GameObject(id, typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(badgeRow, false);
                    var img = go.GetComponent<Image>();
                    if (badgeSprites != null && idx >= 0 && idx < badgeSprites.Length)
                        img.sprite = badgeSprites[idx];
                    img.preserveAspect = true;
                    ((RectTransform)go.transform).sizeDelta = new Vector2(84, 94);
                }
            }
            if (badgeHeader != null)
                badgeHeader.text = r.newBadges.Count > 0
                    ? Loc.F("Yeni rozet: {0}", Loc.T(Badges.Get(r.newBadges[0]).title)) + (r.newBadges.Count > 1
                    ? " +" + (r.newBadges.Count - 1) : "") : "";

            StartCoroutine(Animate(r));
        }

        // Su oranı, yıldızlar ve puan sırayla canlanır
        IEnumerator Animate(RunResult r)
        {
            foreach (var s in stars)
                if (s != null)
                {
                    s.color = starOff;
                    s.transform.localScale = Vector3.one;
                }
            if (waterRadial != null)
                waterRadial.fillAmount = 0f;
            if (totalText != null)
                totalText.text = "0";
            yield return new WaitForSecondsRealtime(0.3f);

            // su doluluk animasyonu
            for (float t = 0; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / 0.9f);
                if (waterRadial != null)
                    waterRadial.fillAmount = r.water01 * k;
                if (waterPercentText != null)
                    waterPercentText.text = Loc.Pct(Mathf.RoundToInt(r.water01 * 100f * k));
                yield return null;
            }
            if (waterRadial != null)
                waterRadial.fillAmount = r.water01;
            if (waterPercentText != null)
                waterPercentText.text = Loc.Pct(Mathf.RoundToInt(r.water01 * 100f));

            var am = AudioManager.Instance;
            for (int i = 0; i < stars.Length; i++)
            {
                if (i < r.stars && stars[i] != null)
                {
                    stars[i].color = starOn;
                    if (am != null)
                        am.PlayUI(am.star, 0.8f);
                    StartCoroutine(UITween.Pop(stars[i].transform, 1.8f, 1f, 0.25f));
                    yield return new WaitForSecondsRealtime(0.25f);
                }
            }
            if (totalText != null)
                yield return UITween.CountUp(totalText, r.total, 0.7f);
            if (r.newBadges.Count > 0 && am != null)
                am.PlayUI(am.badge, 0.9f);
            if (badgeRow != null)
                foreach (Transform b in badgeRow)
                    StartCoroutine(UITween.Pop(b, 0.2f, 1f, 0.35f));
        }

        // Saniyeyi 01:05 biçiminde yazar
        static string FormatTime(float t)
        {
            int s = Mathf.FloorToInt(t);
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        // Kaybetme nedenini ve bir öneriyi yazar
        static string ReasonText(FailReason r, LevelData d)
        {
            switch (r)
            {
                case FailReason.Crash:
                    return Loc.T("Kamyonet devrildi! Yokuşlarda gazı daha dikkatli kullan.");
                case FailReason.Water:
                    return Loc.F("Tankta %{0} az su kaldı. Müşteri siparişi iptal etti.", Loc.English
                        ? Mathf.RoundToInt(d.minWater * 100f).ToString()
                        : TurkishText.Ablative(Mathf.RoundToInt(d.minWater * 100f)));
                case FailReason.Fuel:
                    return Loc.T("Yakıt bitti, yolda kaldın. Yakıt bidonlarını topla.");
                default:
                    return Loc.T("Yoldan çıktın!");
            }
        }

        // Ulaşılan mesafeyi ve rekoru yazar
        static string DistanceText(RunResult r)
        {
            int m = Mathf.RoundToInt(r.distance);
            if (r.newDistanceRecord)
                return "<color=#FF9F1C><b>" + Loc.F("Yeni mesafe rekoru: {0} m!", m) + "</b></color>";
            if (r.prevBestDistance > 0f)
                return Loc.F("Ulaştığın mesafe: {0} m (rekor {1} m)", m, Mathf.RoundToInt(r.prevBestDistance));
            return Loc.F("Ulaştığın mesafe: {0} m", m);
        }

        // Müşterinin yorumu, suyun ne kadarının geldiğine göre değişir
        static string Quote(RunResult r)
        {
            if (!r.success)
            {
                switch (r.reason)
                {
                    case FailReason.Water:
                        return "\"Bu kadar su ile ne yapayım? Siparişi iptal ediyorum.\"";
                    case FailReason.Crash:
                        return "\"Suyum nerede kaldı? Umarım kurye iyidir...\"";
                    default:
                        return "\"Hâlâ bekliyorum... Su ne zaman gelecek?\"";
                }
            }
            if (r.stars >= 3)
                return "\"Harika! Su tertemiz ve eksiksiz geldi. Damla'dan şaşmam!\"";
            if (r.stars == 2)
                return "\"Teşekkürler! Biraz eksik ama idare eder.\"";
            return "\"Geldi ama yarısı yolda kalmış galiba...\"";
        }
    }
}
