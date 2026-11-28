using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MazeHunter
{
    /// <summary>
    /// The ability shop (key B). Lists the four abilities with their price
    /// and an Unlock button. The game is paused while the shop is open.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        [System.Serializable]
        public class Row
        {
            public Image icon;
            public TMP_Text nameText;
            public TMP_Text descriptionText;
            public Button unlockButton;
            public TMP_Text buttonText;
        }

        [SerializeField] AbilitySystem abilitySystem;
        [SerializeField] Row[] rows;
        [SerializeField] TMP_Text coinsText;

        void Awake()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;   // local copy for the lambda
                rows[i].unlockButton.onClick.AddListener(() => Unlock(index));
            }
        }

        void OnEnable() { Refresh(); }

        void Unlock(int index)
        {
            abilitySystem.TryUnlock(index);
            Refresh();
        }

        void Refresh()
        {
            coinsText.text = $"Coins: {GameData.Coins}";
            for (int i = 0; i < rows.Length; i++)
            {
                AbilityDefinition a = abilitySystem.Abilities[i];
                bool unlocked = abilitySystem.IsUnlocked(i);
                rows[i].icon.sprite = a.icon;
                rows[i].nameText.text = $"[{i + 1}] {a.displayName}";
                rows[i].descriptionText.text = a.description;
                rows[i].unlockButton.interactable = !unlocked && GameData.Coins >= a.unlockCost;
                rows[i].buttonText.text = unlocked ? "Unlocked" : $"Unlock ({a.unlockCost})";
            }
        }
    }
}
