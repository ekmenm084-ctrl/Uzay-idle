using AstroCore.Buildings;
using AstroCore.Core;
using AstroCore.Drones;
using AstroCore.Economy;
using AstroCore.Planets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// Binaların üzerinde kameraya dönük (Billboard) olarak duran 3D Dünya Üstü (World-Space)
    /// seviye, doluluk çubuğu ve durum ("DEPO DOLU!", "⚡ 2X HIZ!", "🚀 HAZIR!") göstergesi.
    /// </summary>
    public sealed class BuildingWorldStatusUI : MonoBehaviour
    {
        [SerializeField] private Canvas worldCanvas;
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private RectTransform fillBarRect;
        [SerializeField] private Image fillBarImage;

        [Header("Bağlı İstasyon ( Otomatik Algılanır )")]
        [SerializeField] private MiningStation miningStation;
        [SerializeField] private RefineryStation refineryStation;
        [SerializeField] private LaunchpadStation launchpadStation;
        [SerializeField] private DroneHub droneHub;
        [SerializeField] private ColonyBaseController colonyBase;
        [SerializeField] private string customDisplayTitle;

        private Camera mainCam;

        private void Awake()
        {
            ResolveTargetComponents();
        }

        public void WireReferences(
            Canvas canvas,
            TMP_Text header,
            TMP_Text status,
            RectTransform fillRect,
            Image fillImg,
            string titleOverride = "")
        {
            worldCanvas = canvas;
            headerText = header;
            statusText = status;
            fillBarRect = fillRect;
            fillBarImage = fillImg;
            customDisplayTitle = titleOverride;
            ResolveTargetComponents();
        }

        private void LateUpdate()
        {
            bool visible = UIManager.Instance == null
                || UIManager.Instance.CurrentScreen == UIScreenType.GameplayHUD
                || UIManager.Instance.CurrentScreen == UIScreenType.Pause;

            // Oyuncu ana üssün içine girdiğinde üst çatı etiketi gizlenir ki Resim 3 kesit görüntüsü tertemiz kalsın
            if (visible && colonyBase != null && colonyBase.IsHeroInsideBase)
            {
                visible = false;
            }

            if (mainCam == null) mainCam = Camera.main;

            // Kürenin arka yarımküresinde (kameradan öteye bakan yüzeyde) kalan bina etiketlerini gizle
            if (visible && mainCam != null)
            {
                Vector3 stationUp = transform.parent != null
                    ? SphericalPlanetMath.GetSurfaceNormal(transform.parent.position)
                    : SphericalPlanetMath.GetSurfaceNormal(transform.position);

                if (Vector3.Dot(stationUp, mainCam.transform.forward) > 0.12f)
                {
                    visible = false;
                }
                else if (!mainCam.orthographic && Vector3.Distance(mainCam.transform.position, transform.position) > 195f)
                {
                    visible = false;
                }
            }

            if (worldCanvas != null && worldCanvas.enabled != visible)
            {
                worldCanvas.enabled = visible;
            }
            if (!visible) return;

            if (mainCam != null)
            {
                transform.rotation = mainCam.transform.rotation;
                float targetScale = mainCam.orthographic ? 0.0112f : 0.0074f;
                transform.localScale = Vector3.one * targetScale;
            }

            RefreshContent();
        }

        private void RefreshContent()
        {
            float fill = 0f;
            Color barCol = new Color(0.18f, 0.88f, 1.00f, 1f);

            if (miningStation != null)
            {
                string title = !string.IsNullOrEmpty(customDisplayTitle)
                    ? customDisplayTitle
                    : (miningStation.Resource != null ? miningStation.Resource.displayName : "Maden Kuyusu");

                if (!miningStation.HasAutomatedRig)
                {
                    if (headerText != null) headerText.text = $"{title} · Ham Damar";
                    fill = 0f;
                    barCol = new Color(1.00f, 0.70f, 0.24f, 1f);
                    if (statusText != null) statusText.text = $"Kazma ile Kaz · Kazıcı Kur: {miningStation.RigBuildCost.ToShortString()} Cr";
                }
                else
                {
                    if (headerText != null) headerText.text = $"{title} · Lv.{miningStation.Level}";
                    fill = miningStation.FillRatio;

                    if (miningStation.IsOvercharged)
                    {
                        barCol = new Color(0.25f, 1.00f, 0.58f, 1f);
                        if (statusText != null) statusText.text = $">> 2X HIZ ({miningStation.OverchargeRemainingSeconds:0}s) · {miningStation.ProductionPerSecond:0.0}/sn";
                    }
                    else if (miningStation.IsStorageFull)
                    {
                        barCol = new Color(1.00f, 0.42f, 0.28f, 1f);
                        if (statusText != null) statusText.text = "DEPO DOLU!";
                    }
                    else
                    {
                        if (statusText != null) statusText.text = $"{miningStation.StoredOre.ToShortString()} / {miningStation.MaxCapacity.ToShortString()} ({miningStation.ProductionPerSecond:0.0}/sn)";
                    }
                }
            }
            else if (refineryStation != null)
            {
                if (headerText != null) headerText.text = $"Plazma Rafineri · Lv.{refineryStation.Level}";
                fill = refineryStation.BufferFillRatio;
                barCol = refineryStation.IsOvercharged
                    ? new Color(0.25f, 1.00f, 0.58f, 1f)
                    : new Color(1.00f, 0.62f, 0.20f, 1f);

                if (statusText != null)
                {
                    statusText.text = refineryStation.IsOvercharged
                        ? $">> 2X İŞLEME ({refineryStation.OverchargeRemainingSeconds:0}s)"
                        : $"İşleme: {refineryStation.ProcessRatePerSecond:0.0}/sn · Stok: {refineryStation.ProcessedValueBuffer.ToShortString()}";
                }
            }
            else if (launchpadStation != null)
            {
                if (headerText != null) headerText.text = $"Kargo Roketi · Lv.{launchpadStation.Level}";
                fill = launchpadStation.CargoFillRatio;
                bool warpReady = PlanetManager.Instance != null && PlanetManager.Instance.IsActivePlanetLaunchReady();

                if (launchpadStation.CurrentState == LaunchpadStation.RocketState.Launching)
                {
                    fill = 1f;
                    barCol = new Color(1.00f, 0.80f, 0.22f, 1f);
                    if (statusText != null) statusText.text = "▲ YÖRÜNGEYE İHRAÇ!";
                }
                else if (warpReady)
                {
                    barCol = new Color(0.22f, 0.98f, 0.56f, 1f);
                    if (statusText != null) statusText.text = $"Kargo: {launchpadStation.LoadedCargoValue.ToShortString()} · GEZEGEN %100!";
                }
                else
                {
                    barCol = new Color(0.32f, 0.78f, 1.00f, 1f);
                    if (statusText != null) statusText.text = $"Kargo: {launchpadStation.LoadedCargoValue.ToShortString()} / {launchpadStation.MaxCargoValueCapacity.ToShortString()}";
                }
            }
            else if (colonyBase != null)
            {
                if (headerText != null) headerText.text = $"Ana Üs & Silolar · Lv.{colonyBase.SiloStorageLevel}";
                fill = colonyBase.SiloFillRatio;
                barCol = new Color(0.24f, 0.96f, 0.88f, 1f);
                if (statusText != null)
                {
                    statusText.text = colonyBase.CarriedPlayerOre >= 0.5d
                        ? $"Silo: {colonyBase.StoredBaseOre:0}/{colonyBase.MaxBaseSiloOre:0} · Çanta: {colonyBase.CarriedPlayerOre:0}"
                        : $"4 Cam Silo Deposu: {colonyBase.StoredBaseOre:0} / {colonyBase.MaxBaseSiloOre:0}";
                }
            }
            else if (droneHub != null)
            {
                int droneLvl = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetLevel(UpgradeCategory.DroneHangar) : 1;
                int targetDrones = UpgradeManager.Instance != null ? UpgradeManager.Instance.ActiveDroneTargetCount : 2;
                if (headerText != null) headerText.text = $"Komuta & Hangar · Lv.{droneLvl}";
                fill = Mathf.Clamp01(targetDrones / 6f);
                barCol = new Color(0.28f, 0.92f, 1.00f, 1f);
                if (statusText != null) statusText.text = $"Aktif Filo: {targetDrones} Otonom Drone";
            }

            if (fillBarRect != null)
            {
                fillBarRect.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
            }
            if (fillBarImage != null)
            {
                fillBarImage.color = barCol;
            }
        }

        private void ResolveTargetComponents()
        {
            Transform p = transform.parent != null ? transform.parent : transform;
            if (miningStation == null) miningStation = p.GetComponent<MiningStation>();
            if (refineryStation == null) refineryStation = p.GetComponent<RefineryStation>();
            if (launchpadStation == null) launchpadStation = p.GetComponent<LaunchpadStation>();
            if (droneHub == null) droneHub = p.GetComponent<DroneHub>();
            if (colonyBase == null) colonyBase = p.GetComponent<ColonyBaseController>();
        }
    }
}
