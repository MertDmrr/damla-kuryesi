# 💧 Damla Kuryesi

[English](README.md) | **Türkçe**


**Damla** markasının yeni bir bölgedeki markalaşma ve lojistik sürecini oyunlaştıran, **WheelJoint2D** fizik motoruyla tasarlanmış, Hill Climb Racing tarzı 2B fizik tabanlı teslimat oyunu.

> *"Pınardan kapına, damlası damlasına!"*

## ▶️ Hemen Oyna

**Tarayıcıda oyna:** https://mertdmrr.github.io/damla-kuryesi/

> Oyun ilk açılışta birkaç saniye yüklenir. En iyi deneyim için masaüstü tarayıcıda (Chrome, Edge, Firefox, Safari) oynayın.

| | |
|---|---|
| **Geliştirici** | Mert Demir (yapay zekâ destekli) |
| **Motor** | Unity 6 (6000.2.11f1), 2D Built-In Render Pipeline |
| **Platformlar** | WebGL (tarayıcı) · Windows (.exe) |
| **Tür** | 2B fizik tabanlı sürüş / teslimat, oyunlaştırma |
| **Diller** | Türkçe ve İngilizce |

## 🎮 Oyun

Damla yeni bir bölgeye açılıyor; oyuncu markanın bu bölgedeki ilk **Damla Kuryesi**dir. Su kamyonetiyle engebeli arazide aracı devirmeden ve suyu taşırmadan siparişleri müşterilere ulaştırır. Her başarılı teslimat müşteri memnuniyeti, rozetler ve **Marka Bilinirliği** kazandırır.

### Kontroller
| Tuş | İşlev |
|---|---|
| → / D / ekrandaki **GAZ** pedalı | Gaz (havadayken burnu kaldırır) |
| ← / A / ekrandaki **FREN** pedalı | Fren / geri (havadayken burnu indirir) |
| ESC / P | Mola (Pause) |
| R | Bölümü yeniden başlat |

## ⚙️ Fizik Sistemi (WheelJoint2D)
- Kamyonetin iki tekerleği gövdeye **WheelJoint2D** ile bağlıdır:
  - **Süspansiyon:** `JointSuspension2D` (frekans 4.5 Hz, sönümleme 0.75, açı 90°)
  - **Çekiş:** `JointMotor2D` (motor hızı ±1300°/sn, tork 32 N·m), dört çeker
- Ağırlık merkezi `Rigidbody2D.centerOfMass` ile aşağı alınmıştır.
- **Su**, 60 adet küçük `Rigidbody2D` damlasıyla simüle edilir. Su yokuşta geriye, frende öne yığılır ve aracın ağırlık merkezini gerçekten değiştirir. Sert sarsıntıda tanktan taşar ve teslim edilen su oranı düşer.
- **Su yüzeyi:** damlalar her karede tek parça bir sıvı yüzeyine dönüştürülür (metaball ve marching squares, `WaterSurface.cs`).
- Tavan sensörü (`CrashSensor`) zemine değerse kamyonet devrilmiş sayılır.
- **Usta İniş:** en az 0,45 sn havada kalıp tek damla su dökmeden, gövde zemine paralel inerse +40 puan ve +3 Damla.

## 🗺️ 5 Bölüm ve Zorluk Eğrisi
| # | Bölüm | Müşteri | Uzunluk | Maks. eğim | Özellik | Min. su |
|---|---|---|---|---|---|---|
| 1 | Kaynak Yolu | Mahalle Bakkalı | 220 m | ~15° | Öğretici, yumuşak tepeler | %40 |
| 2 | Köy Yolu | Köy Fırını | 300 m | ~26° | Taşlı yol + ilk rampa | %45 |
| 3 | Orman Patikası | Orman Kampı | 360 m | ~36° | İki rampa, sık engebe | %50 |
| 4 | Kanyon Geçidi | Kanyon Şantiyesi | 420 m | ~38° | Derin vadi, sert tırmanış | %50 |
| 5 | Zirve Oteli | Zirve Oteli | 480 m | ~42° | Buzlu yol + Zirve Rampası | %50 |

