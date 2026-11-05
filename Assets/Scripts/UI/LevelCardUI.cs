using UnityEngine;
using UnityEngine.UI;

namespace DamlaKuryesi
{
    /// <summary>Bölüm seçim ekranındaki tek bir bölüm kartı.</summary>
    public class LevelCardUI : MonoBehaviour
    {
        public int levelNumber = 1;
        public LevelData data;
        public Button button;
        public Text numberText;
        public Text nameText;
        public Text customerText;
        public Text bestText;
        public Text missionText;
        public Image missionCheck;
        public Image[] stars = new Image[3];
        public Image[] difficulty = new Image[5];
        public GameObject lockOverlay;
        public Text lockText;

        public void Refresh()
        {
            var d = SaveSystem.Data;
            int i = levelNumber - 1;
            bool unlocked = levelNumber <= d.unlockedLevel;
            if (numberText != null) numberText.text = "BÖLÜM " + levelNumber;
            if (data != null)
            {
                if (nameText != null) nameText.text = data.levelName;
                if (customerText != null) customerText.text = "Müşteri: " + data.customerName;
                if (missionText != null) missionText.text = data.missionText;
                for (int k = 0; k < difficulty.Length; k++)
                    if (difficulty[k] != null) difficulty[k].color = k < data.difficulty ? new Color(0.16f, 0.71f, 0.96f) : new Color(0.75f, 0.82f, 0.88f);
            }
            for (int k = 0; k < stars.Length; k++)
                if (stars[k] != null) stars[k].color = k < d.bestStars[i] ? new Color(1f, 0.78f, 0.15f) : new Color(0.78f, 0.84f, 0.9f);
            if (bestText != null)
                bestText.text = d.bestScore[i] > 0 ? "En iyi: " + d.bestScore[i] + "  •  Su %" + Mathf.RoundToInt(d.bestWater[i] * 100f)
                              : d.bestDistance[i] >= 15f ? "Rekor mesafe: " + Mathf.RoundToInt(d.bestDistance[i]) + " m"
                              : "Henüz teslimat yok";
            if (missionCheck != null) missionCheck.color = d.missionDone[i] ? new Color(0.18f, 0.72f, 0.45f) : new Color(0.78f, 0.84f, 0.9f);
            if (lockOverlay != null) lockOverlay.SetActive(!unlocked);
            if (lockText != null) lockText.text = "Bölüm " + TurkishText.AccusativePlain(levelNumber - 1) + " tamamla";
            if (button != null) button.interactable = unlocked;
        }
    }
}
