using AstroCore.CameraInput;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// Joystick'in hemen üst çaprazındaki Kamera Bakış Açısı Değiştirme Butonu kontrolcüsü.
    /// Tek basışta 1. şahıs (FPS) bakışına geçer, tekrar basıldığında eski izometrik bakışa döner.
    /// </summary>
    public sealed class CameraViewToggleControl : MonoBehaviour
    {
        [SerializeField] private Button toggleButton;
        [SerializeField] private Image buttonImage;
        [SerializeField] private Sprite isometricModeSprite;
        [SerializeField] private Sprite firstPersonModeSprite;
        [SerializeField] private IsometricCameraRig cameraRig;

        private void Awake()
        {
            EnsureCameraRig();
            if (toggleButton == null) toggleButton = GetComponent<Button>();
            if (buttonImage == null) buttonImage = GetComponent<Image>();

            if (toggleButton != null)
            {
                toggleButton.onClick.AddListener(OnToggleClicked);
            }
        }

        private void OnEnable()
        {
            EnsureCameraRig();
            if (cameraRig != null)
            {
                cameraRig.OnViewModeChanged -= HandleViewModeChanged;
                cameraRig.OnViewModeChanged += HandleViewModeChanged;
                RefreshVisual(cameraRig.IsFirstPerson);
            }
        }

        private void OnDisable()
        {
            if (cameraRig != null)
            {
                cameraRig.OnViewModeChanged -= HandleViewModeChanged;
            }
        }

        private void Update()
        {
            if (UIManager.Instance != null
                && UIManager.Instance.CurrentScreen == UIScreenType.GameplayHUD
                && Keyboard.current != null
                && Keyboard.current.vKey.wasPressedThisFrame)
            {
                OnToggleClicked();
            }
        }

        public void WireReferences(Button btn, Image img, Sprite isoSprite, Sprite fpsSprite, IsometricCameraRig rig = null)
        {
            toggleButton = btn;
            buttonImage = img;
            isometricModeSprite = isoSprite;
            firstPersonModeSprite = fpsSprite;
            if (rig != null) cameraRig = rig;
            RefreshVisual(cameraRig != null && cameraRig.IsFirstPerson);
        }

        private void OnToggleClicked()
        {
            EnsureCameraRig();
            cameraRig?.ToggleViewMode();
        }

        private void HandleViewModeChanged(bool isFirstPerson)
        {
            RefreshVisual(isFirstPerson);
        }

        private void RefreshVisual(bool isFirstPerson)
        {
            if (buttonImage == null) return;
            Sprite target = isFirstPerson ? firstPersonModeSprite : isometricModeSprite;
            if (target != null)
            {
                buttonImage.sprite = target;
            }
        }

        private void EnsureCameraRig()
        {
            if (cameraRig == null)
            {
                cameraRig = FindAnyObjectByType<IsometricCameraRig>();
            }
        }
    }
}
