using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>
    /// Garaj paneli: Damla Puanı ile kamyonet yükseltmeleri (motor, süspansiyon, lastik, tank kapağı).
    /// Ana menüde ve bölüm seçim ekranında aynı bileşen kullanılır.
    /// </summary>
    public class GaragePanelUI : MonoBehaviour
    {
        public UIPanel panel;
        public UpgradeRowUI[] upgrades;
        public Button closeButton;
        public Text damlaText;
        public Text summaryText;

        /// <summary>Satın alma yapıldığında ya da panel kapandığında çağrılır (sayaçları yenilemek için).</summary>
        public System.Action Changed;

        void Start()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
            if (upgrades != null)
                foreach (var u in upgrades)
                    if (u != null)
                        u.OnPurchased = OnPurchased;
            if (panel != null)
                panel.HideImmediate();
        }

        // Garajı açar
        public void Open()
        {
            Refresh();
            if (panel != null)
                panel.Show();
        }

        // Garajı kapatır ve haber verir
        public void Close()
        {
            if (panel != null)
                panel.Hide();
            Changed?.Invoke();
        }

        // Satın alma olunca satırları yeniler
        void OnPurchased()
        {
            Refresh();
            Changed?.Invoke();
        }

        // Parayı ve bütün satırları yeniden yazar
        public void Refresh()
        {
            if (upgrades != null)
                foreach (var u in upgrades)
                    if (u != null)
                        u.Refresh();
            if (damlaText != null)
                damlaText.text = SaveSystem.Data.damla.ToString();
            if (summaryText != null)
            {
                int total = 0;
                foreach (UpgradeType t in System.Enum.GetValues(typeof(UpgradeType)))
                    total += UpgradeSystem.GetLevel(t);
                int max = UpgradeSystem.MaxLevel * System.Enum.GetValues(typeof(UpgradeType)).Length;
                summaryText.text = Loc.F("Kamyonet seviyesi: {0} / {1}", total, max) + "\n" +
                    Loc.T(UpgradeSystem.AnyAffordable() ? "Yeni yükseltme alabilirsin!" : "Damla Puanı için teslimat yap");
            }
        }
    }
}
