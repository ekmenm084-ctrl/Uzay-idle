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
        CharacterSelect = 7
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

        [Header("Başlangıç Modu")]
        [SerializeField] private UIScreenType initialScreen = UIScreenType.MainMenu;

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
            if (Instance == this) Instance = null;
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
            GameObject characterSelect = null)
        {
            mainMenuPanel = mainMenu;
            gameplayHudPanel = hud;
            galaxyMapPanel = galaxyMap;
            shopPanel = shop;
            dailyRewardPanel = dailyReward;
            settingsPanel = settings;
            hangarPanel = hangar;
            characterSelectPanel = characterSelect;
            initialScreen = startScreen;
            ShowScreen(startScreen);
        }

        public void ShowScreen(UIScreenType screen)
        {
            bool wasOverlay = IsModalOverlay(CurrentScreen);
            if (CurrentScreen != screen && !wasOverlay)
            {
                PreviousScreen = CurrentScreen;
            }
            CurrentScreen = screen;

            bool isOverlay = IsModalOverlay(screen);
            // Settings, DailyReward ve Hangar modal overlay olarak açıldığında arka plandaki ekran görünmeye devam etsin
            SetActiveSafe(mainMenuPanel, screen == UIScreenType.MainMenu || (isOverlay && PreviousScreen == UIScreenType.MainMenu));
            SetActiveSafe(gameplayHudPanel, screen == UIScreenType.GameplayHUD || (isOverlay && PreviousScreen == UIScreenType.GameplayHUD));
            SetActiveSafe(galaxyMapPanel, screen == UIScreenType.GalaxyMap);
            SetActiveSafe(shopPanel, screen == UIScreenType.Shop);
            SetActiveSafe(dailyRewardPanel, screen == UIScreenType.DailyReward);
            SetActiveSafe(settingsPanel, screen == UIScreenType.Settings);
            SetActiveSafe(hangarPanel, screen == UIScreenType.Hangar);
            SetActiveSafe(characterSelectPanel, screen == UIScreenType.CharacterSelect);
        }

        public void CloseSettings()
        {
            CloseModalOverlay();
        }

        public void CloseModalOverlay()
        {
            ShowScreen(IsModalOverlay(PreviousScreen) ? UIScreenType.MainMenu : PreviousScreen);
        }

        private static bool IsModalOverlay(UIScreenType s)
        {
            return s == UIScreenType.Settings
                || s == UIScreenType.DailyReward
                || s == UIScreenType.Hangar
                || s == UIScreenType.Shop
                || s == UIScreenType.CharacterSelect;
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
