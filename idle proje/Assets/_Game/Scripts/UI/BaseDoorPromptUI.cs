using AstroCore.Buildings;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// Karakter Ana Üs kapısına yaklaştığında ">> ÜSSE GİR [E]" butonunu,
    /// üssün içindeyken "<< ÜSTEN DIŞARI ÇIK [E]" butonunu gösteren kapı etkileşim arayüzü.
    /// </summary>
    public sealed class BaseDoorPromptUI : MonoBehaviour
    {
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private Button actionButton;
        [SerializeField] private Image actionBgImage;
        [SerializeField] private TMP_Text actionLabel;
        [SerializeField] private Sprite enterButtonSprite;
        [SerializeField] private Sprite exitButtonSprite;

        private void Awake()
        {
            if (actionButton == null && promptRoot != null)
            {
                actionButton = promptRoot.GetComponent<Button>();
            }
            if (actionButton != null)
            {
                actionButton.onClick.AddListener(OnDoorActionClicked);
            }
            if (promptRoot != null)
            {
                promptRoot.SetActive(false);
            }
        }

        public void WireReferences(
            GameObject root,
            Button btn,
            Image bgImg,
            TMP_Text label,
            Sprite enterSprite,
            Sprite exitSprite)
        {
            promptRoot = root;
            actionButton = btn;
            actionBgImage = bgImg;
            actionLabel = label;
            enterButtonSprite = enterSprite;
            exitButtonSprite = exitSprite;
        }

        private void Update()
        {
            var baseCtrl = ColonyBaseController.Instance;
            bool hudActive = UIManager.Instance == null || UIManager.Instance.CurrentScreen == UIScreenType.GameplayHUD;

            if (!hudActive || baseCtrl == null)
            {
                SetVisible(false);
                return;
            }

            bool inside = baseCtrl.IsHeroInsideBase;
            bool nearOutsideDoor = !inside && baseCtrl.IsHeroNearOutsideDoor;
            bool shouldShow = inside || nearOutsideDoor;

            SetVisible(shouldShow);
            if (!shouldShow) return;

            if (actionLabel != null)
            {
                actionLabel.text = inside
                    ? "<< ÜSTEN DIŞARI ÇIK  [E]"
                    : ">> ÜSSE GİR  [E]";
            }

            if (actionBgImage != null)
            {
                Sprite targetSp = inside ? exitButtonSprite : enterButtonSprite;
                if (targetSp != null) actionBgImage.sprite = targetSp;
            }

            if (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                OnDoorActionClicked();
            }
        }

        private static void OnDoorActionClicked()
        {
            var baseCtrl = ColonyBaseController.Instance;
            if (baseCtrl == null) return;

            if (baseCtrl.IsHeroInsideBase)
            {
                baseCtrl.ExitBaseThroughDoor();
            }
            else
            {
                baseCtrl.EnterBaseThroughDoor();
            }
        }

        private void SetVisible(bool show)
        {
            if (promptRoot != null && promptRoot.activeSelf != show)
            {
                promptRoot.SetActive(show);
            }
        }
    }
}
