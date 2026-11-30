using System;
using AstroCore.CameraInput;
using AstroCore.Characters;
using AstroCore.Core;
using AstroCore.Economy;
using UnityEngine;

namespace AstroCore.Buildings
{
    /// <summary>
    /// İçine girilebilen, 4 şeffaf cam siloda cevher depolayan, konveyör bantlı,
    /// hologram konsollu ve çatısında otonom drone iniş pisti bulunan Ana Koloni Üssü kontrolcüsü.
    /// </summary>
    public sealed class ColonyBaseController : MonoBehaviour
    {
        public static ColonyBaseController Instance { get; private set; }

        [Header("Dış Kabuk (Kesit / Cutaway) ve Kapı Referansları")]
        [SerializeField] private GameObject exteriorCutawayGroup;
        [SerializeField] private GameObject interiorCutawayWallsGroup;
        [SerializeField] private Transform doorLeftWing;
        [SerializeField] private Transform doorRightWing;
        [SerializeField] private Transform doorwayAnchor;
        [SerializeField] private Transform interiorConsoleAnchor;
        [SerializeField] private Transform siloClusterAnchor;
        [SerializeField] private Transform rooftopHelipadDropPoint;

        [Header("4 Cam Silo İçindeki Dinamik Cevher Yığınları")]
        [SerializeField] private Transform[] siloOrePiles = Array.Empty<Transform>();

        [Header("Hareketli Konveyör Cevher Parçaları")]
        [SerializeField] private Transform[] intakeConveyorItems = Array.Empty<Transform>();
        [SerializeField] private Transform[] outputConveyorItems = Array.Empty<Transform>();

        [Header("İç Mekan Sınırları (Üs Yerel Koordinatı)")]
        [SerializeField] private Vector2 interiorMinXZ = new Vector2(-3.75f, -2.35f);
        [SerializeField] private Vector2 interiorMaxXZ = new Vector2( 3.75f,  3.55f);
        [SerializeField] private float exteriorCameraOrthoSize = 10.8f;
        [SerializeField] private float interiorCameraOrthoSize = 6.9f;

        private Transform heroTransform;
        private IsometricCameraRig cameraRig;
        private RefineryStation linkedRefinery;
        private MiningStation[] sceneMines;

        private float doorOpenRatio;
        private Vector3 doorLeftClosedPos;
        private Vector3 doorRightClosedPos;
        private bool doorPositionsInitialized;

        private double carriedPlayerOre;
        private double storedBaseOre = 35d;
        private int siloStorageLevel = 1;
        private float harvestTickTimer;
        private float depositTickTimer;
        private float conveyorPhase;

        public bool IsHeroInsideBase { get; private set; }
        public double CarriedPlayerOre => carriedPlayerOre;
        public double MaxPlayerCarryOre => 40d + (siloStorageLevel - 1) * 20d;
        public double StoredBaseOre => storedBaseOre;
        public double MaxBaseSiloOre => 250d * Math.Pow(1.22d, siloStorageLevel - 1);
        public int SiloStorageLevel => siloStorageLevel;
        public float SiloFillRatio => Mathf.Clamp01((float)(storedBaseOre / Math.Max(1d, MaxBaseSiloOre)));

        public Vector3 ConsoleWorldPosition => interiorConsoleAnchor != null
            ? interiorConsoleAnchor.position
            : transform.TransformPoint(new Vector3(1.75f, 0.25f, -1.15f));

        public Vector3 HelipadDropWorldPosition => rooftopHelipadDropPoint != null
            ? rooftopHelipadDropPoint.position
            : transform.TransformPoint(new Vector3(1.95f, 3.05f, 0.65f));

        public event Action OnBaseStateChanged;

        private void Awake()
        {
            Instance = this;
            CacheInitialDoorPositions();
        }

