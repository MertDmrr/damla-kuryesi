using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Rozet koleksiyonu ekranı (kazanılan / kilitli rozetler).</summary>
    public class BadgeGridUI : MonoBehaviour
    {
        public Image[] icons;
        public Text[] titles;
        public Text[] descriptions;
        public Sprite[] badgeSprites;
        public Sprite lockedSprite;
        public Text summaryText;

        // Kazanılan rozetleri renkli, diğerlerini kilitli gösterir
        public void Refresh()
        {
            int have = 0;
            for (int i = 0; i < Badges.All.Length; i++)
            {
                bool owned = SaveSystem.HasBadge(Badges.All[i].id);
                if (owned)
                    have++;
                if (icons != null && i < icons.Length && icons[i] != null)
                {
                    icons[i].sprite = owned && badgeSprites != null && i < badgeSprites.Length ? badgeSprites[i] : lockedSprite;
                    icons[i].color = owned ? Color.white : new Color(1f, 1f, 1f, 0.75f);
                }
                if (titles != null && i < titles.Length && titles[i] != null)
                {
                    titles[i].text = Loc.T(Badges.All[i].title);
                    titles[i].color = owned ? new Color(0.04f, 0.16f, 0.29f) : new Color(0.45f, 0.5f, 0.55f);
                }
                if (descriptions != null && i < descriptions.Length && descriptions[i] != null)
                    descriptions[i].text = Loc.T(Badges.All[i].description);
            }
            if (summaryText != null)
                summaryText.text = Loc.F("{0} / {1} rozet kazanıldı", have, Badges.All.Length);
        }
    }
}
