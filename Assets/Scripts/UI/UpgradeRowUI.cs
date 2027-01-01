using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Garajdaki tek bir yükseltme satırı.</summary>
    public class UpgradeRowUI : MonoBehaviour
    {
        public UpgradeType type;
        public Text titleText;
        public Text descText;
        public Image[] pips = new Image[3]; // Seviye noktaları
        public Button buyButton;
        public Text costText;
        public Text statText;

        public System.Action OnPurchased;

        void Start()
        {
            if (buyButton != null)
                buyButton.onClick.AddListener(Buy);
        }

        // Para yeterse satın alır
        void Buy()
        {
            if (UpgradeSystem.TryBuy(type))
            {
                var am = AudioManager.Instance;
                if (am != null)
                    am.PlayUI(am.badge, 0.8f);
                StartCoroutine(UITween.Pop(transform, 1.06f, 1f, 0.2f));
                OnPurchased?.Invoke();
            }
        }

        // Seviyeyi, fiyatı ve etkiyi yeniden yazar
        public void Refresh()
        {
            int lv = UpgradeSystem.GetLevel(type);
            int cost = UpgradeSystem.NextCost(type);
            if (titleText != null)
                titleText.text = UpgradeSystem.Title(type);
            if (descText != null)
                descText.text = UpgradeSystem.Description(type);
            if (statText != null)
                statText.text = UpgradeSystem.StatLine(type);
            for (int i = 0; i < pips.Length; i++)
                if (pips[i] != null)
                    pips[i].color = i < lv ? new Color(1f, 0.62f, 0.11f) : new Color(0.8f, 0.86f, 0.9f);
            if (costText != null)
                costText.text = cost < 0 ? Loc.T("TAM") : cost.ToString();
            if (buyButton != null)
                buyButton.interactable = cost >= 0 && SaveSystem.Data.damla >= cost;
        }
    }
}
