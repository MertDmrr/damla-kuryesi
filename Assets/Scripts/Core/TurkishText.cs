namespace DamlaKuryesi
{
    /// <summary>
    /// Sayılara doğru Türkçe ek getirir (ünlü uyumu ve ünsüz benzeşmesi):
    /// %40'tan / %45'ten / %50'den,  %40'ını / %45'ini / %50'sini.
    /// </summary>
    public static class TurkishText
    {
        static readonly string[] AblativeDigit = { "dan", "den", "den", "ten", "ten", "ten", "dan", "den", "den", "dan" };
        static readonly string[] AccusativeDigit = { "ını", "ini", "sini", "ünü", "ünü", "ini", "sını", "sini", "ini", "unu" };
        // 10 on, 20 yirmi, 30 otuz, 40 kırk, 50 elli, 60 altmış, 70 yetmiş, 80 seksen, 90 doksan
        static readonly string[] AblativeTens = { "", "dan", "den", "dan", "tan", "den", "tan", "ten", "den", "dan" };
        static readonly string[] AccusativeTens = { "", "unu", "sini", "unu", "ını", "sini", "ını", "ini", "ini", "ını" };

        /// <summary>"-den/-dan/-ten/-tan" (ayrılma hâli). Örn. 50 → "50'den".</summary>
        public static string Ablative(int n) => n + "'" + Pick(n, AblativeDigit, AblativeTens, "den");

        /// <summary>"-ini/-ını/-sini/-ünü..." (iyelik + belirtme). Örn. 40 → "40'ını".</summary>
        public static string Accusative(int n) => n + "'" + Pick(n, AccusativeDigit, AccusativeTens, "ünü");

        static readonly string[] PlainDigit = { "ı", "i", "yi", "ü", "ü", "i", "yı", "yi", "i", "u" };

        /// <summary>Yalın belirtme hâli (tek basamak). Örn. 1 → "1'i", 2 → "2'yi", 3 → "3'ü".</summary>
        public static string AccusativePlain(int n) => n + "'" + PlainDigit[((n % 10) + 10) % 10];

        // Son basamağa, o sıfırsa onlar basamağına bakarak eki seçer
        static string Pick(int n, string[] digit, string[] tens, string hundred)
        {
            n = n < 0 ? -n : n;
            if (n == 0)
                return digit[0];
            if (n % 10 != 0)
                return digit[n % 10];
            if (n % 100 != 0)
                return tens[(n / 10) % 10];
            return n % 1000 == 0 ? (digit == AblativeDigit ? "den" : "ini") : hundred; // yüz / bin
        }
    }
}
