using System.Collections.Generic;
using UnityEngine;

namespace DamlaKuryesi
{
    // Bir rozetin adı ve açıklaması
    public struct BadgeInfo
    {
        public string id, title, description;

        public BadgeInfo(string id, string title, string description)
        {
            this.id = id;
            this.title = title;
            this.description = description;
        }
    }

    /// <summary>Rozet tanımları (Octalysis 2: Başarı & Gelişim).</summary>
    public static class Badges
    {
        public const string First = "badge_first"; // Rozetlerin kayıttaki adları
        public const string Full = "badge_full";
        public const string Speed = "badge_speed";
        public const string Coins = "badge_coins";
        public const string Brand = "badge_brand";
        public const string Fuel = "badge_fuel";
        public const string Summit = "badge_summit";
        public const string Stars = "badge_stars";

        public static readonly BadgeInfo[] All = // Bütün rozetler
        {
            new BadgeInfo(First, "İlk Teslimat", "İlk siparişini başarıyla teslim et."),
            new BadgeInfo(Full, "Damlası Damlasına", "Bir bölümde suyun en az %95'ini teslim et."),
            new BadgeInfo(Speed, "Hızlı Kurye", "Bir bölümü hedef sürenin altında bitir."),
            new BadgeInfo(Coins, "Jeton Avcısı", "Bir bölümdeki tüm Damla Jetonlarını topla."),
            new BadgeInfo(Brand, "Marka Elçisi", "Bir bölümdeki tüm reklam panolarını yak."),
            new BadgeInfo(Fuel, "Tasarruflu Sürücü", "Bölüm 3 veya sonrasını yakıtın %60'ı dolu bitir."),
            new BadgeInfo(Summit, "Zirve Fatihi", "Zirve Oteli'ne su ulaştır (Bölüm 5)."),
            new BadgeInfo(Stars, "Beş Yıldızlı Hizmet", "Tüm bölümlerde 3 yıldız topla."),
        };

        // Rozeti adıyla bulur
        public static BadgeInfo Get(string id)
        {
            foreach (var b in All)
                if (b.id == id)
                    return b;
            return new BadgeInfo(id, id, "");
        }

