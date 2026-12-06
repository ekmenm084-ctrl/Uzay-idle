using AstroCore.Buildings;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// HUD'daki "SIRT ÇANTASI [B]" butonu ve tıklandığında açılan Sırt Çantası Envanter Penceresi.
    /// Çantadaki maden türlerini (Bakır, Demir, Sülfür), doluluk sınırını (0/40) ve tahmini satış değerini gösterir;
    /// üssün içindeyken tek tıkla "4 Cam Siloya Boşalt & Sat" imkânı sunar.
    /// </summary>
    public sealed class BackpackInventoryModalUI : MonoBehaviour
    {
        public static BackpackInventoryModalUI Instance { get; private set; }

        [Header("HUD Çanta Butonu")]
        [SerializeField] private Button hudOpenButton;
        [SerializeField] private Image hudButtonBorder;
        [SerializeField] private TMP_Text hudBadgeText;

        [Header("Envanter Modal Penceresi")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text capacityHeaderText;
        [SerializeField] private RectTransform capacityFillRect;
        [SerializeField] private Image capacityFillImage;
        [SerializeField] private TMP_Text copperRowText;
        [SerializeField] private TMP_Text ironRowText;
        [SerializeField] private TMP_Text sulfurRowText;
        [SerializeField] private TMP_Text summaryFooterText;
        [SerializeField] private Button sellAtBaseButton;
        [SerializeField] private Image sellAtBaseBorderImage;
        [SerializeField] private Image sellAtBaseFillImage;
        [SerializeField] private TMP_Text sellAtBaseLabel;

        private static readonly Color BorderIdle = new Color(0.20f, 0.38f, 0.48f, 0.96f);
        private static readonly Color BorderFull = new Color(1.00f, 0.62f, 0.14f, 1.00f);
        private static readonly Color FillNormal = new Color(0.20f, 0.84f, 0.94f, 1f);
        private static readonly Color FillFull = new Color(1.00f, 0.60f, 0.16f, 1f);
        private static readonly Color SellBorderIdle = new Color(0.23f, 0.75f, 0.82f, 0.96f);
        private static readonly Color SellFillIdle = new Color(0.02f, 0.165f, 0.20f, 0.96f);
        private static readonly Color SellBorderActive = new Color(0.28f, 0.92f, 0.62f, 1.00f);
        private static readonly Color SellFillActive = new Color(0.06f, 0.32f, 0.22f, 0.98f);

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        private void Awake()
        {
            Instance = this;
            BindButtons();
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void OnEnable()
        {
            Instance = this;
            BindButtons();
            RefreshUI();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void WireReferences(
            Button openBtn,
            Image openBorder,
            TMP_Text badgeTxt,
            GameObject modal,
            Button closeBtn,
            TMP_Text capHeader,
            RectTransform capFill,
            Image capFillImg,
            TMP_Text copperTxt,
            TMP_Text ironTxt,
            TMP_Text sulfurTxt,
            TMP_Text footerTxt,
            Button sellBtn,
            TMP_Text sellLbl,
            Image sellBorder = null,
            Image sellFill = null)
        {
            hudOpenButton = openBtn;
            hudButtonBorder = openBorder;
            hudBadgeText = badgeTxt;
            modalRoot = modal;
            closeButton = closeBtn;
            capacityHeaderText = capHeader;
            capacityFillRect = capFill;
            capacityFillImage = capFillImg;
            copperRowText = copperTxt;
            ironRowText = ironTxt;
            sulfurRowText = sulfurTxt;
            summaryFooterText = footerTxt;
            sellAtBaseButton = sellBtn;
            sellAtBaseBorderImage = sellBorder;
            sellAtBaseFillImage = sellFill;
            sellAtBaseLabel = sellLbl;
            BindButtons();
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        public void OpenModal()
        {
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
                RefreshUI();
            }
        }

        public void CloseModal()
        {
            if (modalRoot != null && modalRoot.activeSelf)
            {
                modalRoot.SetActive(false);
            }
        }

        public void ToggleModal()
        {
            if (IsOpen) CloseModal();
            else OpenModal();
        }

        private void Update()
        {
            bool hudActive = UIManager.Instance == null || UIManager.Instance.CurrentScreen == UIScreenType.GameplayHUD;
            if (!hudActive)
            {
                if (IsOpen) CloseModal();
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.bKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame)
                {
                    ToggleModal();
                }
                else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    CloseModal();
                }
            }

            RefreshUI();
        }

        private void BindButtons()
        {
            if (hudOpenButton != null)
            {
                hudOpenButton.onClick.RemoveAllListeners();
                hudOpenButton.onClick.AddListener(ToggleModal);
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(CloseModal);
            }
            if (sellAtBaseButton != null)
            {
                sellAtBaseButton.onClick.RemoveAllListeners();
                sellAtBaseButton.onClick.AddListener(OnSellAtBaseClicked);
            }
        }

        private void OnSellAtBaseClicked()
        {
            var baseCtrl = ColonyBaseController.Instance;
            if (baseCtrl == null || !baseCtrl.IsHeroInsideBase) return;
            baseCtrl.DepositAndSellAllAtBase();
            RefreshUI();
        }

        private void RefreshUI()
        {
            var baseCtrl = ColonyBaseController.Instance;
            double carried = baseCtrl != null ? baseCtrl.CarriedPlayerOre : 0d;
            double maxCarry = baseCtrl != null ? baseCtrl.MaxPlayerCarryOre : 40d;
            bool isFull = baseCtrl != null && baseCtrl.IsBackpackFull;
            float ratio = baseCtrl != null ? baseCtrl.BackpackFillRatio : 0f;

            if (hudBadgeText != null)
            {
                hudBadgeText.text = isFull ? $"DOLU\n{carried:0}/{maxCarry:0}" : $"{carried:0} / {maxCarry:0}";
                hudBadgeText.color = isFull ? new Color(1.00f, 0.80f, 0.28f, 1f) : new Color(0.80f, 0.96f, 1.00f, 1f);
            }
            if (hudButtonBorder != null)
            {
                hudButtonBorder.color = isFull ? BorderFull : BorderIdle;
            }

            if (!IsOpen) return;

            double copper = baseCtrl != null ? baseCtrl.CarriedCopperOre : 0d;
            double iron = baseCtrl != null ? baseCtrl.CarriedIronOre : 0d;
            double sulfur = baseCtrl != null ? baseCtrl.CarriedSulfurOre : 0d;
            double packSellVal = baseCtrl != null ? baseCtrl.EstimatedBackpackSellCredits : 0d;
            double siloOre = baseCtrl != null ? baseCtrl.StoredBaseOre : 0d;
            double siloSellVal = baseCtrl != null ? baseCtrl.EstimatedSiloSellCredits : 0d;
            bool insideBase = baseCtrl != null && baseCtrl.IsHeroInsideBase;

            if (capacityHeaderText != null)
            {
                capacityHeaderText.text = isFull
                    ? $"ÇANTA KAPASİTESİ: {carried:0} / {maxCarry:0} Cevher (%100 · DOLU!)"
                    : $"ÇANTA KAPASİTESİ: {carried:0} / {maxCarry:0} Cevher (%{Mathf.RoundToInt(ratio * 100f)})";
                capacityHeaderText.color = isFull ? FillFull : new Color(0.84f, 0.90f, 0.96f, 1f);
            }

            if (capacityFillRect != null) capacityFillRect.anchorMax = new Vector2(ratio, 1f);
            if (capacityFillImage != null) capacityFillImage.color = isFull ? FillFull : FillNormal;

            if (copperRowText != null)
                copperRowText.text = $"<color=#CE926D>BAKIR KRİSTALİ: {copper:0} adet</color>  <color=#8EA0B5>·</color>  <color=#DCE6F2>Satış Değeri:</color> <color=#DFAA56>{System.Math.Round(copper * 8d):0} Kredi</color>";
            if (ironRowText != null)
                ironRowText.text = $"<color=#8DA8C2>DEMİR CEVHERİ: {iron:0} adet</color>  <color=#8EA0B5>·</color>  <color=#DCE6F2>Satış Değeri:</color> <color=#F3DC6B>{System.Math.Round(iron * 13d):0} Kredi + Altın</color>";
            if (sulfurRowText != null)
                sulfurRowText.text = $"<color=#F2CE42>SÜLFÜR KRİSTALİ: {sulfur:0} adet</color>  <color=#8EA0B5>·</color>  <color=#DCE6F2>Satış Değeri:</color> <color=#E8A938>{System.Math.Round(sulfur * 20d):0} Kredi + Yakıt</color>";

            if (summaryFooterText != null)
            {
                summaryFooterText.text = $"Çanta Değeri: <color=#5DE28D>{packSellVal:0} Kredi</color>  <color=#7A8B9C>|</color>  Üs 4 Cam Silo: <color=#5DE28D>{siloOre:0} Cevher</color> <color=#47B5E8>({siloSellVal:0} Kredi)</color>";
            }

            double combinedSell = packSellVal + siloSellVal;
            bool canSellNow = insideBase && (carried >= 0.5d || siloOre >= 0.5d);
            if (sellAtBaseButton != null) sellAtBaseButton.interactable = canSellNow;
            if (sellAtBaseBorderImage != null) sellAtBaseBorderImage.color = canSellNow ? SellBorderActive : SellBorderIdle;
            if (sellAtBaseFillImage != null) sellAtBaseFillImage.color = canSellNow ? SellFillActive : SellFillIdle;
            if (sellAtBaseLabel != null)
            {
                sellAtBaseLabel.color = canSellNow
                    ? new Color(0.49f, 1.00f, 0.74f, 1f)
                    : new Color(0.43f, 0.91f, 0.96f, 1f);

                if (canSellNow)
                {
                    sellAtBaseLabel.text = $">> ÜSTE BOŞALT & SAT (+{combinedSell:0} Kredi)";
                }
                else if (insideBase)
                {
                    sellAtBaseLabel.text = "SATILACAK CEVHER YOK";
                }
                else
                {
                    sellAtBaseLabel.text = "SATMAK İÇİN ANA ÜSSE GİR [E]";
                }
            }
        }
    }
}
