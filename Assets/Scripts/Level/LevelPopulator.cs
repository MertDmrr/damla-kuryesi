using System.Collections.Generic;
using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>
    /// LevelData'ya göre bölüm içeriğini yerleştirir: dolum tesisi, teslimat noktası, müşteri binası,
    /// jetonlar, yakıt bidonları, reklam panoları ve dekorlar. Editörde önizleme için, oyunda ise
    /// veriyle her zaman tutarlı olması için yeniden oluşturulur.
    /// </summary>
    public class LevelPopulator : MonoBehaviour
    {
        public LevelData data;
        public TerrainGenerator terrain;

        [Header("Prefablar")]
        public GameObject coinPrefab;
        public GameObject fuelPrefab;
        public GameObject billboardPrefab;
        public GameObject finishPrefab;
        public Sprite depotSprite;
        public Sprite signSprite;
        public Sprite recordFlagSprite;

        public readonly List<Pickup> Coins = new List<Pickup>(); // Bölümdeki jetonlar ve panolar
        public readonly List<Billboard> Billboards = new List<Billboard>();
        public int CoinCount { get; private set; }
        /// <summary>Rekor bayrağının x konumu; bayrak yoksa -1.</summary>
        public float RecordX { get; private set; } = -1f;

        // Önceki içeriği siler
        public void Clear()
        {
            Coins.Clear();
            Billboards.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    c.SetActive(false);
                    Destroy(c);
                }
                else
                    DestroyImmediate(c);
            }
        }

        // Bölüm verisine bakarak her şeyi yerine koyar
        public void Populate()
        {
            if (data == null || terrain == null)
                return;
            Clear();
            var decorRoot = new GameObject("Dekorlar").transform;
            decorRoot.SetParent(transform, false);
            var itemRoot = new GameObject("Toplanabilirler").transform;
            itemRoot.SetParent(transform, false);

            // Dolum tesisi (başlangıç)
            if (depotSprite != null)
                MakeSprite("Damla_DolumTesisi", depotSprite, new Vector2(-4.5f, terrain.HeightAt(-4.5f) - 0.15f), -5, transform);

            // Teslimat noktası ve müşteri
            float L = data.length;
            if (finishPrefab != null)
            {
                var f = Instantiate(finishPrefab, transform);
                f.name = "TeslimatNoktasi";
                foreach (var r in f.GetComponentsInChildren<SpriteRenderer>(true))
                    r.sprite = Loc.S(r.sprite);
                f.transform.position = new Vector3(L, terrain.HeightAt(L), 0f);
            }
            if (data.customerSprite != null)
                MakeSprite("Musteri_" + data.customerName, data.customerSprite,
                    new Vector2(L + 7f, terrain.HeightAt(L + 7f) - 0.15f), -5, transform);

            // Jetonlar
            CoinCount = 0;
            if (coinPrefab != null && data.coinClusters != null)
            {
                foreach (var cl in data.coinClusters)
                {
                    for (int k = 0; k < data.coinsPerCluster; k++)
                    {
                        float x = cl.x + (k - (data.coinsPerCluster - 1) * 0.5f) * 1.25f;
                        float arc = Mathf.Sin((float)k / Mathf.Max(1, data.coinsPerCluster - 1) * Mathf.PI) * (cl.y > 1.5f ? 0.8f
                            : 0.25f);
                        var c = Instantiate(coinPrefab, itemRoot);
                        c.name = "DamlaJetonu";
                        c.transform.position = new Vector3(x, terrain.HeightAt(x) + cl.y + arc, 0f);
                        var p = c.GetComponent<Pickup>();
                        if (p != null)
                            Coins.Add(p);
                        CoinCount++;
                    }
                }
            }

            // Yakıt
            if (fuelPrefab != null && data.fuelCans != null)
            {
                foreach (float x in data.fuelCans)
                {
                    var f = Instantiate(fuelPrefab, itemRoot);
                    f.name = "YakitBidonu";
                    f.transform.position = new Vector3(x, terrain.HeightAt(x) + 0.9f, 0f);
                }
            }

            // Reklam panoları: pano arazinin üstüne, direkler her biri kendi zeminine
            if (billboardPrefab != null && data.billboards != null)
            {
                foreach (float x in data.billboards)
                {
                    var b = Instantiate(billboardPrefab, transform);
                    b.name = "ReklamPanosu";
                    var bb = b.GetComponent<Billboard>();
                    if (bb != null)
                    {
                        bb.Plant(terrain, x);
                        Billboards.Add(bb);
                    }
                    else
                        b.transform.position = new Vector3(x, terrain.HeightAt(x) + 1.6f, 0f);
                }
            }

            // Mesafe tabelaları (her 100 m)
            if (signSprite != null)
            {
                for (float x = 100f; x < L - 10f; x += 100f)
                {
                    float sx = x;
                    // reklam panosunun direkleri arasına düşmesin: panonun yanına kaydır
                    if (data.billboards != null)
                        foreach (float b in data.billboards)
                            if (Mathf.Abs(sx - b) < 2.6f)
                                sx = b - 2.8f;
                    MakeSprite("Tabela_" + x, signSprite, new Vector2(sx, GroundUnder(sx, 0.15f) - 0.1f), -3, decorRoot);
                }
            }

            // Rekor bayrağı: bölüm henüz geçilmediyse oyuncunun ulaştığı en uzak nokta
            RecordX = -1f;
            if (recordFlagSprite != null && Application.isPlaying)
            {
                int idx = Mathf.Clamp(data.levelNumber - 1, 0, GameConstants.LevelCount - 1);
                var save = SaveSystem.Data;
                float best = save.bestDistance[idx];
                if (!save.cleared[idx] && best >= 15f && best < L - 6f)
                {
                    RecordX = best;
                    MakeSprite("RekorBayragi", recordFlagSprite, new Vector2(best, GroundUnder(best, 0.1f) - 0.3f), -3,
                        transform);
                }
            }

            // Dekorlar (tohumlu rastgele)
            if (data.decorations != null && data.decorations.Length > 0)
            {
                var rng = new System.Random(data.seed * 977 + 13);
                float x = 6f;
                while (x < L + 30f)
                {
                    x += data.decorationSpacing * (0.55f + (float)rng.NextDouble() * 0.9f);
                    if (Mathf.Abs(x - L) < 9f)
                        continue;
                    if (Mathf.Abs(terrain.SlopeAt(x)) > 0.55f)
                        continue;
                    var s = data.decorations[rng.Next(data.decorations.Length)];
                    float scale = 0.8f + (float)rng.NextDouble() * 0.5f;
                    // geniş dekorlar (çalı, kaya) eğimde köşesi havada kalmasın: tabanın en alçak noktasına otur
                    float baseY = GroundUnder(x, s.bounds.extents.x * scale * 0.6f);
                    var d = MakeSprite("Dekor", s, new Vector2(x, baseY - 0.25f), -8 - rng.Next(2), decorRoot, scale);
                    var sr = d.GetComponent<SpriteRenderer>();
                    float shade = 0.82f + (float)rng.NextDouble() * 0.18f;
                    sr.color = new Color(shade, shade, shade, 1f);
                }
            }
        }

        /// <summary>x çevresindeki [x-halfWidth, x+halfWidth] aralığında en alçak zemin yüksekliği.</summary>
        float GroundUnder(float x, float halfWidth)
        {
            float y = terrain.HeightAt(x);
            for (float s = -halfWidth; s <= halfWidth + 0.001f; s += 0.1f)
                y = Mathf.Min(y, terrain.HeightAt(x + s));
            return y;
        }

        // Alt kenarı zemine oturan bir görsel koyar
        GameObject MakeSprite(string name, Sprite s, Vector2 bottomCenter, int order, Transform parent, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Loc.S(s);
            sr.sortingOrder = order;
            // sprite pivotu merkezde; alt kenarı zemine oturt
            float halfH = (s.bounds.extents.y - s.bounds.center.y) * scale;
            go.transform.localScale = Vector3.one * scale;
            go.transform.position = new Vector3(bottomCenter.x, bottomCenter.y + halfH, 0f);
            return go;
        }
    }
}
