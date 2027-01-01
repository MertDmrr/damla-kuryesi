using System.Collections;
using UnityEngine;

namespace DamlaKuryesi
{
    // Bölümün aşamaları: giriş, sürüş, duraklatma, bitiş
    public enum LevelState { Intro, Playing, Paused, Ended }

    /// <summary>
    /// Bir bölümün oyun akışını yönetir: geri sayım → sürüş → teslimat / başarısızlık → sonuç.
    /// Puan, rozet, marka bilinirliği ve kayıt işlemleri burada toplanır.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; } // Her yerden ulaşılan tek bölüm yöneticisi

        public LevelData data;
        public TerrainGenerator terrain;
        public LevelPopulator populator;
        public VehicleController vehicle;
        public WaterTank tank;
        public CameraFollow cameraFollow;
        public HUDController hud;
        public PauseMenuUI pauseMenu;
        public ResultScreenUI resultScreen;
        public Vector2 startPosition = new Vector2(3.5f, 0f);

        // BÖLÜMÜN DURUMU
        // Bu kısımdaki bilgileri gösterge okur, yalnız bu sınıf değiştirir
        public LevelState State { get; private set; } = LevelState.Intro;
        public float ElapsedTime { get; private set; }
        public int Coins { get; private set; }
        public int BillboardsLit { get; private set; }
        public int PerfectLandings { get; private set; }
        public float MaxDistance { get; private set; } // Ulaşılan en uzak mesafe
        // Yolun ne kadarının gidildiği, 0 ile 1 arası
        public float Progress01 => vehicle != null && vehicle.chassis != null && data != null
            ? Mathf.Clamp01(vehicle.chassis.position.x / data.length) : 0f;

