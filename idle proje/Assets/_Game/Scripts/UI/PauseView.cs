using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// Oyun içi Duraklatma (Pause) menüsü kontrolcüsü.
    /// Resume, Settings, Galaxy Map ve Main Menu aksiyonlarını yönetir.
    /// </summary>
    public sealed class PauseView : MonoBehaviour
    {
        [Header("Duraklatma Menü Butonları")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button galaxyMapButton;
        [SerializeField] private Button mainMenuButton;

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (galaxyMapButton != null) galaxyMapButton.onClick.AddListener(OnGalaxyMapClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                OnResumeClicked();
            }
        }

        public void WireReferences(Button resumeBtn, Button settingsBtn, Button galaxyMapBtn, Button mainMenuBtn)
        {
            resumeButton = resumeBtn;
            settingsButton = settingsBtn;
            galaxyMapButton = galaxyMapBtn;
            mainMenuButton = mainMenuBtn;
        }

        private static void OnResumeClicked()
        {
            UIManager.Instance?.ResumeFromPause();
        }

        private static void OnSettingsClicked()
        {
            UIManager.Instance?.OpenSettingsFromPause();
        }

        private static void OnGalaxyMapClicked()
        {
            UIManager.Instance?.ShowScreen(UIScreenType.GalaxyMap);
        }

        private static void OnMainMenuClicked()
        {
            UIManager.Instance?.ShowScreen(UIScreenType.MainMenu);
        }
    }
}
