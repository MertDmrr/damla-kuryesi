using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>
    /// Dil sistemi. Metinler sahnelerde ve kodda Türkçedir; İngilizce seçiliyse karşılığı tablodan bulunur.
    /// Üzerinde yazı olan görsellerin İngilizceleri Resources/EN klasöründedir.
    /// </summary>
    public static class Loc
    {
        /// <summary>Oyuncu seçim yapmadıysa cihazın dili kullanılır (Türkçe değilse İngilizce).</summary>
        // Seçili dil İngilizce mi
        public static bool English
        {
            get
            {
                if (!Application.isPlaying)
                    return false; // sahneler her zaman Türkçe kurulur
                int l = SaveSystem.Data.language;
                return l < 0 ? Application.systemLanguage != SystemLanguage.Turkish : l == 1;
            }
            set
            {
                SaveSystem.Data.language = value ? 1 : 0;
                SaveSystem.Save();
            }
        }

        /// <summary>Portfolyo sitesinden gelen dil (?lang=tr ya da ?lang=en) kayıtlı seçimin önüne geçer.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LanguageFromUrl()
        {
            string url = Application.absoluteURL ?? "";
            if (url.Contains("lang=en"))
                English = true;
            else if (url.Contains("lang=tr"))
                English = false;
        }

        // Sabit yazının seçili dildeki hâli
        public static string T(string tr)
        {
            if (string.IsNullOrEmpty(tr) || !English)
                return tr;
            return Table.TryGetValue(tr, out var en) ? en : tr;
        }

        // İçinde sayı ya da ad olan yazının seçili dildeki hâli
        public static string F(string tr, params object[] args) => string.Format(T(tr), args);

        /// <summary>Yüzde yazımı: Türkçede %88, İngilizcede 88%.</summary>
        public static string Pct(int n) => English ? n + "%" : "%" + n;

        // Yazıyı seçili dilin kurallarıyla büyük harfe çevirir
        public static string Upper(string s) => English ? s.ToUpperInvariant()
            : s.ToUpper(new System.Globalization.CultureInfo("tr-TR"));

        /// <summary>Görselin İngilizcesi varsa onu, yoksa kendisini döndürür.</summary>
        public static Sprite S(Sprite s)
        {
            if (s == null || !English)
                return s;
            var en = Resources.Load<Sprite>("EN/" + s.name);
            return en != null ? en : s;
        }

        /// <summary>Her sahne açıldığında, sahnede hazır duran yazı ve görselleri çevirir.</summary>
        public static void Watch()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        // Yeni sahne açılınca yazıları çevirir
        static void OnScene(Scene s, LoadSceneMode m) => TranslateScene();

        // Sahneler arasında yaşayan yazıların (yükleme ekranı) Türkçe hâli; dil geri çevrilince kullanılır
        static readonly Dictionary<Text, string> Kept = new Dictionary<Text, string>();

        // Sahnedeki yazıları ve görselleri seçili dile çevirir
        public static void TranslateScene()
        {
            foreach (var k in Kept)
                if (k.Key != null)
                    k.Key.text = k.Value;
            Kept.Clear();
            if (!English)
                return;
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Kept[t] = t.text;
                t.text = T(t.text);
            }
            foreach (var i in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                i.sprite = S(i.sprite);
            foreach (var r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                r.sprite = S(r.sprite);
        }

        // SÖZLÜK
        // Bu kısımda solda Türkçe yazı, sağda İngilizcesi durur
        static readonly Dictionary<string, string> Table = new Dictionary<string, string>
        {
            { DesignSummary.Turkish, DesignSummary.English },
            { "OYNA", "PLAY" },
            { "GARAJ", "GARAGE" },
            { "AYARLAR", "SETTINGS" },
            { "ROZETLER", "BADGES" },
            { "NASIL OYNANIR", "HOW TO PLAY" },
            { "OYUN TASARIMI", "GAME DESIGN" },
            { "ÇIKIŞ", "EXIT" },
            { "Damla sunar", "The Water Delivery Game" },
            { "Damla", "Drop" },
            { "İlerlemeyi Sıfırla", "Reset Progress" },
            { "Emin misin? Tekrar bas", "Are you sure? Press again" },
            { "Sıfırlandı", "Progress reset" },
            { "Müzik", "Music" },
            { "Efekt Sesleri", "Sound Effects" },
            { "Ekran Pedalları", "On-Screen Pedals" },
            { "Öğretici İpuçları", "Tutorial Hints" },
            { "Tam Ekran", "Full Screen" },
            { "Grafik Kalitesi", "Graphics Quality" },
            { "Grafik", "Graphics" },
            { "Grafik: {0}", "Graphics: {0}" },
            { "Çok Düşük", "Very Low" },
            { "Düşük", "Low" },
            { "Orta", "Medium" },
            { "Yüksek", "High" },
            { "Çok Yüksek", "Very High" },
            { "Ultra", "Ultra" },
            { "ROZET KOLEKSİYONU", "BADGE COLLECTION" },
            { "{0} / {1} rozet kazanıldı", "{0} / {1} badges earned" },
            { "NASIL OYNANIR?", "HOW TO PLAY" },
            { "Kontroller", "Controls" },
            { "Sağ ok / D = GAZ, Sol ok / A = FREN-GERİ. Ekrandaki pedallar da kullanılabilir. ESC / P = Mola, R = Yeniden başlat.", "Right arrow / D = GAS, Left arrow / A = BRAKE or REVERSE. You can also use the on-screen pedals. ESC / P = Pause, R = Restart." },
            { "Suyu Koru", "Save the Water" },
            { "Kasadaki su parçacıkları gerçek fizikle çalkalanır. Sert iniş ve ani gaz suyu taşırır. Hedef oranın altına düşersen sipariş iptal!", "The water in the tank moves with real physics. Hard landings and sudden gas spill it. Drop below the target and the order is canceled!" },
            { "Dengede Kal", "Keep Your Balance" },
            { "Havadayken GAZ burnu kaldırır, FREN indirir. Su dökmeden düz inersen USTA İNİŞ bonusu! Kabin tavanı yere değerse kamyonet devrilir.", "In the air, GAS lifts the nose and BRAKE lowers it. Land flat without spilling for a PERFECT LANDING bonus! If the cab roof touches the ground, you crash." },
            { "Yakıt", "Fuel" },
            { "Yakıt zamanla ve gaz verdikçe azalır. Yoldaki kırmızı bidonları topla.",
                "Fuel drops over time and when you press the gas. Collect the red cans on the road." },
            { "Marka Bilinirliği", "Brand Awareness" },
            { "Reklam panolarının önünden tank en az %70 doluyken geç: pano yanar, marka puanı kazanırsın.",
                "Pass the billboards with the tank at least 70% full: they light up and you earn brand points." },
            { "Müşteri Memnuniyeti", "Customer Satisfaction" },
            { "Teslim ettiğin su oranı 1-3 yıldızı belirler. Jetonlarla Garaj'da aracını geliştir, rozetleri topla!",
                "The water you deliver decides your 1-3 stars. Spend coins in the Garage to upgrade the truck, and collect badges!" },
            { "DAMLA'NIN HİKÂYESİ", "THE STORY OF DROP" },
            { "Damla, dağlardaki kaynaklarının temiz suyunu yeni bir bölgeye ulaştırmak istiyor. Ama bu bölgede Damla'yı henüz kimse tanımıyor...", "Drop wants to bring clean mountain spring water to a new region. But nobody here has heard of Drop yet..." },
            { "Sen, Damla'nın bu bölgedeki ilk Damla Kuryesi'sin! Görevin: su kamyonetiyle engebeli yolları aşıp siparişleri müşterilere ulaştırmak.", "You are the first Drop courier in the region! Your job: drive the water truck over rough roads and deliver every order." },
            { "Kasadaki su gerçek fizikle çalkalanır. Hızlı sürersen taşar, yavaş kalırsan yakıtın biter. Dengeyi bul, damlası damlasına teslim et!", "The water in the tank moves with real physics. Drive too fast and it spills, too slow and you run out of fuel. Find the balance and deliver every drop!" },
            { "Her başarılı teslimat müşteri memnuniyeti, rozetler ve Marka Bilinirliği kazandırır. Mahalle bakkalından Zirve Oteli'ne... Damla'yı bölgenin en sevilen suyu yap!", "Every delivery earns happy customers, badges and Brand Awareness. From the corner shop to the Summit Hotel, make Drop the region's favorite water!" },
            { "DEVAM", "NEXT" },
            { "HAYDİ BAŞLAYALIM!", "LET'S GO!" },
            { "İpucu: Tank en az %70 doluyken reklam panolarının önünden geç!",
                "Tip: Pass the billboards with the tank at least 70% full!" },
            { "İpucu: Havadayken GAZ burnu kaldırır, FREN indirir.", "Tip: In the air, GAS lifts the nose and BRAKE lowers it." },
            { "İpucu: Garajdaki Tank Kapağı, sıçrayan suyu büyük ölçüde azaltır.",
                "Tip: The Tank Lid in the Garage greatly reduces spilling." },
            { "İpucu: Dik inişlerde fren kullan; su öne yığılıp aracı devirebilir.",
                "Tip: Brake on steep descents. The water shifts forward and can flip the truck." },
            { "İpucu: Her bölümün bir yan görevi var. Tamamlarsan +100 Damla!",
                "Tip: Every level has a side mission worth +100 Drop Points!" },
            { "Tarayıcıda oynarken oyundan çıkmak için sekmeyi kapatman yeterli. Oynadığın için teşekkürler!",
                "Your progress is saved. Just close this tab to leave. Thanks for playing!" },
            { "Marka: {0}", "Brand: {0}" },
            { "{0} (EN ÜST)", "{0} (MAX)" },
            { "Yerel Kaynak", "Local Spring" },
            { "Mahalle Markası", "Street Favorite" },
            { "Kasaba Favorisi", "Town Favorite" },
            { "Şehrin Suyu", "City Water" },
            { "Bölge Lideri", "Regional Leader" },
            { "Türkiye'nin Damlası", "Nation's Favorite" },
            { "GARAJ · KAMYONETİNİ GELİŞTİR", "GARAGE · UPGRADE YOUR TRUCK" },
            { "Kamyonet seviyesi: {0} / {1}", "Truck level: {0} / {1}" },
            { "Yeni yükseltme alabilirsin!", "You can buy an upgrade!" },
            { "Damla Puanı için teslimat yap", "Deliver water to earn Drop Points" },
            { "Motor Gücü", "Engine Power" },
            { "Süspansiyon", "Suspension" },
            { "Arazi Lastiği", "Off-Road Tires" },
            { "Tank Kapağı", "Tank Lid" },
            { "Dik yokuşlarda daha fazla tork.", "More torque on steep climbs." },
            { "Sarsıntıyı sönümler, su daha az çalkalanır.", "Absorbs bumps, so the water moves less." },
            { "Daha iyi tutuş, buzda ve yokuşta kaymaz.", "Better grip on ice and on climbs." },
            { "Tankın üstünü kapatır, sıçrayan su azalır.", "Covers the tank so less water spills." },
            { "sönüm ", "damping " },
            { "tutuş ", "grip " },
            { "kapak ", "cover " },
            { " (en üst)", " (max)" },
            { "TAM", "MAX" },
            { "TESLİMAT BÖLGELERİ", "DELIVERY AREAS" },
            { "BÖLÜM {0}", "LEVEL {0}" },
            { "Müşteri: {0}", "Customer: {0}" },
            { "En iyi: {0}  •  Su {1}", "Best: {0}  •  Water {1}" },
            { "Rekor mesafe: {0} m", "Best distance: {0} m" },
            { "Henüz teslimat yok", "No deliveries yet" },
            { "TESLİMATA BAŞLA", "START DELIVERY" },
            { "Bölüm {0} tamamla", "Finish level {0}" },
            { "Damla Puanlarınla kamyonetini geliştir!", "Upgrade your truck with Drop Points!" },
            { "Kaynak Yolu", "Spring Road" },
            { "Köy Yolu", "Village Road" },
            { "Orman Patikası", "Forest Trail" },
            { "Kanyon Geçidi", "Canyon Pass" },
            { "Zirve Oteli", "Summit Hotel" },
            { "Mahalle Bakkalı", "Corner Shop" },
            { "Köy Fırını", "Village Bakery" },
            { "Orman Kampı", "Forest Camp" },
            { "Kanyon Şantiyesi", "Canyon Site" },
            { "Tüm Damla Jetonlarını topla", "Collect every Drop coin" },
            { "Suyun en az %85'ini teslim et", "Deliver at least 85% of the water" },
            { "Tüm reklam panolarını yak", "Light up every billboard" },
            { "80 saniyenin altında teslim et", "Deliver in under 80 seconds" },
            { "Suyun en az %70'ini zirveye ulaştır", "Bring at least 70% of the water to the summit" },
            { "SU", "WATER" },
            { "En az {0}", "Min. {0}" },
            { "km/sa", "km/h" },
            { "Bölüm {0} · {1}", "Level {0} · {1}" },
            { "BÖLÜM {0} · {1}", "LEVEL {0} · {1}" },
            { "   •   Rekorun: {0} m", "   •   Your record: {0} m" },
            { "Hedef: suyun en az %{0} teslim et   •   Yan görev: {1}",
                "Goal: deliver at least {0}% of the water   •   Side mission: {1}" },
            { "   •   Usta İniş ×{0}", "   •   Perfect Landing ×{0}" },
            { "YOLA ÇIK!", "GO!" },
            { "GAZ: Sağ ok / D / GAZ pedalı  •  FREN: Sol ok / A / FREN pedalı",
                "GAS: Right arrow / D / GAS pedal  •  BRAKE: Left arrow / A / BRAKE pedal" },
            { "Kasadaki su gerçek fizikle çalkalanır. Sert sürersen taşar!",
                "The water moves with real physics. Drive too hard and it spills!" },
            { "Reklam panosunun önünden tank en az %70 doluyken geç: pano yanar.",
                "Pass the billboard with the tank at least 70% full to light it up." },
            { "Yokuşta gazı ayarla: fazla gaz aracı arkaya devirir.",
                "Go easy on the gas uphill: too much flips the truck backward." },
            { "Teslimat noktasına çok az kaldı. Müşteri seni bekliyor!", "You are almost there. The customer is waiting!" },
            { "Taşlı köy yolu: yavaşla, sarsıntı suyu taşırır.", "Stony village road: slow down, bumps spill the water." },
            { "Rampa! Havada GAZ burnu kaldırır, FREN indirir.", "Ramp! In the air, GAS lifts the nose and BRAKE lowers it." },
            { "Orman rampaları: havada aracı eğime paralel tut.",
                "Forest ramps: keep the truck level with the slope in the air." },
            { "Dik kanyon inişi: frenle kontrollü in, su öne yığılır.",
                "Steep canyon descent: brake gently, the water shifts forward." },
            { "Buzlu yol! Ani gaz verme, tekerler kayar.", "Icy road! Avoid sudden gas, the wheels will slip." },
            { "Zirve rampası: son ve en dik tırmanış!", "Summit ramp: the last and steepest climb!" },
            { "Havadasın! GAZ burnu kaldırır, FREN indirir. Su dökmeden düz in: USTA İNİŞ bonusu!",
                "You are flying! GAS lifts the nose, BRAKE lowers it. Land flat without spilling for a PERFECT LANDING bonus!" },
            { "Rekor mesafeni geçtin!", "New distance record!" },
            { "Dikkat! Su azalıyor — yavaşla!", "Careful! Water is low, slow down!" },
            { "Yakıt azaldı! Bidonları kaçırma.", "Low fuel! Do not miss the cans." },
            { "+Yakıt", "+Fuel" },
            { "Reklam panosu yandı! +Marka", "Billboard lit! +Brand" },
            { "Tank %70'in altında, pano yanmadı...", "Tank below 70%, the billboard stayed dark..." },
            { "Usta İniş! +{0} puan", "Perfect Landing! +{0} points" },
            { "Kamyonet devrildi!", "The truck flipped over!" },
            { "Tankta yeterli su kalmadı!", "Not enough water left!" },
            { "Yakıt bitti!", "Out of fuel!" },
            { "Yoldan çıktın!", "You went off the road!" },
            { "Teslimat noktasına ulaştın!", "You reached the delivery point!" },
            { "MOLA", "PAUSED" },
            { "DEVAM ET", "RESUME" },
            { "YENİDEN BAŞLAT", "RESTART" },
            { "BÖLÜM SEÇİMİ", "LEVEL SELECT" },
            { "ANA MENÜ", "MAIN MENU" },
            { "Tanktaki su: {0}   •   Jeton: {1}   •   Yol: {2}", "Water: {0}   •   Coins: {1}   •   Route: {2}" },
            { "TESLİMAT TAMAMLANDI!", "DELIVERY COMPLETE!" },
            { "TESLİMAT BAŞARISIZ", "DELIVERY FAILED" },
            { "{0} siparişini teslim aldı  •  Süre {1}", "{0} received the order  •  Time {1}" },
            { "KURYE SIRALAMASI", "COURIER RANKING" },
            { "Teslim edilen su", "Water delivered" },
            { "Müşteri memnuniyeti", "Customer satisfaction" },
            { "Teslim edilen su\nZaman bonusu\nDamla Jetonu ({0}/{1})\nReklam panosu ({2}/{3})\nUsta iniş ({4})\nYan görev{5}",
                "Water delivered\nTime bonus\nDrop coins ({0}/{1})\nBillboards ({2}/{3})\nPerfect landings ({4})\nSide mission{5}" },
            { " (tamam)", " (done)" },
            { "TOPLAM", "TOTAL" },
            { "YENİ REKOR!", "NEW RECORD!" },
            { "En iyi: {0}", "Best: {0}" },
            { "+{0} Damla Puanı    +{1} Marka", "+{0} Drop Points    +{1} Brand" },
            { "Marka seviyesi yükseldi: {0}!", "Brand level up: {0}!" },
            { "SEN", "YOU" },
            { "Usta Ayşe", "Ace Ayse" },
            { "Turbo Tarık", "Turbo Tarik" },
            { "Dikkatli Derya", "Careful Derya" },
            { "Hızlı Hasan", "Speedy Hasan" },
            { "Yeni rozet: {0}", "New badge: {0}" },
            { "TEKRAR", "RETRY" },
            { "BÖLÜMLER", "LEVELS" },
            { "SONRAKİ", "NEXT LEVEL" },
            { "Kamyonet devrildi! Yokuşlarda gazı daha dikkatli kullan.",
                "The truck flipped over! Go easier on the gas on slopes." },
            { "Tankta %{0} az su kaldı. Müşteri siparişi iptal etti.",
                "Less than {0}% of the water was left. The customer canceled the order." },
            { "Yakıt bitti, yolda kaldın. Yakıt bidonlarını topla.", "You ran out of fuel. Collect the fuel cans." },
            { "Yeni mesafe rekoru: {0} m!", "New distance record: {0} m!" },
            { "Ulaştığın mesafe: {0} m (rekor {1} m)", "Distance: {0} m (record {1} m)" },
            { "Ulaştığın mesafe: {0} m", "Distance: {0} m" },
            { "\"Bu kadar su ile ne yapayım? Siparişi iptal ediyorum.\"",
                "\"What can I do with this little water? I'm canceling the order.\"" },
            { "\"Suyum nerede kaldı? Umarım kurye iyidir...\"", "\"Where is my water? I hope the courier is okay...\"" },
            { "\"Hâlâ bekliyorum... Su ne zaman gelecek?\"", "\"Still waiting... When will the water arrive?\"" },
            { "\"Harika! Su tertemiz ve eksiksiz geldi. Damla'dan şaşmam!\"",
                "\"Wonderful! Clean water and not a drop missing. Drop is my favorite!\"" },
            { "\"Teşekkürler! Biraz eksik ama idare eder.\"", "\"Thank you! A little short, but it will do.\"" },
            { "\"Geldi ama yarısı yolda kalmış galiba...\"", "\"It is here, but I think half of it stayed on the road...\"" },
            { "İlk Teslimat", "First Delivery" },
            { "İlk siparişini başarıyla teslim et.", "Complete your first delivery." },
            { "Damlası Damlasına", "Every Last Drop" },
            { "Bir bölümde suyun en az %95'ini teslim et.", "Deliver at least 95% of the water in a level." },
            { "Hızlı Kurye", "Fast Courier" },
            { "Bir bölümü hedef sürenin altında bitir.", "Finish a level under the target time." },
            { "Jeton Avcısı", "Coin Hunter" },
            { "Bir bölümdeki tüm Damla Jetonlarını topla.", "Collect every Drop coin in a level." },
            { "Marka Elçisi", "Brand Ambassador" },
            { "Bir bölümdeki tüm reklam panolarını yak.", "Light up every billboard in a level." },
            { "Tasarruflu Sürücü", "Fuel Saver" },
            { "Bölüm 3 veya sonrasını yakıtın %60'ı dolu bitir.", "Finish level 3 or later with 60% fuel left." },
            { "Zirve Fatihi", "Summit Conqueror" },
            { "Zirve Oteli'ne su ulaştır (Bölüm 5).", "Deliver water to the Summit Hotel (Level 5)." },
            { "Beş Yıldızlı Hizmet", "Five-Star Service" },
            { "Tüm bölümlerde 3 yıldız topla.", "Earn 3 stars in every level." },
        };
    }
}
