namespace DamlaKuryesi
{
    /// <summary>
    /// Oyun genelindeki sabit bilgiler (isimler, sahne adları, künye).
    /// </summary>
    public static class GameConstants
    {
        public const string GameName = "Damla Kuryesi";
        public const string CompanyName = "Damla";
        public const string Slogan = "Pınardan kapına, damlası damlasına!";
        public const string Developer = "Mert Demir";
        public const string Version = "1.3.0";

        public const int LevelCount = 5; // Oyundaki bölüm sayısı

        public const string SceneMainMenu = "MainMenu"; // Sahnelerin adları
        public const string SceneLevelSelect = "LevelSelect";

        // Bölümün sahne adı: Level1, Level2...
        public static string LevelScene(int level) => "Level" + level;

        // OYUN KURALLARI
        // Bu kısımdaki sayılar kazanılan Damla Puanı ve sınırlar için
        public const float BillboardWaterThreshold = 0.70f; // pano yalnızca tank bu orandan doluyken yanar
        public const int CoinDamla = 10; // Bir jetonun değeri
        public const int MissionDamla = 100; // Yan görev ödülü
        public const int StarDamla = 20; // Yıldız başına ödül
        public const int FirstClearDamla = 50; // Bir bölümü ilk kez bitirme ödülü

        // Usta İniş: en az bu kadar havada kalıp su kaybetmeden düz inince ödül
        public const float PerfectLandingMinAir = 0.45f;
        public const int PerfectLandingScore = 40;
        public const int PerfectLandingDamla = 3;
    }

    /// <summary>Sahneler arası taşınan oturum bilgisi.</summary>
    public static class GameSession
    {
        public static int SelectedLevel = 1; // Seçilen bölümün numarası
    }
}