        private void OnEnable()
        {
            Instance = this;
            EventBus.Subscribe<OreDeliveredEvent>(OnDroneOreDelivered);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<OreDeliveredEvent>(OnDroneOreDelivered);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void WireReferences(
            GameObject cutawayRoofAndWalls,
            GameObject cutawayInteriorWalls,
            Transform leftDoor,
            Transform rightDoor,
            Transform doorCenter,
            Transform consoleSpot,
            Transform siloSpot,
            Transform helipadPoint,
            Transform[] orePiles,
            Transform[] convIn,
            Transform[] convOut,
            RefineryStation refinery)
        {
            exteriorCutawayGroup = cutawayRoofAndWalls;
            interiorCutawayWallsGroup = cutawayInteriorWalls;
            doorLeftWing = leftDoor;
            doorRightWing = rightDoor;
            doorwayAnchor = doorCenter;
            interiorConsoleAnchor = consoleSpot;
            siloClusterAnchor = siloSpot;
            rooftopHelipadDropPoint = helipadPoint;
            siloOrePiles = orePiles ?? Array.Empty<Transform>();
            intakeConveyorItems = convIn ?? Array.Empty<Transform>();
            outputConveyorItems = convOut ?? Array.Empty<Transform>();
            linkedRefinery = refinery;
            doorPositionsInitialized = false;
            CacheInitialDoorPositions();
        }

        private void Update()
        {
            EnsureReferences();
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdateDoorwayAndCutaway(dt);
            UpdatePlayerMiningAndSiloDeposit(dt);
            AnimateConveyorsAndSiloFill(dt);
        }

        private void UpdateDoorwayAndCutaway(float dt)
        {
            if (heroTransform == null) return;

            Vector3 localHero = transform.InverseTransformPoint(heroTransform.position);
            bool insideNow = localHero.x >= interiorMinXZ.x && localHero.x <= interiorMaxXZ.x
                          && localHero.z >= interiorMinXZ.y && localHero.z <= interiorMaxXZ.y;

            if (insideNow != IsHeroInsideBase)
            {
                IsHeroInsideBase = insideNow;
                if (cameraRig != null && !cameraRig.IsFirstPerson)
                {
                    cameraRig.SetDesiredZoom(IsHeroInsideBase ? interiorCameraOrthoSize : exteriorCameraOrthoSize);
                }
                OnBaseStateChanged?.Invoke();
            }

            // İzometrik bakışta üssün içindeyken çatı ve ön duvarlar kesit (cutaway) olarak gizlenir (Resim 3!),
            // 1. şahıs bakışta veya dışarıdayken tam kubbeli üs görünür (Resim 1 & 2!).
            bool showFullExteriorShell = !IsHeroInsideBase || (cameraRig != null && cameraRig.IsFirstPerson);
            if (exteriorCutawayGroup != null && exteriorCutawayGroup.activeSelf != showFullExteriorShell)
            {
                exteriorCutawayGroup.SetActive(showFullExteriorShell);
            }
            if (interiorCutawayWallsGroup != null && interiorCutawayWallsGroup.activeSelf == showFullExteriorShell)
            {
                // İç mekan kesit duvarları içerideyken (veya 1. şahıstayken) görünür; dışarıdan bakarken kubbe silüetini bozmaz!
                interiorCutawayWallsGroup.SetActive(!showFullExteriorShell || IsHeroInsideBase);
            }

            // Ön enerji kapısı: karakter kapıya 3.0m yaklaştığında X-kanatları iki yana kayarak açılır
            Vector3 doorWorld = doorwayAnchor != null ? doorwayAnchor.position : transform.TransformPoint(new Vector3(-0.20f, 0.2f, -2.55f));
            float distToDoor = Vector2.Distance(new Vector2(heroTransform.position.x, heroTransform.position.z), new Vector2(doorWorld.x, doorWorld.z));
            float targetOpen = distToDoor <= 3.05f ? 1f : 0f;
            doorOpenRatio = Mathf.MoveTowards(doorOpenRatio, targetOpen, dt * 3.8f);

            CacheInitialDoorPositions();
            if (doorLeftWing != null)
            {
                doorLeftWing.localPosition = doorLeftClosedPos + Vector3.left * (1.08f * doorOpenRatio);
            }
            if (doorRightWing != null)
            {
                doorRightWing.localPosition = doorRightClosedPos + Vector3.right * (1.08f * doorOpenRatio);
            }
        }

        private void UpdatePlayerMiningAndSiloDeposit(float dt)
        {
            if (heroTransform == null) return;

            // 1. Karakter maden kuyularının yakınındayken çantasına cevher toplar
            if (carriedPlayerOre < MaxPlayerCarryOre && sceneMines != null)
            {
                for (int i = 0; i < sceneMines.Length; i++)
                {
                    MiningStation m = sceneMines[i];
                    if (m == null || !m.IsUnlocked) continue;
                    float d = Vector2.Distance(
                        new Vector2(heroTransform.position.x, heroTransform.position.z),
                        new Vector2(m.transform.position.x, m.transform.position.z));

                    if (d <= 3.55f)
                    {
                        harvestTickTimer += dt;
                        if (harvestTickTimer >= 0.25f)
                        {
                            harvestTickTimer = 0f;
                            double room = MaxPlayerCarryOre - carriedPlayerOre;
                            double gather = Math.Min(room, Math.Max(2d, m.ProductionPerSecond * 0.65d));
                            BigNumber pulled = m.ExtractOre(new BigNumber(gather));
                            double gained = Math.Max(1.5d, pulled.ToDouble());
                            carriedPlayerOre = Math.Min(MaxPlayerCarryOre, carriedPlayerOre + gained);
                            OnBaseStateChanged?.Invoke();
                        }
                        break;
                    }
                }
            }

            // 2. Karakter üssün içine girip Cam Silolara veya Hologram Konsola yaklaştığında cevheri silolara depolar!
            if (IsHeroInsideBase && carriedPlayerOre > 0.05d)
            {
                Vector3 siloPos = siloClusterAnchor != null ? siloClusterAnchor.position : transform.TransformPoint(new Vector3(-0.20f, 0.2f, 0.55f));
                Vector3 consPos = ConsoleWorldPosition;
                float dSilo = Vector2.Distance(new Vector2(heroTransform.position.x, heroTransform.position.z), new Vector2(siloPos.x, siloPos.z));
                float dCons = Vector2.Distance(new Vector2(heroTransform.position.x, heroTransform.position.z), new Vector2(consPos.x, consPos.z));

                if (dSilo <= 2.95f || dCons <= 2.45f)
                {
                    depositTickTimer += dt;
                    if (depositTickTimer >= 0.18f)
                    {
                        depositTickTimer = 0f;
                        DepositCarriedOreBatch(Math.Min(carriedPlayerOre, 12d));
                    }
                }
            }
        }

        public int DepositAllCarriedOreNow()
        {
            if (carriedPlayerOre <= 0.1d) return 0;
            int deposited = Mathf.Max(1, Mathf.RoundToInt((float)carriedPlayerOre));
            DepositCarriedOreBatch(carriedPlayerOre);
            return deposited;
        }

        public int SellAndProcessStoredSiloOre()
        {
            if (storedBaseOre < 1d || EconomyManager.Instance == null) return 0;
            double amount = storedBaseOre;
            storedBaseOre = 0d;

            BigNumber creditReward = new BigNumber(Math.Round(amount * 14d));
            EconomyManager.Instance.AddCurrency(CurrencyType.GalacticCredits, creditReward);
            if (amount >= 15d)
            {
                EconomyManager.Instance.AddCurrency(CurrencyType.CrystalShards, new BigNumber(Math.Max(1d, Math.Floor(amount / 15d))));
            }
            OnBaseStateChanged?.Invoke();
            return Mathf.RoundToInt((float)amount);
        }

        public (int count, BigNumber cost, bool canAfford) GetSiloUpgradeQuote(int requestedCount)
        {
            const double baseCost = 55d;
            const float growth = 1.18f;
            BigNumber bal = EconomyManager.Instance != null
                ? EconomyManager.Instance.GetBalance(CurrencyType.GalacticCredits)
                : BigNumber.Zero;

            int cnt = requestedCount <= 0
                ? Mathf.Max(1, CostCalculator.GetMaxAffordableCount(baseCost, growth, siloStorageLevel, bal))
                : requestedCount;

            BigNumber cost = CostCalculator.GetBulkCost(baseCost, growth, siloStorageLevel, cnt);
            return (cnt, cost, bal >= cost);
        }

        public bool TryUpgradeSilos(int requestedCount)
        {
            if (EconomyManager.Instance == null) return false;
            var q = GetSiloUpgradeQuote(requestedCount);
            if (!q.canAfford || q.count <= 0) return false;
            if (!EconomyManager.Instance.TrySpend(CurrencyType.GalacticCredits, q.cost)) return false;

            siloStorageLevel += q.count;
            if (linkedRefinery != null)
            {
                linkedRefinery.SetLevel(siloStorageLevel);
            }
            OnBaseStateChanged?.Invoke();
            return true;
        }

        private void DepositCarriedOreBatch(double amount)
        {
            if (amount <= 0d) return;
            carriedPlayerOre = Math.Max(0d, carriedPlayerOre - amount);
            storedBaseOre = Math.Min(MaxBaseSiloOre, storedBaseOre + amount);

            if (EconomyManager.Instance != null)
            {
                // Kişisel teslimat anında kredi bonusu kazandırır
                EconomyManager.Instance.AddCurrency(CurrencyType.GalacticCredits, new BigNumber(Math.Max(5d, Math.Round(amount * 8d))));
            }
            OnBaseStateChanged?.Invoke();
        }

        private void OnDroneOreDelivered(OreDeliveredEvent evt)
        {
            storedBaseOre = Math.Min(MaxBaseSiloOre, storedBaseOre + Math.Max(1d, evt.Amount.ToDouble() * 0.65d));
            OnBaseStateChanged?.Invoke();
        }

        private void AnimateConveyorsAndSiloFill(float dt)
        {
            conveyorPhase = Mathf.Repeat(conveyorPhase + dt * 0.55f, 1f);

            // 4 Cam Silodaki 3D cevher yığınlarının doluluk yüksekliği
            float baseFill = Mathf.Lerp(0.28f, 1.02f, SiloFillRatio);
            for (int i = 0; i < siloOrePiles.Length; i++)
            {
                if (siloOrePiles[i] == null) continue;
                float offset = (i % 2 == 0) ? 0.05f : -0.04f;
                float targetY = Mathf.Clamp(baseFill + offset, 0.22f, 1.05f);
                Vector3 cur = siloOrePiles[i].localScale;
                siloOrePiles[i].localScale = new Vector3(1f, Mathf.Lerp(cur.y, targetY, dt * 5f), 1f);
            }

            // Giriş konveyör bandı (sol önden silolara doğru kayar)
            for (int i = 0; i < intakeConveyorItems.Length; i++)
            {
                if (intakeConveyorItems[i] == null) continue;
                float t = Mathf.Repeat(conveyorPhase + i * (1f / Mathf.Max(1, intakeConveyorItems.Length)), 1f);
                intakeConveyorItems[i].localPosition = new Vector3(0f, 0.19f, Mathf.Lerp(-0.62f, 0.62f, t));
            }

            // Çıkış konveyör bandı (silolardan sağ-arka çıkışa doğru kayar)
            for (int i = 0; i < outputConveyorItems.Length; i++)
            {
                if (outputConveyorItems[i] == null) continue;
                float t = Mathf.Repeat(conveyorPhase + i * (1f / Mathf.Max(1, outputConveyorItems.Length)), 1f);
                outputConveyorItems[i].localPosition = new Vector3(0f, 0.19f, Mathf.Lerp(-0.58f, 0.58f, t));
            }
        }

        private void CacheInitialDoorPositions()
        {
            if (doorPositionsInitialized) return;
            if (doorLeftWing != null) doorLeftClosedPos = doorLeftWing.localPosition;
            if (doorRightWing != null) doorRightClosedPos = doorRightWing.localPosition;
            if (doorLeftWing != null || doorRightWing != null) doorPositionsInitialized = true;
        }

        private void EnsureReferences()
        {
            if (heroTransform == null)
            {
                var loco = FindAnyObjectByType<ColonyHeroLocomotion>();
                if (loco != null) heroTransform = loco.transform;
            }
            if (cameraRig == null)
            {
                cameraRig = FindAnyObjectByType<IsometricCameraRig>();
            }
            if (linkedRefinery == null)
            {
                linkedRefinery = FindAnyObjectByType<RefineryStation>();
            }
            if (sceneMines == null || sceneMines.Length == 0)
            {
                sceneMines = FindObjectsByType<MiningStation>();
            }
        }
    }
}
