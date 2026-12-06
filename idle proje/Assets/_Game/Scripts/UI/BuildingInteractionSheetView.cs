using AstroCore.Buildings;
using AstroCore.CameraInput;
using AstroCore.Characters;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Drones;
using AstroCore.Economy;
using AstroCore.Planets;
using AstroCore.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// Karakter bir binaya yaklaştığında veya oyuncu binaya dokunduğunda açılan
    /// modern Bina Detay, x1/x10/MAX Yükseltme, Lv.10/25/50 Çarpan Eşiği ve 2x Hızlandırma / Kalkış çekmecesi.
    /// </summary>
    public sealed class BuildingInteractionSheetView : MonoBehaviour
    {
        public static BuildingInteractionSheetView Instance { get; private set; }

        [Header("Kart Görsel Referansları")]
        [SerializeField] private GameObject cardRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text milestoneLabel;
        [SerializeField] private RectTransform milestoneFillRect;
        [SerializeField] private Button closeButton;

        [Header("x1 / x10 / MAX Seçici Butonları")]
        [SerializeField] private Button buy1Button;
        [SerializeField] private Image buy1Bg;
        [SerializeField] private Button buy10Button;
        [SerializeField] private Image buy10Bg;
        [SerializeField] private Button buyMaxButton;
        [SerializeField] private Image buyMaxBg;

        [Header("Ana Yükseltme ve İkincil Aksiyon Butonları")]
        [SerializeField] private Button primaryUpgradeButton;
        [SerializeField] private TMP_Text primaryUpgradeLabel;
        [SerializeField] private Button secondaryActionButton;
        [SerializeField] private TMP_Text secondaryActionLabel;

        private Transform heroTransform;
        private MiningStation[] allMines;
        private RefineryStation refinery;
        private LaunchpadStation launchpad;
        private DroneHub droneHub;
        private ColonyBaseController colonyBase;
        private IsometricCameraRig cameraRig;

        private Component activeTarget;
        private bool openedByManualClick;
        private Component dismissedProximityTarget;
        private int buyMode = 1; // 1 = x1, 10 = x10, 0 = MAX
        private Vector2 pointerDownPos;
        private bool pointerStartedOutsideUi;

        private const float StructureScale = 5f;

        private static readonly Color ModeActiveCol = new Color(0.18f, 0.78f, 0.98f, 0.96f);
        private static readonly Color ModeIdleCol = new Color(0.10f, 0.20f, 0.34f, 0.90f);

        public Component ActiveTarget => activeTarget;
        public bool IsCardVisible => cardRoot != null && cardRoot.activeSelf;

        private void Awake()
        {
            Instance = this;
            if (closeButton != null) closeButton.onClick.AddListener(CloseManual);
            if (buy1Button != null) buy1Button.onClick.AddListener(() => SetBuyMode(1));
            if (buy10Button != null) buy10Button.onClick.AddListener(() => SetBuyMode(10));
            if (buyMaxButton != null) buyMaxButton.onClick.AddListener(() => SetBuyMode(0));

            if (primaryUpgradeButton != null) primaryUpgradeButton.onClick.AddListener(OnPrimaryClicked);
            if (secondaryActionButton != null) secondaryActionButton.onClick.AddListener(OnSecondaryClicked);

            RefreshBuyModeButtons();
            if (cardRoot != null) cardRoot.SetActive(false);
        }

        private void OnEnable()
        {
            Instance = this;
            CacheSceneBuildings();
            EventBus.Subscribe<CurrencyChangedEvent>(OnCurrencyChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CurrencyChangedEvent>(OnCurrencyChanged);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void WireReferences(
            GameObject root,
            TMP_Text title,
            TMP_Text stats,
            TMP_Text mileLbl,
            RectTransform mileFill,
            Button closeBtn,
            Button b1, Image b1Img,
            Button b10, Image b10Img,
            Button bMax, Image bMaxImg,
            Button primaryBtn, TMP_Text primaryLbl,
            Button secondaryBtn, TMP_Text secondaryLbl)
        {
            cardRoot = root;
            titleText = title;
            statsText = stats;
            milestoneLabel = mileLbl;
            milestoneFillRect = mileFill;
            closeButton = closeBtn;
            buy1Button = b1; buy1Bg = b1Img;
            buy10Button = b10; buy10Bg = b10Img;
            buyMaxButton = bMax; buyMaxBg = bMaxImg;
            primaryUpgradeButton = primaryBtn; primaryUpgradeLabel = primaryLbl;
            secondaryActionButton = secondaryBtn; secondaryActionLabel = secondaryLbl;
        }

        private void Update()
        {
            if (UIManager.Instance != null && UIManager.Instance.CurrentScreen != UIScreenType.GameplayHUD)
            {
                if (cardRoot != null && cardRoot.activeSelf) cardRoot.SetActive(false);
                return;
            }

            EnsureHeroAndBuildings();
            HandleWorldTapSelection();
            HandleProximitySelection();

            if (activeTarget != null && cardRoot != null && cardRoot.activeSelf)
            {
                RefreshCardUI();
            }
        }

        public void InspectBuilding(Component building, bool manualClick = true)
        {
            if (building == null) return;
            activeTarget = building;
            openedByManualClick = manualClick;
            if (cardRoot != null && !cardRoot.activeSelf)
            {
                cardRoot.SetActive(true);
            }
            RefreshBuyModeButtons();
            RefreshCardUI();
        }

        private void CloseManual()
        {
            if (activeTarget != null && !openedByManualClick)
            {
                dismissedProximityTarget = activeTarget;
            }
            activeTarget = null;
            openedByManualClick = false;
            if (cardRoot != null) cardRoot.SetActive(false);
        }

        private void SetBuyMode(int mode)
        {
            buyMode = mode;
            RefreshBuyModeButtons();
            RefreshCardUI();
        }

        private void RefreshBuyModeButtons()
        {
            if (buy1Bg != null) buy1Bg.color = buyMode == 1 ? ModeActiveCol : ModeIdleCol;
            if (buy10Bg != null) buy10Bg.color = buyMode == 10 ? ModeActiveCol : ModeIdleCol;
            if (buyMaxBg != null) buyMaxBg.color = buyMode == 0 ? ModeActiveCol : ModeIdleCol;
        }

        private void HandleWorldTapSelection()
        {
            // 1. Şahıs (FPS) modunda sol tık kazma vurma aksiyonu içindir; tıklamayla kartı zorla açma
            if (cameraRig != null && cameraRig.IsFirstPerson) return;

            Pointer ptr = Pointer.current;
            if (ptr == null) return;

            if (ptr.press.wasPressedThisFrame)
            {
                pointerStartedOutsideUi = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
                pointerDownPos = ptr.position.ReadValue();
            }
            else if (ptr.press.wasReleasedThisFrame && pointerStartedOutsideUi)
            {
                Vector2 upPos = ptr.position.ReadValue();
                // Yalnızca kısa tıklamalarda (ekran sürükleme değilken) bina seç
                if ((upPos - pointerDownPos).sqrMagnitude <= 400f && Camera.main != null)
                {
                    Ray ray = Camera.main.ScreenPointToRay(upPos);
                    if (Physics.Raycast(ray, out RaycastHit hit, 1500f))
                    {
                        Component station = FindStationOnHit(hit.transform);
                        if (station != null)
                        {
                            dismissedProximityTarget = null;
                            InspectBuilding(station, manualClick: true);
                        }
                    }
                }
                pointerStartedOutsideUi = false;
            }
        }

        private void HandleProximitySelection()
        {
            if (heroTransform == null) return;

            Component nearest = FindNearestBuildingInProximity(heroTransform.position, out float nearestDist);

            if (dismissedProximityTarget != null && nearest != dismissedProximityTarget)
            {
                dismissedProximityTarget = null;
            }

            if (nearest != null && nearest != dismissedProximityTarget)
            {
                if (activeTarget == null || !openedByManualClick)
                {
                    if (activeTarget != nearest)
                    {
                        InspectBuilding(nearest, manualClick: false);
                    }
                }
            }
            else if (activeTarget != null && !openedByManualClick)
            {
                // Yakınlıkla açılan kart, karakter binadan uzaklaşınca otomatik kapanır
                float exitDist = GetProximityRadius(activeTarget) + 0.65f * StructureScale;
                Vector3 refPos = activeTarget is ColonyBaseController cb ? cb.ConsoleWorldPosition : activeTarget.transform.position;
                float curDist = PlanarDistance(heroTransform.position, refPos);
                if (curDist > exitDist || (activeTarget is ColonyBaseController cbOut && !cbOut.IsHeroInsideBase))
                {
                    activeTarget = null;
                    if (cardRoot != null) cardRoot.SetActive(false);
                }
            }
        }

        private Component FindNearestBuildingInProximity(Vector3 heroPos, out float bestDist)
        {
            Component best = null;
            bestDist = float.MaxValue;

            if (allMines != null)
            {
                for (int i = 0; i < allMines.Length; i++)
                {
                    if (allMines[i] == null) continue;
                    float d = PlanarDistance(heroPos, allMines[i].transform.position);
                    if (d <= 3.45f * StructureScale && d < bestDist) { bestDist = d; best = allMines[i]; }
                }
            }

            if (colonyBase != null)
            {
                // Ana Üs konsolu yalnızca üssün içindeyken hologram konsola yaklaşıldığında açılır
                if (colonyBase.IsHeroInsideBase)
                {
                    float dCons = PlanarDistance(heroPos, colonyBase.ConsoleWorldPosition);
                    if (dCons <= 1.85f * StructureScale && dCons < bestDist) { bestDist = dCons; best = colonyBase; }
                }
            }
            else
            {
                if (refinery != null)
                {
                    float d = PlanarDistance(heroPos, refinery.transform.position);
                    if (d <= 3.65f * StructureScale && d < bestDist) { bestDist = d; best = refinery; }
                }

                if (droneHub != null)
                {
                    float d = PlanarDistance(heroPos, droneHub.transform.position);
                    if (d <= 2.15f * StructureScale && d < bestDist) { bestDist = d; best = droneHub; }
                }
            }

            if (launchpad != null)
            {
                float d = PlanarDistance(heroPos, launchpad.transform.position);
                if (d <= 3.65f * StructureScale && d < bestDist) { bestDist = d; best = launchpad; }
            }

            return best;
        }

        private float GetProximityRadius(Component c)
        {
            if (c is ColonyBaseController) return 1.85f * StructureScale;
            if (c is DroneHub) return 2.15f * StructureScale;
            if (c is MiningStation) return 3.45f * StructureScale;
            return 3.65f * StructureScale;
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            return Vector3.Distance(a, b);
        }

        private static Component FindStationOnHit(Transform t)
        {
            Transform cur = t;
            while (cur != null)
            {
                if (cur.name == "FrontEnergyAirlockPortal" || cur.name == "DoorEntryPadTrigger" || cur.name == "InteriorExitPadTrigger")
                {
                    return null; // Kapı ve giriş/çıkış platformu tıklamaları ColonyBaseController kapı geçişini tetikler
                }
                if (cur.TryGetComponent<ColonyBaseController>(out var cb))
                {
                    return cb.IsHeroInsideBase ? cb : null;
                }
                if (cur.TryGetComponent<MiningStation>(out var m)) return m;
                if (cur.TryGetComponent<RefineryStation>(out var r)) return r;
                if (cur.TryGetComponent<LaunchpadStation>(out var l)) return l;
                if (cur.TryGetComponent<DroneHub>(out var h)) return h;
                cur = cur.parent;
            }
            return null;
        }

        private void SetBuyModeButtonsVisible(bool visible)
        {
            if (buy1Button != null && buy1Button.gameObject.activeSelf != visible) buy1Button.gameObject.SetActive(visible);
            if (buy10Button != null && buy10Button.gameObject.activeSelf != visible) buy10Button.gameObject.SetActive(visible);
            if (buyMaxButton != null && buyMaxButton.gameObject.activeSelf != visible) buyMaxButton.gameObject.SetActive(visible);
        }

        private void RefreshCardUI()
        {
            if (activeTarget == null) return;

            bool showBuyModes = !(activeTarget is MiningStation rawMine && !rawMine.HasAutomatedRig)
                                && !(activeTarget is DroneHub);
            SetBuyModeButtonsVisible(showBuyModes);

            if (activeTarget is ColonyBaseController baseCtrl)
            {
                if (titleText != null) titleText.text = $"ANA ÜS & 4 CAM SİLO DEPOSU  ·  LV.{baseCtrl.SiloStorageLevel}";
                if (statsText != null) statsText.text = $"Silo Deposu: <color=#58F5FF>{baseCtrl.StoredBaseOre:0} / {baseCtrl.MaxBaseSiloOre:0}</color>   |   Çantadaki Cevher: <color=#FFE066>{baseCtrl.CarriedPlayerOre:0} / {baseCtrl.MaxPlayerCarryOre:0}</color>";

                UpdateMilestoneBar(baseCtrl.SiloStorageLevel);
                var q = baseCtrl.GetSiloUpgradeQuote(buyMode);
                SetPrimaryButton($"▲ SİLO KAPASİTE (+{q.count})\n{q.cost.ToShortString()} Kredi", q.canAfford);

                if (baseCtrl.CarriedPlayerOre >= 1d)
                {
                    SetSecondaryButton($">> ÇANTAYI SİLOYA BOŞALT\n(+{baseCtrl.CarriedPlayerOre:0} Cevher)", true);
                }
                else if (baseCtrl.StoredBaseOre >= 1d)
                {
                    SetSecondaryButton($">> SİLOYU SAT & BAKİYEYE EKLE\n(+{baseCtrl.EstimatedSiloSellCredits:0} Kredi)", true);
                }
                else
                {
                    SetSecondaryButton(">> DRONE HANGARINI\nDETAYLI AÇ", true);
                }
            }
            else if (activeTarget is MiningStation mine)
            {
                string resName = mine.Resource != null ? mine.Resource.displayName : "Kristal Madeni";
                if (!mine.HasAutomatedRig)
                {
                    if (titleText != null) titleText.text = $"{resName.ToUpperInvariant()} - HAM DAMAR";
                    if (statsText != null) statsText.text = "Durum: <color=#D9A754>Elle Kazım (Kazma ile Vur)</color>  |  Otomasyon: <color=#8A99AA>Kurulmadı</color>";

                    if (milestoneLabel != null) milestoneLabel.text = "Otomatik Kazıcı kurulduğunda bu maden kendi kendine üretim yapmaya başlar.";
                    if (milestoneFillRect != null) milestoneFillRect.anchorMax = new Vector2(0f, 1f);

                    SetPrimaryButton($"+ OTOMATİK KAZICI KUR\n{mine.RigBuildCost.ToShortString()} Kredi", mine.CanAffordAutomatedRig());
                    bool inFps = cameraRig != null && cameraRig.IsFirstPerson;
                    SetSecondaryButton(inFps ? ">> KAZMAYA DEVAM\n(Sol Tık ile Vur)" : ">> 1. ŞAHIS KAZI\n(Crosshair Modu)", true);
                }
                else
                {
                    if (titleText != null) titleText.text = $"{resName.ToUpperInvariant()} - LV.{mine.Level}";
                    if (statsText != null) statsText.text = $"Otomatik Kazım: <color=#58F5FF>{mine.ProductionPerSecond:0.0}/sn</color>  |  Depo: <color=#D9A754>{mine.StoredOre.ToShortString()} / {mine.MaxCapacity.ToShortString()}</color>";

                    UpdateMilestoneBar(mine.Level);
                    var q = mine.GetUpgradeQuote(buyMode);
                    SetPrimaryButton($"▲ YÜKSELT (+{q.count})\n{q.cost.ToShortString()} Kredi", q.canAfford);
                    SetSecondaryButton(
                        mine.IsOvercharged ? $">> 2X AKTİF ({mine.OverchargeRemainingSeconds:0}s)" : ">> 2X HIZLANDIR\n(10 Saniye)",
                        true);
                }
            }
            else if (activeTarget is RefineryStation refSt)
            {
                if (titleText != null) titleText.text = $"PLAZMA RAFİNERİSİ  ·  LV.{refSt.Level}";
                if (statsText != null) statsText.text = $"İşleme Hızı: <color=#FFB84D>{refSt.ProcessRatePerSecond:0.0}/sn</color>   |   İşlenmiş Değer: <color=#64FF9B>{refSt.ProcessedValueBuffer.ToShortString()}</color>";

                UpdateMilestoneBar(refSt.Level);
                var q = refSt.GetUpgradeQuote(buyMode);
                SetPrimaryButton($"▲ YÜKSELT (+{q.count})\n{q.cost.ToShortString()} Kredi", q.canAfford);
                SetSecondaryButton(
                    refSt.IsOvercharged ? $">> 2X AKTİF ({refSt.OverchargeRemainingSeconds:0}s)" : ">> 2X HIZLANDIR\n(10 Saniye)",
                    true);
            }
            else if (activeTarget is LaunchpadStation padSt)
            {
                if (titleText != null) titleText.text = $"KARGO ROKETİ RAMPASI  ·  LV.{padSt.Level}";
                if (statsText != null) statsText.text = $"Yüklü Kargo: <color=#64FF9B>{padSt.LoadedCargoValue.ToShortString()}</color> / {padSt.MaxCargoValueCapacity.ToShortString()} Kredi";

                UpdateMilestoneBar(padSt.Level);
                var q = padSt.GetUpgradeQuote(buyMode);
                SetPrimaryButton($"▲ KAPASİTE (+{q.count})\n{q.cost.ToShortString()} Kredi", q.canAfford);

                bool warpReady = PlanetManager.Instance != null && PlanetManager.Instance.IsActivePlanetLaunchReady();
                if (warpReady)
                {
                    SetSecondaryButton("▲ SONRAKİ GEZEGENE\nWARP İLE UÇ!", true);
                }
                else if (padSt.CurrentState == LaunchpadStation.RocketState.Loading && padSt.LoadedCargoValue > BigNumber.Zero)
                {
                    SetSecondaryButton("▲ ROKETİ ŞİMDİ\nYÖRÜNGEYE FIRLAT", true);
                }
                else
                {
                    SetSecondaryButton(">> GALAKSİ\nHARİTASINI AÇ", true);
                }
            }
            else if (activeTarget is DroneHub)
            {
                int lvl = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetLevel(UpgradeCategory.DroneHangar) : 1;
                int drones = UpgradeManager.Instance != null ? UpgradeManager.Instance.ActiveDroneTargetCount : 2;
                BigNumber cost = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetNextCost(UpgradeCategory.DroneHangar, 1) : new BigNumber(120);
                bool canAfford = UpgradeManager.Instance != null && UpgradeManager.Instance.CanPurchase(UpgradeCategory.DroneHangar, 1);

                if (titleText != null) titleText.text = $"MERKEZ KOMUTA & HANGAR  ·  LV.{lvl}";
                if (statsText != null) statsText.text = $"Aktif Otonom Filo: <color=#58F5FF>{drones} Drone</color>   |   Kazım Çarpanı: <color=#64FF9B>x{(UpgradeManager.Instance != null ? UpgradeManager.Instance.MiningSpeedMultiplier : 1f):0.00}</color>";

                UpdateMilestoneBar(lvl);
                SetPrimaryButton($"+ YENİ DRONE ÜRET\n{cost.ToShortString()} Kredi", canAfford);
                SetSecondaryButton(">> DRONE HANGARINI\nDETAYLI AÇ", true);
            }
        }

        private void UpdateMilestoneBar(int level)
        {
            BuildingConfigSO.GetNextMilestoneInfo(level, out _, out int nextM, out float ratio);
            double curMult = BuildingConfigSO.GetMilestoneMultiplier(level);
            if (milestoneLabel != null)
            {
                milestoneLabel.text = $"Sonraki x2 Hız Eşiği: Lv.{level} / {nextM}  (Aktif Çarpan: x{curMult:0})";
            }
            if (milestoneFillRect != null)
            {
                milestoneFillRect.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            }
        }

        private void SetPrimaryButton(string text, bool interactable)
        {
            if (primaryUpgradeLabel != null) primaryUpgradeLabel.text = text;
            if (primaryUpgradeButton != null) primaryUpgradeButton.interactable = interactable;
        }

        private void SetSecondaryButton(string text, bool interactable)
        {
            if (secondaryActionLabel != null) secondaryActionLabel.text = text;
            if (secondaryActionButton != null) secondaryActionButton.interactable = interactable;
        }

        private void OnPrimaryClicked()
        {
            bool upgraded = false;
            if (activeTarget is ColonyBaseController baseCtrl)
            {
                upgraded = baseCtrl.TryUpgradeSilos(buyMode);
            }
            else if (activeTarget is MiningStation mine)
            {
                upgraded = mine.HasAutomatedRig ? mine.TryUpgrade(buyMode) : mine.TryBuildAutomatedRig();
            }
            else if (activeTarget is RefineryStation refSt)
            {
                upgraded = refSt.TryUpgrade(buyMode);
            }
            else if (activeTarget is LaunchpadStation padSt)
            {
                upgraded = padSt.TryUpgrade(buyMode);
            }
            else if (activeTarget is DroneHub && UpgradeManager.Instance != null)
            {
                upgraded = UpgradeManager.Instance.TryPurchaseUpgrade(UpgradeCategory.DroneHangar, 1);
            }

            if (upgraded)
            {
                SaveManager.Instance?.SaveNow();
                RefreshCardUI();
            }
        }

        private void OnSecondaryClicked()
        {
            if (activeTarget is ColonyBaseController baseCtrl)
            {
                if (baseCtrl.CarriedPlayerOre >= 1d)
                {
                    baseCtrl.DepositAllCarriedOreNow();
                    RefreshCardUI();
                }
                else if (baseCtrl.StoredBaseOre >= 1d)
                {
                    baseCtrl.SellAndProcessStoredSiloOre();
                    RefreshCardUI();
                }
                else
                {
                    UIManager.Instance?.ShowScreen(UIScreenType.Hangar);
                }
            }
            else if (activeTarget is MiningStation mine)
            {
                if (!mine.HasAutomatedRig)
                {
                    if (cameraRig != null && !cameraRig.IsFirstPerson)
                    {
                        cameraRig.SetFirstPerson(true);
                    }
                    CloseManual();
                }
                else
                {
                    mine.ActivateOvercharge(10f);
                    RefreshCardUI();
                }
            }
            else if (activeTarget is RefineryStation refSt)
            {
                refSt.ActivateOvercharge(10f);
                RefreshCardUI();
            }
            else if (activeTarget is LaunchpadStation padSt)
            {
                if (PlanetManager.Instance != null && PlanetManager.Instance.IsActivePlanetLaunchReady())
                {
                    PlanetManager.Instance.TryLaunchToNextPlanet();
                    RefreshCardUI();
                }
                else if (!padSt.ForceImmediateLaunch())
                {
                    UIManager.Instance?.ShowScreen(UIScreenType.GalaxyMap);
                }
            }
            else if (activeTarget is DroneHub)
            {
                UIManager.Instance?.ShowScreen(UIScreenType.Hangar);
            }
        }

        private void OnCurrencyChanged(CurrencyChangedEvent _)
        {
            if (IsCardVisible) RefreshCardUI();
        }

        private void EnsureHeroAndBuildings()
        {
            if (heroTransform == null)
            {
                var loco = FindAnyObjectByType<ColonyHeroLocomotion>();
                if (loco != null)
                {
                    heroTransform = loco.transform;
                }
                else
                {
                    GameObject spawn = GameObject.Find("ColonyHeroSpawnPoint");
                    if (spawn != null) heroTransform = spawn.transform;
                }
            }
            if (allMines == null || allMines.Length == 0 || refinery == null || launchpad == null)
            {
                CacheSceneBuildings();
            }
        }

        private void CacheSceneBuildings()
        {
            allMines = FindObjectsByType<MiningStation>();
            refinery = FindAnyObjectByType<RefineryStation>();
            launchpad = FindAnyObjectByType<LaunchpadStation>();
            droneHub = FindAnyObjectByType<DroneHub>();
            colonyBase = FindAnyObjectByType<ColonyBaseController>();
            cameraRig = FindAnyObjectByType<IsometricCameraRig>();
        }
    }
}
