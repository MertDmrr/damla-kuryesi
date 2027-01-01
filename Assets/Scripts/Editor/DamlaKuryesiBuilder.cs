using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static DamlaKuryesi.EditorTools.DKUI;

namespace DamlaKuryesi.EditorTools
{
    /// <summary>
    /// Damla Kuryesi proje kurulum aracı.
    /// Menü: Damla Kuryesi → "1) Projeyi Kur" ile tüm bölüm verileri, prefablar, 7 sahne,
    /// Build Settings ve Player Settings tek tıkla oluşturulur.
    /// </summary>
    public static class DamlaKuryesiBuilder
    {
        // DOSYA YERLERİ
        // Bu kısımdaki yollar sahneler, prefablar ve bölüm verileri için
        const string ScenesDir = "Assets/Scenes";
        const string PrefabDir = "Assets/Prefabs";
        const string DataDir = "Assets/Data/Levels";
        const string PhysDir = "Assets/Physics";
        const string MatDir = "Assets/Art/Materials";

        static PhysicsMaterial2D _tire, _ground, _ice, _water, _chassisMat; // Lastik, zemin, buz, su ve kasanın sürtünme ayarları
        static Material _fillMat, _edgeMat;
        static GameObject _systemsPrefab, _vehiclePrefab, _coinPrefab, _fuelPrefab, _billboardPrefab, _finishPrefab;
        static LevelData[] _levels;

