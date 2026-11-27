using System;
using System.Collections.Generic;
using System.Globalization;
using AstroCore.Core;
using AstroCore.Economy;
using AstroCore.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AstroCore.UI
{
    /// <summary>
    /// Konsept Hangar tasarımıyla piksel-piksel birebir uyumlu Drone Filosu ve Yükseltme (Mining Speed, Cargo Capacity, Flight Thrusters, Deploy New Drone) ekranı.
    /// </summary>
    public sealed class HangarView : MonoBehaviour
    {
        [Serializable]
        public sealed class HangarUpgradeRow
        {
            public UpgradeCategory category;
            public TMP_Text levelText;
            public TMP_Text costText;
            public RectTransform barFillRect;
            public UnityEngine.UI.Button upgradeButton;
        }

        [Header("Üst Kapatma ve Önizleme Okları")]
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private UnityEngine.UI.Button prevDroneArrowButton;
        [SerializeField] private UnityEngine.UI.Button nextDroneArrowButton;

        [Header("Sol Alt 4 Drone Yuvası")]
        [SerializeField] private List<UnityEngine.UI.Button> droneSlotButtons = new List<UnityEngine.UI.Button>();
        [SerializeField] private List<RectTransform> droneSlotTransforms = new List<RectTransform>();
        [SerializeField] private UnityEngine.UI.Image fourthSlotImage;
        [SerializeField] private Sprite unlockedDroneSlotSprite;
        [SerializeField] private Sprite lockedDroneSlotSprite;

        [Header("Sağ Yükseltme Satırları ve Yeni Drone")]
        [SerializeField] private List<HangarUpgradeRow> upgradeRows = new List<HangarUpgradeRow>();
        [SerializeField] private UnityEngine.UI.Button deployNewDroneButton;

        private int selectedSlotIndex;
        private bool hasUserSelectedSlot;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(() => UIManager.Instance?.CloseModalOverlay());
            }

            if (prevDroneArrowButton != null)
            {
                prevDroneArrowButton.onClick.AddListener(() => CycleSlot(-1));
            }

            if (nextDroneArrowButton != null)
            {
                nextDroneArrowButton.onClick.AddListener(() => CycleSlot(1));
            }

            for (int i = 0; i < droneSlotButtons.Count; i++)
            {
                int slotIdx = i;
                if (droneSlotButtons[i] != null)
                {
                    droneSlotButtons[i].onClick.AddListener(() => SelectSlot(slotIdx));
                }
            }

            for (int i = 0; i < upgradeRows.Count; i++)
            {
                UpgradeCategory cat = upgradeRows[i].category;
                if (upgradeRows[i].upgradeButton != null)
                {
                    upgradeRows[i].upgradeButton.onClick.AddListener(() => Purchase(cat));
                }
            }

            if (deployNewDroneButton != null)
            {
                deployNewDroneButton.onClick.AddListener(() => Purchase(UpgradeCategory.DroneHangar));
            }
        }

        private void OnEnable()
        {
            hasUserSelectedSlot = false;
            selectedSlotIndex = 0;
            EventBus.Subscribe<UpgradePurchasedEvent>(OnUpgraded);
            EventBus.Subscribe<CurrencyChangedEvent>(OnCurrencyChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<UpgradePurchasedEvent>(OnUpgraded);
            EventBus.Unsubscribe<CurrencyChangedEvent>(OnCurrencyChanged);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                UIManager.Instance?.CloseModalOverlay();
            }
        }

        public void WireExactReferences(
            UnityEngine.UI.Button closeBtn,
            UnityEngine.UI.Button prevArrow,
            UnityEngine.UI.Button nextArrow,
            List<UnityEngine.UI.Button> slotBtns,
            List<RectTransform> slotRts,
            UnityEngine.UI.Image slot4Img,
            Sprite unlockedSlotSp,
            Sprite lockedSlotSp,
            List<HangarUpgradeRow> rows,
            UnityEngine.UI.Button deployBtn)
        {
            closeButton = closeBtn;
            prevDroneArrowButton = prevArrow;
            nextDroneArrowButton = nextArrow;
            droneSlotButtons = slotBtns ?? new List<UnityEngine.UI.Button>();
            droneSlotTransforms = slotRts ?? new List<RectTransform>();
            fourthSlotImage = slot4Img;
            unlockedDroneSlotSprite = unlockedSlotSp;
            lockedDroneSlotSprite = lockedSlotSp;
            upgradeRows = rows ?? new List<HangarUpgradeRow>();
            deployNewDroneButton = deployBtn;
        }

        private void CycleSlot(int delta)
        {
            int unlockedSlots = GetUnlockedSlotCount();
            if (unlockedSlots <= 0) return;
            selectedSlotIndex = (selectedSlotIndex + delta + unlockedSlots) % unlockedSlots;
            hasUserSelectedSlot = true;
            Refresh();
        }

        private void SelectSlot(int idx)
        {
            if (idx >= GetUnlockedSlotCount()) return;
            selectedSlotIndex = idx;
            hasUserSelectedSlot = true;
            Refresh();
        }

        private int GetUnlockedSlotCount()
        {
            int hangarLvl = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetLevel(UpgradeCategory.DroneHangar) : 1;
            return hangarLvl >= 2 ? 4 : 3;
        }

        private void Purchase(UpgradeCategory cat)
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryPurchaseUpgrade(cat, 1))
            {
                SaveManager.Instance?.SaveNow();
            }
            Refresh();
        }

        private void OnUpgraded(UpgradePurchasedEvent evt) => Refresh();
        private void OnCurrencyChanged(CurrencyChangedEvent evt) => Refresh();

        public void Refresh()
        {
            bool mgrReady = UpgradeManager.Instance != null;
            int unlockedSlots = GetUnlockedSlotCount();

            if (fourthSlotImage != null)
            {
                Sprite targetSp = unlockedSlots >= 4 ? unlockedDroneSlotSprite : lockedDroneSlotSprite;
                if (targetSp != null) fourthSlotImage.sprite = targetSp;
            }

            for (int i = 0; i < droneSlotButtons.Count; i++)
            {
                bool isSlotUnlocked = i < unlockedSlots;
                if (droneSlotButtons[i] != null)
                {
                    droneSlotButtons[i].interactable = isSlotUnlocked;
                }

                if (i < droneSlotTransforms.Count && droneSlotTransforms[i] != null)
                {
                    bool highlight = hasUserSelectedSlot && i == selectedSlotIndex && isSlotUnlocked;
                    droneSlotTransforms[i].localScale = highlight ? new Vector3(1.045f, 1.045f, 1f) : Vector3.one;
                }
            }

            for (int i = 0; i < upgradeRows.Count; i++)
            {
                HangarUpgradeRow row = upgradeRows[i];
                int lvl = mgrReady ? UpgradeManager.Instance.GetLevel(row.category) : 1;
                BigNumber cost = mgrReady ? UpgradeManager.Instance.GetNextCost(row.category, 1) : new BigNumber(50);
                bool canBuy = !mgrReady || UpgradeManager.Instance.CanPurchase(row.category, 1);

                if (row.levelText != null)
                {
                    row.levelText.text = $"LVL {lvl}";
                }

                if (row.costText != null)
                {
                    row.costText.text = $"{FormatCost(cost)} CREDITS";
                }

                if (row.barFillRect != null)
                {
                    // Seviye 1'de dahi görsel doluluk başlar, seviye arttıkça bar pürüzsüz dolar
                    float fillRatio = Mathf.Clamp(0.28f + ((lvl - 1) * 0.06f), 0.22f, 1f);
                    row.barFillRect.anchorMax = new Vector2(fillRatio, 1f);
                }

                if (row.upgradeButton != null)
                {
                    row.upgradeButton.interactable = canBuy;
                }
            }

            if (deployNewDroneButton != null)
            {
                deployNewDroneButton.interactable = !mgrReady || UpgradeManager.Instance.CanPurchase(UpgradeCategory.DroneHangar, 1);
            }
        }

        private static string FormatCost(BigNumber val)
        {
            if (val.IsZero) return "0";
            if (val.Exponent < 6)
            {
                return Math.Round(val.ToDouble()).ToString("#,##0", CultureInfo.InvariantCulture);
            }
            return val.ToShortString();
        }
    }
}