Araziler `LevelData` (ScriptableObject) verisinden deterministik olarak üretilir: gürültü katmanları, tasarlanmış özellikler (tepe, rampa, vadi, taşlı yol), eğim sınırı ve buz bölgeleri.

## 🏆 Oyunlaştırma
- **Müşteri memnuniyeti:** teslim edilen su oranına göre 1-3 yıldız ve müşteri yorumu
- **Marka Bilinirliği:** Yerel Kaynak → Mahalle Markası → … → Türkiye'nin Damlası
- **Reklam panoları:** tank en az %70 doluyken önünden geçilirse yanar. Direkler araziye göre uzar, panolar eğimde de zemine oturur
- **Rekor mesafe:** geçilemeyen bölümde ulaşılan en uzak nokta yolda **REKOR** bayrağıyla ve rota çubuğunda turuncu işaretle gösterilir
- **8 rozet**, **yan görevler**, **Damla Puanı** ve **Garaj** yükseltmeleri (motor, süspansiyon, lastik, tank kapağı). Garaj ana menüden ve bölüm seçiminden açılır; alınabilecek yükseltme varsa butonda "!" rozeti çıkar
- **Kurye sıralaması** (rakip kuryeler)

## 🗂️ Proje Yapısı
```
Assets/
├── Art/            Fonts, Materials, Sprites (UI, Vehicle, World, Pickups, Decor, Backgrounds), Textures
├── Audio/          Music, SFX
├── Data/Levels/    5 adet LevelData (bölüm tasarım verisi)
├── Physics/        PhysicsMaterial2D (Lastik, Zemin, Buz, Su, Gövde)
├── Prefabs/        SuKamyoneti, DamlaJetonu, YakitBidonu, ReklamPanosu, TeslimatNoktasi, Sistemler
├── Scenes/         MainMenu, LevelSelect, Level1-5
├── Scripts/        Core, Data, Gamification, Level, UI, Vehicle, Editor
└── WebGLTemplates/ DamlaKuryesi (özel yükleme ekranı)
docs/               WebGL build (GitHub Pages ile yayınlanan oynanabilir sürüm)
```

## 🛠️ Kurulum ve Build
1. Projeyi Unity 6000.2.x ile açın.
2. Sahneler yoksa üst menüden **Damla Kuryesi → 1) Projeyi Kur** çalıştırın.
3. **Damla Kuryesi → Build → WebGL** komutu `docs/` klasörüne çıktı alır. Bu klasör GitHub Pages ile yayınlanır (Settings → Pages → `main` dalı, `/docs` klasörü). itch.io'ya yüklemek için klasörün içeriğini (index.html en üstte) zip'leyin.
4. **Damla Kuryesi → Build → Windows (.exe)** komutu `Builds/Windows/` klasörüne çıktı alır.

## 📝 Sürüm Notları
- **v1.1.0:** reklam panoları ve geniş dekorlar zemine oturtuldu; Usta İniş bonusu, rekor bayrağı, başarısızlıkta ulaşılan mesafe, odak kaybında otomatik mola ve doğru Türkçe sayı ekleri eklendi. Garaj ana menüye taşındı (şimdiki → sonraki değer, "!" bildirimi). Arka plan müziği dizüstü hoparlörler için yeniden mikslendi ve sesi yükseltildi.
- **v1.0.0:** ilk sürüm.

## 📄 Lisanslar
Tüm görseller, sesler ve müzikler bu proje için özgün olarak üretilmiştir. Fontlar: Baloo 2 ve Nunito (SIL Open Font License).

> Not: Damla markası bu ders projesinde örnek marka olarak kullanılmıştır; proje ticari değildir ve markayla resmî bir bağlantısı yoktur.
