using System;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Economy;
using UnityEngine;

namespace AstroCore.Buildings
{
    /// <summary>
    /// Rafineriden gelen işlenmiş ürünleri yükleyen ve dolduğunda (veya periyodik sürede)
    /// yörüngeye fırlatarak Galaktik Kredi kazandıran Kargo Roketi Rampası (Issue #9).
    /// </summary>
    public sealed class LaunchpadStation : MonoBehaviour
    {
        public enum RocketState
        {
            Loading = 0,
            Launching = 1,
            Returning = 2
        }

        [Header("Yapılandırma")]
        [SerializeField] private BuildingConfigSO config;
        [SerializeField] private RefineryStation sourceRefinery;
        [SerializeField, Min(1)] private int level = 1;

        [Header("Roket Görseli ve Hareket")]
        [SerializeField] private Transform rocketTransform;
        [SerializeField] private float launchHeight = 16f;
        [SerializeField] private float launchDuration = 1.8f;
        [SerializeField] private float returnDuration = 1.4f;
        [SerializeField] private float autoLaunchInterval = 8f;

        private RocketState state = RocketState.Loading;
        private BigNumber loadedCargoValue = BigNumber.Zero;
        private float loadTimer;
        private float flightTimer;
        private Vector3 rocketRestLocalPos;
        private float pulseTimer;
        private Vector3 restLocalScale = Vector3.one;

        public BuildingConfigSO Config => config;
        public RocketState CurrentState => state;
        public BigNumber LoadedCargoValue => loadedCargoValue;
        public int Level => level;

        public float CargoFillRatio
        {
            get
            {
                double max = System.Math.Max(1d, MaxCargoValueCapacity.ToDouble());
                return Mathf.Clamp01((float)(loadedCargoValue.ToDouble() / max));
            }
        }

        public BigNumber MaxCargoValueCapacity
        {
            get
            {
                double baseCap = config != null ? config.GetCapacityAtLevel(level).ToDouble() : 100d;
                double milestoneMult = BuildingConfigSO.GetMilestoneMultiplier(level);
                return new BigNumber(baseCap * 10d * milestoneMult);
            }
        }

        public event Action<LaunchpadStation> OnLaunchpadUpdated;

        private void Awake()
        {
            if (transform.localScale.sqrMagnitude > 0.001f)
            {
                restLocalScale = transform.localScale;
            }
            if (rocketTransform != null)
            {
                rocketRestLocalPos = rocketTransform.localPosition;
            }
        }

        public void Initialize(BuildingConfigSO buildingConfig, RefineryStation refinery, Transform rocketVisual, int startLevel = 1)
        {
            config = buildingConfig;
            sourceRefinery = refinery;
            rocketTransform = rocketVisual;
            level = Mathf.Max(1, startLevel);
            if (rocketTransform != null)
            {
                rocketRestLocalPos = rocketTransform.localPosition;
            }

            state = RocketState.Loading;
            loadedCargoValue = BigNumber.Zero;
            loadTimer = 0f;
            flightTimer = 0f;
            OnLaunchpadUpdated?.Invoke(this);
        }

        private void Update()
        {
            UpdateScalePulse();
            switch (state)
            {
                case RocketState.Loading:
                    UpdateLoading();
                    break;
                case RocketState.Launching:
                    UpdateLaunching();
                    break;
                case RocketState.Returning:
                    UpdateReturning();
                    break;
            }
        }

        private void UpdateLoading()
        {
            if (sourceRefinery != null && loadedCargoValue < MaxCargoValueCapacity)
            {
                BigNumber roomLeft = MaxCargoValueCapacity - loadedCargoValue;
                BigNumber collected = sourceRefinery.CollectProcessedCargoValue(roomLeft);
                if (collected > BigNumber.Zero)
                {
                    loadedCargoValue += collected;
                    OnLaunchpadUpdated?.Invoke(this);
                }
            }

            if (loadedCargoValue > BigNumber.Zero)
            {
                loadTimer += Time.deltaTime;
                if (loadedCargoValue >= MaxCargoValueCapacity || loadTimer >= autoLaunchInterval)
                {
                    BeginLaunch();
                }
            }
        }