        // MENÜLER
        // Bu kısımdaki kodlar editörün üst menüsünde görünür
        // Her şeyi sırayla kurar
        [MenuItem("Damla Kuryesi/1) Projeyi Kur (Tüm Sahneler)", priority = 0)]
        public static void BuildAll()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Damla Kuryesi", "Görseller içe aktarılıyor...", 0.05f);
                EnsureFolders();
                AssetDatabase.ImportAsset("Assets/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
                AssetDatabase.Refresh();
                LoadAssets();

                EditorUtility.DisplayProgressBar("Damla Kuryesi", "Fizik malzemeleri ve materyaller...", 0.15f);
                CreatePhysicsMaterials();
                CreateMaterials();

                EditorUtility.DisplayProgressBar("Damla Kuryesi", "Bölüm verileri (LevelData)...", 0.25f);
                CreateLevelData();

                EditorUtility.DisplayProgressBar("Damla Kuryesi", "Prefablar...", 0.35f);
                CreatePrefabs();

                EditorUtility.DisplayProgressBar("Damla Kuryesi", "Ana Menü sahnesi...", 0.45f);
                BuildMainMenu();
                EditorUtility.DisplayProgressBar("Damla Kuryesi", "Bölüm Seçimi sahnesi...", 0.55f);
                BuildLevelSelect();
                for (int i = 1; i <= GameConstants.LevelCount; i++)
                {
                    EditorUtility.DisplayProgressBar("Damla Kuryesi", "Bölüm " + i + " sahnesi...", 0.55f + i * 0.07f);
                    BuildLevelScene(i);
                }

                EditorUtility.DisplayProgressBar("Damla Kuryesi", "Build ve Player ayarları...", 0.95f);
                ConfigureBuildSettings();
                ConfigurePlayerSettings();

                if (File.Exists("Assets/Scenes/SampleScene.unity"))
                    AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorSceneManager.OpenScene(ScenesDir + "/MainMenu.unity");
                Debug.Log("[DamlaKuryesi] Kurulum tamamlandı: 7 sahne, prefablar ve ayarlar hazır. Play'e basabilirsiniz.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // Tarayıcı sürümünü derler
        [MenuItem("Damla Kuryesi/Build/WebGL (docs klasörüne)", priority = 20)]
        public static void BuildWebGL()
        {
            ConfigurePlayerSettings();
            var opts = new BuildPlayerOptions
            {
                scenes = ScenePaths(),
                locationPathName = "docs",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[DamlaKuryesi] WebGL build: " + report.summary.result + " → " + Path.GetFullPath("docs"));
        }

        /// <summary>Komut satırından: sahneleri yeniden kurar ve web sürümünü Builds/DamlaKuryesi klasörüne derler.</summary>
        public static void RebuildForWeb()
        {
            BuildAll();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = ScenePaths(),
                locationPathName = "Builds/DamlaKuryesi",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            Debug.Log("[DamlaKuryesi] WEB SONUC: " + report.summary.result);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("Web derlemesi başarısız.");
        }

        // Windows sürümünü derler
        [MenuItem("Damla Kuryesi/Build/Windows (.exe)", priority = 21)]
        public static void BuildWindows()
        {
            ConfigurePlayerSettings();
            var opts = new BuildPlayerOptions
            {
                scenes = ScenePaths(),
                locationPathName = "Builds/Windows/DamlaKuryesi.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[DamlaKuryesi] Windows build: " + report.summary.result + " → " + Path.GetFullPath("Builds/Windows"));
        }

        [MenuItem("Damla Kuryesi/Sahneyi Aç/Ana Menü", priority = 40)] static void OpenMenu() => OpenScene("MainMenu");

        [MenuItem("Damla Kuryesi/Sahneyi Aç/Bölüm Seçimi", priority = 41)] static void OpenSelect() => OpenScene("LevelSelect");

        [MenuItem("Damla Kuryesi/Sahneyi Aç/Bölüm 1", priority = 42)] static void OpenL1() => OpenScene("Level1");

        [MenuItem("Damla Kuryesi/Sahneyi Aç/Bölüm 5", priority = 46)] static void OpenL5() => OpenScene("Level5");

        // Kayıtlı ilerlemeyi siler
        [MenuItem("Damla Kuryesi/Kayıtlı İlerlemeyi Sil (PlayerPrefs)", priority = 60)]
        static void ClearPrefs()
        {
            PlayerPrefs.DeleteAll();
            SaveSystem.Load();
            Debug.Log("[DamlaKuryesi] Kayıt silindi.");
        }

        // Denemek için bütün bölümleri açar
        [MenuItem("Damla Kuryesi/Tüm Bölümlerin Kilidini Aç (Test)", priority = 61)]
        static void UnlockAll()
        {
            SaveSystem.Data.unlockedLevel = GameConstants.LevelCount;
            SaveSystem.Data.damla += 1000;
            SaveSystem.Save();
            Debug.Log("[DamlaKuryesi] Tüm bölümler açıldı, +1000 Damla.");
        }

        // Adı verilen sahneyi açar
        static void OpenScene(string n)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenesDir + "/" + n + ".unity");
        }

        // Derlenecek sahnelerin listesi
        static string[] ScenePaths()
        {
            var list = new List<string> { ScenesDir + "/MainMenu.unity", ScenesDir + "/LevelSelect.unity" };
            for (int i = 1; i <= GameConstants.LevelCount; i++)
                list.Add(ScenesDir + "/Level" + i + ".unity");
            return list.ToArray();
        }

        // OYUN DOSYALARI
        // Bu kısımdaki kodlar fizik ayarlarını, malzemeleri ve bölüm verilerini oluşturur
        // Gerekli klasörleri açar
        static void EnsureFolders()
        {
            foreach (var d in new[] { ScenesDir, PrefabDir, DataDir, PhysDir, MatDir, "Assets/StreamingAssets" })
                if (!AssetDatabase.IsValidFolder(d))
                {
                    string parent = Path.GetDirectoryName(d).Replace('\\', '/');
                    if (!AssetDatabase.IsValidFolder(parent))
                        AssetDatabase.CreateFolder(Path.GetDirectoryName(parent).Replace('\\', '/'), Path.GetFileName(parent));
                    AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
                }
        }

        // Dosya varsa üstüne yazar, yoksa oluşturur
        static T CreateOrReplace<T>(T asset, string path) where T : Object
        {
            asset.name = Path.GetFileNameWithoutExtension(path);
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(asset, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // Sürtünmesi ve sekmesi belli bir fizik malzemesi
        static PhysicsMaterial2D PM(string name, float friction, float bounce)
        {
            var m = new PhysicsMaterial2D(name) { friction = friction, bounciness = bounce };
            return CreateOrReplace(m, PhysDir + "/" + name + ".physicsMaterial2D");
        }

        // Lastik, zemin, buz, su ve kasa malzemeleri
        static void CreatePhysicsMaterials()
        {
            _tire = PM("Lastik", 1.15f, 0f);
            _ground = PM("Zemin", 0.9f, 0f);
            _ice = PM("Buz", 0.18f, 0f);
            _ice.frictionCombine = PhysicsMaterialCombine2D.Minimum;
            EditorUtility.SetDirty(_ice);
            _water = PM("Su", 0.05f, 0f);
            _chassisMat = PM("Govde", 0.4f, 0f);
        }

        // Çizim malzemeleri
        static void CreateMaterials()
        {
            var sh = Shader.Find("Sprites/Default");
            var fill = new Material(sh) { name = "ZeminDolgu",
                mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/ground_detail.png") };
            _fillMat = CreateOrReplace(fill, MatDir + "/ZeminDolgu.mat");
            var edge = new Material(sh) { name = "ZeminKenar",
                mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/ground_edge.png") };
            _edgeMat = CreateOrReplace(edge, MatDir + "/ZeminKenar.mat");
        }

        // Yeni bir bölüm verisi açar
        static LevelData NewLevel(int n)
        {
            var d = ScriptableObject.CreateInstance<LevelData>();
            d.levelNumber = n;
            return d;
        }

        // Beş bölümün yolu, kuralları ve görünümü
        static void CreateLevelData()
        {
            var L = new LevelData[5];

            var l1 = NewLevel(1);
            l1.levelName = "Kaynak Yolu";
            l1.customerName = "Mahalle Bakkalı";
            l1.difficulty = 1;
            l1.description = "Damla dolum tesisinden mahalleye uzanan yumuşak çayır yolu. Kamyoneti ve suyun hareketini tanıma bölümü.";
            l1.length = 220;
            l1.seed = 11;
            l1.octaves = new[] { new Vector2(2.4f, 46f), new Vector2(0.7f, 15f) };
            l1.bumpAmplitude = 0;
            l1.trend = 0;
            l1.maxSlope = 0.32f;
            l1.features = new[] { new TerrainFeature(FeatureType.Hill, 95, 34, 3) };
            l1.minWater = 0.40f;
            l1.starThresholds = new Vector3(0.40f, 0.70f, 0.90f);
            l1.parTime = 34;
            l1.startFuel = 100;
            l1.coinClusters = new[] { new Vector2(35, 1f), new Vector2(75, 1f), new Vector2(130, 1.2f), new Vector2(180, 1f) };
            l1.fuelCans = new[] { 120f };
            l1.billboards = new[] { 60f, 150f };
            l1.mission = MissionType.CollectAllCoins;
            l1.missionText = "Tüm Damla Jetonlarını topla";
            Theme(l1, 1, "7EC8F2", "D8F1FF", "8D6E4A", "5D4330", "6CC24A",
                new[] { "tree_round", "bush", "rock", "tree_round" }, 8f);
            l1.customerSprite = S("customer_1");
            L[0] = l1;

            var l2 = NewLevel(2);
            l2.levelName = "Köy Yolu";
            l2.customerName = "Köy Fırını";
            l2.difficulty = 2;
            l2.description = "Taşlı köy yolu ve ilk rampa. Fırının hamuru Damla suyunu bekliyor!";
            l2.length = 300;
            l2.seed = 23;
            l2.octaves = new[] { new Vector2(3.4f, 40f), new Vector2(1.1f, 13f) };
            l2.bumpAmplitude = 0.18f;
            l2.bumpWavelength = 2.6f;
            l2.maxSlope = 0.48f;
            l2.features = new[] { new TerrainFeature(FeatureType.Washboard, 130, 26, 0.14f),
                new TerrainFeature(FeatureType.Kicker, 205, 12, 1.8f) };
            l2.minWater = 0.45f;
            l2.starThresholds = new Vector3(0.45f, 0.70f, 0.88f);
            l2.parTime = 46;
            l2.startFuel = 100;
            l2.coinClusters = new[] { new Vector2(40, 1f), new Vector2(95, 1f), new Vector2(170, 1f), new Vector2(223, 2.4f),
                new Vector2(265, 1f) };
            l2.fuelCans = new[] { 150f };
            l2.billboards = new[] { 70f, 180f, 250f };
            l2.mission = MissionType.WaterAtLeast;
            l2.missionValue = 0.85f;
            l2.missionText = "Suyun en az %85'ini teslim et";
            Theme(l2, 2, "8FD0F5", "FFF1D6", "A1785A", "6B4C36", "9CCB5B", new[] { "tree_round", "tree_autumn", "bush" }, 8f);
            l2.customerSprite = S("customer_2");
            L[1] = l2;

            var l3 = NewLevel(3);
            l3.levelName = "Orman Patikası";
            l3.customerName = "Orman Kampı";
            l3.difficulty = 3;
            l3.description = "Sık ormanda dik yokuşlar ve iki rampa. Kampçılar temiz su bekliyor.";
            l3.length = 360;
            l3.seed = 37;
            l3.octaves = new[] { new Vector2(4.8f, 38f), new Vector2(1.5f, 12f), new Vector2(0.35f, 4f) };
            l3.bumpAmplitude = 0.25f;
            l3.bumpWavelength = 2.2f;
            l3.maxSlope = 0.62f;
            l3.features = new[] { new TerrainFeature(FeatureType.Kicker, 120, 12, 2.2f),
                new TerrainFeature(FeatureType.Washboard, 200, 30, 0.18f),
                new TerrainFeature(FeatureType.Kicker, 270, 14, 2.6f) };
            l3.minWater = 0.50f;
            l3.starThresholds = new Vector3(0.50f, 0.70f, 0.85f);
            l3.parTime = 56;
            l3.startFuel = 100;
            l3.coinClusters = new[] { new Vector2(50, 1f), new Vector2(137, 2.5f), new Vector2(215, 1.1f),
                new Vector2(289, 2.8f), new Vector2(330, 1f) };
            l3.fuelCans = new[] { 130f, 250f };
            l3.billboards = new[] { 90f, 180f, 310f };
            l3.mission = MissionType.AllBillboards;
            l3.missionText = "Tüm reklam panolarını yak";
            Theme(l3, 3, "6CB3D9", "CFEAD9", "6B5038", "3F2E21", "3E9B4F",
                new[] { "pine", "pine", "tree_round", "bush", "rock" }, 6f);
            l3.customerSprite = S("customer_3");
            L[2] = l3;

            var l4 = NewLevel(4);
            l4.levelName = "Kanyon Geçidi";
            l4.customerName = "Kanyon Şantiyesi";
            l4.difficulty = 4;
            l4.description = "Kızıl kayalıklar, derin bir vadi ve sert tırmanışlar. Şantiye işçileri susuz kaldı!";
            l4.length = 420;
            l4.seed = 53;
            l4.octaves = new[] { new Vector2(6.5f, 42f), new Vector2(2.0f, 13f), new Vector2(0.45f, 4f) };
            l4.bumpAmplitude = 0.3f;
            l4.bumpWavelength = 2.0f;
            l4.maxSlope = 0.78f;
            l4.features = new[] { new TerrainFeature(FeatureType.Valley, 140, 55, 9),
                new TerrainFeature(FeatureType.Kicker, 250, 14, 3), new TerrainFeature(FeatureType.Hill, 320, 40, 8) };
            l4.minWater = 0.50f;
            l4.starThresholds = new Vector3(0.50f, 0.68f, 0.82f);
            l4.parTime = 70;
            l4.startFuel = 100;
            l4.coinClusters = new[] { new Vector2(60, 1f), new Vector2(167, 1f), new Vector2(269, 3f), new Vector2(340, 1.2f),
                new Vector2(390, 1f) };
            l4.fuelCans = new[] { 140f, 280f };
            l4.billboards = new[] { 100f, 230f, 370f };
            l4.mission = MissionType.FinishUnderTime;
            l4.missionValue = 80f;
            l4.missionText = "80 saniyenin altında teslim et";
            Theme(l4, 4, "F59E62", "FFE0B2", "C0673E", "7A3A22", "E3A867", new[] { "cactus", "rock", "cactus", "rock" }, 10f);
            l4.customerSprite = S("customer_4");
            L[3] = l4;

            var l5 = NewLevel(5);
            l5.levelName = "Zirve Oteli";
            l5.customerName = "Zirve Oteli";
            l5.difficulty = 5;
            l5.description = "Karlı dağ yolu, buzlu bölümler ve en sonda dik Zirve Rampası. Damla'nın en zorlu teslimatı!";
            l5.length = 480;
            l5.seed = 71;
            l5.octaves = new[] { new Vector2(6.5f, 40f), new Vector2(2.2f, 12f), new Vector2(0.4f, 3.5f) };
            l5.bumpAmplitude = 0.22f;
            l5.bumpWavelength = 1.9f;
            l5.trend = 0.05f;
            l5.maxSlope = 0.9f;
            l5.features = new[] { new TerrainFeature(FeatureType.Kicker, 110, 14, 2.2f),
                new TerrainFeature(FeatureType.Washboard, 230, 30, 0.2f), new TerrainFeature(FeatureType.Hill, 400, 50, 12) };
            l5.iceZones = new[] { new Vector2(170, 200), new Vector2(300, 330) };
            l5.minWater = 0.50f;
            l5.starThresholds = new Vector3(0.50f, 0.65f, 0.80f);
            l5.parTime = 85;
            l5.startFuel = 100;
            l5.coinClusters = new[] { new Vector2(60, 1f), new Vector2(129, 2.8f), new Vector2(185, 1f), new Vector2(245, 1.1f),
                new Vector2(315, 1f), new Vector2(425, 1.2f) };
            l5.fuelCans = new[] { 150f, 290f, 400f };
            l5.billboards = new[] { 90f, 210f, 350f, 460f };
            l5.mission = MissionType.WaterAtLeast;
            l5.missionValue = 0.70f;
            l5.missionText = "Suyun en az %70'ini zirveye ulaştır";
            Theme(l5, 5, "5C8BD6", "E3F2FD", "8A98A8", "56606B", "F5FAFF", new[] { "pine_snow", "pine_snow", "rock" }, 7f);
            l5.iceColor = Hex("BFE9FF");
            l5.snow = true;
            l5.customerSprite = S("customer_5");
            L[4] = l5;

            _levels = new LevelData[5];
            for (int i = 0; i < 5; i++)
                _levels[i] = CreateOrReplace(L[i], DataDir + "/Bolum" + (i + 1) + "_" + Slug(L[i].levelName) + ".asset");
        }

        // Türkçe harfleri dosya adına uygun hâle getirir
        static string Slug(string s)
        {
            s = s.Replace("ı", "i").Replace("İ", "I").Replace("ş", "s").Replace("Ş", "S").Replace("ğ", "g").Replace("Ğ", "G")
                .Replace("ü", "u").Replace("Ü", "U").Replace("ö", "o").Replace("Ö", "O").Replace("ç", "c").Replace("Ç", "C");
            return s.Replace(" ", "");
        }

        // Bölümün renklerini, arka planını ve süslerini seçer
        static void Theme(LevelData d, int bg, string skyTop, string skyBottom, string gTop, string gBottom, string edge,
            string[] decor, float spacing)
        {
            d.skyTop = Hex(skyTop);
            d.skyBottom = Hex(skyBottom);
            d.groundTop = Hex(gTop);
            d.groundBottom = Hex(gBottom);
            d.edgeColor = Hex(edge);
            d.skySprite = S("bg" + bg + "_sky");
            d.farSprite = S("bg" + bg + "_far");
            d.nearSprite = S("bg" + bg + "_near");
            var list = new List<Sprite>();
            foreach (var n in decor)
            {
                var s = S(n);
                if (s != null)
                    list.Add(s);
            }
            d.decorations = list.ToArray();
            d.decorationSpacing = spacing;
        }

        // PREFABLAR
        // Bu kısımdaki kodlar tekrar kullanılan nesneleri hazırlar
        // Nesneyi prefab olarak saklar
        static GameObject SavePrefab(GameObject go, string name)
        {
            string path = PrefabDir + "/" + name + ".prefab";
            var p = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return p;
        }

        // Nesneye bir görsel ekler
        static SpriteRenderer SR(Transform parent, string name, string sprite, int order, Vector3 localPos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = S(sprite);
            sr.sortingOrder = order;
            return sr;
        }

        // Jeton, yakıt, pano ve teslimat noktasını hazırlar
        static void CreatePrefabs()
        {
            _systemsPrefab = SavePrefab(BuildSystems(), "Sistemler");
            _vehiclePrefab = SavePrefab(BuildVehicle(), "SuKamyoneti");

            // Damla Jetonu
            var coin = new GameObject("DamlaJetonu");
            var cc = coin.AddComponent<CircleCollider2D>();
            cc.isTrigger = true;
            cc.radius = 0.45f;
            var cp = coin.AddComponent<Pickup>();
            cp.type = PickupType.Coin;
            var cv = SR(coin.transform, "Gorsel", "coin", 3);
            cp.visual = cv.transform;
            _coinPrefab = SavePrefab(coin, "DamlaJetonu");

            // Yakıt bidonu
            var fuel = new GameObject("YakitBidonu");
            var fc = fuel.AddComponent<BoxCollider2D>();
            fc.isTrigger = true;
            fc.size = new Vector2(0.9f, 1.1f);
            var fp = fuel.AddComponent<Pickup>();
            fp.type = PickupType.Fuel;
            fp.fuelAmount = 40f;
            var fv = SR(fuel.transform, "Gorsel", "fuel_can", 3);
            fp.visual = fv.transform;
            _fuelPrefab = SavePrefab(fuel, "YakitBidonu");

            // Reklam panosu (pivot: pano alt kenarı). Direkler ayrı sprite; Billboard.Plant ile
            // her biri kendi zemin yüksekliğine kadar uzatılır, böylece eğimde havada kalmaz.
            var bb = new GameObject("ReklamPanosu");
            var bsr = SR(bb.transform, "Pano", "billboard_off", -4, new Vector3(0, 0.85f, 0));
            var pl = SR(bb.transform, "DirekSol", "billboard_post", -5, new Vector3(-1.1f, -1f, 0));
            var pr = SR(bb.transform, "DirekSag", "billboard_post", -5, new Vector3(1.1f, -1f, 0));
            pl.transform.localScale = pr.transform.localScale = new Vector3(1f, 2.6f, 1f);
            var bcol = bb.AddComponent<BoxCollider2D>();
            bcol.isTrigger = true;
            bcol.size = new Vector2(1.2f, 14f);
            bcol.offset = new Vector2(0, 0);
            var bbc = bb.AddComponent<Billboard>();
            bbc.face = bsr;
            bbc.offSprite = S("billboard_off");
            bbc.onSprite = S("billboard_on");
            bbc.postLeft = pl.transform;
            bbc.postRight = pr.transform;
            _billboardPrefab = SavePrefab(bb, "ReklamPanosu");

            // Teslimat noktası (pivot: zemin)
            var fin = new GameObject("TeslimatNoktasi");
            var arch = SR(fin.transform, "Kemer", "finish_arch", -3);
            arch.transform.localPosition = new Vector3(0, arch.sprite != null
                ? arch.sprite.bounds.extents.y - arch.sprite.bounds.center.y - 0.15f : 1.6f, 0);
            var fz = fin.AddComponent<BoxCollider2D>();
            fz.isTrigger = true;
            fz.size = new Vector2(1.5f, 16f);
            fz.offset = new Vector2(0.8f, 0);
            fin.AddComponent<DeliveryZone>();
            _finishPrefab = SavePrefab(fin, "TeslimatNoktasi");
        }

        // Ses ve sahne geçişini taşıyan kalıcı nesne
        static GameObject BuildSystems()
        {
            var root = new GameObject("Sistemler");
            root.AddComponent<GameBootstrap>();
            var am = root.AddComponent<AudioManager>();
            am.menuMusic = Clip("Music/music_menu");
            am.gameMusic = Clip("Music/music_game");
            am.click = Clip("SFX/click");
            am.coin = Clip("SFX/coin");
            am.fuel = Clip("SFX/fuel");
            am.billboard = Clip("SFX/billboard");
            am.splash = Clip("SFX/splash");
            am.slosh = Clip("SFX/slosh");
            am.crash = Clip("SFX/crash");
            am.land = Clip("SFX/land");
            am.success = Clip("SFX/success");
            am.fail = Clip("SFX/fail");
            am.star = Clip("SFX/star");
            am.badge = Clip("SFX/badge");
            am.beep = Clip("SFX/beep");
            am.go = Clip("SFX/go");
            am.warning = Clip("SFX/warning");
            am.engineLoop = Clip("SFX/engine_loop");
            var loader = root.AddComponent<SceneLoader>();

            var canvas = MakeCanvas("GecisPerdesi", 1000);
            canvas.transform.SetParent(root.transform, false);
            var cg = canvas.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
            var bg = Img(canvas.transform, "Perde", null, Hex("0D47A1"));
            Stretch(RT(bg));
            var drop = Img(canvas.transform, "Damla", "icon_drop", Hex("4FC3F7"));
            Place(RT(drop), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(120, 120));
            var t = Txt(canvas.transform, "Yazi", "Damla", 44, Color.white, TextAnchor.MiddleCenter, true);
            Place(RT(t), new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(800, 80));
            loader.fadeGroup = cg;
            loader.loadingIcon = RT(drop);
            return root;
        }

        // Ses dosyasını yükler
        static AudioClip Clip(string rel) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + rel + ".wav");

        // Çarpma kutusu ekler
        static BoxCollider2D Box(GameObject go, Vector2 size, Vector2 offset, PhysicsMaterial2D m)
        {
            var b = go.AddComponent<BoxCollider2D>();
            b.size = size;
            b.offset = offset;
            b.sharedMaterial = m;
            return b;
        }

        // Su kamyonetini gövdesi, tankı ve tekerlekleriyle kurar
        static GameObject BuildVehicle()
        {
            var root = new GameObject("SuKamyoneti");
            var vc = root.AddComponent<VehicleController>();
            var tank = root.AddComponent<WaterTank>();

            // Gövde
            var ch = new GameObject("Govde");
            ch.transform.SetParent(root.transform, false);
            var rb = ch.AddComponent<Rigidbody2D>();
            rb.useAutoMass = false;
            rb.mass = 2.0f;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.3f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            Box(ch, new Vector2(3.2f, 0.5f), new Vector2(0f, -0.25f), _chassisMat); // şasi
            Box(ch, new Vector2(0.9f, 0.75f), new Vector2(1.15f, 0.35f), _chassisMat); // kabin
            Box(ch, new Vector2(2.0f, 0.12f), new Vector2(-0.47f, 0.06f), _chassisMat); // tank tabanı
            Box(ch, new Vector2(0.16f, 1.05f), new Vector2(-1.45f, 0.58f), _chassisMat); // tank arka duvar
            Box(ch, new Vector2(0.16f, 1.05f), new Vector2(0.51f, 0.58f), _chassisMat); // tank ön duvar
            SR(ch.transform, "TankArka", "tank_back", 5);
            SR(ch.transform, "TankOn", "tank_front", 7);
            SR(ch.transform, "Kasa", "truck_body", 8);

            // Tank kapakları (yükseltme)
            Transform MakeLid(string n)
            {
                var lid = SR(ch.transform, n, "tank_lid", 7).gameObject;
                Box(lid, new Vector2(0.9f, 0.09f), Vector2.zero, _chassisMat);
                lid.SetActive(false);
                return lid.transform;
            }
            vc.lidLeft = MakeLid("KapakSol");
            vc.lidRight = MakeLid("KapakSag");

            // Devrilme sensörü
            var head = new GameObject("TavanSensoru");
            head.transform.SetParent(ch.transform, false);
            head.transform.localPosition = new Vector3(1.15f, 0.78f, 0);
            var hc = head.AddComponent<CircleCollider2D>();
            hc.isTrigger = true;
            hc.radius = 0.2f;
            var cs = head.AddComponent<CrashSensor>();
            cs.vehicle = vc;

            // Motor sesi
            var eng = ch.AddComponent<AudioSource>();
            eng.playOnAwake = false;
            eng.loop = true;
            eng.spatialBlend = 0f;
            eng.volume = 0f;

            // Tekerlekler + WheelJoint2D
            Rigidbody2D Wheel(string n, Vector2 anchor, out WheelJoint2D joint)
            {
                var w = new GameObject(n);
                w.transform.SetParent(root.transform, false);
                w.transform.localPosition = anchor;
                var wrb = w.AddComponent<Rigidbody2D>();
                wrb.useAutoMass = false;
                wrb.mass = 0.3f;
                wrb.angularDamping = 0.05f;
                wrb.interpolation = RigidbodyInterpolation2D.Interpolate;
                wrb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                wrb.sleepMode = RigidbodySleepMode2D.NeverSleep;
                var col = w.AddComponent<CircleCollider2D>();
                col.radius = 0.42f;
                col.sharedMaterial = _tire;
                var sr = w.AddComponent<SpriteRenderer>();
                sr.sprite = S("wheel");
                sr.sortingOrder = 9;

                joint = ch.AddComponent<WheelJoint2D>();
                joint.connectedBody = wrb;
                joint.autoConfigureConnectedAnchor = false;
                joint.anchor = anchor;
                joint.connectedAnchor = Vector2.zero;
                joint.enableCollision = false;
                var susp = new JointSuspension2D { dampingRatio = 0.75f, frequency = 4.5f, angle = 90f };
                joint.suspension = susp;
                joint.useMotor = true;
                joint.motor = new JointMotor2D { motorSpeed = 0f, maxMotorTorque = 32f };
                return wrb;
            }
            vc.rearWheel = Wheel("TekerArka", new Vector2(-1.05f, -0.55f), out var rj);
            vc.frontWheel = Wheel("TekerOn", new Vector2(1.15f, -0.55f), out var fj);
            vc.rearJoint = rj;
            vc.frontJoint = fj;
            vc.chassis = rb;
            vc.tireMaterial = _tire;
            vc.engineSource = eng;

            var drops = new GameObject("SuDamlalari");
            drops.transform.SetParent(root.transform, false);
            tank.chassis = rb;
            tank.dropsRoot = drops.transform;
            tank.dropSprite = S("water_blob");
            tank.waterMaterial = _water;
            return root;
        }

        // SAHNELER
        // Bu kısımdaki kodlar sahneleri boş hâlinden başlayarak kurar
        // Boş bir sahne açar
        static UnityEngine.SceneManagement.Scene NewScene()
        {
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        // Sahneyi kaydeder
        static void Save(UnityEngine.SceneManagement.Scene s, string name)
        {
            EditorSceneManager.SaveScene(s, ScenesDir + "/" + name + ".unity");
        }

        // Menü sahnelerinin kamerası
        static Camera UICamera(Color bg)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        // Kalıcı nesneyi sahneye koyar
        static void AddSystems()
        {
            PrefabUtility.InstantiatePrefab(_systemsPrefab);
        }

        /// <summary>Menü arka planı: gökyüzü, dağlar, tepeler, zemin.</summary>
        static void MenuBackdrop(Transform canvas, int theme, string groundTop, string grass)
        {
            var sky = Img(canvas, "Gokyuzu", "bg" + theme + "_sky", Color.white);
            Stretch(RT(sky));
            for (int i = 0; i < 3; i++)
            {
                var cl = Img(canvas, "Bulut" + i, "cloud", new Color(1, 1, 1, 0.9f));
                Place(RT(cl), new Vector2(0, 1), new Vector2(300 + i * 640, -120 - (i % 2) * 90),
                    new Vector2(300 - i * 30, 130 - i * 13));
                var m = cl.gameObject.AddComponent<UIIdleMotion>();
                m.bobAmount = 8;
                m.bobSpeed = 0.6f + i * 0.2f;
                m.phase = i;
            }
            var far = Img(canvas, "Daglar", "bg" + theme + "_far", Color.white);
            var frt = RT(far);
            frt.anchorMin = new Vector2(0, 0);
            frt.anchorMax = new Vector2(1, 0);
            frt.pivot = new Vector2(0.5f, 0);
            frt.sizeDelta = new Vector2(0, 560);
            frt.anchoredPosition = new Vector2(0, 140);
            var near = Img(canvas, "Tepeler", "bg" + theme + "_near", Color.white);
            var nrt = RT(near);
            nrt.anchorMin = new Vector2(0, 0);
            nrt.anchorMax = new Vector2(1, 0);
            nrt.pivot = new Vector2(0.5f, 0);
            nrt.sizeDelta = new Vector2(0, 440);
            nrt.anchoredPosition = new Vector2(0, 60);
            var ground = Img(canvas, "Zemin", "white", Hex(groundTop));
            var grt = RT(ground);
            grt.anchorMin = new Vector2(0, 0);
            grt.anchorMax = new Vector2(1, 0);
            grt.pivot = new Vector2(0.5f, 0);
            grt.sizeDelta = new Vector2(0, 150);
            grt.anchoredPosition = Vector2.zero;
            var g = Img(canvas, "Cimen", "white", Hex(grass));
            var gr = RT(g);
            gr.anchorMin = new Vector2(0, 0);
            gr.anchorMax = new Vector2(1, 0);
            gr.pivot = new Vector2(0.5f, 0);
            gr.sizeDelta = new Vector2(0, 26);
            gr.anchoredPosition = new Vector2(0, 140);
        }

        // Marka seviyesi ve puan kutusu
        static BrandBarUI BrandPanel(Transform parent, Vector2 anchor, Vector2 pos)
        {
            var p = Img(parent, "MarkaPaneli", "panel", Color.white, true);
            Place(RT(p), anchor, pos, new Vector2(560, 170), anchor);
            var logo = Img(p.transform, "Logo", "brand_logo", Color.white);
            Place(RT(logo), new Vector2(0, 0.5f), new Vector2(84, 0), new Vector2(120, 120));
            var bb = p.gameObject.AddComponent<BrandBarUI>();
            bb.titleText = Txt(p.transform, "Unvan", "Marka: Yerel Kaynak", 30, Navy, TextAnchor.MiddleLeft, true);
            Place(RT(bb.titleText), new Vector2(0, 1), new Vector2(160, -40), new Vector2(380, 50), new Vector2(0, 0.5f));
            var barBg = Img(p.transform, "CubukArka", "bar_bg", Hex("D6E6F2"), true);
            Place(RT(barBg), new Vector2(0, 1), new Vector2(160, -86), new Vector2(370, 28), new Vector2(0, 0.5f));
            bb.fill = Filled(barBg.transform, "Dolgu", "bar_fill", Orange, Image.FillMethod.Horizontal, 0);
            Stretch(RT(bb.fill), 3, 3, 3, 3);
            bb.valueText = Txt(p.transform, "Deger", "0 / 300", 22, Hex("546E7A"), TextAnchor.MiddleLeft);
            Place(RT(bb.valueText), new Vector2(0, 1), new Vector2(160, -122), new Vector2(200, 36), new Vector2(0, 0.5f));
            var coin = Img(p.transform, "JetonIkon", "coin", Color.white);
            Place(RT(coin), new Vector2(1, 0), new Vector2(-150, 46), new Vector2(46, 46));
            bb.damlaText = Txt(p.transform, "Damla", "0", 32, Hex("B35F00"), TextAnchor.MiddleLeft, true);
            Place(RT(bb.damlaText), new Vector2(1, 0), new Vector2(-120, 46), new Vector2(110, 50), new Vector2(0, 0.5f));
            return bb;
        }

        // Ana menü: düğmeler, ayarlar, rozetler, garaj ve hikâye
        static void BuildMainMenu()
        {
            var scene = NewScene();
            AddSystems();
            UICamera(Hex("7EC8F2"));
            var canvas = MakeCanvas("Canvas", 0).transform;
            MakeEventSystem();
            MenuBackdrop(canvas, 1, "8D6E4A", "6CC24A");

            // Sağ taraf: dolum tesisi, kamyonet ve maskot
            var depot = Img(canvas, "DolumTesisi", "depot", Color.white);
            Place(RT(depot), new Vector2(1, 0), new Vector2(-900, 150), new Vector2(500, 330), new Vector2(0.5f, 0));
            var truck = Img(canvas, "Kamyonet", "menu_truck", Color.white);
            Place(RT(truck), new Vector2(1, 0), new Vector2(-470, 118), new Vector2(720, 452), new Vector2(0.5f, 0));
            truck.gameObject.AddComponent<UIIdleMotion>().bobAmount = 3f;
            var mascot = Img(canvas, "Maskot", "mascot_happy", Color.white);
            Place(RT(mascot), new Vector2(1, 0), new Vector2(-120, 150), new Vector2(190, 230), new Vector2(0.5f, 0));
            var mm = mascot.gameObject.AddComponent<UIIdleMotion>();
            mm.bobAmount = 8;
            mm.bobSpeed = 2.2f;
            var bubble = Img(canvas, "Konusma", "panel", Color.white, true);
            Place(RT(bubble), new Vector2(1, 0), new Vector2(-330, 620), new Vector2(560, 130), new Vector2(0.5f, 0));
            var tip = Txt(bubble.transform, "Ipucu", "İpucu", 26, Navy, TextAnchor.MiddleCenter);
            Stretch(RT(tip), 24, 24, 10, 14);

            // Başlık
            var title = Img(canvas, "OyunLogosu", "title_logo", Color.white);
            Place(RT(title), new Vector2(0, 1), new Vector2(520, -40), new Vector2(760, 256), new Vector2(0.5f, 1));
            title.gameObject.AddComponent<UIIdleMotion>().bobAmount = 5f;
            var by = Txt(canvas, "Sunar", "Damla sunar", 30, Color.white, TextAnchor.MiddleCenter, true);
            Place(RT(by), new Vector2(0, 1), new Vector2(520, -300), new Vector2(600, 44), new Vector2(0.5f, 0.5f));
            AddShadow(by, new Color(0, 0, 0, 0.35f));

            // Butonlar
            var col = Obj("Butonlar", canvas, typeof(VerticalLayoutGroup));
            Place(RT(col), new Vector2(0, 1), new Vector2(520, -336), new Vector2(480, 680), new Vector2(0.5f, 1));
            var vl = col.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 12;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlHeight = false;
            vl.childControlWidth = false;
            vl.childForceExpandHeight = false;
            vl.childForceExpandWidth = false;
            var menu = canvas.gameObject.AddComponent<MainMenuUI>();
            menu.playButton = Btn(col.transform, "Oyna", "OYNA", "btn_orange", new Vector2(480, 124), 56, "icon_play");
            menu.garageButton = Btn(col.transform, "Garaj", "GARAJ", "btn_blue", new Vector2(420, 78), 34, "icon_wrench");
            menu.garageAlert = AlertBadge(menu.garageButton.transform);
            menu.settingsButton = Btn(col.transform, "Ayarlar", "AYARLAR", "btn_blue", new Vector2(420, 78), 34, "icon_settings");
            menu.badgesButton = Btn(col.transform, "Rozetler", "ROZETLER", "btn_blue", new Vector2(420, 78), 34, "icon_trophy");
            menu.howToButton = Btn(col.transform, "NasilOynanir", "NASIL OYNANIR", "btn_blue", new Vector2(420, 78), 32,
                "icon_keyboard");
            menu.gddButton = Btn(col.transform, "GDD", "OYUN TASARIMI", "btn_green", new Vector2(420, 78), 32, "icon_doc");
            menu.quitButton = Btn(col.transform, "Cikis", "ÇIKIŞ", "btn_red", new Vector2(420, 78), 34, "icon_exit");

            menu.brandBar = BrandPanel(canvas, new Vector2(1, 1), new Vector2(-30, -30));
            menu.tipText = tip;
            menu.languageButton = Btn(canvas, "Dil", "English", "btn_white", new Vector2(200, 78), 30, null, Navy);
            Place(RT(menu.languageButton), new Vector2(1, 1), new Vector2(-606, -34), new Vector2(200, 78), new Vector2(1, 1));
            menu.languageText = menu.languageButton.transform.Find("Yazi").GetComponent<Text>();
            menu.creditsText = Txt(canvas, "Kunye", "", 24, Color.white, TextAnchor.MiddleLeft, true);
            menu.creditsText.alignment = TextAnchor.MiddleCenter;
            Place(RT(menu.creditsText), new Vector2(0.5f, 0), new Vector2(120, 34), new Vector2(900, 40),
                new Vector2(0.5f, 0.5f));
            AddShadow(menu.creditsText, new Color(0, 0, 0, 0.4f));

            // ---- Ayarlar paneli
            var sp = Modal(canvas, "AyarlarPaneli", "AYARLAR", new Vector2(980, 820), Blue, out var sw, out var sClose);
            var settings = sp.gameObject.AddComponent<SettingsPanel>();
            settings.panel = sp;
            settings.closeButton = sClose;
            float y = -140;
            Row(sw, "Müzik", y, 820, out var slot);
            settings.musicSlider = MakeSlider(slot, "MuzikSlider", new Vector2(430, 52));
            Center(settings.musicSlider);
            y -= 92;
            Row(sw, "Efekt Sesleri", y, 820, out slot);
            settings.sfxSlider = MakeSlider(slot, "EfektSlider", new Vector2(430, 52));
            Center(settings.sfxSlider);
            y -= 92;
            Row(sw, "Ekran Pedalları", y, 820, out slot);
            settings.pedalsToggle = MakeToggle(slot, "PedalToggle");
            Center(settings.pedalsToggle);
            y -= 92;
            Row(sw, "Öğretici İpuçları", y, 820, out slot);
            settings.hintsToggle = MakeToggle(slot, "IpucuToggle");
            Center(settings.hintsToggle);
            y -= 92;
            Row(sw, "Tam Ekran", y, 820, out slot);
            settings.fullscreenToggle = MakeToggle(slot, "TamEkranToggle");
            Center(settings.fullscreenToggle);
            y -= 92;
            Row(sw, "Grafik Kalitesi", y, 820, out slot);
            settings.qualityButton = Btn(slot, "Kalite", "Grafik", "btn_white", new Vector2(360, 70), 30, null, Navy);
            settings.qualityText = settings.qualityButton.GetComponentInChildren<Text>();
            Center(settings.qualityButton);
            settings.resetButton = Btn(sw, "Sifirla", "İlerlemeyi Sıfırla", "btn_red", new Vector2(460, 80), 32, "icon_restart");
            Place(RT(settings.resetButton), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(460, 80));
            settings.resetText = settings.resetButton.transform.Find("Yazi").GetComponent<Text>();
            menu.settings = settings;

            // ---- GDD paneli
            var gp = Modal(canvas, "GDDPaneli", "OYUN TASARIMI", new Vector2(1400, 900), Green, out var gw, out var gClose);
            menu.gddPanel = gp;
            menu.gddCloseButton = gClose;
            var scroll = Scroll(gw, "Kaydirma", out var content);
            var srt = RT(scroll);
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(50, 50);
            srt.offsetMax = new Vector2(-40, -130);
            var gtext = Txt(content, "GDDOzet", DesignSummary.Turkish, 28, Navy, TextAnchor.UpperLeft);
            gtext.horizontalOverflow = HorizontalWrapMode.Wrap;

            // ---- Rozetler paneli
            var bp = Modal(canvas, "RozetPaneli", "ROZET KOLEKSİYONU", new Vector2(1440, 900), Hex("AB47BC"), out var bw,
                out var bClose);
            menu.badgesPanel = bp;
            menu.badgesCloseButton = bClose;
            var grid = bp.gameObject.AddComponent<BadgeGridUI>();
            grid.icons = new Image[8];
            grid.titles = new Text[8];
            grid.descriptions = new Text[8];
            grid.badgeSprites = BadgeSprites();
            grid.lockedSprite = S("badge_locked");
            grid.summaryText = Txt(bw, "Ozet", "0 / 8 rozet", 32, Hex("546E7A"), TextAnchor.MiddleCenter, true);
            Place(RT(grid.summaryText), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(800, 50));
            for (int i = 0; i < 8; i++)
            {
                int cx = i % 4, cy = i / 4;
                var slotGo = Img(bw, "Rozet" + i, "panel", Hex("F1F8FD"), true);
                Place(RT(slotGo), new Vector2(0.5f, 1), new Vector2(-495 + cx * 330, -200 - cy * 335), new Vector2(300, 315),
                    new Vector2(0.5f, 1));
                grid.icons[i] = Img(slotGo.transform, "Ikon", "badge_locked", Color.white);
                grid.icons[i].preserveAspect = true;
                Place(RT(grid.icons[i]), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(140, 158), new Vector2(0.5f, 1));
                grid.titles[i] = Txt(slotGo.transform, "Ad", "Rozet", 28, Navy, TextAnchor.MiddleCenter, true);
                Place(RT(grid.titles[i]), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(280, 44));
                grid.descriptions[i] = Txt(slotGo.transform, "Aciklama", "", 20, Hex("546E7A"), TextAnchor.UpperCenter);
                Place(RT(grid.descriptions[i]), new Vector2(0.5f, 1), new Vector2(0, -226), new Vector2(270, 80),
                    new Vector2(0.5f, 1));
            }
            menu.badgeGrid = grid;

            // ---- Nasıl oynanır paneli
            var hp = Modal(canvas, "NasilOynanirPaneli", "NASIL OYNANIR?", new Vector2(1400, 880), Orange, out var hw,
                out var hClose);
            menu.howToPanel = hp;
            menu.howToCloseButton = hClose;
            var items = new (string icon, string title, string text)[]
            {
                ("icon_keyboard", "Kontroller",
                    "Sağ ok / D = GAZ, Sol ok / A = FREN-GERİ. Ekrandaki pedallar da kullanılabilir. ESC / P = Mola, R = Yeniden başlat."),
                ("icon_drop", "Suyu Koru",
                    "Kasadaki su parçacıkları gerçek fizikle çalkalanır. Sert iniş ve ani gaz suyu taşırır. Hedef oranın altına düşersen sipariş iptal!"),
                ("icon_truck", "Dengede Kal",
                    "Havadayken GAZ burnu kaldırır, FREN indirir. Su dökmeden düz inersen USTA İNİŞ bonusu! Kabin tavanı yere değerse kamyonet devrilir."),
                ("icon_fuel", "Yakıt", "Yakıt zamanla ve gaz verdikçe azalır. Yoldaki kırmızı bidonları topla."),
                ("icon_megaphone", "Marka Bilinirliği",
                    "Reklam panolarının önünden tank en az %70 doluyken geç: pano yanar, marka puanı kazanırsın."),
                ("icon_star", "Müşteri Memnuniyeti",
                    "Teslim ettiğin su oranı 1-3 yıldızı belirler. Jetonlarla Garaj'da aracını geliştir, rozetleri topla!"),
            };
            for (int i = 0; i < items.Length; i++)
            {
                int cx = i % 2, cy = i / 2;
                var card = Img(hw, "Madde" + i, "panel", Hex("F1F8FD"), true);
                Place(RT(card), new Vector2(0.5f, 1), new Vector2(-325 + cx * 650, -140 - cy * 225), new Vector2(620, 205),
                    new Vector2(0.5f, 1));
                var icBg = Img(card.transform, "IkonArka", "circle", i % 2 == 0 ? Blue : Orange);
                Place(RT(icBg), new Vector2(0, 0.5f), new Vector2(75, 0), new Vector2(100, 100));
                var ic = Img(icBg.transform, "Ikon", items[i].icon, Color.white);
                Place(RT(ic), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
                var tt = Txt(card.transform, "Baslik", items[i].title, 32, Navy, TextAnchor.MiddleLeft, true);
                Place(RT(tt), new Vector2(0, 1), new Vector2(145, -38), new Vector2(450, 44), new Vector2(0, 0.5f));
                var tx = Txt(card.transform, "Metin", items[i].text, 21, Hex("37474F"), TextAnchor.UpperLeft);
                Place(RT(tx), new Vector2(0, 1), new Vector2(145, -64), new Vector2(455, 130), new Vector2(0, 1));
            }

            // ---- Garaj paneli (bölüm seçimindekiyle aynı)
            menu.garage = BuildGarage(canvas);

            // ---- Hikâye paneli (ilk açılış)
            var stp = Modal(canvas, "HikayePaneli", "DAMLA'NIN HİKÂYESİ", new Vector2(1240, 640), Blue, out var stw, out _,
                false);
            menu.storyPanel = stp;
            var smas = Img(stw, "Maskot", "mascot_happy", Color.white);
            Place(RT(smas), new Vector2(0, 0.5f), new Vector2(190, -30), new Vector2(250, 300));
            smas.gameObject.AddComponent<UIIdleMotion>().bobAmount = 6;
            menu.storyText = Txt(stw, "Metin", "", 34, Navy, TextAnchor.MiddleLeft);
            Place(RT(menu.storyText), new Vector2(0, 0.5f), new Vector2(360, 10), new Vector2(800, 300), new Vector2(0, 0.5f));
            menu.storyPageText = Txt(stw, "Sayfa", "1 / 4", 26, Hex("78909C"), TextAnchor.MiddleLeft, true);
            Place(RT(menu.storyPageText), new Vector2(0, 0), new Vector2(360, 70), new Vector2(200, 40), new Vector2(0, 0.5f));
            menu.storyNextButton = Btn(stw, "Devam", "DEVAM", "btn_orange", new Vector2(420, 90), 36, "icon_next");
            Place(RT(menu.storyNextButton), new Vector2(1, 0), new Vector2(-50, 50), new Vector2(420, 90), new Vector2(1, 0));
            menu.storyNextLabel = menu.storyNextButton.transform.Find("Yazi").GetComponent<Text>();

            Save(scene, "MainMenu");
        }

        // Nesneyi ortaya hizalar
        static void Center(Component c)
        {
            var rt = RT(c);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
            rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(10, 0);
        }

        // Rozet görsellerini sırayla yükler
        static Sprite[] BadgeSprites()
        {
            var arr = new Sprite[Badges.All.Length];
            for (int i = 0; i < arr.Length; i++)
                arr[i] = S(Badges.All[i].id);
            return arr;
        }

        /// <summary>Garaj panelini kurar. Ana menü ve bölüm seçim ekranı aynı paneli kullanır.</summary>
        static GaragePanelUI BuildGarage(Transform canvas)
        {
            var gp = Modal(canvas, "GarajPaneli", "GARAJ · KAMYONETİNİ GELİŞTİR", new Vector2(1500, 860), Orange, out var gw,
                out var gClose);
            var g = gp.gameObject.AddComponent<GaragePanelUI>();
            g.panel = gp;
            g.closeButton = gClose;
            var gTruck = Img(gw, "Kamyonet", "menu_truck", Color.white);
            gTruck.preserveAspect = true;
            Place(RT(gTruck), new Vector2(0, 0.5f), new Vector2(300, 20), new Vector2(520, 330));
            var bal = Img(gw, "Bakiye", "panel", Hex("FFF3E0"), true);
            Place(RT(bal), new Vector2(0, 0), new Vector2(300, 190), new Vector2(380, 90));
            var balIcon = Img(bal.transform, "Jeton", "coin", Color.white);
            Place(RT(balIcon), new Vector2(0, 0.5f), new Vector2(55, 0), new Vector2(60, 60));
            g.damlaText = Txt(bal.transform, "Deger", "0", 44, Hex("B35F00"), TextAnchor.MiddleLeft, true);
            Place(RT(g.damlaText), new Vector2(0, 0.5f), new Vector2(100, 0), new Vector2(260, 70), new Vector2(0, 0.5f));
            g.summaryText = Txt(gw, "Ozet", "", 24, Hex("546E7A"), TextAnchor.UpperCenter, true);
            Place(RT(g.summaryText), new Vector2(0, 0), new Vector2(300, 100), new Vector2(480, 70), new Vector2(0.5f, 0.5f));
            var upTypes = new[] { UpgradeType.Engine, UpgradeType.Suspension, UpgradeType.Tire, UpgradeType.Lid };
            var upIcons = new[] { "icon_speed", "icon_truck", "icon_settings", "icon_drop" };
            g.upgrades = new UpgradeRowUI[4];
            for (int i = 0; i < 4; i++)
            {
                var row = Img(gw, "Yukseltme" + i, "panel", Hex("F1F8FD"), true);
                Place(RT(row), new Vector2(1, 1), new Vector2(-40, -140 - i * 165), new Vector2(880, 150), new Vector2(1, 1));
                var u = row.gameObject.AddComponent<UpgradeRowUI>();
                u.type = upTypes[i];
                var icBg = Img(row.transform, "IkonArka", "circle", Blue);
                Place(RT(icBg), new Vector2(0, 0.5f), new Vector2(70, 0), new Vector2(96, 96));
                var ic = Img(icBg.transform, "Ikon", upIcons[i], Color.white);
                Place(RT(ic), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58, 58));
                u.titleText = Txt(row.transform, "Ad", "", 34, Navy, TextAnchor.MiddleLeft, true);
                Place(RT(u.titleText), new Vector2(0, 1), new Vector2(135, -38), new Vector2(380, 46), new Vector2(0, 0.5f));
                u.descText = Txt(row.transform, "Aciklama", "", 21, Hex("546E7A"), TextAnchor.MiddleLeft);
                Place(RT(u.descText), new Vector2(0, 1), new Vector2(135, -80), new Vector2(440, 40), new Vector2(0, 0.5f));
                u.pips = new Image[3];
                for (int k = 0; k < 3; k++)
                {
                    u.pips[k] = Img(row.transform, "Seviye" + k, "bar_bg", Hex("CFD8DC"), true);
                    Place(RT(u.pips[k]), new Vector2(0, 0), new Vector2(160 + k * 70, 30), new Vector2(60, 18));
                }
                u.statText = Txt(row.transform, "Deger", "", 21, Blue, TextAnchor.MiddleLeft, true);
                Place(RT(u.statText), new Vector2(0, 0), new Vector2(370, 30), new Vector2(230, 30), new Vector2(0, 0.5f));
                u.buyButton = Btn(row.transform, "SatinAl", "0", "btn_green", new Vector2(250, 92), 38, "coin");
                Place(RT(u.buyButton), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(250, 92), new Vector2(1, 0.5f));
                u.buyButton.transform.Find("Ikon").GetComponent<Image>().color = Color.white;
                u.costText = u.buyButton.transform.Find("Yazi").GetComponent<Text>();
                g.upgrades[i] = u;
            }
            return g;
        }

        /// <summary>Butonun sağ üst köşesine kırmızı "!" rozeti (alınabilecek yükseltme bildirimi).</summary>
        static GameObject AlertBadge(Transform button)
        {
            var dot = Img(button, "Uyari", "circle", Red);
            Place(RT(dot), new Vector2(1, 1), new Vector2(-6, -6), new Vector2(44, 44));
            AddOutline(dot, Color.white, 3);
            var t = Txt(dot.transform, "Isaret", "!", 32, Color.white, TextAnchor.MiddleCenter, true);
            Stretch(RT(t), 0, 0, 0, 3);
            dot.gameObject.AddComponent<UIIdleMotion>().bobAmount = 3f;
            return dot.gameObject;
        }

        // Bölüm seçimi: beş kart ve garaj
        static void BuildLevelSelect()
        {
            var scene = NewScene();
            AddSystems();
            UICamera(Hex("8FD0F5"));
            var canvas = MakeCanvas("Canvas", 0).transform;
            MakeEventSystem();
            MenuBackdrop(canvas, 2, "A1785A", "9CCB5B");
            var ui = canvas.gameObject.AddComponent<LevelSelectUI>();

            ui.backButton = IconButton(canvas, "Geri", "circle", "icon_back", 100, Color.white);
            ui.backButton.GetComponent<Image>().color = Blue;
            Place(RT(ui.backButton), new Vector2(0, 1), new Vector2(40, -40), new Vector2(100, 100), new Vector2(0, 1));
            var title = Txt(canvas, "Baslik", "TESLİMAT BÖLGELERİ", 70, Color.white, TextAnchor.MiddleLeft, true);
            Place(RT(title), new Vector2(0, 1), new Vector2(170, -90), new Vector2(900, 100), new Vector2(0, 0.5f));
            AddOutline(title, Hex("0A3570"), 4);
            ui.brandBar = BrandPanel(canvas, new Vector2(1, 1), new Vector2(-30, -30));

            ui.cards = new LevelCardUI[5];
            for (int i = 0; i < 5; i++)
            {
                var d = _levels[i];
                float x = -2 * 356 + i * 356;
                var cardGo = Obj("Kart" + (i + 1), canvas, typeof(Image), typeof(Button), typeof(UIButtonFX),
                    typeof(LevelCardUI));
                var cimg = cardGo.GetComponent<Image>();
                cimg.sprite = S("panel");
                cimg.type = Image.Type.Sliced;
                cimg.raycastTarget = true;
                Place(RT(cardGo), new Vector2(0.5f, 0.5f), new Vector2(x, -10), new Vector2(330, 600));
                var card = cardGo.GetComponent<LevelCardUI>();
                card.levelNumber = i + 1;
                card.data = d;
                card.button = cardGo.GetComponent<Button>();
                card.button.targetGraphic = cimg;

                // küçük resim
                var thumb = Obj("OnIzleme", cardGo.transform, typeof(RectMask2D));
                Place(RT(thumb), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(302, 190), new Vector2(0.5f, 1));
                var tsky = Img(thumb.transform, "Gok", "bg" + (i + 1) + "_sky", Color.white);
                Stretch(RT(tsky));
                var tfar = Img(thumb.transform, "Dag", "bg" + (i + 1) + "_far", Color.white);
                Place(RT(tfar), new Vector2(0.5f, 0), new Vector2(0, -10), new Vector2(700, 175), new Vector2(0.5f, 0));
                var tnear = Img(thumb.transform, "Tepe", "bg" + (i + 1) + "_near", Color.white);
                Place(RT(tnear), new Vector2(0.5f, 0), new Vector2(60, -30), new Vector2(700, 175), new Vector2(0.5f, 0));
                var tcus = Img(thumb.transform, "Musteri", "customer_" + (i + 1), Color.white);
                tcus.preserveAspect = true;
                Place(RT(tcus), new Vector2(0.5f, 0), new Vector2(40, 6), new Vector2(170, 130), new Vector2(0.5f, 0));
                var tground = Img(thumb.transform, "Yer", "white", d.groundTop);
                Place(RT(tground), new Vector2(0.5f, 0), Vector2.zero, new Vector2(302, 14), new Vector2(0.5f, 0));
                var tedge = Img(thumb.transform, "Kenar", "white", d.edgeColor);
                Place(RT(tedge), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(302, 6), new Vector2(0.5f, 0));

                card.numberText = Txt(cardGo.transform, "No", "BÖLÜM " + (i + 1), 26, Aqua, TextAnchor.MiddleCenter, true);
                Place(RT(card.numberText), new Vector2(0.5f, 1), new Vector2(0, -228), new Vector2(300, 36));
                card.nameText = Txt(cardGo.transform, "Ad", d.levelName, 38, Navy, TextAnchor.MiddleCenter, true);
                Place(RT(card.nameText), new Vector2(0.5f, 1), new Vector2(0, -268), new Vector2(310, 50));
                card.customerText = Txt(cardGo.transform, "Musteri", "Müşteri: " + d.customerName, 21, Hex("546E7A"),
                    TextAnchor.MiddleCenter);
                Place(RT(card.customerText), new Vector2(0.5f, 1), new Vector2(0, -305), new Vector2(310, 34));

                card.difficulty = new Image[5];
                for (int k = 0; k < 5; k++)
                {
                    card.difficulty[k] = Img(cardGo.transform, "Zorluk" + k, "icon_drop", Aqua);
                    Place(RT(card.difficulty[k]), new Vector2(0.5f, 1), new Vector2(-72 + k * 36, -345), new Vector2(30, 30));
                }
                card.stars = new Image[3];
                for (int k = 0; k < 3; k++)
                {
                    card.stars[k] = Img(cardGo.transform, "Yildiz" + k, "icon_star", Hex("CFD8DC"));
                    Place(RT(card.stars[k]), new Vector2(0.5f, 1), new Vector2(-62 + k * 62, -395), new Vector2(58, 58));
                }
                card.missionCheck = Img(cardGo.transform, "GorevTik", "circle", Hex("CFD8DC"));
                Place(RT(card.missionCheck), new Vector2(0, 1), new Vector2(34, -462), new Vector2(34, 34));
                var tick = Img(card.missionCheck.transform, "Tik", "icon_check", Color.white);
                Place(RT(tick), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
                card.missionText = Txt(cardGo.transform, "Gorev", d.missionText, 19, Hex("37474F"), TextAnchor.MiddleLeft);
                Place(RT(card.missionText), new Vector2(0, 1), new Vector2(60, -462), new Vector2(255, 56), new Vector2(0, 0.5f));
                card.bestText = Txt(cardGo.transform, "EnIyi", "", 19, Hex("78909C"), TextAnchor.MiddleCenter);
                Place(RT(card.bestText), new Vector2(0.5f, 1), new Vector2(0, -510), new Vector2(310, 30));
                var go = Img(cardGo.transform, "Baslat", "btn_orange", Color.white, true);
                Place(RT(go), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(290, 62), new Vector2(0.5f, 0));
                var gtx = Txt(go.transform, "Yazi", "TESLİMATA BAŞLA", 26, Color.white, TextAnchor.MiddleCenter, true);
                Stretch(RT(gtx), 0, 0, 0, 6);

                var lockGo = Img(cardGo.transform, "Kilit", "panel", new Color(0.04f, 0.12f, 0.22f, 0.9f), true);
                Stretch(RT(lockGo));
                var lockIcon = Img(lockGo.transform, "KilitIkon", "icon_lock", Color.white);
                Place(RT(lockIcon), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(120, 120));
                card.lockText = Txt(lockGo.transform, "KilitYazi", "", 26, Color.white, TextAnchor.MiddleCenter, true);
                Place(RT(card.lockText), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(290, 80));
                card.lockOverlay = lockGo.gameObject;
                ui.cards[i] = card;
            }

            ui.garageButton = Btn(canvas, "Garaj", "GARAJ", "btn_orange", new Vector2(420, 100), 44, "icon_wrench");
            Place(RT(ui.garageButton), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(420, 100), new Vector2(0.5f, 0));
            ui.garageAlert = AlertBadge(ui.garageButton.transform);
            var gHint = Txt(canvas, "GarajIpucu", "Damla Puanlarınla kamyonetini geliştir!", 26, Color.white,
                TextAnchor.MiddleLeft, true);
            Place(RT(gHint), new Vector2(0.5f, 0), new Vector2(240, 100), new Vector2(560, 40), new Vector2(0, 0.5f));
            AddShadow(gHint, new Color(0, 0, 0, 0.4f));

            // ---- Garaj paneli (ana menüdekiyle aynı bileşen)
            ui.garage = BuildGarage(canvas);
            Save(scene, "LevelSelect");
        }

        // Oynanan bölüm: kamera, arka plan, arazi, araç ve göstergeler
        static void BuildLevelScene(int n)
        {
            var d = _levels[n - 1];
            var scene = NewScene();
            AddSystems();

            // Kamera + gökyüzü
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = d.skyBottom;
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();
            var sky = SR(camGo.transform, "Gokyuzu", "bg" + n + "_sky", -100, new Vector3(0, 0, 20));
            follow.sky = sky;

            // Arka plan katmanları
            var bgRoot = new GameObject("ArkaPlan").transform;
            float L = d.length;
            Parallax(bgRoot, "Daglar", "bg" + n + "_far", -90, 0.85f, 0.92f, 1.2f, L, Color.white, true, Hex(FarFill[n - 1]));
            var clouds = new GameObject("Bulutlar");
            clouds.transform.SetParent(bgRoot, false);
            var cpl = clouds.AddComponent<ParallaxLayer>();
            cpl.factorX = 0.9f;
            cpl.factorY = 0.95f;
            cpl.offsetY = 3.5f;
            cpl.driftSpeed = -0.25f;
            var rng = new System.Random(n * 31);
            for (int i = 0; i < 9; i++)
            {
                var c = SR(clouds.transform, "Bulut", "cloud", -95,
                    new Vector3(i * 14f - 20f + (float)rng.NextDouble() * 6f, (float)rng.NextDouble() * 2.5f, 0));
                float s = 0.7f + (float)rng.NextDouble() * 0.7f;
                c.transform.localScale = Vector3.one * s;
                c.color = new Color(1, 1, 1, d.snow ? 0.95f : 0.85f);
            }
            Parallax(bgRoot, "Tepeler", "bg" + n + "_near", -80, 0.6f, 0.85f, 0.8f, L, Color.white, true, Hex(NearFill[n - 1]));

            // Arazi
            var terrGo = new GameObject("Arazi");
            var terr = terrGo.AddComponent<TerrainGenerator>();
            terr.data = d;
            terr.groundMaterial = _ground;
            terr.iceMaterial = _ice;
            var fill = new GameObject("ZeminDolgu");
            fill.transform.SetParent(terrGo.transform, false);
            terr.fillMesh = fill.AddComponent<MeshFilter>();
            terr.fillRenderer = fill.AddComponent<MeshRenderer>();
            terr.fillRenderer.sharedMaterial = _fillMat;
            var edge = new GameObject("ZeminKenar");
            edge.transform.SetParent(terrGo.transform, false);
            terr.edgeMesh = edge.AddComponent<MeshFilter>();
            terr.edgeRenderer = edge.AddComponent<MeshRenderer>();
            terr.edgeRenderer.sharedMaterial = _edgeMat;
            terr.Generate();

            // İçerik
            var contentGo = new GameObject("BolumIcerigi");
            var pop = contentGo.AddComponent<LevelPopulator>();
            pop.data = d;
            pop.terrain = terr;
            pop.coinPrefab = _coinPrefab;
            pop.fuelPrefab = _fuelPrefab;
            pop.billboardPrefab = _billboardPrefab;
            pop.finishPrefab = _finishPrefab;
            pop.depotSprite = S("depot");
            pop.signSprite = S("sign_post");
            pop.recordFlagSprite = S("record_flag");
            pop.Populate();

            // Araç
            var veh = (GameObject)PrefabUtility.InstantiatePrefab(_vehiclePrefab);
            float gy = terr.HeightAt(3.5f);
            veh.transform.position = new Vector3(3.5f, gy + 1.02f, 0);
            var vc = veh.GetComponent<VehicleController>();
            follow.target = vc.chassis;
            camGo.transform.position = new Vector3(3.5f + follow.offset.x, gy + 1f + follow.offset.y, -10);

            // Efektler
            var fxGo = new GameObject("Efektler");
            var fx = fxGo.AddComponent<SimpleFX>();
            fx.dustSprite = S("dust");
            fx.splashSprite = S("splash_drop");
            fx.sparkleSprite = S("dust");

            // Yönetici
            var lmGo = new GameObject("BolumYoneticisi");
            var lm = lmGo.AddComponent<LevelManager>();
            lm.data = d;
            lm.terrain = terr;
            lm.populator = pop;
            lm.vehicle = vc;
            lm.tank = veh.GetComponent<WaterTank>();
            lm.cameraFollow = follow;
            lm.startPosition = new Vector2(3.5f, 0);

            // Arayüz
            lm.hud = BuildHUD(d);
            var menus = MakeCanvas("MenuCanvas", 10).transform;
            lm.pauseMenu = BuildPause(menus);
            lm.resultScreen = BuildResult(menus);
            MakeEventSystem();

            Save(scene, "Level" + n);
        }

        // Arka plandaki yakın ve uzak tepelerin dolgu renkleri
        static readonly string[] NearFill = { "5DAE63", "8BAE52", "2F7348", "9C4A2C", "C9D7EA" };
        static readonly string[] FarFill = { "9CC9E0", "A9C4D6", "7FA9A0", "D9875A", "AFC3E0" };

        // Kameradan yavaş kayan bir arka plan katmanı
        static void Parallax(Transform parent, string name, string sprite, int order, float fx, float fy, float offsetY,
            float levelLength, Color tint, bool addFill, Color fillColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = S(sprite);
            sr.sortingOrder = order;
            sr.color = tint;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            float h = sr.sprite != null ? sr.sprite.bounds.size.y : 8f;
            float w = 2f * (18f + (levelLength * 0.5f + 20f) * (1f - fx)) + 40f;
            sr.size = new Vector2(w, h);
            var pl = go.AddComponent<ParallaxLayer>();
            pl.factorX = fx;
            pl.factorY = fy;
            pl.offsetY = offsetY;
            pl.baseX = levelLength * 0.5f * (1f - fx);
            if (addFill && sr.sprite != null)
            {
                // Katmanın altını aynı renkle doldur (boşluk görünmesin)
                Color c = fillColor;
                var under = new GameObject("AltDolgu");
                under.transform.SetParent(go.transform, false);
                var usr = under.AddComponent<SpriteRenderer>();
                usr.sprite = S("white");
                usr.color = c;
                usr.sortingOrder = order;
                usr.drawMode = SpriteDrawMode.Sliced;
                float uh = 30f;
                usr.size = new Vector2(w, uh);
                under.transform.localPosition = new Vector3(0, -h * 0.5f - uh * 0.5f + 0.05f, 0);
            }
        }

        // OYUN EKRANLARI
        // Bu kısımdaki kodlar gösterge, mola ve sonuç ekranı için
        // Su, yakıt, hız, rota ve sayaçlar
        static HUDController BuildHUD(LevelData d)
        {
            var canvas = MakeCanvas("HUDCanvas", 5);
            var c = canvas.transform;
            var root = canvas.gameObject.AddComponent<CanvasGroup>();
            var hud = canvas.gameObject.AddComponent<HUDController>();
            hud.root = root;

            // --- Su göstergesi (damacana) + yakıt
            var wpanel = Img(c, "SuPaneli", "panel_glass", Color.white, true);
            Place(RT(wpanel), new Vector2(0, 1), new Vector2(24, -24), new Vector2(380, 270), new Vector2(0, 1));
            var bottle = Obj("Damacana", wpanel.transform);
            Place(RT(bottle), new Vector2(0, 1), new Vector2(84, -135), new Vector2(110, 220));
            var bbg = Img(bottle.transform, "Arka", "bottle_bg", Color.white);
            Stretch(RT(bbg));
            hud.waterFill = Filled(bottle.transform, "Su", "bottle_fill", Aqua, Image.FillMethod.Vertical, 0);
            Stretch(RT(hud.waterFill));
            hud.waterFrame = Img(bottle.transform, "Cerceve", "bottle_frame", Color.white);
            Stretch(RT(hud.waterFrame));
            var minLine = Img(bottle.transform, "MinCizgi", "white", Hex("FF7A62"));
            var mrt = RT(minLine);
            mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.pivot = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(120, 5);
            mrt.anchoredPosition = new Vector2(0, -60);
            hud.waterMinLine = mrt;
            var wl = Txt(wpanel.transform, "SuEtiket", "SU", 30, Hex("B3E5FC"), TextAnchor.MiddleLeft, true);
            Place(RT(wl), new Vector2(0, 1), new Vector2(160, -50), new Vector2(200, 40), new Vector2(0, 0.5f));
            hud.waterText = Txt(wpanel.transform, "SuYuzde", "%100", 64, Color.white, TextAnchor.MiddleLeft, true);
            Place(RT(hud.waterText), new Vector2(0, 1), new Vector2(160, -104), new Vector2(210, 74), new Vector2(0, 0.5f));
            AddShadow(hud.waterText, new Color(0, 0, 0, 0.3f));
            var minT = Txt(wpanel.transform, "Hedef", "En az %" + Mathf.RoundToInt(d.minWater * 100), 22, Hex("FF9E8A"),
                TextAnchor.MiddleLeft, true);
            hud.waterMinText = minT;
            Place(RT(minT), new Vector2(0, 1), new Vector2(160, -150), new Vector2(210, 30), new Vector2(0, 0.5f));
            var fIcon = Img(wpanel.transform, "YakitIkon", "icon_fuel", Hex("FFB74D"));
            Place(RT(fIcon), new Vector2(0, 1), new Vector2(178, -212), new Vector2(40, 40));
            var fBg = Img(wpanel.transform, "YakitArka", "bar_bg", new Color(1, 1, 1, 0.25f), true);
            Place(RT(fBg), new Vector2(0, 1), new Vector2(206, -212), new Vector2(150, 28), new Vector2(0, 0.5f));
            hud.fuelFill = Filled(fBg.transform, "Yakit", "bar_fill", Hex("FFB74D"), Image.FillMethod.Horizontal, 0);
            Stretch(RT(hud.fuelFill), 3, 3, 3, 3);

            // --- Rota ilerlemesi
            hud.levelText = Txt(c, "BolumAdi", "", 30, Color.white, TextAnchor.MiddleCenter, true);
            Place(RT(hud.levelText), new Vector2(0.5f, 1), new Vector2(0, -38), new Vector2(900, 44));
            AddOutline(hud.levelText, new Color(0.04f, 0.16f, 0.29f, 0.8f), 2);
            var track = Img(c, "Rota", "bar_bg", new Color(1, 1, 1, 0.55f), true);
            Place(RT(track), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(820, 26));
            hud.progressTrack = RT(track);
            hud.progressFill = Filled(track.transform, "Ilerleme", "bar_fill", Aqua, Image.FillMethod.Horizontal, 0);
            Stretch(RT(hud.progressFill), 3, 3, 3, 3);
            var startIc = Img(c, "BaslangicIkon", "brand_logo", Color.white);
            Place(RT(startIc), new Vector2(0.5f, 1), new Vector2(-450, -92), new Vector2(64, 64));
            var flagBg = Img(c, "BayrakArka", "circle", Green);
            Place(RT(flagBg), new Vector2(0.5f, 1), new Vector2(450, -92), new Vector2(64, 64));
            var flag = Img(flagBg.transform, "Bayrak", "icon_flag", Color.white);
            Place(RT(flag), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            var truckMarker = Img(track.transform, "KamyonetIsareti", "icon_truck", Color.white);
            var tmrt = RT(truckMarker);
            tmrt.anchorMin = tmrt.anchorMax = new Vector2(0.5f, 0.5f);
            tmrt.sizeDelta = new Vector2(58, 58);
            tmrt.anchoredPosition = new Vector2(-410, 26);
            AddOutline(truckMarker, new Color(0.04f, 0.16f, 0.29f, 0.8f), 2);
            hud.progressTruck = tmrt;
            // rekor mesafe işareti (bölüm geçilmediyse oyuncunun en uzak noktası)
            var rec = Img(track.transform, "RekorIsareti", "white", Orange);
            var rrt = RT(rec);
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(8, 44);
            rrt.anchoredPosition = new Vector2(0, 0);
            AddOutline(rec, new Color(0.04f, 0.16f, 0.29f, 0.8f), 2);
            rec.transform.SetSiblingIndex(1); // dolgu üstünde, kamyonet işaretinin altında
            hud.recordMarker = rrt;
            hud.distanceText = Txt(c, "Mesafe", "0 / 0 m", 24, Color.white, TextAnchor.MiddleCenter, true);
            Place(RT(hud.distanceText), new Vector2(0.5f, 1), new Vector2(0, -128), new Vector2(700, 34));
            AddOutline(hud.distanceText, new Color(0.04f, 0.16f, 0.29f, 0.8f), 2);

            // --- Sağ üst sayaçlar
            var spanel = Img(c, "SayacPaneli", "panel_glass", Color.white, true);
            Place(RT(spanel), new Vector2(1, 1), new Vector2(-150, -24), new Vector2(300, 200), new Vector2(1, 1));
            Text Counter(string icon, string nm, float y, Color ic)
            {
                var i = Img(spanel.transform, nm + "Ikon", icon, ic);
                Place(RT(i), new Vector2(0, 1), new Vector2(50, y), new Vector2(46, 46));
                var t = Txt(spanel.transform, nm, "0", 38, Color.white, TextAnchor.MiddleLeft, true);
                Place(RT(t), new Vector2(0, 1), new Vector2(90, y), new Vector2(190, 50), new Vector2(0, 0.5f));
                return t;
            }
            hud.coinText = Counter("coin", "Jeton", -42, Color.white);
            hud.billboardText = Counter("icon_megaphone", "Pano", -100, Hex("FFD54F"));
            hud.timeText = Counter("icon_clock", "Sure", -158, Hex("B3E5FC"));
            hud.pauseButton = IconButton(c, "Mola", "circle", "icon_pause", 104, Color.white);
            hud.pauseButton.GetComponent<Image>().color = Orange;
            Place(RT(hud.pauseButton), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(104, 104), new Vector2(1, 1));

            // --- Hız göstergesi
            var speedo = Obj("HizGostergesi", c);
            Place(RT(speedo), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(260, 260));
            var dial = Img(speedo.transform, "Kadran", "speedo_dial", Color.white);
            Stretch(RT(dial));
            var arc = Img(speedo.transform, "HizYayi", "speedo_arc", Color.white);
            Stretch(RT(arc));
            arc.type = Image.Type.Filled;
            arc.fillMethod = Image.FillMethod.Radial360;
            arc.fillOrigin = (int)Image.Origin360.Bottom;
            arc.fillClockwise = true;
            arc.fillAmount = 45f / 360f;
            arc.raycastTarget = false;
            hud.speedArc = arc;
            var needle = Img(speedo.transform, "Ibre", "speedo_needle", Color.white);
            var nrt = RT(needle);
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
            nrt.pivot = new Vector2(0.5f, 0.5f);
            nrt.sizeDelta = new Vector2(32, 256);
            hud.speedNeedle = nrt;
            hud.speedText = Txt(speedo.transform, "Hiz", "0", 52, Color.white, TextAnchor.MiddleCenter, true);
            Place(RT(hud.speedText), new Vector2(0.5f, 0.5f), new Vector2(0, -62), new Vector2(160, 60));
            var kmh = Txt(speedo.transform, "Birim", "km/sa", 20, Hex("B3E5FC"), TextAnchor.MiddleCenter, true);
            Place(RT(kmh), new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(160, 30));

            // --- Pedallar
            var brake = Obj("FrenPedali", c, typeof(Image), typeof(PedalButton));
            var bimg = brake.GetComponent<Image>();
            bimg.sprite = S("pedal_brake");
            bimg.raycastTarget = true;
            Place(RT(brake), new Vector2(0, 0), new Vector2(140, 150), new Vector2(170, 246));
            brake.GetComponent<PedalButton>().isGas = false;
            hud.brakePedal = brake;
            var gas = Obj("GazPedali", c, typeof(Image), typeof(PedalButton));
            var gimg = gas.GetComponent<Image>();
            gimg.sprite = S("pedal_gas");
            gimg.raycastTarget = true;
            Place(RT(gas), new Vector2(1, 0), new Vector2(-140, 150), new Vector2(170, 246));
            gas.GetComponent<PedalButton>().isGas = true;
            hud.gasPedal = gas;

            // --- İpucu kutusu
            var hint = Obj("IpucuKutusu", c, typeof(CanvasGroup));
            Place(RT(hint), new Vector2(0.5f, 1), new Vector2(0, -222), new Vector2(1040, 104));
            var hbg = Img(hint.transform, "Arka", "panel", Color.white, true);
            Stretch(RT(hbg));
            var hm = Img(hint.transform, "Maskot", "mascot_happy", Color.white);
            Place(RT(hm), new Vector2(0, 0.5f), new Vector2(60, 4), new Vector2(84, 100));
            hud.hintText = Txt(hint.transform, "Metin", "", 30, Navy, TextAnchor.MiddleLeft, true);
            Stretch(RT(hud.hintText), 120, 30, 6, 10);
            hud.hintText.resizeTextForBestFit = true;
            hud.hintText.resizeTextMinSize = 20;
            hud.hintText.resizeTextMaxSize = 30;
            hud.hintGroup = hint.GetComponent<CanvasGroup>();
            hud.hintGroup.blocksRaycasts = false;

            // --- Bildirim
            var toast = Obj("Bildirim", c, typeof(CanvasGroup));
            Place(RT(toast), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1200, 90));
            hud.toastText = Txt(toast.transform, "Metin", "", 52, Color.white, TextAnchor.MiddleCenter, true);
            Stretch(RT(hud.toastText));
            AddOutline(hud.toastText, new Color(0.04f, 0.16f, 0.29f, 0.9f), 3);
            hud.toastGroup = toast.GetComponent<CanvasGroup>();
            hud.toastGroup.blocksRaycasts = false;

            // --- Giriş kartı ve geri sayım
            var intro = Obj("GirisKarti", c, typeof(CanvasGroup));
            Stretch(RT(intro));
            intro.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var ibg = Img(intro.transform, "Arka", "panel", new Color(1, 1, 1, 0.94f), true);
            Place(RT(ibg), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1300, 230));
            hud.introTitle = Txt(ibg.transform, "Baslik", "", 56, Blue, TextAnchor.MiddleCenter, true);
            Place(RT(hud.introTitle), new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(1250, 70));
            hud.introSubtitle = Txt(ibg.transform, "Musteri", "", 32, Navy, TextAnchor.MiddleCenter, true);
            Place(RT(hud.introSubtitle), new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(1250, 44));
            hud.introGoal = Txt(ibg.transform, "Hedef", "", 24, Hex("546E7A"), TextAnchor.MiddleCenter);
            Place(RT(hud.introGoal), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(1250, 60));
            hud.countdownText = Txt(intro.transform, "GeriSayim", "", 150, Color.white, TextAnchor.MiddleCenter, true);
            Place(RT(hud.countdownText), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(1000, 200));
            AddOutline(hud.countdownText, Hex("0A3570"), 5);
            hud.introGroup = intro.GetComponent<CanvasGroup>();
            return hud;
        }

        // Duraklatma penceresi
        static PauseMenuUI BuildPause(Transform canvas)
        {
            var p = Modal(canvas, "MolaPaneli", "MOLA", new Vector2(820, 860), Blue, out var w, out _, false);
            var ui = p.gameObject.AddComponent<PauseMenuUI>();
            ui.panel = p;
            var mascot = Img(w, "Maskot", "mascot_ok", Color.white);
            Place(RT(mascot), new Vector2(0.5f, 1), new Vector2(-330, -118), new Vector2(72, 86), new Vector2(0.5f, 1));
            ui.infoText = Txt(w, "Bilgi", "", 24, Hex("546E7A"), TextAnchor.MiddleCenter, true);
            Place(RT(ui.infoText), new Vector2(0.5f, 1), new Vector2(30, -158), new Vector2(680, 40));
            float y = -215;
            ui.resumeButton = Btn(w, "Devam", "DEVAM ET", "btn_green", new Vector2(560, 100), 44, "icon_play");
            Place(RT(ui.resumeButton), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(560, 100), new Vector2(0.5f, 1));
            ui.restartButton = Btn(w, "YenidenBaslat", "YENİDEN BAŞLAT", "btn_blue", new Vector2(560, 90), 36, "icon_restart");
            Place(RT(ui.restartButton), new Vector2(0.5f, 1), new Vector2(0, y - 118), new Vector2(560, 90),
                new Vector2(0.5f, 1));
            ui.levelSelectButton = Btn(w, "BolumSecimi", "BÖLÜM SEÇİMİ", "btn_blue", new Vector2(560, 90), 36, "icon_flag");
            Place(RT(ui.levelSelectButton), new Vector2(0.5f, 1), new Vector2(0, y - 226), new Vector2(560, 90),
                new Vector2(0.5f, 1));
            ui.menuButton = Btn(w, "AnaMenu", "ANA MENÜ", "btn_white", new Vector2(560, 90), 36, "icon_home", Navy);
            Place(RT(ui.menuButton), new Vector2(0.5f, 1), new Vector2(0, y - 334), new Vector2(560, 90), new Vector2(0.5f, 1));
            ui.musicButton = IconButton(w, "Muzik", "circle", "icon_music", 90, Color.white);
            ui.musicButton.GetComponent<Image>().color = Hex("AB47BC");
            Place(RT(ui.musicButton), new Vector2(0.5f, 0), new Vector2(-60, 50), new Vector2(90, 90), new Vector2(0.5f, 0));
            ui.musicIcon = ui.musicButton.transform.Find("Ikon").GetComponent<Image>();
            ui.sfxButton = IconButton(w, "Efekt", "circle", "icon_sound", 90, Color.white);
            ui.sfxButton.GetComponent<Image>().color = Hex("AB47BC");
            Place(RT(ui.sfxButton), new Vector2(0.5f, 0), new Vector2(60, 50), new Vector2(90, 90), new Vector2(0.5f, 0));
            ui.sfxIcon = ui.sfxButton.transform.Find("Ikon").GetComponent<Image>();
            return ui;
        }

        // Sonuç penceresi
        static ResultScreenUI BuildResult(Transform canvas)
        {
            var p = Modal(canvas, "SonucPaneli", "TESLİMAT TAMAMLANDI!", new Vector2(1720, 960), Green, out var w, out _, false);
            var ui = p.gameObject.AddComponent<ResultScreenUI>();
            ui.panel = p;
            ui.headerImage = w.Find("Baslik").GetComponent<Image>();
            ui.titleText = w.Find("Baslik/BaslikYazi").GetComponent<Text>();
            ui.reasonText = Txt(w, "Aciklama", "", 28, Hex("37474F"), TextAnchor.MiddleCenter, true);
            Place(RT(ui.reasonText), new Vector2(0.5f, 1), new Vector2(0, -136), new Vector2(1600, 44));

            // Sol sütun: müşteri + sıralama
            var left = Img(w, "MusteriKutusu", "panel", Hex("F1F8FD"), true);
            Place(RT(left), new Vector2(0, 1), new Vector2(40, -180), new Vector2(520, 600), new Vector2(0, 1));
            ui.mascotImage = Img(left.transform, "Maskot", "mascot_happy", Color.white);
            ui.mascotImage.preserveAspect = true;
            Place(RT(ui.mascotImage), new Vector2(0, 1), new Vector2(90, -110), new Vector2(150, 180));
            ui.mascotHappy = S("mascot_happy");
            ui.mascotOk = S("mascot_ok");
            ui.mascotSad = S("mascot_sad");
            ui.customerText = Txt(left.transform, "Musteri", "", 30, Navy, TextAnchor.MiddleLeft, true);
            Place(RT(ui.customerText), new Vector2(0, 1), new Vector2(180, -40), new Vector2(330, 44), new Vector2(0, 0.5f));
            ui.quoteText = Txt(left.transform, "Yorum", "", 22, Hex("37474F"), TextAnchor.UpperLeft);
            Place(RT(ui.quoteText), new Vector2(0, 1), new Vector2(180, -66), new Vector2(320, 150), new Vector2(0, 1));
            var lbh = Txt(left.transform, "SiralamaBaslik", "KURYE SIRALAMASI", 26, Blue, TextAnchor.MiddleLeft, true);
            Place(RT(lbh), new Vector2(0, 1), new Vector2(30, -240), new Vector2(460, 40), new Vector2(0, 0.5f));
            ui.leaderboardText = Txt(left.transform, "Siralama", "", 26, Navy, TextAnchor.UpperLeft, true);
            ui.leaderboardText.lineSpacing = 1.15f;
            Place(RT(ui.leaderboardText), new Vector2(0, 1), new Vector2(30, -270), new Vector2(460, 300), new Vector2(0, 1));

            // Orta sütun: su oranı + yıldızlar
            var mid = Obj("SuOrani", w);
            Place(RT(mid), new Vector2(0.5f, 1), new Vector2(-50, -400), new Vector2(330, 330));
            var ring = Img(mid.transform, "Halka", "circle", Hex("D6EAF5"));
            Stretch(RT(ring));
            ui.waterRadial = Filled(mid.transform, "Dolgu", "circle", Aqua, Image.FillMethod.Radial360, (int)Image.Origin360.Top);
            Stretch(RT(ui.waterRadial));
            var inner = Img(mid.transform, "Ic", "circle", Color.white);
            Place(RT(inner), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250, 250));
            var dropIc = Img(inner.transform, "Damla", "icon_drop", Hex("B3E5FC"));
            Place(RT(dropIc), new Vector2(0.5f, 0.5f), new Vector2(0, 62), new Vector2(54, 54));
            ui.waterPercentText = Txt(inner.transform, "Yuzde", "%0", 76, Blue, TextAnchor.MiddleCenter, true);
            Place(RT(ui.waterPercentText), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(240, 90));
            var wlab = Txt(inner.transform, "Etiket", "Teslim edilen su", 20, Hex("546E7A"), TextAnchor.MiddleCenter, true);
            Place(RT(wlab), new Vector2(0.5f, 0.5f), new Vector2(0, -62), new Vector2(240, 30));
            ui.stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                ui.stars[i] = Img(w, "Yildiz" + i, "icon_star", Hex("CFD8DC"));
                Place(RT(ui.stars[i]), new Vector2(0.5f, 1), new Vector2(-50 + (i - 1) * 120, -625 - (i == 1 ? 14 : 0)),
                    new Vector2(110, 110));
            }
            var sat = Txt(w, "Memnuniyet", "Müşteri memnuniyeti", 24, Hex("546E7A"), TextAnchor.MiddleCenter, true);
            Place(RT(sat), new Vector2(0.5f, 1), new Vector2(-50, -715), new Vector2(400, 36));

            // Sağ sütun: puan
            var right = Img(w, "PuanKutusu", "panel", Hex("F1F8FD"), true);
            Place(RT(right), new Vector2(1, 1), new Vector2(-40, -180), new Vector2(620, 600), new Vector2(1, 1));
            ui.breakdownLabels = Txt(right.transform, "Etiketler", "", 24, Hex("37474F"), TextAnchor.UpperLeft, true);
            ui.breakdownLabels.lineSpacing = 1.08f;
            Place(RT(ui.breakdownLabels), new Vector2(0, 1), new Vector2(34, -26), new Vector2(420, 236), new Vector2(0, 1));
            ui.breakdownValues = Txt(right.transform, "Degerler", "", 24, Navy, TextAnchor.UpperRight, true);
            ui.breakdownValues.lineSpacing = 1.08f;
            Place(RT(ui.breakdownValues), new Vector2(1, 1), new Vector2(-34, -26), new Vector2(150, 236), new Vector2(1, 1));
            var line = Img(right.transform, "Cizgi", "white", Hex("CFD8DC"));
            Place(RT(line), new Vector2(0.5f, 1), new Vector2(0, -268), new Vector2(560, 3));
            var tl = Txt(right.transform, "ToplamEtiket", "TOPLAM", 34, Navy, TextAnchor.MiddleLeft, true);
            Place(RT(tl), new Vector2(0, 1), new Vector2(34, -310), new Vector2(260, 60), new Vector2(0, 0.5f));
            ui.totalText = Txt(right.transform, "Toplam", "0", 60, Orange, TextAnchor.MiddleRight, true);
            Place(RT(ui.totalText), new Vector2(1, 1), new Vector2(-34, -310), new Vector2(300, 70), new Vector2(1, 0.5f));
            ui.bestText = Txt(right.transform, "Rekor", "", 24, Green, TextAnchor.MiddleRight, true);
            Place(RT(ui.bestText), new Vector2(1, 1), new Vector2(-34, -360), new Vector2(400, 36), new Vector2(1, 0.5f));
            ui.rewardText = Txt(right.transform, "Odul", "", 23, Hex("B35F00"), TextAnchor.MiddleLeft, true);
            Place(RT(ui.rewardText), new Vector2(0, 1), new Vector2(34, -420), new Vector2(560, 70), new Vector2(0, 0.5f));
            ui.badgeHeader = Txt(right.transform, "RozetBaslik", "", 22, Hex("8E24AA"), TextAnchor.MiddleLeft, true);
            Place(RT(ui.badgeHeader), new Vector2(0, 1), new Vector2(34, -480), new Vector2(560, 34), new Vector2(0, 0.5f));
            var row = Obj("YeniRozetler", right.transform, typeof(HorizontalLayoutGroup));
            Place(RT(row), new Vector2(0, 1), new Vector2(34, -500), new Vector2(560, 94), new Vector2(0, 1));
            var hl = row.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = 10;
            hl.childControlWidth = false;
            hl.childControlHeight = false;
            hl.childForceExpandWidth = false;
            hl.childAlignment = TextAnchor.MiddleLeft;
            ui.badgeRow = RT(row);
            ui.badgeSprites = BadgeSprites();

            // Butonlar
            float by = 44;
            ui.retryButton = Btn(w, "Tekrar", "TEKRAR", "btn_blue", new Vector2(330, 96), 36, "icon_restart");
            Place(RT(ui.retryButton), new Vector2(0.5f, 0), new Vector2(-560, by), new Vector2(330, 96), new Vector2(0.5f, 0));
            ui.levelSelectButton = Btn(w, "Bolumler", "BÖLÜMLER", "btn_blue", new Vector2(330, 96), 36, "icon_flag");
            Place(RT(ui.levelSelectButton), new Vector2(0.5f, 0), new Vector2(-195, by), new Vector2(330, 96),
                new Vector2(0.5f, 0));
            ui.menuButton = Btn(w, "AnaMenu", "ANA MENÜ", "btn_white", new Vector2(330, 96), 36, "icon_home", Navy);
            Place(RT(ui.menuButton), new Vector2(0.5f, 0), new Vector2(170, by), new Vector2(330, 96), new Vector2(0.5f, 0));
            ui.nextButton = Btn(w, "Sonraki", "SONRAKİ", "btn_green", new Vector2(360, 96), 38, "icon_next");
            Place(RT(ui.nextButton), new Vector2(0.5f, 0), new Vector2(555, by), new Vector2(360, 96), new Vector2(0.5f, 0));
            return ui;
        }

        // DERLEME AYARLARI
        // Bu kısımdaki kodlar sahne listesi ve oyunun bilgileri için
        // Derlenecek sahneleri sıraya koyar
        static void ConfigureBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (var p in ScenePaths())
                list.Add(new EditorBuildSettingsScene(p, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // Oyunun adı, sürümü ve platform ayarları
        static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = GameConstants.Developer;
            PlayerSettings.productName = GameConstants.GameName;
            PlayerSettings.bundleVersion = GameConstants.Version;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            if (AssetDatabase.IsValidFolder("Assets/WebGLTemplates/DamlaKuryesi"))
                PlayerSettings.WebGL.template = "PROJECT:DamlaKuryesi";
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/UI/app_icon.png");
            if (icon != null)
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            Time.fixedDeltaTime = 1f / 60f;
            AssetDatabase.SaveAssets();
        }
    }
}
