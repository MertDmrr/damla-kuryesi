using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>
    /// Oynanış arayüzü: su (damacana) göstergesi, yakıt, hız göstergesi, rota ilerlemesi,
    /// jeton / pano sayaçları, süre, geri sayım, bildirimler ve öğretici ipuçları.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public CanvasGroup root;

        [Header("Su")]
        public Image waterFill;
        public Text waterText;
        public RectTransform waterMinLine;
        public Text waterMinText;
        public Image waterFrame;

        [Header("Yakıt")]
        public Image fuelFill;
        public Text fuelText;

        [Header("Hız")]
        public RectTransform speedNeedle;
        public Image speedArc; // kadran yayı: alttan saat yönünde dolar (0 km/sa = 225°)
        public Text speedText;
        public float maxKmh = 50f;

        [Header("Rota")]
        public RectTransform progressTrack;
        public RectTransform progressTruck;
        public Image progressFill;
        public Text distanceText;
        public RectTransform recordMarker;

        [Header("Sayaçlar")]
        public Text coinText;
        public Text billboardText;
        public Text timeText;
        public Text levelText;
        public Button pauseButton;

        [Header("Pedallar")]
        public GameObject gasPedal;
        public GameObject brakePedal;

        [Header("Giriş / Geri sayım")]
        public CanvasGroup introGroup;
        public Text introTitle;
        public Text introSubtitle;
        public Text introGoal;
        public Text countdownText;

        [Header("Bildirim ve ipucu")]
        public CanvasGroup toastGroup;
        public Text toastText;
        public CanvasGroup hintGroup;
        public Text hintText;

        LevelManager _lm;
        Coroutine _toastCo, _hintCo, _flashCo;
        int _hintIndex;
        bool _airHintShown;
        float _displayWater = 1f;

        // Yolun belli bir yerinde çıkan ipucu
        struct Hint
        {
            public float x;
            public string text;

            public Hint(float x, string t)
            {
                this.x = x;
                text = t;
            }
        }

        // Her bölümün ipuçları
        static Hint[] HintsFor(int level)
        {
            switch (level)
            {
                case 1:
                    return new[]
                    {
                        new Hint(-100f, "GAZ: Sağ ok / D / GAZ pedalı  •  FREN: Sol ok / A / FREN pedalı"),
                        new Hint(18f, "Kasadaki su gerçek fizikle çalkalanır. Sert sürersen taşar!"),
                        new Hint(55f, "Reklam panosunun önünden tank en az %70 doluyken geç: pano yanar."),
                        new Hint(90f, "Yokuşta gazı ayarla: fazla gaz aracı arkaya devirir."),
                        new Hint(160f, "Teslimat noktasına çok az kaldı. Müşteri seni bekliyor!"),
                    };
                case 2:
                    return new[] { new Hint(120f, "Taşlı köy yolu: yavaşla, sarsıntı suyu taşırır."),
                        new Hint(195f, "Rampa! Havada GAZ burnu kaldırır, FREN indirir.") };
                case 3:
                    return new[] { new Hint(110f, "Orman rampaları: havada aracı eğime paralel tut.") };
                case 4:
                    return new[] { new Hint(130f, "Dik kanyon inişi: frenle kontrollü in, su öne yığılır.") };
                case 5:
                    return new[] { new Hint(160f, "Buzlu yol! Ani gaz verme, tekerler kayar."),
                        new Hint(385f, "Zirve rampası: son ve en dik tırmanış!") };
            }
            return new Hint[0];
        }

        Hint[] _hints;

        // HAZIRLIK
        // Bu kısımdaki kod göstergeleri bölüme göre ayarlar
        public void Init(LevelManager lm)
        {
            _lm = lm;
            _hints = HintsFor(lm.data != null ? lm.data.levelNumber : 0);
            _hintIndex = 0;
            var d = SaveSystem.Data;
            if (gasPedal != null)
                gasPedal.SetActive(d.showPedals);
            if (brakePedal != null)
                brakePedal.SetActive(d.showPedals);
            if (pauseButton != null)
                pauseButton.onClick.AddListener(() => _lm.Pause());
            if (waterMinText != null && lm.data != null)
                waterMinText.text = Loc.F("En az {0}", Loc.Pct(Mathf.RoundToInt(lm.data.minWater * 100f)));
            if (levelText != null && lm.data != null)
                levelText.text = Loc.F("Bölüm {0} · {1}", lm.data.levelNumber, Loc.T(lm.data.levelName));
            if (waterMinLine != null && waterFill != null && lm.data != null)
            {
                var r = waterFill.rectTransform.rect;
                waterMinLine.anchoredPosition = new Vector2(waterMinLine.anchoredPosition.x,
                    r.yMin + r.height * lm.data.minWater * 0.86f);
            }
            if (recordMarker != null)
            {
                float rx = lm.populator != null ? lm.populator.RecordX : -1f;
                bool show = rx > 0f && lm.data != null && progressTrack != null;
                recordMarker.gameObject.SetActive(show);
                if (show)
                {
                    float w = progressTrack.rect.width;
                    recordMarker.anchoredPosition = new Vector2(-w * 0.5f + w * Mathf.Clamp01(rx / lm.data.length),
                        recordMarker.anchoredPosition.y);
                }
            }
            if (toastGroup != null)
                toastGroup.alpha = 0f;
            if (hintGroup != null)
                hintGroup.alpha = 0f;
            SetVisible(true);
        }

        // Göstergeyi gösterir ya da gizler
        public void SetVisible(bool v)
        {
            if (root == null)
                return;
            root.alpha = v ? 1f : 0f;
            root.blocksRaycasts = v;
        }

        // HER KAREDE
        // Bu kısımdaki kod suyu, yakıtı, hızı ve rotayı günceller
        void Update()
        {
            if (_lm == null)
                return;
            var v = _lm.vehicle;
            var t = _lm.tank;

            if (t != null)
            {
                _displayWater = Mathf.Lerp(_displayWater, t.Water01, Time.deltaTime * 8f);
                // damacananın boyun kısmı ~%14, gövde ~%86
                if (waterFill != null)
                    waterFill.fillAmount = _displayWater * 0.86f;
                if (waterText != null)
                    waterText.text = Loc.Pct(Mathf.RoundToInt(t.Water01 * 100f));
                if (waterFill != null)
                {
                    bool danger = _lm.data != null && t.Water01 < _lm.data.minWater + 0.1f;
                    Color c = danger ? new Color(1f, 0.45f, 0.35f) : new Color(0.31f, 0.76f, 0.97f);
                    if (danger)
                        c = Color.Lerp(c, Color.white, (Mathf.Sin(Time.time * 10f) + 1f) * 0.2f);
                    waterFill.color = c;
                }
            }
            if (v != null)
            {
                if (fuelFill != null)
                {
                    fuelFill.fillAmount = v.Fuel01;
                    fuelFill.color = v.Fuel01 < 0.2f ? new Color(1f, 0.45f, 0.3f) : new Color(1f, 0.72f, 0.2f);
                }
                if (fuelText != null)
                    fuelText.text = Loc.Pct(Mathf.CeilToInt(v.Fuel01 * 100f));
                float kmh = v.SpeedKmh;
                if (speedText != null)
                    speedText.text = Mathf.RoundToInt(kmh).ToString();
                if (speedNeedle != null)
                {
                    float a = Mathf.Lerp(135f, -135f, Mathf.Clamp01(kmh / maxKmh));
                    speedNeedle.localEulerAngles = new Vector3(0, 0, a);
                }
                if (speedArc != null)
                    speedArc.fillAmount = (45f + 270f * Mathf.Clamp01(kmh / maxKmh)) / 360f;
                if (!_airHintShown && v.AirTime > 0.5f && _lm.data != null && _lm.data.levelNumber <= 2)
                {
                    _airHintShown = true;
                    ShowHint("Havadasın! GAZ burnu kaldırır, FREN indirir. Su dökmeden düz in: USTA İNİŞ bonusu!");
                }
            }

            float p = _lm.Progress01;
            if (progressFill != null)
                progressFill.fillAmount = p;
            if (progressTruck != null && progressTrack != null)
            {
                float w = progressTrack.rect.width;
                progressTruck.anchoredPosition = new Vector2(-w * 0.5f + w * p, progressTruck.anchoredPosition.y);
            }
            if (distanceText != null && _lm.data != null)
                distanceText.text = Mathf.RoundToInt(p * _lm.data.length) + " / " + Mathf.RoundToInt(_lm.data.length) + " m" +
                    (_lm.PerfectLandings > 0 ? Loc.F("   •   Usta İniş ×{0}", _lm.PerfectLandings) : "");

            if (coinText != null)
                coinText.text = _lm.Coins.ToString();
            if (billboardText != null)
                billboardText.text = _lm.BillboardsLit + "/" + (_lm.populator != null ? _lm.populator.Billboards.Count : 0);
            if (timeText != null)
            {
                int s = Mathf.FloorToInt(_lm.ElapsedTime);
                timeText.text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
            }

            // ipuçları
            if (SaveSystem.Data.showHints && _hints != null && _hintIndex < _hints.Length && _lm.State == LevelState.Playing
                && v != null)
            {
                if (v.chassis.position.x >= _hints[_hintIndex].x)
                {
                    ShowHint(_hints[_hintIndex].text);
                    _hintIndex++;
                }
            }
        }

        // GİRİŞ VE GERİ SAYIM
        // Bu kısımdaki kodlar bölümün başındaki yazılar için
        // Bölümün adını ve hedefini gösterir
        public void ShowIntro(LevelData d)
        {
            if (introGroup == null)
                return;
            introGroup.gameObject.SetActive(true);
            introGroup.alpha = 1f;
            if (introTitle != null)
                introTitle.text = Loc.F("BÖLÜM {0} · {1}", d.levelNumber, Loc.Upper(Loc.T(d.levelName)));
            if (introSubtitle != null)
                introSubtitle.text = Loc.F("Müşteri: {0}", Loc.T(d.customerName));
            if (introGoal != null)
            {
                int idx = Mathf.Clamp(d.levelNumber - 1, 0, GameConstants.LevelCount - 1);
                var save = SaveSystem.Data;
                string record = !save.cleared[idx] && save.bestDistance[idx] >= 15f
                    ? Loc.F("   •   Rekorun: {0} m", Mathf.RoundToInt(save.bestDistance[idx])) : "";
                introGoal.text = Loc.F("Hedef: suyun en az %{0} teslim et   •   Yan görev: {1}", Loc.English
                    ? Mathf.RoundToInt(d.minWater * 100f).ToString()
                    : TurkishText.Accusative(Mathf.RoundToInt(d.minWater * 100f)),
                    Loc.T(d.missionText)) + record;
            }
            if (countdownText != null)
                countdownText.text = "";
        }

        // 3, 2, 1 yazılarını gösterir
        public void ShowCountdown(string s)
        {
            if (countdownText == null)
                return;
            countdownText.text = s;
            StartCoroutine(UITween.Pop(countdownText.transform, 1.8f, 1f, 0.3f));
        }

        // Giriş yazılarını kaldırır
        public void HideIntro()
        {
            if (introGroup != null)
                StartCoroutine(FadeOut(introGroup, 0.8f, 0.5f));
        }

        // Grubu bekleyip yavaşça soldurur
        IEnumerator FadeOut(CanvasGroup g, float delay, float dur)
        {
            yield return new WaitForSeconds(delay);
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                g.alpha = 1f - t / dur;
                yield return null;
            }
            g.alpha = 0f;
            g.gameObject.SetActive(false);
        }

        // BİLDİRİM VE İPUCU
        // Bu kısımdaki kodlar ekranda kısa süre görünen yazılar için
        // Ortada kısa bir bildirim gösterir
        public void Toast(string msg, Color color)
        {
            if (toastText == null || toastGroup == null)
                return;
            toastText.text = Loc.T(msg);
            toastText.color = color;
            if (_toastCo != null)
                StopCoroutine(_toastCo);
            _toastCo = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            toastGroup.alpha = 1f;
            StartCoroutine(UITween.Pop(toastGroup.transform, 0.7f, 1f, 0.2f));
            yield return new WaitForSeconds(1.8f);
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                toastGroup.alpha = 1f - t / 0.4f;
                yield return null;
            }
            toastGroup.alpha = 0f;
        }

        // Altta bir ipucu gösterir
        public void ShowHint(string msg)
        {
            if (hintGroup == null || hintText == null)
                return;
            hintText.text = Loc.T(msg);
            if (_hintCo != null)
                StopCoroutine(_hintCo);
            _hintCo = StartCoroutine(HintRoutine());
        }

        IEnumerator HintRoutine()
        {
            for (float t = 0; t < 0.25f; t += Time.deltaTime)
            {
                hintGroup.alpha = t / 0.25f;
                yield return null;
            }
            hintGroup.alpha = 1f;
            yield return new WaitForSeconds(4.5f);
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                hintGroup.alpha = 1f - t / 0.4f;
                yield return null;
            }
            hintGroup.alpha = 0f;
        }

        // Su kaybolunca göstergeyi kırmızı yakıp söndürür
        public void FlashWater()
        {
            if (waterFrame == null)
                return;
            if (_flashCo != null)
                StopCoroutine(_flashCo);
            _flashCo = StartCoroutine(Flash());
        }

        IEnumerator Flash()
        {
            waterFrame.color = new Color(1f, 0.5f, 0.4f);
            var tr = waterFrame.transform.parent;
            if (tr != null)
                tr.localScale = Vector3.one * 1.08f;
            for (float t = 0; t < 0.25f; t += Time.deltaTime)
            {
                waterFrame.color = Color.Lerp(new Color(1f, 0.5f, 0.4f), Color.white, t / 0.25f);
                if (tr != null)
                    tr.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, t / 0.25f);
                yield return null;
            }
            waterFrame.color = Color.white;
            if (tr != null)
                tr.localScale = Vector3.one;
        }

        // Sayı değişince yazıyı bir kez büyütür
        public void Pulse(Text t)
        {
            if (t != null)
                StartCoroutine(UITween.Pop(t.transform, 1.4f, 1f, 0.2f));
        }
    }
}