        private void BeginLaunch()
        {
            state = RocketState.Launching;
            flightTimer = 0f;
            loadTimer = 0f;
            OnLaunchpadUpdated?.Invoke(this);
        }

        private void UpdateLaunching()
        {
            flightTimer += Time.deltaTime;
            float t = Mathf.Clamp01(flightTimer / Mathf.Max(0.1f, launchDuration));
            float eased = t * t * t; // Hızlanarak fırlama (Ease-in cubic)

            if (rocketTransform != null)
            {
                rocketTransform.localPosition = rocketRestLocalPos + Vector3.up * (launchHeight * eased);
            }

            if (t >= 1f)
            {
                CompleteSaleAndStartReturn();
            }
        }

        private void CompleteSaleAndStartReturn()
        {
            BigNumber soldValue = loadedCargoValue;
            loadedCargoValue = BigNumber.Zero;

            if (soldValue > BigNumber.Zero && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCurrency(CurrencyType.GalacticCredits, soldValue);
                EventBus.Publish(new CargoRocketLaunchedEvent(soldValue));
            }

            state = RocketState.Returning;
            flightTimer = 0f;
            OnLaunchpadUpdated?.Invoke(this);
        }

        private void UpdateReturning()
        {
            flightTimer += Time.deltaTime;
            float t = Mathf.Clamp01(flightTimer / Mathf.Max(0.1f, returnDuration));
            float eased = 1f - Mathf.Pow(1f - t, 3f); // Yavaşlayarak yumuşak iniş (Ease-out cubic)

            if (rocketTransform != null)
            {
                rocketTransform.localPosition = rocketRestLocalPos + Vector3.up * (launchHeight * (1f - eased));
            }

            if (t >= 1f)
            {
                if (rocketTransform != null)
                {
                    rocketTransform.localPosition = rocketRestLocalPos;
                }
                state = RocketState.Loading;
                OnLaunchpadUpdated?.Invoke(this);
            }
        }

        public void SetLevel(int newLevel)
        {
            level = Mathf.Max(1, newLevel);
            OnLaunchpadUpdated?.Invoke(this);
        }

        public bool ForceImmediateLaunch()
        {
            if (state != RocketState.Loading || loadedCargoValue <= BigNumber.Zero) return false;
            BeginLaunch();
            TriggerPulse();
            return true;
        }

        public (int count, BigNumber cost, bool canAfford) GetUpgradeQuote(int requestedCount)
        {
            double baseCost = config != null ? config.baseUpgradeCost : 100d;
            float growth = config != null ? config.costGrowthRate : 1.16f;
            BigNumber balance = EconomyManager.Instance != null
                ? EconomyManager.Instance.GetBalance(CurrencyType.GalacticCredits)
                : BigNumber.Zero;

            int count = requestedCount <= 0
                ? Mathf.Max(1, CostCalculator.GetMaxAffordableCount(baseCost, growth, level, balance))
                : requestedCount;

            BigNumber cost = CostCalculator.GetBulkCost(baseCost, growth, level, count);
            return (count, cost, balance >= cost);
        }

        public bool TryUpgrade(int requestedCount)
        {
            if (EconomyManager.Instance == null) return false;
            var quote = GetUpgradeQuote(requestedCount);
            if (!quote.canAfford || quote.count <= 0) return false;
            if (!EconomyManager.Instance.TrySpend(CurrencyType.GalacticCredits, quote.cost)) return false;

            level += quote.count;
            TriggerPulse();
            OnLaunchpadUpdated?.Invoke(this);
            return true;
        }

        private void TriggerPulse()
        {
            pulseTimer = 0.22f;
        }

        private void UpdateScalePulse()
        {
            if (pulseTimer <= 0f) return;
            pulseTimer = Mathf.Max(0f, pulseTimer - Time.deltaTime);
            float t = 1f - (pulseTimer / 0.22f);
            float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.08f;
            float sy = 1f + Mathf.Sin(t * Mathf.PI) * 0.11f;
            transform.localScale = new Vector3(restLocalScale.x * s, restLocalScale.y * sy, restLocalScale.z * s);
            if (pulseTimer <= 0f) transform.localScale = restLocalScale;
        }
    }
}
