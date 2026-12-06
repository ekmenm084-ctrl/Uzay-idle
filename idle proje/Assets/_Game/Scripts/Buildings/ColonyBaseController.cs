using System;
using AstroCore.CameraInput;
using AstroCore.Characters;
using AstroCore.Core;
using AstroCore.Economy;
using AstroCore.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AstroCore.Buildings
{
    /// <summary>
    /// İçine girilebilen, kapısıyla etkileşime girildiğinde veya kapıdan yüründüğünde
    /// dış kabuğu kesit (cutaway) moduna açıp 4 şeffaf cam cevher silosunu, konveyör bantları
    /// ve kavisli hologram konsolu gösteren Ana Koloni Üssü kontrolcüsü.
    /// </summary>
    public sealed class ColonyBaseController : MonoBehaviour
    {
        public static ColonyBaseController Instance { get; private set; }

        [Header("Dış Kabuk (Kesit / Cutaway) ve Kapı Referansları")]
        [SerializeField] private GameObject exteriorCutawayGroup;
        [SerializeField] private GameObject interiorCutawayWallsGroup;
        [SerializeField] private Transform doorLeftWing;
        [SerializeField] private Transform doorRightWing;
        [SerializeField] private Transform doorwayOutsidePad;
        [SerializeField] private Transform doorwayInsideSpawn;
        [SerializeField] private Transform interiorConsoleAnchor;
        [SerializeField] private Transform siloClusterAnchor;
        [SerializeField] private Transform rooftopHelipadDropPoint;

        [Header("4 Cam Silo İçindeki Dinamik Cevher Yığınları")]
        [SerializeField] private Transform[] siloOrePiles = Array.Empty<Transform>();

        [Header("Hareketli Konveyör Cevher Parçaları")]
        [SerializeField] private Transform[] intakeConveyorItems = Array.Empty<Transform>();
        [SerializeField] private Transform[] outputConveyorItems = Array.Empty<Transform>();

        private const float StructureScale = 5f;

        [Header("İç Mekan Sınırları (Üs Yerel Koordinatı)")]
        [SerializeField] private Vector2 interiorMinXZ = new Vector2(-3.72f, -2.30f);
        [SerializeField] private Vector2 interiorMaxXZ = new Vector2( 3.72f,  3.55f);
        [SerializeField] private float exteriorCameraOrthoSize = 48f;
        [SerializeField] private float interiorCameraOrthoSize = 32f;

        private Transform heroTransform;
        private IsometricCameraRig cameraRig;
        private RefineryStation linkedRefinery;
        private MiningStation[] sceneMines;

        private float doorOpenRatio;
        private float forcedDoorHoldTimer;
        private Vector3 doorLeftClosedPos;
        private Vector3 doorRightClosedPos;
        private bool doorPositionsInitialized;

        private Vector2 pointerDownPos;
        private bool pointerOutsideUi;

        private double carriedPlayerOre;
        private double carriedOreCreditValue;
        private double storedBaseOre = 0d;
        private double totalPlayerDepositedOre = 0d;
        private int totalManualHits;
        private int siloStorageLevel = 1;
        private float harvestTickTimer;
        private float depositTickTimer;
        private float conveyorPhase;
        private int siloCycleIndex;
        private MiningStation activePlayerMiningTarget;

        public bool IsHeroInsideBase { get; private set; }
        public bool IsHeroNearOutsideDoor { get; private set; }
        public MiningStation ActivePlayerMiningTarget => activePlayerMiningTarget;
        public float DoorOpenRatio => doorOpenRatio;
        public double CarriedPlayerOre => carriedPlayerOre;
        public double MaxPlayerCarryOre => 40d + (siloStorageLevel - 1) * 20d;
        public bool IsBackpackFull => carriedPlayerOre >= MaxPlayerCarryOre - 0.01d;
        public float BackpackFillRatio => Mathf.Clamp01((float)(carriedPlayerOre / Math.Max(1d, MaxPlayerCarryOre)));
        public double StoredBaseOre => storedBaseOre;
        public double TotalPlayerDepositedOre => totalPlayerDepositedOre;
        public int TotalManualHits => totalManualHits;
        public double MaxBaseSiloOre => 250d * Math.Pow(1.22d, siloStorageLevel - 1);
        public int SiloStorageLevel => siloStorageLevel;
        public float SiloFillRatio => Mathf.Clamp01((float)(storedBaseOre / Math.Max(1d, MaxBaseSiloOre)));

        public Vector3 OutsideDoorWorldPosition => doorwayOutsidePad != null
            ? doorwayOutsidePad.position
            : transform.TransformPoint(new Vector3(-0.20f, 0.02f, -3.25f));

        public Vector3 InsideFoyerWorldPosition => doorwayInsideSpawn != null
            ? doorwayInsideSpawn.position
            : transform.TransformPoint(new Vector3(-0.15f, 0.18f, -1.25f));

        public Vector3 ConsoleWorldPosition => interiorConsoleAnchor != null
            ? interiorConsoleAnchor.position
            : transform.TransformPoint(new Vector3(1.95f, 0.18f, -1.35f));

        public Vector3 HelipadDropWorldPosition => rooftopHelipadDropPoint != null
            ? rooftopHelipadDropPoint.position
            : transform.TransformPoint(new Vector3(1.92f, 3.28f, 0.55f));

        public event Action OnBaseStateChanged;
        public event Action<MiningStation, double> OnPlayerHarvestedOre;
        public event Action<Transform, double> OnPlayerDepositedOre;
        public event Action<string, Color> OnGameplayToast;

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
            Transform outsidePad,
            Transform insideFoyer,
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
            doorwayOutsidePad = outsidePad;
            doorwayInsideSpawn = insideFoyer;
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

            HandleDirectDoorClick();
            UpdateDoorwayAndCutaway(dt);
            UpdatePlayerMiningAndSiloDeposit(dt);
            AnimateConveyorsAndSiloFill(dt);
        }

        /// <summary>
        /// Kapı butonu ("ÜSSE GİR"), E tuşu veya kapıya doğrudan tıklama ile karakteri kapıdan içeri sokar ve iç mekanı açar.
        /// </summary>
        public void EnterBaseThroughDoor()
        {
            EnsureReferences();
            if (heroTransform == null) return;

            forcedDoorHoldTimer = 1.4f;
            doorOpenRatio = 1f;
            ApplyDoorWingPositions();

            Vector3 targetInside = InsideFoyerWorldPosition;
            heroTransform.position = targetInside;
            // Karakter mesh'i -Z yönüne baktığı için +180° (yani +Z, 4 Cam Siloya doğru) baksın
            heroTransform.rotation = Quaternion.Euler(0f, 180f, 0f);

            SetInsideState(true, immediateCameraFocus: true);
            if (cameraRig != null && cameraRig.IsFirstPerson)
            {
                cameraRig.AlignFirstPersonToHeroForward(pitchDegrees: 4f);
            }
        }

        /// <summary>
        /// İçerideyken "<< ÜSTEN DIŞARI ÇIK" butonu veya E tuşu ile karakteri ön kapıdan dışarı çıkarır ve dış kubbeyi kapatır.
        /// </summary>
        public void ExitBaseThroughDoor()
        {
            EnsureReferences();
            if (heroTransform == null) return;

            forcedDoorHoldTimer = 1.1f;
            Vector3 targetOutside = OutsideDoorWorldPosition + new Vector3(0f, 0f, -3.6f);
            targetOutside.y = 0.02f;
            heroTransform.position = targetOutside;
            heroTransform.rotation = Quaternion.Euler(0f, 0f, 0f);

            SetInsideState(false, immediateCameraFocus: true);
            if (cameraRig != null && cameraRig.IsFirstPerson)
            {
                cameraRig.AlignFirstPersonToHeroForward(pitchDegrees: 2f);
            }
        }

        private void HandleDirectDoorClick()
        {
            if (UIManager.Instance != null && UIManager.Instance.CurrentScreen != UIScreenType.GameplayHUD)
                return;

            Pointer ptr = Pointer.current;
            if (ptr == null) return;

            if (ptr.press.wasPressedThisFrame)
            {
                pointerOutsideUi = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
                pointerDownPos = ptr.position.ReadValue();
            }
            else if (ptr.press.wasReleasedThisFrame && pointerOutsideUi)
            {
                Vector2 upPos = ptr.position.ReadValue();
                if ((upPos - pointerDownPos).sqrMagnitude <= 400f && Camera.main != null)
                {
                    Ray ray = Camera.main.ScreenPointToRay(upPos);
                    if (Physics.Raycast(ray, out RaycastHit hit, 1500f))
                    {
                        Transform t = hit.transform;
                        while (t != null)
                        {
                            if (t.name == "FrontEnergyAirlockPortal" || t.name == "DoorEntryPadTrigger")
                            {
                                if (IsHeroInsideBase) ExitBaseThroughDoor();
                                else EnterBaseThroughDoor();
                                break;
                            }
                            if (t.name == "InteriorExitPadTrigger" && IsHeroInsideBase)
                            {
                                ExitBaseThroughDoor();
                                break;
                            }
                            t = t.parent;
                        }
                    }
                }
                pointerOutsideUi = false;
            }
        }

        private void UpdateDoorwayAndCutaway(float dt)
        {
            if (heroTransform == null) return;

            if (forcedDoorHoldTimer > 0f)
            {
                forcedDoorHoldTimer = Mathf.Max(0f, forcedDoorHoldTimer - dt);
            }

            Vector3 localHero = transform.InverseTransformPoint(heroTransform.position);

            // Histerezisli 3D iç mekan algılama (Güney Kutbu'nda y = -420 iken tetiklenmez!)
            float zEnterThreshold = IsHeroInsideBase ? (interiorMinXZ.y - 0.35f) : (interiorMinXZ.y + 0.12f);
            bool insideNow = localHero.y >= -1.2f && localHero.y <= 3.8f
                          && localHero.x >= interiorMinXZ.x && localHero.x <= interiorMaxXZ.x
                          && localHero.z >= zEnterThreshold && localHero.z <= interiorMaxXZ.y;

            if (insideNow != IsHeroInsideBase)
            {
                SetInsideState(insideNow, immediateCameraFocus: false);
            }

            // Dış kapı 3D yakınlık kontrolü ("ÜSSE GİR" butonunu tetikler ve kapı kanatlarını aralar)
            Vector3 padWorld = OutsideDoorWorldPosition;
            float distToOutsidePad = Vector3.Distance(heroTransform.position, padWorld);

            IsHeroNearOutsideDoor = !IsHeroInsideBase && distToOutsidePad <= 3.65f * StructureScale;

            bool showFullExteriorShell = !IsHeroInsideBase || (cameraRig != null && cameraRig.IsFirstPerson);
            if (exteriorCutawayGroup != null && exteriorCutawayGroup.activeSelf != showFullExteriorShell)
            {
                exteriorCutawayGroup.SetActive(showFullExteriorShell);
            }
            if (interiorCutawayWallsGroup != null)
            {
                bool showInteriorWalls = !showFullExteriorShell || IsHeroInsideBase;
                if (interiorCutawayWallsGroup.activeSelf != showInteriorWalls)
                {
                    interiorCutawayWallsGroup.SetActive(showInteriorWalls);
                }
            }

            float targetOpen = (forcedDoorHoldTimer > 0f || distToOutsidePad <= 3.35f * StructureScale || (IsHeroInsideBase && localHero.z <= -1.1f)) ? 1f : 0f;
            doorOpenRatio = Mathf.MoveTowards(doorOpenRatio, targetOpen, dt * 4.2f);
            ApplyDoorWingPositions();
        }

        private void SetInsideState(bool inside, bool immediateCameraFocus)
        {
            IsHeroInsideBase = inside;
            if (cameraRig != null && !cameraRig.IsFirstPerson)
            {
                cameraRig.SetDesiredZoom(inside ? interiorCameraOrthoSize : exteriorCameraOrthoSize);
                if (immediateCameraFocus)
                {
                    Vector3 focusTarget = inside ? transform.position + new Vector3(0f, 0f, 0.35f * StructureScale) : heroTransform.position;
                    cameraRig.FocusOn(focusTarget);
                }
            }

            bool showFullExteriorShell = !IsHeroInsideBase || (cameraRig != null && cameraRig.IsFirstPerson);
            if (exteriorCutawayGroup != null) exteriorCutawayGroup.SetActive(showFullExteriorShell);
            if (interiorCutawayWallsGroup != null) interiorCutawayWallsGroup.SetActive(!showFullExteriorShell || IsHeroInsideBase);

            OnBaseStateChanged?.Invoke();
        }

        private void ApplyDoorWingPositions()
        {
            CacheInitialDoorPositions();
            if (doorLeftWing != null)
            {
                doorLeftWing.localPosition = doorLeftClosedPos + Vector3.left * (1.12f * doorOpenRatio);
            }
            if (doorRightWing != null)
            {
                doorRightWing.localPosition = doorRightClosedPos + Vector3.right * (1.12f * doorOpenRatio);
            }
        }

        private void UpdatePlayerMiningAndSiloDeposit(float dt)
        {
            if (heroTransform == null)
            {
                activePlayerMiningTarget = null;
                return;
            }

            MiningStation foundMine = null;
            bool isFirstPerson = cameraRig != null && cameraRig.IsFirstPerson;
            if (!IsHeroInsideBase && !isFirstPerson && sceneMines != null)
            {
                float bestDist = float.MaxValue;
                for (int i = 0; i < sceneMines.Length; i++)
                {
                    MiningStation m = sceneMines[i];
                    if (m == null || !m.IsUnlocked) continue;
                    float d = Vector3.Distance(heroTransform.position, m.transform.position);

                    if (d <= 3.55f * StructureScale && d < bestDist)
                    {
                        bestDist = d;
                        foundMine = m;
                    }
                }
            }

            activePlayerMiningTarget = foundMine;

            if (foundMine != null)
            {
                harvestTickTimer += dt;
                if (harvestTickTimer >= 0.42f)
                {
                    harvestTickTimer = 0f;
                    PerformManualPickaxeHit(foundMine, 1f);
                }
            }
            else
            {
                harvestTickTimer = 0f;
            }

            if (IsHeroInsideBase && carriedPlayerOre > 0.05d)
            {
                Vector3 siloPos = siloClusterAnchor != null ? siloClusterAnchor.position : transform.TransformPoint(new Vector3(-0.25f, 0.2f, 0.85f));
                Vector3 consPos = ConsoleWorldPosition;
                float dSilo = Vector3.Distance(heroTransform.position, siloPos);
                float dCons = Vector3.Distance(heroTransform.position, consPos);

                if (dSilo <= 3.60f * StructureScale || dCons <= 2.75f * StructureScale)
                {
                    depositTickTimer += dt;
                    if (depositTickTimer >= 0.16f)
                    {
                        depositTickTimer = 0f;
                        DepositCarriedOreBatch(Math.Min(carriedPlayerOre, 12d));
                    }
                }
            }
        }

        public void ResetOres()
        {
            carriedPlayerOre = 0d;
            carriedOreCreditValue = 0d;
            storedBaseOre = 0d;
            totalPlayerDepositedOre = 0d;
            totalManualHits = 0;
            OnBaseStateChanged?.Invoke();
        }

        /// <summary>
        /// Aşama 1 çekirdek döngüsü: Oyuncu elindeki kazmayla ham Bakır/Demir damarına vurur,
        /// sırt çantası dolana kadar cevher toplar; çanta dolunca üssün içindeki 4 Cam Siloya boşaltır!
        /// </summary>
        public double PerformManualPickaxeHit(MiningStation targetMine, float powerMultiplier = 1f)
        {
            if (targetMine == null || !targetMine.IsUnlocked) return 0d;

            if (IsBackpackFull)
            {
                OnGameplayToast?.Invoke("Sırt çantan DOLU! Üsse girip [E] 4 Cam Siloya boşalt!", new Color(1.00f, 0.74f, 0.22f));
                return 0d;
            }

            double rawYield = targetMine.ManualPickaxeHit(powerMultiplier);
            if (targetMine.HasAutomatedRig && targetMine.StoredOre > BigNumber.Zero)
            {
                BigNumber extra = targetMine.ExtractOre(new BigNumber(Math.Max(2d, rawYield)));
                rawYield += extra.ToDouble();
            }

            double room = Math.Max(0d, MaxPlayerCarryOre - carriedPlayerOre);
            double addedToPack = Math.Min(room, Math.Max(2.5d, rawYield));
            if (addedToPack <= 0.01d) return 0d;

            double unitValue = targetMine.Resource != null ? targetMine.Resource.rawUnitValue : 6d;
            carriedPlayerOre = Math.Min(MaxPlayerCarryOre, carriedPlayerOre + addedToPack);
            carriedOreCreditValue += addedToPack * unitValue;
            totalManualHits++;

            if (EconomyManager.Instance != null)
            {
                // Anlık küçük kazı getirisi (asıl büyük kredi 4 Cam Siloya boşaltınca ödenir!)
                double instantCredit = Math.Max(2d, Math.Round(addedToPack * unitValue * 0.30d));
                EconomyManager.Instance.AddCurrency(CurrencyType.GalacticCredits, new BigNumber(instantCredit));

                double shardReward = Math.Max(1d, Math.Floor(addedToPack * 0.35d));
                EconomyManager.Instance.AddCurrency(CurrencyType.CrystalShards, new BigNumber(shardReward));

                bool isSulfur = (targetMine.Resource != null && targetMine.Resource.name.Contains("Sulfur")) || targetMine.name.Contains("Sulfur");
                bool isIron = (targetMine.Resource != null && targetMine.Resource.name.Contains("Iron")) || targetMine.name.Contains("02") || targetMine.name.Contains("Iron");
                if (isIron || isSulfur)
                {
                    EconomyManager.Instance.AddCurrency(CurrencyType.GoldIngots, new BigNumber(1d));
                }
                if (isSulfur)
                {
                    EconomyManager.Instance.AddCurrency(CurrencyType.PlasmaFuel, new BigNumber(1d));
                }
            }

            if (Planets.PlanetManager.Instance != null)
            {
                Planets.PlanetManager.Instance.RecordMinedProgress(addedToPack);
            }

            string resName = targetMine.Resource != null ? targetMine.Resource.displayName : "Ham Cevher";
            if (IsBackpackFull)
            {
                OnGameplayToast?.Invoke($"ÇANTA DOLDU ({carriedPlayerOre:0}/{MaxPlayerCarryOre:0})! Üsse girip 4 Cam Siloya boşalt!", new Color(1.00f, 0.80f, 0.24f));
            }
            else
            {
                OnGameplayToast?.Invoke($"+{addedToPack:0} {resName}  (Çanta: {carriedPlayerOre:0}/{MaxPlayerCarryOre:0})", new Color(0.32f, 0.96f, 1.00f));
            }

            OnPlayerHarvestedOre?.Invoke(targetMine, addedToPack);
            OnBaseStateChanged?.Invoke();
            return addedToPack;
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
            if (amount <= 0d || carriedPlayerOre <= 0d) return;

            double actualAmount = Math.Min(carriedPlayerOre, amount);
            double fraction = carriedPlayerOre > 0.001d ? Mathf.Clamp01((float)(actualAmount / carriedPlayerOre)) : 1f;
            double valuePortion = carriedOreCreditValue * fraction;

            carriedPlayerOre = Math.Max(0d, carriedPlayerOre - actualAmount);
            carriedOreCreditValue = Math.Max(0d, carriedOreCreditValue - valuePortion);
            if (carriedPlayerOre < 0.05d)
            {
                carriedPlayerOre = 0d;
                carriedOreCreditValue = 0d;
            }

            storedBaseOre = Math.Min(MaxBaseSiloOre, storedBaseOre + actualAmount);
            totalPlayerDepositedOre += actualAmount;

            Transform targetSilo = siloClusterAnchor;
            if (siloOrePiles != null && siloOrePiles.Length > 0)
            {
                Transform candidate = siloOrePiles[siloCycleIndex % siloOrePiles.Length];
                siloCycleIndex++;
                if (candidate != null) targetSilo = candidate;
            }

            double creditEarned = Math.Max(12d, Math.Round(Math.Max(valuePortion, actualAmount * 6d) * 1.15d));
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCurrency(CurrencyType.GalacticCredits, new BigNumber(creditEarned));
                if (actualAmount >= 8d)
                {
                    EconomyManager.Instance.AddCurrency(CurrencyType.CrystalShards, new BigNumber(Math.Max(1d, Math.Floor(actualAmount * 0.25d))));
                }
            }

            if (carriedPlayerOre <= 0.05d)
            {
                OnGameplayToast?.Invoke($"4 Cam Siloya Boşaltıldı! +{creditEarned:0} Kredi (Toplam Depo: {storedBaseOre:0})", new Color(0.26f, 1.00f, 0.62f));
            }

            OnPlayerDepositedOre?.Invoke(targetSilo, actualAmount);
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

            float baseFill = Mathf.Lerp(0.28f, 1.02f, SiloFillRatio);
            for (int i = 0; i < siloOrePiles.Length; i++)
            {
                if (siloOrePiles[i] == null) continue;
                float offset = (i % 2 == 0) ? 0.05f : -0.04f;
                float targetY = Mathf.Clamp(baseFill + offset, 0.22f, 1.05f);
                Vector3 cur = siloOrePiles[i].localScale;
                siloOrePiles[i].localScale = new Vector3(1f, Mathf.Lerp(cur.y, targetY, dt * 5f), 1f);
            }

            for (int i = 0; i < intakeConveyorItems.Length; i++)
            {
                if (intakeConveyorItems[i] == null) continue;
                float t = Mathf.Repeat(conveyorPhase + i * (1f / Mathf.Max(1, intakeConveyorItems.Length)), 1f);
                intakeConveyorItems[i].localPosition = new Vector3(0f, 0.19f, Mathf.Lerp(-0.62f, 0.62f, t));
            }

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
