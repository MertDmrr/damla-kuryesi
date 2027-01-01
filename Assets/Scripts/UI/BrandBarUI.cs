using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Marka Bilinirliği çubuğu ve Damla Puanı göstergesi (menü ve bölüm seçiminde).</summary>
    public class BrandBarUI : MonoBehaviour
    {
        public Text titleText;
        public Image fill;
        public Text valueText;
        public Text damlaText;

        void OnEnable()
        {
            Refresh();
        }

        // Marka seviyesini, çubuğu ve puanı yeniden yazar
        public void Refresh()
        {
            var d = SaveSystem.Data;
            if (titleText != null)
                titleText.text = Loc.F("Marka: {0}", Loc.T(BrandSystem.Title(d.brandPoints)));
            if (fill != null)
                fill.fillAmount = BrandSystem.Progress(d.brandPoints);
            if (valueText != null)
            {
                int lv = BrandSystem.Level(d.brandPoints);
                valueText.text = lv >= BrandSystem.Thresholds.Length - 1
                    ? Loc.F("{0} (EN ÜST)", d.brandPoints)
                    : d.brandPoints + " / " + BrandSystem.NextThreshold(d.brandPoints);
            }
            if (damlaText != null)
                damlaText.text = d.damla.ToString();
        }
    }
}
