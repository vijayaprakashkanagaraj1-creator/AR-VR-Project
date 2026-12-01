using System;
using UnityEngine;
using UnityEngine.UI;

namespace VirtualDressingRoom
{
    /// <summary>
    /// Controls outfit switching on the 3D male avatar, ensuring only one outfit is active at a time.
    /// </summary>
    public class VirtualDressingRoomManager : MonoBehaviour
    {
        public enum OutfitType
        {
            Innerwear = 0,
            Outfit1 = 1,
            Outfit2 = 2,
            Outfit3 = 3,
            OutfitXL = 4
        }

        [Header("Outfit Groups (Child objects bound to the avatar skeleton)")]
        [SerializeField] private GameObject innerwearGroup;
        [SerializeField] private GameObject outfit1Group;
        [SerializeField] private GameObject outfit2Group;
        [SerializeField] private GameObject outfit3Group;
        [SerializeField] private GameObject outfitXLGroup;

        [Header("UI Buttons")]
        [SerializeField] private Button outfit1Button;
        [SerializeField] private Button outfit2Button;
        [SerializeField] private Button outfit3Button;
        [SerializeField] private Button xlSizeButton;
        [SerializeField] private Button resetButton;

        [Header("UI Feedback (Optional)")]
        [SerializeField] private Text activeOutfitLabel;

        [Header("Button Colors")]
        [SerializeField] private Color normalButtonColor = new Color(0.18f, 0.22f, 0.28f, 1f);
        [SerializeField] private Color selectedButtonColor = new Color(0.16f, 0.52f, 0.78f, 1f);
        [SerializeField] private Color resetButtonColor = new Color(0.55f, 0.24f, 0.24f, 1f);

        private OutfitType _currentOutfit = OutfitType.Innerwear;

        public OutfitType CurrentOutfit => _currentOutfit;

        private void Awake()
        {
            BindButtons();
        }

        private void Start()
        {
            ResetOutfit();
        }

        private void OnDestroy()
        {
            UnbindButtons();
        }

        /// <summary>
        /// Assigns outfit group references (used by scene setup or dynamic initialization).
        /// </summary>
        public void ConfigureOutfits(
            GameObject innerwear,
            GameObject outfit1,
            GameObject outfit2,
            GameObject outfit3,
            GameObject outfitXL)
        {
            innerwearGroup = innerwear;
            outfit1Group = outfit1;
            outfit2Group = outfit2;
            outfit3Group = outfit3;
            outfitXLGroup = outfitXL;
        }

        /// <summary>
        /// Assigns UI button and label references.
        /// </summary>
        public void ConfigureUI(
            Button btnOutfit1,
            Button btnOutfit2,
            Button btnOutfit3,
            Button btnXLSize,
            Button btnReset,
            Text statusLabel)
        {
            UnbindButtons();
            outfit1Button = btnOutfit1;
            outfit2Button = btnOutfit2;
            outfit3Button = btnOutfit3;
            xlSizeButton = btnXLSize;
            resetButton = btnReset;
            activeOutfitLabel = statusLabel;
            BindButtons();
        }

        public void SelectOutfit1() => SetActiveOutfit(OutfitType.Outfit1);
        public void SelectOutfit2() => SetActiveOutfit(OutfitType.Outfit2);
        public void SelectOutfit3() => SetActiveOutfit(OutfitType.Outfit3);
        public void SelectOutfitXL() => SetActiveOutfit(OutfitType.OutfitXL);
        public void ResetOutfit() => SetActiveOutfit(OutfitType.Innerwear);

        /// <summary>
        /// Activates exactly one outfit group and disables all others.
        /// </summary>
        public void SetActiveOutfit(OutfitType outfit)
        {
            _currentOutfit = outfit;

            SetGroupActive(innerwearGroup, outfit == OutfitType.Innerwear);
            SetGroupActive(outfit1Group, outfit == OutfitType.Outfit1);
            SetGroupActive(outfit2Group, outfit == OutfitType.Outfit2);
            SetGroupActive(outfit3Group, outfit == OutfitType.Outfit3);
            SetGroupActive(outfitXLGroup, outfit == OutfitType.OutfitXL);

            UpdateUIState(outfit);
        }

