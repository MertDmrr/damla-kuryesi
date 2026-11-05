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
        public const string StudentNo = "2506127004";
        public const string Version = "1.2.0";

        public const int LevelCount = 5;

        public const string SceneMainMenu = "MainMenu";
        public const string SceneLevelSelect = "LevelSelect";
        public static string LevelScene(int level) => "Level" + level;

        public const string GddFileName = "DamlaKuryesi_GDD.pdf";

        // Gameplay
        public const float BillboardWaterThreshold = 0.70f; // pano yalnızca tank bu orandan doluyken yanar
        public const int CoinDamla = 10;
        public const int MissionDamla = 100;
        public const int StarDamla = 20;
        public const int FirstClearDamla = 50;

        // Usta İniş: en az bu kadar havada kalıp su kaybetmeden düz inince ödül
        public const float PerfectLandingMinAir = 0.45f;
        public const int PerfectLandingScore = 40;
        public const int PerfectLandingDamla = 3;
    }

    /// <summary>Sahneler arası taşınan oturum bilgisi.</summary>
    public static class GameSession
    {
        public static int SelectedLevel = 1;
    }
}
