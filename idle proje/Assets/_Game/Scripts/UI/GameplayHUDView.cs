using AstroCore.Core;
using AstroCore.Economy;
using AstroCore.Planets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AstroCore.UI
{
    /// <summary>
    /// Oyun İçi Ana Ekran (HUD): Aktif gezegen adı ve % tamamlama çubuğu,
    /// para birimleri, 3 hızlı yükseltme kartı (Kazı Hızı, Kargo, Yeni Drone) ve Kalkış butonu.
    /// </summary>
    public sealed class GameplayHUDView : MonoBehaviour
    {
        [Header("Üst Bilgi ve Gezegen İlerlemesi")]
        [SerializeField] private TMP_Text planetNameText;
        [SerializeField] private TMP_Text planetPercentText;
        [SerializeField] private UnityEngine.UI.Slider planetProgressSlider;
        [SerializeField] private TMP_Text creditsText;
        [SerializeField] private TMP_Text shardsText;
        [SerializeField] private TMP_Text fuelText;
        [SerializeField] private TMP_Text goldText;

        [Header("Hızlı Erişim ve Kalkış Butonları")]
        [SerializeField] private UnityEngine.UI.Button menuButton;
        [SerializeField] private UnityEngine.UI.Button galaxyMapButton;
        [SerializeField] private UnityEngine.UI.Button shopButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private UnityEngine.UI.Button launchPlanetButton;

        [Header("Yükseltme Kartları")]
        [SerializeField] private UnityEngine.UI.Button upgradeSpeedButton;
        [SerializeField] private TMP_Text upgradeSpeedLabel;
        [SerializeField] private UnityEngine.UI.Button upgradeCargoButton;
        [SerializeField] private TMP_Text upgradeCargoLabel;
        [SerializeField] private UnityEngine.UI.Button upgradeDroneButton;
        [SerializeField] private TMP_Text upgradeDroneLabel;

        private void Awake()
        {
            if (menuButton != null) menuButton.onClick.AddListener(() => UIManager.Instance?.ShowScreen(UIScreenType.MainMenu));
            if (galaxyMapButton != null) galaxyMapButton.onClick.AddListener(() => UIManager.Instance?.ShowScreen(UIScreenType.GalaxyMap));
            if (shopButton != null) shopButton.onClick.AddListener(() => UIManager.Instance?.ShowScreen(UIScreenType.Shop));
            if (settingsButton != null) settingsButton.onClick.AddListener(() => UIManager.Instance?.ShowScreen(UIScreenType.Settings));
            if (pauseButton != null) pauseButton.onClick.AddListener(() => UIManager.Instance?.OpenPause());
            if (launchPlanetButton != null) launchPlanetButton.onClick.AddListener(OnLaunchClicked);

            if (upgradeSpeedButton != null) upgradeSpeedButton.onClick.AddListener(() => BuyUpgrade(UpgradeCategory.MiningSpeed));
            if (upgradeCargoButton != null) upgradeCargoButton.onClick.AddListener(() => BuyUpgrade(UpgradeCategory.CargoCapacity));
            if (upgradeDroneButton != null) upgradeDroneButton.onClick.AddListener(() => BuyUpgrade(UpgradeCategory.DroneHangar));
        }

        private void Update()
        {
            if (UIManager.Instance != null
                && UIManager.Instance.CurrentScreen == UIScreenType.GameplayHUD
                && Keyboard.current != null
                && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                UIManager.Instance.OpenPause();
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CurrencyChangedEvent>(OnCurrencyChanged);
            EventBus.Subscribe<PlanetProgressChangedEvent>(OnPlanetProgressChanged);
            EventBus.Subscribe<PlanetChangedEvent>(OnPlanetChanged);
            EventBus.Subscribe<UpgradePurchasedEvent>(OnUpgradePurchased);
            RefreshAll();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CurrencyChangedEvent>(OnCurrencyChanged);
            EventBus.Unsubscribe<PlanetProgressChangedEvent>(OnPlanetProgressChanged);
            EventBus.Unsubscribe<PlanetChangedEvent>(OnPlanetChanged);
            EventBus.Unsubscribe<UpgradePurchasedEvent>(OnUpgradePurchased);
        }

        public void WireReferences(
            TMP_Text planetName, TMP_Text planetPct, UnityEngine.UI.Slider progSlider,
            TMP_Text credits, TMP_Text shards, TMP_Text fuel, TMP_Text gold,
            UnityEngine.UI.Button menuBtn, UnityEngine.UI.Button mapBtn, UnityEngine.UI.Button shopBtn,
            UnityEngine.UI.Button settingsBtn, UnityEngine.UI.Button launchBtn,
            UnityEngine.UI.Button speedBtn, TMP_Text speedLbl,
            UnityEngine.UI.Button cargoBtn, TMP_Text cargoLbl,
            UnityEngine.UI.Button droneBtn, TMP_Text droneLbl,
            UnityEngine.UI.Button pauseBtn = null)
        {
            planetNameText = planetName; planetPercentText = planetPct; planetProgressSlider = progSlider;
            creditsText = credits; shardsText = shards; fuelText = fuel; goldText = gold;
            menuButton = menuBtn; galaxyMapButton = mapBtn; shopButton = shopBtn;
            settingsButton = settingsBtn; pauseButton = pauseBtn; launchPlanetButton = launchBtn;
            upgradeSpeedButton = speedBtn; upgradeSpeedLabel = speedLbl;
            upgradeCargoButton = cargoBtn; upgradeCargoLabel = cargoLbl;
            upgradeDroneButton = droneBtn; upgradeDroneLabel = droneLbl;
        }

        private void BuyUpgrade(UpgradeCategory cat)
        {
            UpgradeManager.Instance?.TryPurchaseUpgrade(cat, 1);
            RefreshUpgrades();
        }

        private void OnLaunchClicked()
        {
            if (PlanetManager.Instance != null && PlanetManager.Instance.IsActivePlanetLaunchReady())
            {
                PlanetManager.Instance.TryLaunchToNextPlanet();
            }
            else
            {
                UIManager.Instance?.ShowScreen(UIScreenType.GalaxyMap);
            }
        }

        private void OnCurrencyChanged(CurrencyChangedEvent evt) { RefreshCurrencies(); RefreshUpgrades(); }
        private void OnPlanetProgressChanged(PlanetProgressChangedEvent evt) => RefreshPlanetHeader();
        private void OnPlanetChanged(PlanetChangedEvent evt) => RefreshPlanetHeader();
        private void OnUpgradePurchased(UpgradePurchasedEvent evt) => RefreshUpgrades();

        public void RefreshAll()
        {
            RefreshCurrencies();
            RefreshPlanetHeader();
            RefreshUpgrades();
        }

        private void RefreshCurrencies()
        {
            if (EconomyManager.Instance == null) return;
            if (creditsText != null) creditsText.text = EconomyManager.Instance.GetBalance(CurrencyType.GalacticCredits).ToShortString();
            if (shardsText != null) shardsText.text = EconomyManager.Instance.GetBalance(CurrencyType.CrystalShards).ToShortString();
            if (fuelText != null) fuelText.text = EconomyManager.Instance.GetBalance(CurrencyType.PlasmaFuel).ToShortString();
            if (goldText != null) goldText.text = EconomyManager.Instance.GetBalance(CurrencyType.GoldIngots).ToShortString();
        }

        private void RefreshPlanetHeader()
        {
            if (PlanetManager.Instance == null || PlanetManager.Instance.ActivePlanet == null) return;
            var active = PlanetManager.Instance.ActivePlanet;
            float ratio = PlanetManager.Instance.GetCompletionRatio(active.planetId);

            if (planetNameText != null) planetNameText.text = active.displayName;
            if (planetPercentText != null) planetPercentText.text = $"%{Mathf.RoundToInt(ratio * 100f)}";
            if (planetProgressSlider != null) planetProgressSlider.value = ratio;
            if (launchPlanetButton != null) launchPlanetButton.interactable = ratio >= 1f;
        }

        private void RefreshUpgrades()
        {
            if (UpgradeManager.Instance == null) return;
            UpdateUpgradeCard(UpgradeCategory.MiningSpeed, "Kazı Hızı", upgradeSpeedButton, upgradeSpeedLabel);
            UpdateUpgradeCard(UpgradeCategory.CargoCapacity, "Kargo Kap.", upgradeCargoButton, upgradeCargoLabel);
            UpdateUpgradeCard(UpgradeCategory.DroneHangar, "Yeni Drone", upgradeDroneButton, upgradeDroneLabel);
        }

        private static void UpdateUpgradeCard(UpgradeCategory cat, string title, UnityEngine.UI.Button btn, TMP_Text label)
        {
            if (UpgradeManager.Instance == null) return;
            int lvl = UpgradeManager.Instance.GetLevel(cat);
            BigNumber cost = UpgradeManager.Instance.GetNextCost(cat, 1);
            bool canAfford = UpgradeManager.Instance.CanPurchase(cat, 1);

            if (label != null) label.text = $"{title} (Lv.{lvl})\n{cost.ToShortString()} Kredi";
            if (btn != null) btn.interactable = canAfford;
        }
    }
}
