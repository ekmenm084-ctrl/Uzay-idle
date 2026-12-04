using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// Ekranın alt orta kısmında yer alan bilim-kurgu Envanter Barı (Hotbar).
    /// Oyuncu slotlara tıklayarak (veya 1-4 tuşlarıyla) ekipman seçebilir;
    /// karakter maden kazmaya geldiğinde kazma slotu otomatik seçilir ve karakterin eline gelir.
    /// </summary>
    public sealed class InventoryHotbarUI : MonoBehaviour
    {
        public static InventoryHotbarUI Instance { get; private set; }

        [Serializable]
        public sealed class HotbarSlotRefs
        {
            public Button button;
            public Image background;
            public Image borderGlow;
            public Image iconImage;
            public TMP_Text keyText;
            public TMP_Text labelText;
        }

        [SerializeField] private HotbarSlotRefs[] slots = Array.Empty<HotbarSlotRefs>();

        private static readonly Color SlotBgIdle = new Color(0.05f, 0.11f, 0.21f, 0.88f);
        private static readonly Color SlotBgSelected = new Color(0.11f, 0.24f, 0.40f, 0.96f);
        private static readonly Color BorderIdle = new Color(0.20f, 0.56f, 0.80f, 0.55f);
        private static readonly Color BorderSelected = new Color(1.00f, 0.56f, 0.16f, 1.00f);

        private int selectedSlotIndex = -1; // -1: el boş, 0: Kazma
        private int previousManualSlot = -1;
        private bool autoEquippedForMining;

        public int SelectedSlotIndex => selectedSlotIndex;
        public bool IsPickaxeSelected => selectedSlotIndex == 0;

        public event Action<int> OnSlotSelectionChanged;

        private void Awake()
        {
            Instance = this;
            BindSlotButtons();
            RefreshVisuals();
        }

        private void OnEnable()
        {
            Instance = this;
            RefreshVisuals();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void WireSlots(HotbarSlotRefs[] slotRefs)
        {
            slots = slotRefs ?? Array.Empty<HotbarSlotRefs>();
            BindSlotButtons();
            RefreshVisuals();
        }

        private void Update()
        {
            if (UIManager.Instance != null && UIManager.Instance.CurrentScreen != UIScreenType.GameplayHUD)
                return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) ToggleManualSlot(0);
            else if (kb.digit2Key.wasPressedThisFrame) ToggleManualSlot(1);
            else if (kb.digit3Key.wasPressedThisFrame) ToggleManualSlot(2);
            else if (kb.digit4Key.wasPressedThisFrame) ToggleManualSlot(3);
        }

        public void ToggleManualSlot(int slotIndex)
        {
            autoEquippedForMining = false;
            int next = (selectedSlotIndex == slotIndex) ? -1 : slotIndex;
            SetSelectedSlot(next);
            previousManualSlot = selectedSlotIndex;
        }

        public void SelectSlot(int slotIndex)
        {
            autoEquippedForMining = false;
            SetSelectedSlot(slotIndex);
            previousManualSlot = selectedSlotIndex;
        }

        /// <summary>
        /// Karakter madene yaklaşıp kazmaya başladığında otomatik olarak 0. slottaki Kazma'yı eline verir;
        /// kazma bittiğinde önceki el durumuna döndürür.
        /// </summary>
        public void NotifyAutoMiningState(bool isMining)
        {
            if (isMining)
            {
                if (!autoEquippedForMining && selectedSlotIndex != 0)
                {
                    previousManualSlot = selectedSlotIndex;
                    autoEquippedForMining = true;
                    SetSelectedSlot(0);
                }
            }
            else if (autoEquippedForMining)
            {
                autoEquippedForMining = false;
                SetSelectedSlot(previousManualSlot);
            }
        }

        private void SetSelectedSlot(int slotIndex)
        {
            if (selectedSlotIndex == slotIndex) return;
            selectedSlotIndex = slotIndex;
            RefreshVisuals();
            OnSlotSelectionChanged?.Invoke(selectedSlotIndex);
        }

        private void BindSlotButtons()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i]?.button == null) continue;
                int captured = i;
                slots[i].button.onClick.RemoveAllListeners();
                slots[i].button.onClick.AddListener(() => ToggleManualSlot(captured));
            }
        }

        private void RefreshVisuals()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                HotbarSlotRefs s = slots[i];
                if (s == null) continue;

                bool active = (i == selectedSlotIndex);
                if (s.background != null) s.background.color = active ? SlotBgSelected : SlotBgIdle;
                if (s.borderGlow != null) s.borderGlow.color = active ? BorderSelected : BorderIdle;
                if (s.button != null)
                {
                    s.button.transform.localScale = active ? Vector3.one * 1.08f : Vector3.one;
                }
                if (s.labelText != null && i == 0)
                {
                    s.labelText.color = active ? new Color(1.00f, 0.84f, 0.38f, 1f) : new Color(0.76f, 0.92f, 1.00f, 0.90f);
                }
            }
        }
    }
}
