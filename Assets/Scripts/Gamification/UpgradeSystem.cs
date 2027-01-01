namespace DamlaKuryesi
{
    // Motor, süspansiyon, lastik ve tank kapağı
    public enum UpgradeType { Engine, Suspension, Tire, Lid }

    /// <summary>
    /// Garaj yükseltmeleri (Octalysis: Sahiplik & Gelişim). Her yükseltme 3 seviyelidir ve
    /// Damla Puanı ile satın alınır. Değerler fizik simülasyonuyla ayarlanmıştır.
    /// </summary>
    public static class UpgradeSystem
    {
        public const int MaxLevel = 3;

        // SEVİYELERİN ETKİSİ
        // İlk sayı geliştirme yokken, diğerleri 1, 2 ve 3. seviyede
        public static readonly float[] EngineTorque = { 32f, 37f, 42f, 47f };
        public static readonly float[] SuspensionDamping = { 0.75f, 0.85f, 0.95f, 1.05f };
        public static readonly float[] SuspensionFrequency = { 4.5f, 4.3f, 4.1f, 3.9f };
        public static readonly float[] TireFriction = { 1.15f, 1.3f, 1.45f, 1.6f };
        public static readonly float[] LidCoverage = { 0f, 0.12f, 0.2f, 0.28f };

        static readonly int[][] Costs = // Her seviyenin fiyatı
        {
            new[] { 100, 200, 350 }, // Motor
            new[] { 80, 180, 300 }, // Süspansiyon
            new[] { 60, 150, 260 }, // Lastik
            new[] { 120, 250, 400 }, // Tank kapağı
        };

        // Geliştirmenin adı
        public static string Title(UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Engine:
                    return Loc.T("Motor Gücü");
                case UpgradeType.Suspension:
                    return Loc.T("Süspansiyon");
                case UpgradeType.Tire:
                    return Loc.T("Arazi Lastiği");
                default:
                    return Loc.T("Tank Kapağı");
            }
        }

        // Geliştirmenin ne işe yaradığı
        public static string Description(UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Engine:
                    return Loc.T("Dik yokuşlarda daha fazla tork.");
                case UpgradeType.Suspension:
                    return Loc.T("Sarsıntıyı sönümler, su daha az çalkalanır.");
                case UpgradeType.Tire:
                    return Loc.T("Daha iyi tutuş, buzda ve yokuşta kaymaz.");
                default:
                    return Loc.T("Tankın üstünü kapatır, sıçrayan su azalır.");
            }
        }

        // Geliştirmenin şu anki seviyesi
        public static int GetLevel(UpgradeType t)
        {
            var d = SaveSystem.Data;
            switch (t)
            {
                case UpgradeType.Engine:
                    return d.engineLv;
                case UpgradeType.Suspension:
                    return d.suspensionLv;
                case UpgradeType.Tire:
                    return d.tireLv;
                default:
                    return d.lidLv;
            }
        }

        // Yeni seviyeyi kayda yazar
        static void SetLevel(UpgradeType t, int lv)
        {
            var d = SaveSystem.Data;
            switch (t)
            {
                case UpgradeType.Engine:
                    d.engineLv = lv;
                    break;
                case UpgradeType.Suspension:
                    d.suspensionLv = lv;
                    break;
                case UpgradeType.Tire:
                    d.tireLv = lv;
                    break;
                default:
                    d.lidLv = lv;
                    break;
            }
        }

        /// <summary>Bir sonraki seviyenin fiyatı; en üst seviyedeyse -1.</summary>
        public static int NextCost(UpgradeType t)
        {
            int lv = GetLevel(t);
            return lv >= MaxLevel ? -1 : Costs[(int)t][lv];
        }

        /// <summary>Şu an satın alınabilecek (parası yeten) en az bir yükseltme var mı?</summary>
        public static bool AnyAffordable()
        {
            foreach (UpgradeType t in System.Enum.GetValues(typeof(UpgradeType)))
            {
                int c = NextCost(t);
                if (c >= 0 && SaveSystem.Data.damla >= c)
                    return true;
            }
            return false;
        }

        /// <summary>Fiziksel etkinin şimdiki ve bir sonraki değeri. Örn. "32 → 37 N·m".</summary>
        public static string StatLine(UpgradeType t)
        {
            int lv = GetLevel(t);
            bool max = lv >= MaxLevel;
            string Fmt(float v)
            {
                switch (t)
                {
                    case UpgradeType.Engine:
                        return v.ToString("0") + " N·m";
                    case UpgradeType.Suspension:
                        return Loc.T("sönüm ") + v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                    case UpgradeType.Tire:
                        return Loc.T("tutuş ") + v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                    default:
                        return Loc.T("kapak ") + Loc.Pct(UnityEngine.Mathf.RoundToInt(v * 100f));
                }
            }
            float[] arr = t == UpgradeType.Engine ? EngineTorque : t == UpgradeType.Suspension ? SuspensionDamping :
                t == UpgradeType.Tire ? TireFriction : LidCoverage;
            return max ? Fmt(arr[lv]) + Loc.T(" (en üst)")
                : Fmt(arr[lv]) + " → " + Fmt(arr[lv + 1]).Replace(Loc.T("sönüm "), "").Replace(Loc.T("tutuş "),
                "").Replace(Loc.T("kapak "), "");
        }

        // Para yeterse satın alır ve true döner
        public static bool TryBuy(UpgradeType t)
        {
            int cost = NextCost(t);
            if (cost < 0 || SaveSystem.Data.damla < cost)
                return false;
            SaveSystem.Data.damla -= cost;
            SetLevel(t, GetLevel(t) + 1);
            SaveSystem.Save();
            return true;
        }
    }
}
