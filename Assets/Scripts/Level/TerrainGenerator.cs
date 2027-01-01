using System.Collections.Generic;
using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>
    /// LevelData'dan Hill Climb tarzı engebeli arazi üretir:
    /// gürültü katmanları + tasarlanmış özellikler (tepe, rampa, vadi, taşlı yol) + eğim sınırı.
    /// Çıktı: doldurulmuş zemin mesh'i, üst kenar şeridi ve EdgeCollider2D'ler (buz bölgeleri ayrı malzemeli).
    /// </summary>
    [ExecuteAlways]
    public class TerrainGenerator : MonoBehaviour
    {
        public LevelData data;

        [Header("Görsel")]
        public MeshFilter fillMesh;
        public MeshRenderer fillRenderer;
        public MeshFilter edgeMesh;
        public MeshRenderer edgeRenderer;
        public float bottomDepth = 40f; // Zeminin ekranın altına kadar inmesi için derinlik
        public float edgeThickness = 0.5f;
        public float edgeLift = 0.16f;

        [Header("Fizik")]
        public PhysicsMaterial2D groundMaterial;
        public PhysicsMaterial2D iceMaterial;

        public const float Dx = 0.5f; // İki nokta arasındaki mesafe
        public const float StartX = -30f; // Arazinin başladığı yer
        public const float StartFlat = 14f; // Başlangıçtaki düz yolun sonu

        [HideInInspector] public float[] heights; // Her noktanın yüksekliği
        public readonly List<Collider2D> Colliders = new List<Collider2D>();
        public float MinHeight { get; private set; }
        public float MaxHeight { get; private set; }

        public static TerrainGenerator Instance { get; private set; }

        void OnEnable()
        {
            Instance = this;
        }

        void Awake()
        {
            Instance = this;
            if (Application.isPlaying)
                Generate();
        }

        // RASTGELE AMA SABİT TEPELER
        // Bu kısımdaki kodlar aynı bölümde her zaman aynı araziyi üretir
        // Sayıdan, hep aynı çıkan rastgele görünümlü bir değer üretir
        static float Hash(int n)
        {
            unchecked
            {
                n = (n << 13) ^ n;
                int t = (n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff;
                return 1f - t / 1073741824f;
            }
        }

        // Bu değerlerin arasını yumuşakça doldurur
        static float Noise(float x)
        {
            int i = Mathf.FloorToInt(x);
            float f = x - i;
            float u = f * f * f * (f * (f * 6f - 15f) + 10f);
            float a = Hash(i), b = Hash(i + 1);
            return a + (b - a) * u;
        }

        // 0'dan 1'e yumuşak geçiş
        static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // Bölüm verisine göre bütün noktaların yüksekliğini hesaplar
        public static float[] BuildHeights(LevelData d)
        {
            float x1 = d.length + 60f;
            int n = Mathf.RoundToInt((x1 - StartX) / Dx) + 1;
            var ys = new float[n];
            for (int i = 0; i < n; i++)
            {
                float x = StartX + i * Dx;
                float y = 0f;
                for (int k = 0; k < d.octaves.Length; k++)
                    y += d.octaves[k].x * Noise(x / d.octaves[k].y + d.seed * 0.731f + k * 17.31f);
                float rough = Smooth01((x - 10f) / 40f);
                y *= 0.35f + 0.65f * rough;
                if (d.bumpAmplitude > 0f)
                    y += d.bumpAmplitude * rough * Noise(x / Mathf.Max(0.1f, d.bumpWavelength) + 913.7f + d.seed);
                y += d.trend * Mathf.Max(0f, x);
                foreach (var f in d.features)
                {
                    switch (f.type)
                    {
                        case FeatureType.Hill:
                            if (x >= f.x && x <= f.x + f.width)
                                y += f.height * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (x - f.x) / f.width));
                            break;
                        case FeatureType.Valley:
                            if (x >= f.x && x <= f.x + f.width)
                                y -= f.height * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (x - f.x) / f.width));
                            break;
                        case FeatureType.Kicker:
                            if (x >= f.x && x < f.x + f.width)
                                y += f.height * Smooth01((x - f.x) / f.width);
                            else if (x >= f.x + f.width && x < f.x + f.width + 3f)
                                y += f.height * (1f - (x - f.x - f.width) / 3f);
                            break;
                        case FeatureType.Washboard:
                            if (x >= f.x && x <= f.x + f.width)
                                y += f.height * Mathf.Abs(Mathf.Sin(Mathf.PI * (x - f.x) / 1.6f));
                            break;
                    }
                }
                ys[i] = y;
            }
            // yumuşatma
            for (int p = 0; p < 2; p++)
            {
                var c = (float[])ys.Clone();
                for (int i = 1; i < n - 1; i++)
                    ys[i] = (c[i - 1] + c[i] * 2f + c[i + 1]) / 4f;
            }
            // eğim sınırı
            float m = d.maxSlope * Dx;
            for (int i = 1; i < n; i++)
            {
                float dy = ys[i] - ys[i - 1];
                if (dy > m)
                    ys[i] = ys[i - 1] + m;
                else if (dy < -m)
                    ys[i] = ys[i - 1] - m;
            }
            // başlangıç ve bitiş düzlükleri
            float endStart = d.length - 4f;
            int iS = Mathf.RoundToInt((StartFlat - StartX) / Dx);
            int iE = Mathf.Clamp(Mathf.RoundToInt((endStart - StartX) / Dx), 0, n - 1);
            float yS = ys[iS], yE = ys[iE];
            for (int i = 0; i < n; i++)
            {
                float x = StartX + i * Dx;
                if (x <= StartFlat)
                    ys[i] = yS;
                else if (x < StartFlat + 8f)
                    ys[i] = yS + (ys[i] - yS) * Smooth01((x - StartFlat) / 8f);
                if (x >= endStart)
                    ys[i] = yE;
                else if (x > endStart - 10f)
                    ys[i] = yE + (ys[i] - yE) * Smooth01((endStart - x) / 10f);
            }
            for (int i = 0; i < n; i++)
                ys[i] -= yS;
            return ys;
        }

        // ARAZİYİ SORMA
        // Bu kısımdaki kodlar başka sınıfların zemini öğrenmesi için
        // Verilen noktadaki zemin yüksekliği
        public float HeightAt(float x)
        {
            if (heights == null || heights.Length < 2)
                return 0f;
            float f = (x - StartX) / Dx;
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, heights.Length - 2);
            float u = Mathf.Clamp01(f - i);
            return Mathf.Lerp(heights[i], heights[i + 1], u);
        }

        // Verilen noktadaki eğim
        public float SlopeAt(float x)
        {
            return (HeightAt(x + 0.75f) - HeightAt(x - 0.75f)) / 1.5f;
        }

        static Color Lin(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;

        // Bu nokta buzlu mu
        public bool IsIce(float x)
        {
            if (data == null || data.iceZones == null)
                return false;
            foreach (var z in data.iceZones)
                if (x >= z.x && x <= z.y)
                    return true;
            return false;
        }

        // ARAZİYİ ÇİZME
        // Bu kısımdaki kodlar zemini, çim şeridini ve çarpışma çizgisini kurar
        [ContextMenu("Araziyi Yeniden Üret")]
        public void Generate()
        {
            if (data == null)
                return;
            heights = BuildHeights(data);
            int n = heights.Length;
            MinHeight = float.MaxValue;
            MaxHeight = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                MinHeight = Mathf.Min(MinHeight, heights[i]);
                MaxHeight = Mathf.Max(MaxHeight, heights[i]);
            }
            BuildFillMesh();
            BuildEdgeMesh();
            BuildColliders();
        }

        // Toprağın dolgusu
        void BuildFillMesh()
        {
            if (fillMesh == null)
                return;
            int n = heights.Length;
            float bottom = MinHeight - bottomDepth;
            var v = new Vector3[n * 2];
            var uv = new Vector2[n * 2];
            var col = new Color[n * 2];
            var tri = new int[(n - 1) * 6];
            for (int i = 0; i < n; i++)
            {
                float x = StartX + i * Dx, y = heights[i];
                v[i * 2] = new Vector3(x, y, 0);
                v[i * 2 + 1] = new Vector3(x, bottom, 0);
                uv[i * 2] = new Vector2(x / 6f, y / 6f);
                uv[i * 2 + 1] = new Vector2(x / 6f, bottom / 6f);
                col[i * 2] = Lin(data.groundTop);
                col[i * 2 + 1] = Lin(data.groundBottom);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 2, t = i * 6;
                tri[t] = a;
                tri[t + 1] = a + 2;
                tri[t + 2] = a + 1;
                tri[t + 3] = a + 1;
                tri[t + 4] = a + 2;
                tri[t + 5] = a + 3;
            }
            var mesh = new Mesh { name = "TerrainFill" };
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.colors = col;
            mesh.triangles = tri;
            mesh.RecalculateBounds();
            fillMesh.sharedMesh = mesh;
            if (fillRenderer != null)
                fillRenderer.sortingOrder = 0;
        }

        // Üstteki çim ya da kar şeridi
        void BuildEdgeMesh()
        {
            if (edgeMesh == null)
                return;
            int n = heights.Length;
            var v = new Vector3[n * 2];
            var uv = new Vector2[n * 2];
            var col = new Color[n * 2];
            var tri = new int[(n - 1) * 6];
            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = StartX + i * Dx, y = heights[i];
                float yPrev = heights[Mathf.Max(0, i - 1)], yNext = heights[Mathf.Min(n - 1, i + 1)];
                Vector2 tangent = new Vector2(2f * Dx, yNext - yPrev).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                if (i > 0)
                    dist += new Vector2(Dx, heights[i] - heights[i - 1]).magnitude;
                Vector2 top = new Vector2(x, y) + normal * edgeLift;
                Vector2 bot = new Vector2(x, y) - normal * edgeThickness;
                v[i * 2] = top;
                v[i * 2 + 1] = bot;
                uv[i * 2] = new Vector2(dist / 4f, 1f);
                uv[i * 2 + 1] = new Vector2(dist / 4f, 0f);
                Color c = Lin(IsIce(x) ? data.iceColor : data.edgeColor);
                col[i * 2] = c;
                col[i * 2 + 1] = c;
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 2, t = i * 6;
                tri[t] = a;
                tri[t + 1] = a + 2;
                tri[t + 2] = a + 1;
                tri[t + 3] = a + 1;
                tri[t + 4] = a + 2;
                tri[t + 5] = a + 3;
            }
            var mesh = new Mesh { name = "TerrainEdge" };
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.colors = col;
            mesh.triangles = tri;
            mesh.RecalculateBounds();
            edgeMesh.sharedMesh = mesh;
            if (edgeRenderer != null)
                edgeRenderer.sortingOrder = 1;
        }

        // Aracın üstünde gittiği çizgi, buzlu yerler ayrı parça
        void BuildColliders()
        {
            // önceki çarpıştırıcıları temizle
            var old = GetComponents<EdgeCollider2D>();
            foreach (var c in old)
            {
                if (Application.isPlaying)
                    Destroy(c);
                else
                    DestroyImmediate(c);
            }
            Colliders.Clear();

            int n = heights.Length;
            int segStart = 0;
            bool segIce = IsIce(StartX);
            for (int i = 1; i < n; i++)
            {
                float x = StartX + i * Dx;
                bool ice = IsIce(x);
                if (ice != segIce || i == n - 1)
                {
                    AddSegment(segStart, i, segIce);
                    segStart = i;
                    segIce = ice;
                }
            }
        }

        // Çarpışma çizgisine bir parça ekler
        void AddSegment(int from, int to, bool ice)
        {
            int count = to - from + 1;
            if (count < 2)
                return;
            var pts = new Vector2[count];
            for (int k = 0; k < count; k++)
            {
                int i = from + k;
                pts[k] = new Vector2(StartX + i * Dx, heights[i]);
            }
            var ec = gameObject.AddComponent<EdgeCollider2D>();
            ec.points = pts;
            ec.edgeRadius = 0.02f;
            ec.sharedMaterial = ice ? iceMaterial : groundMaterial;
            if (from > 0)
            {
                ec.useAdjacentStartPoint = true;
                ec.adjacentStartPoint = new Vector2(StartX + (from - 1) * Dx, heights[from - 1]);
            }
            if (to < heights.Length - 1)
            {
                ec.useAdjacentEndPoint = true;
                ec.adjacentEndPoint = new Vector2(StartX + (to + 1) * Dx, heights[to + 1]);
            }
            Colliders.Add(ec);
        }

        // Bu çarpıştırıcı zemin mi
        public bool IsGround(Collider2D c)
        {
            return c != null && c.gameObject == gameObject && !c.isTrigger;
        }
    }
}
