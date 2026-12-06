using AstroCore.Buildings;
using AstroCore.Core;
using AstroCore.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// Aşama 1 (Manuel Keşif & İlk Kazı) HUD paneli:
    /// 1) Canlı Sırt Çantası doluluk çubuğu (0/40 -> DOLU! ÜSSE DÖN!)
    /// 2) Adım adım Aşama 1 görev takipçisi (Kaz -> Çantayı Doldur -> 4 Cam Siloya Boşalt -> İlk Kazıcıyı Kur)
    /// 3) Ekran ortası üstünde kısa kazı / boşaltma geri bildirim bandı (Toast)
    /// </summary>
    public sealed class Stage1ProgressionHUD : MonoBehaviour
    {
        [Header("Sırt Çantası ve Aşama 1 Görev Kartı")]
        [SerializeField] private TMP_Text backpackText;
        [SerializeField] private RectTransform backpackFillRect;
        [SerializeField] private Image backpackFillImage;
        [SerializeField] private TMP_Text stageHeaderText;
        [SerializeField] private TMP_Text objectiveText;

        [Header("Kazı / Silo Geri Bildirim Bandı (Toast)")]
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private CanvasGroup toastCanvasGroup;
        [SerializeField] private TMP_Text toastLabel;

        private static readonly Color PackNormalCol = new Color(0.22f, 0.88f, 1.00f, 1f);
        private static readonly Color PackFullCol = new Color(1.00f, 0.64f, 0.16f, 1f);
        private static readonly Color StepDoneCol = new Color(0.28f, 1.00f, 0.62f, 1f);
        private static readonly Color StepActiveCol = new Color(0.92f, 0.97f, 1.00f, 1f);

        private ColonyBaseController boundBase;
        private MiningStation[] cachedMines;
        private float toastRemaining;
        private float mineScanTimer;

        public int CurrentStageStep { get; private set; } = 1;

        public void WireReferences(
            TMP_Text packTxt,
            RectTransform packFill,
            Image packFillImg,
            TMP_Text stageHdr,
            TMP_Text objTxt,
            GameObject tRoot,
            CanvasGroup tGroup,
            TMP_Text tLbl)
        {
            backpackText = packTxt;
            backpackFillRect = packFill;
            backpackFillImage = packFillImg;
            stageHeaderText = stageHdr;
            objectiveText = objTxt;
            toastRoot = tRoot;
            toastCanvasGroup = tGroup;
            toastLabel = tLbl;
            if (toastRoot != null) toastRoot.SetActive(false);
        }

        private void OnEnable()
        {
            TryBindBase();
            RefreshUI();
        }

        private void OnDisable()
        {
            UnbindBase();
        }

        private void Update()
        {
            TryBindBase();
            mineScanTimer -= Time.deltaTime;
            if (mineScanTimer <= 0f)
            {
                mineScanTimer = 1.5f;
                cachedMines = FindObjectsByType<MiningStation>();
            }

            RefreshUI();
            UpdateToastFade(Time.deltaTime);
        }

        private void TryBindBase()
        {
            ColonyBaseController current = ColonyBaseController.Instance;
            if (current == boundBase) return;
            UnbindBase();
            boundBase = current;
            if (boundBase != null)
            {
                boundBase.OnGameplayToast += HandleToast;
            }
        }

        private void UnbindBase()
        {
            if (boundBase != null)
            {
                boundBase.OnGameplayToast -= HandleToast;
                boundBase = null;
            }
        }

        private void HandleToast(string message, Color color)
        {
            if (toastRoot == null || toastLabel == null) return;
            toastLabel.text = message;
            toastLabel.color = color;
            toastRemaining = 2.4f;
            toastRoot.SetActive(true);
            if (toastCanvasGroup != null) toastCanvasGroup.alpha = 1f;
        }

        private void UpdateToastFade(float dt)
        {
            if (toastRoot == null || !toastRoot.activeSelf) return;
            toastRemaining -= dt;
            if (toastRemaining <= 0f)
            {
                toastRoot.SetActive(false);
                return;
            }
            if (toastCanvasGroup != null)
            {
                toastCanvasGroup.alpha = toastRemaining < 0.5f ? Mathf.Clamp01(toastRemaining / 0.5f) : 1f;
            }
        }

        private void RefreshUI()
        {
            double carried = boundBase != null ? boundBase.CarriedPlayerOre : 0d;
            double maxCarry = boundBase != null ? boundBase.MaxPlayerCarryOre : 40d;
            bool isFull = boundBase != null && boundBase.IsBackpackFull;
            float ratio = boundBase != null ? boundBase.BackpackFillRatio : 0f;

            if (backpackText != null)
            {
                backpackText.text = isFull
                    ? $"SIRT ÇANTASI: {carried:0} / {maxCarry:0}  (DOLU! ÜSSE DÖN)"
                    : $"SIRT ÇANTASI: {carried:0} / {maxCarry:0} Cevher";
                backpackText.color = isFull ? PackFullCol : new Color(0.84f, 0.96f, 1.00f, 1f);
            }

            if (backpackFillRect != null)
            {
                backpackFillRect.anchorMax = new Vector2(ratio, 1f);
            }

            if (backpackFillImage != null)
            {
                backpackFillImage.color = isFull ? PackFullCol : PackNormalCol;
            }

            int automatedMines = 0;
            if (cachedMines != null)
            {
                for (int i = 0; i < cachedMines.Length; i++)
                {
                    if (cachedMines[i] != null && cachedMines[i].HasAutomatedRig) automatedMines++;
                }
            }

            double deposited = boundBase != null ? boundBase.TotalPlayerDepositedOre : 0d;
            double soldCredits = boundBase != null ? boundBase.TotalPlayerSoldCredits : 0d;
            int hits = boundBase != null ? boundBase.TotalManualHits : 0;
            double credits = EconomyManager.Instance != null
                ? EconomyManager.Instance.GetBalance(CurrencyType.GalacticCredits).ToDouble()
                : 0d;

            if (automatedMines > 0)
            {
                CurrentStageStep = 5;
                if (stageHeaderText != null) stageHeaderText.text = "AŞAMA 1 TAMAMLANDI · OTOMASYON BAŞLADI";
                if (objectiveText != null)
                {
                    objectiveText.text = $"Aktif Otomatik Kazıcı: {automatedMines} · Yeni damarlar keşfet!";
                    objectiveText.color = StepDoneCol;
                }
            }
            else if (soldCredits >= 10d)
            {
                CurrentStageStep = 4;
                if (stageHeaderText != null) stageHeaderText.text = "AŞAMA 1 (4/4) · İLK OTOMASYON";
                if (objectiveText != null)
                {
                    objectiveText.text = credits >= 100d
                        ? "100 Kredi hazır! Bir madene yaklaşıp Otomatik Kazıcı kur"
                        : $"İlk Otomatik Kazıcı için 100 Kredi topla ({credits:0}/100)";
                    objectiveText.color = credits >= 100d ? StepDoneCol : StepActiveCol;
                }
            }
            else if (isFull || deposited >= 5d)
            {
                CurrentStageStep = 3;
                if (stageHeaderText != null) stageHeaderText.text = "AŞAMA 1 (3/4) · ÜSSE GÖTÜR & SAT";
                if (objectiveText != null)
                {
                    bool inside = boundBase != null && boundBase.IsHeroInsideBase;
                    double siloOre = boundBase != null ? boundBase.StoredBaseOre : 0d;
                    if (!inside)
                    {
                        objectiveText.text = "Çanta doldu! Ana Üsse gir [E], siloya boşalt ve SAT";
                    }
                    else if (carried >= 0.5d)
                    {
                        objectiveText.text = "4 Cam Siloya yaklaş/tıkla boşalt, ardından SAT!";
                    }
                    else
                    {
                        objectiveText.text = $"Siloda {siloOre:0} cevher hazır! Siloya Sol Tıkla veya Çantadan SAT";
                    }
                    objectiveText.color = PackFullCol;
                }
            }
            else if (hits > 0)
            {
                CurrentStageStep = 2;
                if (stageHeaderText != null) stageHeaderText.text = "AŞAMA 1 (2/4) · SIRT ÇANTANI DOLDUR";
                if (objectiveText != null)
                {
                    objectiveText.text = $"Ham damarları kazarak sırt çantanı doldur ({carried:0}/{maxCarry:0})";
                    objectiveText.color = StepActiveCol;
                }
            }
            else
            {
                CurrentStageStep = 1;
                if (stageHeaderText != null) stageHeaderText.text = "AŞAMA 1 (1/4) · MANUEL KEŞİF & İLK KAZI";
                if (objectiveText != null)
                {
                    objectiveText.text = "Bakır veya Demir damarına bakıp Sol Tık ile kazmayla vur";
                    objectiveText.color = StepActiveCol;
                }
            }
        }
    }
}
