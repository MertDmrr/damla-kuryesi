namespace DamlaKuryesi
{
    public enum UpgradeType { Engine, Suspension, Tire, Lid }

    /// <summary>
    /// Garaj yükseltmeleri (Octalysis: Sahiplik & Gelişim). Her yükseltme 3 seviyelidir ve
    /// Damla Puanı ile satın alınır. Değerler fizik simülasyonuyla ayarlanmıştır.
    /// </summary>
    public static class UpgradeSystem
    {
        public const int MaxLevel = 3;

        public static readonly float[] EngineTorque = { 32f, 37f, 42f, 47f };
        public static readonly float[] SuspensionDamping = { 0.75f, 0.85f, 0.95f, 1.05f };
        public static readonly float[] SuspensionFrequency = { 4.5f, 4.3f, 4.1f, 3.9f };
        public static readonly float[] TireFriction = { 1.15f, 1.3f, 1.45f, 1.6f };
        public static readonly float[] LidCoverage = { 0f, 0.12f, 0.2f, 0.28f };

        static readonly int[][] Costs =
        {
            new[] { 100, 200, 350 },  // Motor
            new[] { 80, 180, 300 },   // Süspansiyon
            new[] { 60, 150, 260 },   // Lastik
            new[] { 120, 250, 400 },  // Tank kapağı
        };

        public static string Title(UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Engine: return "Motor Gücü";
                case UpgradeType.Suspension: return "Süspansiyon";
                case UpgradeType.Tire: return "Arazi Lastiği";
                default: return "Tank Kapağı";
            }
        }

        public static string Description(UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Engine: return "Dik yokuşlarda daha fazla tork.";
                case UpgradeType.Suspension: return "Sarsıntıyı sönümler, su daha az çalkalanır.";
                case UpgradeType.Tire: return "Daha iyi tutuş, buzda ve yokuşta kaymaz.";
                default: return "Tankın üstünü kapatır, sıçrayan su azalır.";
            }
        }

        public static int GetLevel(UpgradeType t)
        {
            var d = SaveSystem.Data;
            switch (t)
            {
                case UpgradeType.Engine: return d.engineLv;
                case UpgradeType.Suspension: return d.suspensionLv;
                case UpgradeType.Tire: return d.tireLv;
                default: return d.lidLv;
            }
        }

        static void SetLevel(UpgradeType t, int lv)
        {
            var d = SaveSystem.Data;
            switch (t)
            {
                case UpgradeType.Engine: d.engineLv = lv; break;
                case UpgradeType.Suspension: d.suspensionLv = lv; break;
                case UpgradeType.Tire: d.tireLv = lv; break;
                default: d.lidLv = lv; break;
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
                if (c >= 0 && SaveSystem.Data.damla >= c) return true;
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
                    case UpgradeType.Engine: return v.ToString("0") + " N·m";
                    case UpgradeType.Suspension: return "sönüm " + v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                    case UpgradeType.Tire: return "tutuş " + v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                    default: return "kapak %" + UnityEngine.Mathf.RoundToInt(v * 100f);
                }
            }
            float[] arr = t == UpgradeType.Engine ? EngineTorque : t == UpgradeType.Suspension ? SuspensionDamping :
                          t == UpgradeType.Tire ? TireFriction : LidCoverage;
            return max ? Fmt(arr[lv]) + " (en üst)" : Fmt(arr[lv]) + " → " + Fmt(arr[lv + 1]).Replace("sönüm ", "").Replace("tutuş ", "").Replace("kapak ", "");
        }

        public static bool TryBuy(UpgradeType t)
        {
            int cost = NextCost(t);
            if (cost < 0 || SaveSystem.Data.damla < cost) return false;
            SaveSystem.Data.damla -= cost;
            SetLevel(t, GetLevel(t) + 1);
            SaveSystem.Save();
            return true;
        }
    }
}