        /// <summary>
        /// Returns how many of the configured outfit groups are currently active in the hierarchy.
        /// </summary>
        public int GetActiveOutfitGroupCount()
        {
            int count = 0;
            if (innerwearGroup != null && innerwearGroup.activeSelf) count++;
            if (outfit1Group != null && outfit1Group.activeSelf) count++;
            if (outfit2Group != null && outfit2Group.activeSelf) count++;
            if (outfit3Group != null && outfit3Group.activeSelf) count++;
            if (outfitXLGroup != null && outfitXLGroup.activeSelf) count++;
            return count;
        }

        public GameObject GetOutfitGroup(OutfitType outfit)
        {
            return outfit switch
            {
                OutfitType.Innerwear => innerwearGroup,
                OutfitType.Outfit1 => outfit1Group,
                OutfitType.Outfit2 => outfit2Group,
                OutfitType.Outfit3 => outfit3Group,
                OutfitType.OutfitXL => outfitXLGroup,
                _ => null
            };
        }

        private void BindButtons()
        {
            BindSingleButton(outfit1Button, SelectOutfit1);
            BindSingleButton(outfit2Button, SelectOutfit2);
            BindSingleButton(outfit3Button, SelectOutfit3);
            BindSingleButton(xlSizeButton, SelectOutfitXL);
            BindSingleButton(resetButton, ResetOutfit);
        }

        private static void BindSingleButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;
            button.onClick.RemoveListener(action);
            if (button.onClick.GetPersistentEventCount() == 0)
            {
                button.onClick.AddListener(action);
            }
        }

        private void UnbindButtons()
        {
            if (outfit1Button != null) outfit1Button.onClick.RemoveListener(SelectOutfit1);
            if (outfit2Button != null) outfit2Button.onClick.RemoveListener(SelectOutfit2);
            if (outfit3Button != null) outfit3Button.onClick.RemoveListener(SelectOutfit3);
            if (xlSizeButton != null) xlSizeButton.onClick.RemoveListener(SelectOutfitXL);
            if (resetButton != null) resetButton.onClick.RemoveListener(ResetOutfit);
        }

        private static void SetGroupActive(GameObject group, bool active)
        {
            if (group != null && group.activeSelf != active)
            {
                group.SetActive(active);
            }
        }

        private void UpdateUIState(OutfitType outfit)
        {
            SetButtonTint(outfit1Button, outfit == OutfitType.Outfit1 ? selectedButtonColor : normalButtonColor);
            SetButtonTint(outfit2Button, outfit == OutfitType.Outfit2 ? selectedButtonColor : normalButtonColor);
            SetButtonTint(outfit3Button, outfit == OutfitType.Outfit3 ? selectedButtonColor : normalButtonColor);
            SetButtonTint(xlSizeButton, outfit == OutfitType.OutfitXL ? selectedButtonColor : normalButtonColor);
            SetButtonTint(resetButton, resetButtonColor);

            if (activeOutfitLabel != null)
            {
                activeOutfitLabel.text = outfit switch
                {
                    OutfitType.Innerwear => "Current: Innerwear (Vest & Shorts)",
                    OutfitType.Outfit1 => "Current: Outfit 1 (T-Shirt & Jeans)",
                    OutfitType.Outfit2 => "Current: Outfit 2 (Formal Shirt & Trousers)",
                    OutfitType.Outfit3 => "Current: Outfit 3 (Kurta & Trousers)",
                    OutfitType.OutfitXL => "Current: XL Size (Loose Fit)",
                    _ => "Current: Innerwear"
                };
            }
        }

        private static void SetButtonTint(Button button, Color color)
        {
            if (button != null && button.targetGraphic != null)
            {
                button.targetGraphic.color = color;
            }
        }
    }
}
