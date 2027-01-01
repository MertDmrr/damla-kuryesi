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

        // Kartın kilidini, yıldızlarını ve en iyi sonucunu yazar
        public void Refresh()
        {
            var d = SaveSystem.Data;
            int i = levelNumber - 1;
            bool unlocked = levelNumber <= d.unlockedLevel;
            if (numberText != null)
                numberText.text = Loc.F("BÖLÜM {0}", levelNumber);
            if (data != null)
            {
                if (nameText != null)
                    nameText.text = Loc.T(data.levelName);
                if (customerText != null)
                    customerText.text = Loc.F("Müşteri: {0}", Loc.T(data.customerName));
                if (missionText != null)
                    missionText.text = Loc.T(data.missionText);
                for (int k = 0; k < difficulty.Length; k++)
                    if (difficulty[k] != null)
                        difficulty[k].color = k < data.difficulty ? new Color(0.16f, 0.71f, 0.96f)
                            : new Color(0.75f, 0.82f, 0.88f);
            }
            for (int k = 0; k < stars.Length; k++)
                if (stars[k] != null)
                    stars[k].color = k < d.bestStars[i] ? new Color(1f, 0.78f, 0.15f) : new Color(0.78f, 0.84f, 0.9f);
            if (bestText != null)
                bestText.text = d.bestScore[i] > 0
                    ? Loc.F("En iyi: {0}  •  Su {1}", d.bestScore[i], Loc.Pct(Mathf.RoundToInt(d.bestWater[i] * 100f)))
                    : d.bestDistance[i] >= 15f ? Loc.F("Rekor mesafe: {0} m", Mathf.RoundToInt(d.bestDistance[i]))
                    : Loc.T("Henüz teslimat yok");
            if (missionCheck != null)
                missionCheck.color = d.missionDone[i] ? new Color(0.18f, 0.72f, 0.45f) : new Color(0.78f, 0.84f, 0.9f);
            if (lockOverlay != null)
                lockOverlay.SetActive(!unlocked);
            if (lockText != null)
                lockText.text = Loc.F("Bölüm {0} tamamla", Loc.English ? (levelNumber - 1).ToString()
                    : TurkishText.AccusativePlain(levelNumber - 1));
            if (button != null)
                button.interactable = unlocked;
        }
    }
}