        bool _waterWarned, _fuelWarned, _recordPassed; // Uyarılar bir kez verilsin diye
        int _dropsLost, _lostAtTakeoff;
        bool _inAir;
        float _airStart, _lastPerfectLanding = -10f;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameInput.ResetPedals();
            if (data != null)
                GameSession.SelectedLevel = data.levelNumber;
        }

        // BAŞLANGIÇ
        // Bu kısımdaki kodlar araziyi, içeriği, aracı ve suyu hazırlar
        void Start()
        {
            if (terrain != null && (terrain.heights == null || terrain.heights.Length == 0))
                terrain.Generate();
            if (populator != null)
                populator.Populate();

            if (vehicle != null)
            {
                PlaceVehicle();
                vehicle.ApplyUpgrades();
                vehicle.SetFuel(data != null ? data.startFuel : 100f);
                vehicle.ControlsEnabled = false;
            }
            if (tank != null)
            {
                tank.Fill();
                tank.DropLost += OnDropLost;
            }
            if (cameraFollow != null)
                cameraFollow.SnapToTarget();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicDuck(0.8f);
                AudioManager.Instance.PlayMusic(AudioManager.Instance.gameMusic);
            }
            SaveSystem.Data.totalAttempts++;
            if (hud != null)
                hud.Init(this);
            StartCoroutine(Countdown());
        }

        // Aracı başlangıç noktasında yere oturtur
        void PlaceVehicle()
        {
            float ground = terrain != null ? terrain.HeightAt(startPosition.x) : 0f;
            // gövde merkezi, tekerlekler zemine değecek yükseklikte (bağlantı noktası -0.55, yarıçap 0.42)
            Vector3 p = new Vector3(startPosition.x, ground + 0.55f + 0.42f + 0.05f, 0f);
            Vector3 delta = p - vehicle.chassis.transform.position;
            vehicle.transform.position += delta;
        }

        // Bölümü tanıtır ve geri sayar, sonra sürüş başlar
        IEnumerator Countdown()
        {
            State = LevelState.Intro;
            if (hud != null)
                hud.ShowIntro(data);
            yield return new WaitForSeconds(1.2f);
            var am = AudioManager.Instance;
            for (int i = 3; i >= 1; i--)
            {
                if (hud != null)
                    hud.ShowCountdown(i.ToString());
                if (am != null)
                    am.Play(am.beep, 0.7f);
                yield return new WaitForSeconds(0.7f);
            }
            if (hud != null)
                hud.ShowCountdown(Loc.T("YOLA ÇIK!"));
            if (am != null)
                am.Play(am.go, 0.8f);
            if (hud != null)
                hud.HideIntro();
            State = LevelState.Playing;
            if (vehicle != null)
                vehicle.ControlsEnabled = true;
        }

        // HER KAREDE
        // Bu kısımdaki kod süreye, mesafeye, uyarılara ve kaybetme koşullarına bakar
        void Update()
        {
            if (GameInput.PausePressed && (State == LevelState.Playing || State == LevelState.Paused))
            {
                if (State == LevelState.Paused)
                    Resume();
                else
                    Pause();
            }
            if (State == LevelState.Playing && GameInput.RestartPressed)
                Restart();

            if (State != LevelState.Playing)
                return;
            ElapsedTime += Time.deltaTime;
            if (vehicle != null && vehicle.chassis != null)
            {
                MaxDistance = Mathf.Max(MaxDistance, vehicle.chassis.position.x);
                TrackAirtime();
                // Rekor bayrağını geçme
                if (!_recordPassed && populator != null && populator.RecordX > 0f
                    && vehicle.chassis.position.x > populator.RecordX)
                {
                    _recordPassed = true;
                    if (hud != null)
                        hud.Toast("Rekor mesafeni geçtin!", new Color(1f, 0.62f, 0.11f));
                    if (SimpleFX.Instance != null)
                        SimpleFX.Instance.Sparkle(vehicle.chassis.position + Vector2.up * 1.2f, new Color(1f, 0.7f, 0.2f), 10);
                }
            }

            // Uyarılar
            if (tank != null && !_waterWarned && tank.Water01 < data.minWater + 0.1f)
            {
                _waterWarned = true;
                if (hud != null)
                    hud.Toast("Dikkat! Su azalıyor — yavaşla!", new Color(1f, 0.45f, 0.35f));
                AudioManager.Sfx(AudioManager.Instance != null ? AudioManager.Instance.warning : null, 0.7f);
            }
            if (vehicle != null && !_fuelWarned && vehicle.Fuel01 < 0.2f)
            {
                _fuelWarned = true;
                if (hud != null)
                    hud.Toast("Yakıt azaldı! Bidonları kaçırma.", new Color(1f, 0.6f, 0.2f));
            }

            // Başarısızlık koşulları
            if (tank != null && tank.Water01 < data.minWater)
            {
                Fail(FailReason.Water);
                return;
            }
            if (vehicle != null && vehicle.StuckOutOfFuelTime > 2.5f)
            {
                Fail(FailReason.Fuel);
                return;
            }
            if (vehicle != null && terrain != null && vehicle.chassis.position.y < terrain.MinHeight - 25f)
            {
                Fail(FailReason.Fall);
                return;
            }
            // Teslimat (tetikleyiciye ek güvence)
            if (vehicle != null && vehicle.chassis.position.x >= data.length + 1.5f)
                OnReachedDelivery();
        }

        // OLAYLAR
        // Bu kısımdaki kodlar jeton, yakıt, pano ve su kaybı için
        // Jeton toplanınca
        public void OnCoinCollected(Pickup p)
        {
            Coins++;
            SaveSystem.Data.totalCoins++;
            var am = AudioManager.Instance;
            if (am != null)
                am.Play(am.coin, 0.7f, 1f + (Coins % 5) * 0.04f);
            if (SimpleFX.Instance != null)
                SimpleFX.Instance.Sparkle(p.transform.position, new Color(1f, 0.85f, 0.3f), 6);
            if (hud != null)
                hud.Pulse(hud.coinText);
        }

        // Yakıt bidonu toplanınca
        public void OnFuelCollected(Pickup p)
        {
            if (vehicle != null)
                vehicle.AddFuel(p.fuelAmount);
            _fuelWarned = false;
            var am = AudioManager.Instance;
            if (am != null)
                am.Play(am.fuel, 0.8f);
            if (hud != null)
                hud.Toast("+Yakıt", new Color(0.4f, 0.9f, 0.5f));
        }

        // Pano önünden geçilince: tank yeterince doluysa pano yanar
        public bool OnBillboardPassed(Billboard b)
        {
            bool lit = tank != null && tank.Water01 >= GameConstants.BillboardWaterThreshold;
            var am = AudioManager.Instance;
            if (lit)
            {
                BillboardsLit++;
                if (am != null)
                    am.Play(am.billboard, 0.8f);
                if (hud != null)
                    hud.Toast("Reklam panosu yandı! +Marka", new Color(1f, 0.85f, 0.2f));
                if (SimpleFX.Instance != null)
                    SimpleFX.Instance.Sparkle(b.Center, new Color(1f, 0.95f, 0.5f), 12);
            }
            else if (hud != null)
                hud.Toast("Tank %70'in altında, pano yanmadı...", new Color(0.8f, 0.85f, 0.9f));
            return lit;
        }

        // Tanktan damla düşünce
        void OnDropLost(Vector2 pos)
        {
            _dropsLost++;
            if (hud != null)
                hud.FlashWater();
        }

        // USTA İNİŞ
        // Bu kısımdaki kodlar su dökmeden düzgün inişi ödüllendirir
        // Kalkış ve iniş anını takip eder
        void TrackAirtime()
        {
            bool air = !vehicle.Grounded;
            if (air && !_inAir)
            {
                _inAir = true;
                _airStart = Time.time;
                _lostAtTakeoff = _dropsLost;
            }
            else if (!air && _inAir)
            {
                _inAir = false;
                if (Time.time - _airStart >= GameConstants.PerfectLandingMinAir)
                    StartCoroutine(CheckLanding(_lostAtTakeoff));
            }
        }

        /// <summary>
        /// İnişten kısa süre sonra: kalkıştan beri tek damla kaybedilmediyse ve araç zemin eğimine
        /// paralel duruyorsa (yokuş/iniş üstünde de) Usta İniş ödülü verilir.
        /// </summary>
        IEnumerator CheckLanding(int lostBefore)
        {
            yield return new WaitForSeconds(0.5f);
            if (State != LevelState.Playing || vehicle == null || vehicle.Crashed)
                yield break;
            if (_dropsLost != lostBefore)
                yield break;
            float slopeAngle = terrain != null ? Mathf.Atan(terrain.SlopeAt(vehicle.chassis.position.x)) * Mathf.Rad2Deg : 0f;
            float bodyAngle = Mathf.DeltaAngle(0f, vehicle.chassis.rotation);
            if (Mathf.Abs(Mathf.DeltaAngle(bodyAngle, slopeAngle)) > 25f)
                yield break;
            if (Time.time - _lastPerfectLanding < 1f)
                yield break;
            _lastPerfectLanding = Time.time;
            PerfectLandings++;
            SaveSystem.Data.totalPerfectLandings++;
            var am = AudioManager.Instance;
            if (am != null)
                am.Play(am.star, 0.7f, 1.15f);
            if (hud != null)
                hud.Toast(Loc.F("Usta İniş! +{0} puan", GameConstants.PerfectLandingScore), new Color(0.45f, 0.95f, 1f));
            if (SimpleFX.Instance != null)
                SimpleFX.Instance.Sparkle(vehicle.chassis.position + Vector2.up * 1.4f, new Color(0.6f, 0.9f, 1f), 10);
        }