        // Rozetin listedeki sırası
        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].id == id)
                    return i;
            return -1;
        }
    }

    /// <summary>Marka Bilinirliği seviyeleri: markanın yeni bölgede tanınırlığının büyümesi.</summary>
    public static class BrandSystem
    {
        public static readonly int[] Thresholds = { 0, 300, 800, 1500, 2400, 3500 }; // Her seviyenin başladığı puan
        public static readonly string[] Titles =
        {
            "Yerel Kaynak", "Mahalle Markası", "Kasaba Favorisi", "Şehrin Suyu", "Bölge Lideri", "Türkiye'nin Damlası"
        };

        // Puana göre kaçıncı seviyede olunduğu
        public static int Level(int points)
        {
            int lv = 0;
            for (int i = 0; i < Thresholds.Length; i++)
                if (points >= Thresholds[i])
                    lv = i;
            return lv;
        }

        // Seviyenin adı
        public static string Title(int points) => Titles[Level(points)];

        /// <summary>Mevcut seviyedeki ilerleme (0-1). Son seviyede 1.</summary>
        public static float Progress(int points)
        {
            int lv = Level(points);
            if (lv >= Thresholds.Length - 1)
                return 1f;
            return Mathf.InverseLerp(Thresholds[lv], Thresholds[lv + 1], points);
        }

        // Sonraki seviye için gereken puan
        public static int NextThreshold(int points)
        {
            int lv = Level(points);
            return lv >= Thresholds.Length - 1 ? Thresholds[lv] : Thresholds[lv + 1];
        }
    }

    // Bölümün neden kaybedildiği
    public enum FailReason { None, Crash, Water, Fuel, Fall }

    // Bir yolculuğun bütün sonuçları
    public class RunResult
    {
        public bool success;
        public FailReason reason;
        public int level;
        public float water01;
        public float time;
        public float fuel01;
        public int coins, coinTotal;
        public int billboardsLit, billboardTotal;
        public int perfectLandings; // Usta İniş: havadan su kaybetmeden yere inme
        public float distance; // ulaşılan mesafe (m)
        public float prevBestDistance;
        public bool newDistanceRecord;
        public int stars;
        public bool missionDone;

        public int waterScore, timeBonus, coinScore, brandScore, landingScore, missionScore, total;
        public int damlaEarned, brandEarned;
        public bool newBest;
        public int prevBest;
        public readonly List<string> newBadges = new List<string>();
        public int brandLevelBefore, brandLevelAfter;
    }

    // Puanı, yıldızı ve kazanılanları hesaplar
    public static class ScoreCalculator
    {
        // Teslim edilen su oranına göre yıldız sayısı
        public static int Stars(LevelData d, float water01)
        {
            if (water01 >= d.starThresholds.z)
                return 3;
            if (water01 >= d.starThresholds.y)
                return 2;
            if (water01 >= d.starThresholds.x)
                return 1;
            return 0;
        }

        // Bölümün yan görevi yapıldı mı
        public static bool MissionCompleted(LevelData d, RunResult r)
        {
            if (!r.success)
                return false;
            switch (d.mission)
            {
                case MissionType.CollectAllCoins:
                    return r.coinTotal > 0 && r.coins >= r.coinTotal;
                case MissionType.WaterAtLeast:
                    return r.water01 >= d.missionValue;
                case MissionType.AllBillboards:
                    return r.billboardTotal > 0 && r.billboardsLit >= r.billboardTotal;
                case MissionType.FinishUnderTime:
                    return r.time <= d.missionValue;
                case MissionType.FuelAtLeast:
                    return r.fuel01 >= d.missionValue;
            }
            return false;
        }

        // Her kalemin puanını ve toplamı hesaplar
        public static void Compute(LevelData d, RunResult r)
        {
            r.stars = r.success ? Mathf.Max(1, Stars(d, r.water01)) : 0;
            r.missionDone = MissionCompleted(d, r);
            r.waterScore = Mathf.RoundToInt(r.water01 * 1000f);
            r.timeBonus = r.success ? Mathf.RoundToInt(Mathf.Max(0f, d.parTime - r.time) * 10f) : 0;
            r.coinScore = r.coins * 25;
            r.brandScore = r.billboardsLit * 100;
            r.landingScore = r.perfectLandings * GameConstants.PerfectLandingScore;
            r.missionScore = r.missionDone ? 200 : 0;
            r.total = r.success ? r.waterScore + r.timeBonus + r.coinScore + r.brandScore + r.landingScore + r.missionScore : 0;

            r.damlaEarned = r.coins * GameConstants.CoinDamla + r.perfectLandings * GameConstants.PerfectLandingDamla +
                (r.success ? r.stars * GameConstants.StarDamla : 0);
            r.brandEarned = r.success ? Mathf.RoundToInt(r.water01 * 100f) + r.billboardsLit * 50 + r.stars * 25 : 0;
        }
    }

    /// <summary>Sonuç ekranındaki rakip kurye sıralaması (Octalysis 5: Sosyal Etki).</summary>
    public static class RivalBoard
    {
        static readonly string[] Names = { "Usta Ayşe", "Turbo Tarık", "Dikkatli Derya", "Hızlı Hasan" };
        static readonly float[] Factor = { 1.12f, 0.95f, 0.82f, 0.66f };

        // Oyuncunun puanını rakiplerle birlikte sıralar
        public static List<KeyValuePair<string, int>> Build(int level, int playerScore)
        {
            int baseScore = 1150 + level * 180;
            var list = new List<KeyValuePair<string, int>>();
            for (int i = 0; i < Names.Length; i++)
                list.Add(new KeyValuePair<string, int>(Names[i], Mathf.RoundToInt(baseScore * Factor[i] / 10f) * 10));
            list.Add(new KeyValuePair<string, int>("SEN", playerScore));
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            return list;
        }
    }
}
