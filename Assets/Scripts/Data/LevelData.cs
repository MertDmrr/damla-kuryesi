using System;
using UnityEngine;

namespace DamlaKuryesi
{
    // Tepe, rampa, vadi ve taşlı yol
    public enum FeatureType { Hill, Kicker, Valley, Washboard }

    // Yola eklenen tek bir engel
    [Serializable]
    public struct TerrainFeature
    {
        public FeatureType type;
        public float x; // Başladığı yer, genişliği ve yüksekliği
        public float width;
        public float height;

        public TerrainFeature(FeatureType type, float x, float width, float height)
        {
            this.type = type;
            this.x = x;
            this.width = width;
            this.height = height;
        }
    }

    // Yan görev türleri
    public enum MissionType { CollectAllCoins, WaterAtLeast, AllBillboards, FinishUnderTime, FuelAtLeast }

    /// <summary>
    /// Bir bölümün tüm tasarım verisi. Arazi bu veriden deterministik olarak üretilir
    /// (veri odaklı seviye tasarımı) — değerleri değiştirip Play'e basmak yeterlidir.
    /// </summary>
    [CreateAssetMenu(menuName = "Damla Kuryesi/Bölüm Verisi", fileName = "LevelData")]
    public class LevelData : ScriptableObject
    {
        [Header("Kimlik")]
        public int levelNumber = 1;
        public string levelName = "Kaynak Yolu";
        public string customerName = "Mahalle Bakkalı";
        [TextArea(2, 4)] public string description;
        [Range(1, 5)] public int difficulty = 1;

        [Header("Arazi Üretimi")]
        public float length = 220f;
        public int seed = 11;
        [Tooltip("x = genlik (m), y = dalga boyu (m)")]
        public Vector2[] octaves = { new Vector2(2.4f, 46f), new Vector2(0.7f, 15f) };
        public float bumpAmplitude; // Yoldaki küçük tümseklerin boyu
        public float bumpWavelength = 3f;
        [Tooltip("Metre başına genel yükselme (zirveye tırmanış)")]
        public float trend;
        [Tooltip("İzin verilen en büyük eğim (dy/dx). 0.32 ≈ 18°, 0.9 ≈ 42°")]
        public float maxSlope = 0.32f;
        public TerrainFeature[] features = new TerrainFeature[0];
        [Tooltip("Buzlu (kaygan) bölgeler: x = başlangıç, y = bitiş")]
        public Vector2[] iceZones = new Vector2[0];

        [Header("Kurallar")]
        [Range(0f, 1f)] public float minWater = 0.4f; // Bölümü geçmek için gereken en az su
        [Tooltip("1, 2 ve 3 yıldız için gereken su oranı")]
        public Vector3 starThresholds = new Vector3(0.4f, 0.7f, 0.9f);
        public float parTime = 40f; // Hedef süre (saniye)
        public float startFuel = 100f; // Başlangıçtaki yakıt

        [Header("Toplanabilirler")]
        [Tooltip("Jeton grupları: x = konum, y = yerden yükseklik")]
        public Vector2[] coinClusters = new Vector2[0];
        public int coinsPerCluster = 5;
        public float[] fuelCans = new float[0]; // Yakıt bidonlarının yerleri
        public float[] billboards = new float[0]; // Reklam panolarının yerleri

        [Header("Yan Görev")]
        public MissionType mission = MissionType.CollectAllCoins;
        public float missionValue; // Yan görevde ulaşılması gereken değer
        public string missionText = "Tüm Damla Jetonlarını topla";

        [Header("Görsel Tema")]
        public Color skyTop = new Color(0.49f, 0.78f, 0.95f);
        public Color skyBottom = new Color(0.85f, 0.95f, 1f);
        public Color groundTop = new Color(0.55f, 0.43f, 0.29f);
        public Color groundBottom = new Color(0.36f, 0.26f, 0.19f);
        public Color edgeColor = new Color(0.42f, 0.76f, 0.29f);
        public Color iceColor = new Color(0.75f, 0.91f, 1f);
        public Color farTint = Color.white;
        public Color nearTint = Color.white;
        public Sprite skySprite;
        public Sprite farSprite;
        public Sprite nearSprite;
        public Sprite customerSprite;
        public Sprite[] decorations = new Sprite[0];
        public float decorationSpacing = 9f;
        public bool snow; // Kar yağıyor mu
    }
}