#if !UNITY_EDITOR
        void OnApplicationFocus(bool focus) { if (!focus && State == LevelState.Playing) Pause(); }
        void OnApplicationPause(bool paused) { if (paused && State == LevelState.Playing) Pause(); }
#endif

        // BÖLÜMÜN SONU
        // Bu kısımdaki kodlar teslimat ve kaybetme için
        // Araç devrildi
        public void OnVehicleCrashed()
        {
            if (State == LevelState.Playing)
                Fail(FailReason.Crash);
        }

        // Teslimat noktasına ulaşıldı
        public void OnReachedDelivery()
        {
            if (State != LevelState.Playing)
                return;
            Finish(true, FailReason.None);
        }

        void Fail(FailReason reason)
        {
            if (State != LevelState.Playing)
                return;
            Finish(false, reason);
        }

        // Aracı ve suyu durdurur, sonucu hesaplar
        void Finish(bool success, FailReason reason)
        {
            State = LevelState.Ended;
            if (tank != null)
                tank.Freeze();
            if (vehicle != null)
                vehicle.StopEngine();
            var r = BuildResult(success, reason);
            ApplyProgress(r);
            StartCoroutine(ShowResult(r));
        }

        // Yolculuğun sayılarını tek yerde toplar
        RunResult BuildResult(bool success, FailReason reason)
        {
            var r = new RunResult
            {
                success = success,
                reason = reason,
                level = data.levelNumber,
                water01 = tank != null ? tank.Water01 : 0f,
                time = ElapsedTime,
                fuel01 = vehicle != null ? vehicle.Fuel01 : 0f,
                coins = Coins,
                coinTotal = populator != null ? populator.CoinCount : 0,
                billboardsLit = BillboardsLit,
                billboardTotal = populator != null ? populator.Billboards.Count : 0,
                perfectLandings = PerfectLandings,
                distance = success ? data.length : Mathf.Clamp(MaxDistance, 0f, data.length),
            };
            ScoreCalculator.Compute(data, r);
            return r;
        }

        // Rekorları, puanları ve rozetleri kayda işler
        void ApplyProgress(RunResult r)
        {
            var d = SaveSystem.Data;
            int idx = Mathf.Clamp(data.levelNumber - 1, 0, GameConstants.LevelCount - 1);
            r.brandLevelBefore = BrandSystem.Level(d.brandPoints);
            r.prevBest = d.bestScore[idx];
            r.prevBestDistance = d.bestDistance[idx];
            if (r.distance > d.bestDistance[idx] + 0.5f)
            {
                r.newDistanceRecord = d.bestDistance[idx] > 0f;
                d.bestDistance[idx] = r.distance;
            }

            if (r.success)
            {
                bool firstClear = !d.cleared[idx];
                d.cleared[idx] = true;
                d.totalDeliveries++;
                if (r.total > d.bestScore[idx])
                {
                    d.bestScore[idx] = r.total;
                    r.newBest = true;
                }
                d.bestStars[idx] = Mathf.Max(d.bestStars[idx], r.stars);
                d.bestWater[idx] = Mathf.Max(d.bestWater[idx], r.water01);
                if (d.bestTime[idx] <= 0f || r.time < d.bestTime[idx])
                    d.bestTime[idx] = r.time;
                if (firstClear)
                    r.damlaEarned += GameConstants.FirstClearDamla;
                if (r.missionDone && !d.missionDone[idx])
                {
                    d.missionDone[idx] = true;
                    r.damlaEarned += GameConstants.MissionDamla;
                }
                if (data.levelNumber < GameConstants.LevelCount)
                    d.unlockedLevel = Mathf.Max(d.unlockedLevel, data.levelNumber + 1);

                // Rozetler
                TryBadge(r, Badges.First, true);
                TryBadge(r, Badges.Full, r.water01 >= 0.95f);
                TryBadge(r, Badges.Speed, r.time <= data.parTime);
                TryBadge(r, Badges.Coins, r.coinTotal > 0 && r.coins >= r.coinTotal);
                TryBadge(r, Badges.Brand, r.billboardTotal > 0 && r.billboardsLit >= r.billboardTotal);
                TryBadge(r, Badges.Fuel, r.fuel01 >= 0.6f && data.levelNumber >= 3);
                TryBadge(r, Badges.Summit, data.levelNumber == GameConstants.LevelCount);
                bool allThree = true;
                for (int i = 0; i < GameConstants.LevelCount; i++)
                    if (d.bestStars[i] < 3)
                        allThree = false;
                TryBadge(r, Badges.Stars, allThree);
            }
            d.damla += r.damlaEarned;
            d.brandPoints += r.brandEarned;
            r.brandLevelAfter = BrandSystem.Level(d.brandPoints);
            SaveSystem.Save();
        }

        // Koşul sağlandıysa rozeti verir
        void TryBadge(RunResult r, string id, bool condition)
        {
            if (condition && SaveSystem.GrantBadge(id))
                r.newBadges.Add(id);
        }

        // Kısa bir beklemeden sonra sonuç ekranını açar
        IEnumerator ShowResult(RunResult r)
        {
            var am = AudioManager.Instance;
            if (!r.success && hud != null)
            {
                string msg = r.reason == FailReason.Crash ? "Kamyonet devrildi!" :
                    r.reason == FailReason.Water ? "Tankta yeterli su kalmadı!" :
                    r.reason == FailReason.Fuel ? "Yakıt bitti!" : "Yoldan çıktın!";
                hud.Toast(msg, new Color(1f, 0.4f, 0.3f));
            }
            if (r.success && hud != null)
                hud.Toast("Teslimat noktasına ulaştın!", new Color(0.4f, 1f, 0.6f));
            yield return new WaitForSeconds(r.success ? 1.4f : 1.6f);
            if (am != null)
                am.Play(r.success ? am.success : am.fail, 0.9f);
            if (hud != null)
                hud.SetVisible(false);
            if (resultScreen != null)
                resultScreen.Show(r, data);
        }

        // DURAKLATMA VE GEÇİŞLER
        // Bu kısımdaki kodlar duraklatma menüsü ve sahne değiştirmek için
        public void Pause()
        {
            if (State != LevelState.Playing)
                return;
            State = LevelState.Paused;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            GameInput.ResetPedals();
            if (pauseMenu != null)
                pauseMenu.Show();
        }

        // Oyunu sürdürür
        public void Resume()
        {
            if (State != LevelState.Paused)
                return;
            State = LevelState.Playing;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (pauseMenu != null)
                pauseMenu.Hide();
        }

        public void Restart() => SceneLoader.Reload();

        public void GoToMenu() => SceneLoader.Load(GameConstants.SceneMainMenu);

        public void GoToLevelSelect() => SceneLoader.Load(GameConstants.SceneLevelSelect);

        // Sıradaki bölüme geçer, son bölümden sonra listeye döner
        public void NextLevel()
        {
            int next = data.levelNumber + 1;
            if (next > GameConstants.LevelCount)
            {
                GoToLevelSelect();
                return;
            }
            GameSession.SelectedLevel = next;
            SceneLoader.Load(GameConstants.LevelScene(next));
        }

        // Sahne kapanırken haberleşmeyi kapatır
        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (tank != null)
                tank.DropLost -= OnDropLost;
        }
    }
}
