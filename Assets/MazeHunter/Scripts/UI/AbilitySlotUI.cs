using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MazeHunter
{
    /// <summary>
    /// One ability icon in the HUD: shows the hotkey, a lock with the price
    /// while locked, and a dark radial "clock" while the ability recharges.
    /// </summary>
    public class AbilitySlotUI : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] Image cooldownOverlay;   // Image type = Filled, Radial 360
        [SerializeField] GameObject lockedOverlay;
        [SerializeField] TMP_Text costText;
        [SerializeField] TMP_Text hotkeyText;
        [SerializeField] TMP_Text cooldownText;
        [SerializeField] Image activeFrame;

        public void Setup(AbilityDefinition ability, int index)
        {
            icon.sprite = ability.icon;
            hotkeyText.text = (index + 1).ToString();
            costText.text = ability.unlockCost.ToString();
        }

        public void Refresh(bool unlocked, float cooldownProgress, float cooldownSeconds, bool effectActive)
        {
            lockedOverlay.SetActive(!unlocked);
            icon.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            cooldownOverlay.fillAmount = unlocked ? cooldownProgress : 0f;
            cooldownText.text = unlocked && cooldownSeconds > 0.05f ? Mathf.CeilToInt(cooldownSeconds).ToString() : string.Empty;
            if (activeFrame != null) activeFrame.enabled = effectActive;
        }
    }
}
