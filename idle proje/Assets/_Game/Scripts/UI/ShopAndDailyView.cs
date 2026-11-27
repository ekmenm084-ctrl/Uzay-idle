using System.Collections.Generic;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Drones;
using AstroCore.Economy;
using AstroCore.Rewards;
using AstroCore.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AstroCore.UI
{
    /// <summary>
    /// modeller/shop.jpg ve modeller/GÜNLÜK-ÖDÜL EKRAN.jpg referanslarıyla birebir uyumlu Mağaza & Günlük Ödül kontrolcüsü.
    /// </summary>
    public sealed class ShopAndDailyView : MonoBehaviour
    {
        [System.Serializable]
        public sealed class CrateButtonSlot
        {
            public CrateDefinitionSO crate;
            public UnityEngine.UI.Button buyButton;
            public RectTransform buttonTransform;
            public int tabCategoryIndex; // 0: Chests, 1: Currencies, 2: Boosts
            public TMP_Text labelText;
        }

        [Header("Mağaza Bileşenleri (1:1 Modal Overlay)")]
        [SerializeField] private UnityEngine.UI.Button shopBackButton;
        [SerializeField] private TMP_Text lastRewardResultText;
        [SerializeField] private List<CrateButtonSlot> crateSlots = new List<CrateButtonSlot>();
        [SerializeField] private List<UnityEngine.UI.Button> shopTabButtons = new List<UnityEngine.UI.Button>();
        [SerializeField] private GameObject dynamicTabOverlayRoot;
        [SerializeField] private List<UnityEngine.UI.Image> dynamicTabImages = new List<UnityEngine.UI.Image>();
        [SerializeField] private Sprite shopTabActiveSprite;
        [SerializeField] private Sprite shopTabIdleSprite;

        [Header("Günlük Ödül Bileşenleri (1:1 Modal Overlay)")]
        [SerializeField] private UnityEngine.UI.Button dailyBackButton;
        [SerializeField] private UnityEngine.UI.Button claimDailyButton;
        [SerializeField] private TMP_Text dailyStatusText;
        [SerializeField] private List<UnityEngine.UI.Image> dynamicDayCheckmarks = new List<UnityEngine.UI.Image>();

        private int selectedShopTabIndex;

        private void Awake()
        {
            if (shopBackButton != null)
            {
                shopBackButton.onClick.AddListener(() => UIManager.Instance?.CloseModalOverlay());
            }

            if (dailyBackButton != null)
            {
                dailyBackButton.onClick.AddListener(() => UIManager.Instance?.CloseModalOverlay());
            }

            if (claimDailyButton != null)
            {
                claimDailyButton.onClick.AddListener(OnClaimDailyClicked);
            }

            for (int i = 0; i < shopTabButtons.Count; i++)
            {
                int tabIdx = i;
                if (shopTabButtons[i] != null)
                {
                    shopTabButtons[i].onClick.AddListener(() => SelectShopTab(tabIdx));
                }
            }

            for (int i = 0; i < crateSlots.Count; i++)
            {
                CrateDefinitionSO c = crateSlots[i].crate;
                if (crateSlots[i].buyButton != null)
                {
                    crateSlots[i].buyButton.onClick.RemoveAllListeners();
                    crateSlots[i].buyButton.onClick.AddListener(() => OnBuyCrateClicked(c));
                }
            }
        }

        private void OnEnable()
        {
            selectedShopTabIndex = 0;
            EventBus.Subscribe<CurrencyChangedEvent>(OnCurrencyChanged);
            RefreshAll();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CurrencyChangedEvent>(OnCurrencyChanged);
        }

        private void Update()
        {
            if (UIManager.Instance != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                UIScreenType cur = UIManager.Instance.CurrentScreen;
                if (cur == UIScreenType.DailyReward || cur == UIScreenType.Shop)
                {
                    UIManager.Instance.CloseModalOverlay();
                }
            }
        }

        public void WireShopExactReferences(
            UnityEngine.UI.Button back,
            List<CrateButtonSlot> slots,
            List<UnityEngine.UI.Button> tabBtns,
            GameObject tabOverlayRoot,
            List<UnityEngine.UI.Image> tabImgs,
            Sprite activeTabSp,
            Sprite idleTabSp)
        {
            shopBackButton = back;
            crateSlots = slots ?? new List<CrateButtonSlot>();
            shopTabButtons = tabBtns ?? new List<UnityEngine.UI.Button>();
            dynamicTabOverlayRoot = tabOverlayRoot;
            dynamicTabImages = tabImgs ?? new List<UnityEngine.UI.Image>();
            shopTabActiveSprite = activeTabSp;
            shopTabIdleSprite = idleTabSp;
        }

        public void WireDailyReferences(
            UnityEngine.UI.Button back,
            UnityEngine.UI.Button claimBtn,
            TMP_Text statusTxt,
            List<UnityEngine.UI.Image> extraCheckmarks = null)
        {
            dailyBackButton = back;
            claimDailyButton = claimBtn;
            dailyStatusText = statusTxt;
            dynamicDayCheckmarks = extraCheckmarks ?? new List<UnityEngine.UI.Image>();
        }

        private void SelectShopTab(int tabIdx)
        {
            selectedShopTabIndex = Mathf.Clamp(tabIdx, 0, 2);
            RefreshAll();
        }

        private void OnBuyCrateClicked(CrateDefinitionSO crate)
        {
            if (RewardService.Instance == null || crate == null) return;
            if (RewardService.Instance.TryBuyAndOpenCrate(crate, out string summary))
            {
                if (crate.crateType == CrateType.MysteryPod && UpgradeManager.Instance != null)
                {
                    UpgradeManager.Instance.ActivateSpeedBoost(180f);
                }
                else if (crate.crateType == CrateType.DroneCapsule)
                {
                    DroneHub hub = Object.FindAnyObjectByType<DroneHub>();
                    if (hub != null) hub.SpawnAdditionalDrone();
                }

                SaveManager.Instance?.SaveNow();
                if (lastRewardResultText != null) lastRewardResultText.text = $"{crate.displayName}: {summary}";
            }
            RefreshAll();
        }

        private void OnClaimDailyClicked()
        {
            if (RewardService.Instance == null) return;
            if (RewardService.Instance.TryClaimDailyReward(out string summary))
            {
                SaveManager.Instance?.SaveNow();
                if (dailyStatusText != null) dailyStatusText.text = $"Alındı: {summary}";
            }
            RefreshAll();
        }

        private void OnCurrencyChanged(CurrencyChangedEvent evt) => RefreshAll();

        public void RefreshAll()
        {
            // CHESTS (0) seçiliyken orijinal piksel sekme görünümü %100 korunur; CURRENCIES (1) veya BOOSTS (2) seçildiğinde dinamik sekme aktifleşir
            if (dynamicTabOverlayRoot != null)
            {
                dynamicTabOverlayRoot.SetActive(selectedShopTabIndex != 0);
                if (selectedShopTabIndex != 0)
                {
                    for (int i = 0; i < dynamicTabImages.Count; i++)
                    {
                        if (dynamicTabImages[i] != null)
                        {
                            dynamicTabImages[i].sprite = i == selectedShopTabIndex ? shopTabActiveSprite : shopTabIdleSprite;
                        }
                    }
                }
            }

            for (int i = 0; i < crateSlots.Count; i++)
            {
                var slot = crateSlots[i];
                if (slot.buttonTransform != null)
                {
                    bool highlightCategory = selectedShopTabIndex != 0 && slot.tabCategoryIndex == selectedShopTabIndex;
                    slot.buttonTransform.localScale = highlightCategory ? new Vector3(1.05f, 1.05f, 1f) : Vector3.one;
                }
            }

            if (RewardService.Instance != null)
            {
                bool canClaim = RewardService.Instance.CanClaimToday;
                if (claimDailyButton != null)
                {
                    claimDailyButton.interactable = canClaim;
                }

                int claimedInCycle = RewardService.Instance.ClaimedDaysCount % 7;
                if (RewardService.Instance.ClaimedDaysCount > 0 && claimedInCycle == 0 && !canClaim)
                {
                    claimedInCycle = 7;
                }

                for (int i = 0; i < dynamicDayCheckmarks.Count; i++)
                {
                    if (dynamicDayCheckmarks[i] != null)
                    {
                        int dayNumber = i + 3;
                        dynamicDayCheckmarks[i].gameObject.SetActive(claimedInCycle >= dayNumber);
                    }
                }
            }
        }
    }
}
