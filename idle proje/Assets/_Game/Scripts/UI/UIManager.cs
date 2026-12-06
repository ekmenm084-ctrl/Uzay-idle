using UnityEngine;

namespace AstroCore.UI
{
    public enum UIScreenType
    {
        MainMenu = 0,
        GameplayHUD = 1,
        GalaxyMap = 2,
        Shop = 3,
        DailyReward = 4,
        Settings = 5,
        Hangar = 6,
        CharacterSelect = 7,
        Pause = 8
    }

    /// <summary>
    /// Oyun içi ekranlar ve alt paneller arasındaki geçişi yöneten merkezi UI yönlendirici.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Ekran Panelleri")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject gameplayHudPanel;
        [SerializeField] private GameObject galaxyMapPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject dailyRewardPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject hangarPanel;
        [SerializeField] private GameObject characterSelectPanel;
        [SerializeField] private GameObject pausePanel;

        [Header("Başlangıç Modu")]
        [SerializeField] private UIScreenType initialScreen = UIScreenType.MainMenu;

        private bool _returnToPauseFromSettings;
        private bool _returnToPauseFromGalaxyMap;
        private bool _hasAutoEnteredFpsOnPlay;

        public UIScreenType CurrentScreen { get; private set; }
        public UIScreenType PreviousScreen { get; private set; } = UIScreenType.MainMenu;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            ShowScreen(initialScreen);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        public void ConfigurePanels(
            GameObject mainMenu,
            GameObject hud,
            GameObject galaxyMap,
            GameObject shop,
            GameObject dailyReward,
            GameObject settings,
            GameObject hangar,
            UIScreenType startScreen = UIScreenType.MainMenu,
            GameObject characterSelect = null,
            GameObject pause = null)
        {
            mainMenuPanel = mainMenu;
            gameplayHudPanel = hud;
            galaxyMapPanel = galaxyMap;
            shopPanel = shop;
            dailyRewardPanel = dailyReward;
            settingsPanel = settings;
            hangarPanel = hangar;
            characterSelectPanel = characterSelect;
            pausePanel = pause;
            initialScreen = startScreen;
            ShowScreen(startScreen);
        }

        public void ShowScreen(UIScreenType screen)
        {
            bool fromPauseToMap = CurrentScreen == UIScreenType.Pause && screen == UIScreenType.GalaxyMap;
            bool wasOverlay = IsModalOverlay(CurrentScreen);
            if (CurrentScreen != screen && !wasOverlay)
            {
                PreviousScreen = CurrentScreen;
            }
            CurrentScreen = screen;

            if (fromPauseToMap)
            {
                _returnToPauseFromGalaxyMap = true;
            }
            else if (screen != UIScreenType.GalaxyMap && screen != UIScreenType.Pause)
            {
                _returnToPauseFromGalaxyMap = false;
            }

            if (screen != UIScreenType.Settings && screen != UIScreenType.Pause)
            {
                _returnToPauseFromSettings = false;
            }

            if (screen == UIScreenType.MainMenu || screen == UIScreenType.GalaxyMap || screen == UIScreenType.CharacterSelect)
            {
                var camRig = FindAnyObjectByType<AstroCore.CameraInput.IsometricCameraRig>();
                if (camRig != null && camRig.IsFirstPerson)
                {
                    camRig.SetFirstPerson(false);
                }
            }
            else if (screen == UIScreenType.GameplayHUD && !_hasAutoEnteredFpsOnPlay)
            {
                _hasAutoEnteredFpsOnPlay = true;
                var camRig = FindAnyObjectByType<AstroCore.CameraInput.IsometricCameraRig>();
                if (camRig != null && !camRig.IsFirstPerson)
                {
                    camRig.SetFirstPerson(true);
                }
            }

            bool shouldPauseTime = screen == UIScreenType.Pause || (screen == UIScreenType.Settings && _returnToPauseFromSettings);
            Time.timeScale = shouldPauseTime ? 0f : 1f;

            bool isOverlay = IsModalOverlay(screen);
            // Settings, DailyReward, Hangar ve Pause modal overlay olarak açıldığında arka plandaki ekran görünmeye devam etsin
            SetActiveSafe(mainMenuPanel, screen == UIScreenType.MainMenu || (isOverlay && PreviousScreen == UIScreenType.MainMenu));
            SetActiveSafe(gameplayHudPanel, screen == UIScreenType.GameplayHUD || (isOverlay && PreviousScreen == UIScreenType.GameplayHUD));
            SetActiveSafe(galaxyMapPanel, screen == UIScreenType.GalaxyMap);
            SetActiveSafe(shopPanel, screen == UIScreenType.Shop);
            SetActiveSafe(dailyRewardPanel, screen == UIScreenType.DailyReward);
            SetActiveSafe(settingsPanel, screen == UIScreenType.Settings);
            SetActiveSafe(hangarPanel, screen == UIScreenType.Hangar);
            SetActiveSafe(characterSelectPanel, screen == UIScreenType.CharacterSelect);
            SetActiveSafe(pausePanel, screen == UIScreenType.Pause);
        }

        public void OpenPause()
        {
            _returnToPauseFromSettings = false;
            ShowScreen(UIScreenType.Pause);
        }

        public void ResumeFromPause()
        {
            _returnToPauseFromSettings = false;
            ShowScreen(UIScreenType.GameplayHUD);
        }

        public void OpenSettingsFromPause()
        {
            _returnToPauseFromSettings = true;
            ShowScreen(UIScreenType.Settings);
        }

        public void CloseSettings()
        {
            CloseModalOverlay();
        }

        public void CloseModalOverlay()
        {
            if (_returnToPauseFromSettings)
            {
                _returnToPauseFromSettings = false;
                ShowScreen(UIScreenType.Pause);
                return;
            }
            ShowScreen(IsModalOverlay(PreviousScreen) ? UIScreenType.MainMenu : PreviousScreen);
        }

        /// <summary>
        /// Tüm alt menülerdeki "GERİ DÖN" butonları için ortak güvenli geri dönüş yönlendiricisi.
        /// </summary>
        public void NavigateBack()
        {
            if (CurrentScreen == UIScreenType.MainMenu || CurrentScreen == UIScreenType.GameplayHUD)
                return;

            if (CurrentScreen == UIScreenType.Pause)
            {
                ResumeFromPause();
                return;
            }

            if (CurrentScreen == UIScreenType.GalaxyMap)
            {
                if (_returnToPauseFromGalaxyMap)
                {
                    _returnToPauseFromGalaxyMap = false;
                    ShowScreen(UIScreenType.Pause);
                    return;
                }
                UIScreenType target = (PreviousScreen == UIScreenType.GameplayHUD) ? UIScreenType.GameplayHUD : UIScreenType.MainMenu;
                ShowScreen(target);
                return;
            }

            CloseModalOverlay();
        }

        private static bool IsModalOverlay(UIScreenType s)
        {
            return s == UIScreenType.Settings
                || s == UIScreenType.DailyReward
                || s == UIScreenType.Hangar
                || s == UIScreenType.Shop
                || s == UIScreenType.CharacterSelect
                || s == UIScreenType.Pause;
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
            {
                go.SetActive(active);
            }
        }
    }
}
