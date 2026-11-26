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

        public RocketState CurrentState => state;
        public BigNumber LoadedCargoValue => loadedCargoValue;
        public int Level => level;

        public BigNumber MaxCargoValueCapacity
        {
            get
            {
                double baseCap = config != null ? config.GetCapacityAtLevel(level).ToDouble() : 100d;
                return new BigNumber(baseCap * 10d);
            }
        }

        public event Action<LaunchpadStation> OnLaunchpadUpdated;

        private void Awake()
        {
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
    }
}
