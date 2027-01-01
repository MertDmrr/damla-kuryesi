namespace DamlaKuryesi
{
    /// <summary>Ana menüdeki "Oyun Tasarımı" panelinin metni.</summary>
    public static class DesignSummary
    {
        // Türkçe metin
        public const string Turkish =
            "<size=40><b>Damla Kuryesi</b></size>\n" +
            "<i>Su taşıyan bir kamyonetle engebeli yolları aştığın, 2B fizik tabanlı teslimat oyunu.</i>\n\n" +
            "<b>Tür:</b> 2B fizik tabanlı sürüş ve teslimat\n" +
            "<b>Platform:</b> WebGL (tarayıcı) ve Windows   <b>Motor:</b> Unity 6\n" +
            "<b>Hedef kitle:</b> Kısa oturumlu fizik oyunlarını seven 12 yaş üstü oyuncular\n\n" +
            "<size=34><b>Hikâye</b></size>\n" +
            "Damla, dağlardaki kaynaklarının suyunu yeni bir bölgeye ulaştırıyor ama burada Damla'yı henüz kimse tanımıyor. Oyuncu, bölgedeki ilk Damla Kuryesi olarak siparişleri mahalle bakkalından Zirve Oteli'ne kadar ulaştırır; her teslimat markayı büyütür.\n\n" +
            "<size=34><b>Temel Mekanik</b></size>\n" +
            "• Tekerlekler gövdeye Wheel\u200AJoint2D ile bağlıdır: süspansiyon ve dört çeker motor.\n" +
            "• Havadayken gaz ve fren aracı döndürür.\n" +
            "• Kasadaki su 60 küçük fizik parçacığıdır. Yokuşta geriye, frende öne yığılır ve aracın ağırlık merkezini gerçekten değiştirir. Sert sarsıntıda tanktan taşar.\n" +
            "• Suyun yüzeyi, bu parçacıklardan her karede yeniden hesaplanır (metaball ve marching squares).\n" +
            "• Usta İniş: havada kalıp tek damla dökmeden düz inen oyuncu bonus kazanır.\n\n" +
            "<size=34><b>Bölümler ve Zorluk</b></size>\n" +
            "1. Kaynak Yolu (220 m): öğretici, yumuşak çayır\n" +
            "2. Köy Yolu (300 m): taşlı yol ve ilk rampa\n" +
            "3. Orman Patikası (360 m): iki rampa, sık engebe\n" +
            "4. Kanyon Geçidi (420 m): derin vadi, sert tırmanış\n" +
            "5. Zirve Oteli (480 m): buzlu bölümler ve son rampa\n" +
            "Her bölümde engebe, eğim, uzunluk ve gereken su oranı artar.\n\n" +
            "<size=34><b>Oyuncuyu Oyunda Tutan Sistemler</b></size>\n" +
            "• Hedef: 1-3 yıldız, 8 rozet, puan ve mesafe rekorları\n" +
            "• Gelişim: motor, süspansiyon, lastik ve tank kapağı yükseltmeleri\n" +
            "• Geri bildirim: anlık su göstergesi, taşma efektleri, müşteri yorumları\n" +
            "• Risk ve ödül: reklam panoları yalnızca tank en az %70 doluyken yanar\n" +
            "• Merak: her bölümde yeni arazi, yeni müşteri ve yan görev\n\n" +
            "<b>Tasarım, yönlendirme ve test:</b> Mert Demir\n" +
            "Kod, görsel ve sesler yapay zekâ desteğiyle üretildi.";

        // İngilizce metin
        public const string English =
            "<size=40><b>Drop Courier</b></size>\n" +
            "<i>A 2D physics-based delivery game where you carry water over rough roads in a small truck.</i>\n\n" +
            "<b>Genre:</b> 2D physics driving and delivery\n" +
            "<b>Platform:</b> WebGL (browser) and Windows   <b>Engine:</b> Unity 6\n" +
            "<b>Audience:</b> Players aged 12+ who enjoy short physics games\n\n" +
            "<size=34><b>Story</b></size>\n" +
            "Drop wants to bring its mountain spring water to a new region, but nobody here knows the brand yet. As the first Drop courier, you deliver orders to everyone from the corner shop to the Summit Hotel, and every delivery grows the brand.\n\n" +
            "<size=34><b>Core Mechanic</b></size>\n" +
            "• The wheels are attached with Wheel\u200AJoint2D: suspension plus a four-wheel-drive motor.\n" +
            "• In the air, gas and brake rotate the truck.\n" +
            "• The water is made of 60 small physics particles. It shifts back on climbs and forward when braking, and it really moves the truck's center of mass. Hard bumps spill it.\n" +
            "• The water surface is rebuilt from those particles every frame (metaballs and marching squares).\n" +
            "• Perfect Landing: land flat without losing a drop to earn a bonus.\n\n" +
            "<size=34><b>Levels and Difficulty</b></size>\n" +
            "1. Spring Road (220 m): tutorial, gentle meadow\n" +
            "2. Village Road (300 m): stony road and the first ramp\n" +
            "3. Forest Trail (360 m): two ramps, frequent bumps\n" +
            "4. Canyon Pass (420 m): deep valley, steep climb\n" +
            "5. Summit Hotel (480 m): icy sections and a final ramp\n" +
            "Bumps, slopes, distance and the required water level grow with every level.\n\n" +
            "<size=34><b>Systems That Keep Players Going</b></size>\n" +
            "• Goals: 1-3 stars, 8 badges, score and distance records\n" +
            "• Growth: engine, suspension, tire and tank lid upgrades\n" +
            "• Feedback: live water gauge, spill effects, customer comments\n" +
            "• Risk and reward: billboards only light up while the tank is at least 70% full\n" +
            "• Curiosity: new terrain, a new customer and a side mission in every level\n\n" +
            "<b>Design, direction and testing:</b> Mert Demir\n" +
            "Code, art and sound were made with AI assistance.";
    }
}
