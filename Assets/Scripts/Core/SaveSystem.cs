using System;
using System.Collections.Generic;
using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>Oyuncunun kalıcı ilerleme verisi (JSON olarak PlayerPrefs'e yazılır).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int unlockedLevel = 1; // Açılmış son bölüm

        // BÖLÜM REKORLARI
        // Her bölüm için ayrı saklanan en iyi sonuçlar
        public int[] bestScore = new int[GameConstants.LevelCount];
        public int[] bestStars = new int[GameConstants.LevelCount];
        public float[] bestWater = new float[GameConstants.LevelCount];
        public float[] bestTime = new float[GameConstants.LevelCount];
        public bool[] missionDone = new bool[GameConstants.LevelCount];
        public bool[] cleared = new bool[GameConstants.LevelCount];
        public float[] bestDistance = new float[GameConstants.LevelCount]; // ulaşılan en uzak mesafe (m)
        public List<string> badges = new List<string>(); // Kazanılan rozetler

        public int damla; // oyun içi para birimi (Damla Puanı)
        public int brandPoints; // Marka Bilinirliği puanı
        public int engineLv, suspensionLv, tireLv, lidLv; // Garajdaki geliştirmelerin seviyeleri
        public int totalDeliveries, totalCoins, totalAttempts, totalPerfectLandings; // Bütün oyunun toplamları

        // AYARLAR
        // Bu kısımdaki seçimler ayarlar ekranından değişir
        public float musicVolume = 0.75f;
        public float sfxVolume = 0.9f;
        public bool showPedals = true;
        public bool showHints = true;
        public bool fullscreen = true;
        public int quality = -1; // -1: proje varsayılanı
        public bool storySeen; // Açılış hikâyesi gösterildi mi
        public int language = -1; // -1: cihazın dili, 0: Türkçe, 1: İngilizce
    }

    // Kaydı cihazdan okur ve cihaza yazar
    public static class SaveSystem
    {
        const string Key = "DamlaKuryesi.Save.v1";
        static SaveData _data;

        // Kayıt ilk istendiğinde okunur
        public static SaveData Data
        {
            get
            {
                if (_data == null)
                    Load();
                return _data;
            }
        }

        // Kaydı okur, bozuksa yeni bir kayıt açar
        public static void Load()
        {
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                _data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Kayıt okunamadı, yeni kayıt oluşturuluyor: " + e.Message);
                _data = new SaveData();
            }
            Sanitize(_data);
        }

        // Eski ya da eksik kayıtları bugünkü bölüm sayısına uydurur
        static void Sanitize(SaveData d)
        {
            int n = GameConstants.LevelCount;
            if (d.bestScore == null || d.bestScore.Length != n)
                d.bestScore = Resize(d.bestScore, n);
            if (d.bestStars == null || d.bestStars.Length != n)
                d.bestStars = Resize(d.bestStars, n);
            if (d.bestWater == null || d.bestWater.Length != n)
                d.bestWater = Resize(d.bestWater, n);
            if (d.bestTime == null || d.bestTime.Length != n)
                d.bestTime = Resize(d.bestTime, n);
            if (d.missionDone == null || d.missionDone.Length != n)
                d.missionDone = Resize(d.missionDone, n);
            if (d.cleared == null || d.cleared.Length != n)
                d.cleared = Resize(d.cleared, n);
            if (d.bestDistance == null || d.bestDistance.Length != n)
                d.bestDistance = Resize(d.bestDistance, n);
            if (d.badges == null)
                d.badges = new List<string>();
            d.unlockedLevel = Mathf.Clamp(d.unlockedLevel, 1, n);
        }

        // Diziyi yeni boya getirir, eski değerleri korur
        static T[] Resize<T>(T[] src, int n)
        {
            var a = new T[n];
            if (src != null)
                Array.Copy(src, a, Mathf.Min(n, src.Length));
            return a;
        }

        // Kaydı cihaza yazar
        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        // İlerlemeyi siler, ayarları korur
        public static void ResetProgress()
        {
            var old = Data;
            _data = new SaveData
            {
                musicVolume = old.musicVolume,
                sfxVolume = old.sfxVolume,
                showPedals = old.showPedals,
                showHints = old.showHints,
                fullscreen = old.fullscreen,
                quality = old.quality,
                language = old.language,
                storySeen = true
            };
            Save();
        }

        // Rozet kazanıldı mı
        public static bool HasBadge(string id) => Data.badges.Contains(id);

        /// <summary>Rozeti verir; yeni kazanıldıysa true döner.</summary>
        public static bool GrantBadge(string id)
        {
            if (Data.badges.Contains(id))
                return false;
            Data.badges.Add(id);
            return true;
        }
    }
}
