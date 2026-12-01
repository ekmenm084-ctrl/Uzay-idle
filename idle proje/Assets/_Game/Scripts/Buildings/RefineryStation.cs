using System;
using System.Collections.Generic;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Economy;
using AstroCore.Planets;
using UnityEngine;

namespace AstroCore.Buildings
{
    /// <summary>
    /// Drone'ların getirdiği ham cevheri işleyerek enerji külçesine dönüştüren Rafineri istasyonu (Issue #8).
    /// İşlenen ürünler çıkış deposunda birikir ve Kargo Roketine aktarılır.
    /// </summary>
    public sealed class RefineryStation : MonoBehaviour
    {
        [Header("Yapılandırma")]
        [SerializeField] private BuildingConfigSO config;
        [SerializeField, Min(1)] private int level = 1;
        [SerializeField] private Transform droneDropPoint;

        private readonly Dictionary<string, (ResourceDefinitionSO def, BigNumber amount)> rawQueue =
            new Dictionary<string, (ResourceDefinitionSO, BigNumber)>(4);

        private BigNumber processedValueBuffer = BigNumber.Zero;
        private double processAccumulator;
        private float overchargeRemaining;
        private float pulseTimer;
        private Vector3 restLocalScale = Vector3.one;

        public BuildingConfigSO Config => config;
        public int Level => level;
        public BigNumber ProcessedValueBuffer => processedValueBuffer;
        public bool IsOvercharged => overchargeRemaining > 0.01f;
        public float OverchargeRemainingSeconds => overchargeRemaining;
        public double ProcessRatePerSecond => (config != null ? config.GetRateAtLevel(level) : 3d) * (IsOvercharged ? 2.0d : 1.0d);
        public BigNumber MaxBufferCapacity => config != null ? config.GetCapacityAtLevel(level) : new BigNumber(50);

        public float BufferFillRatio
        {
            get
            {
                double max = System.Math.Max(1d, MaxBufferCapacity.ToDouble() * 12d);
                return Mathf.Clamp01((float)(processedValueBuffer.ToDouble() / max));
            }
        }

        public Vector3 DropPosition => droneDropPoint != null
            ? droneDropPoint.position
            : transform.position + Vector3.up * 11.0f;

        public BigNumber TotalRawOreQueued
        {
            get
            {
                BigNumber total = BigNumber.Zero;
                foreach (var entry in rawQueue.Values)
                {
                    total += entry.amount;
                }
                return total;
            }
        }

        public event Action<RefineryStation> OnRefineryUpdated;

        private void Awake()
        {
            if (transform.localScale.sqrMagnitude > 0.001f)
            {
                restLocalScale = transform.localScale;
            }
        }

        public void Initialize(BuildingConfigSO buildingConfig, int startLevel = 1)
        {
            config = buildingConfig;
            level = Mathf.Max(1, startLevel);
            rawQueue.Clear();
            processedValueBuffer = BigNumber.Zero;
            processAccumulator = 0d;
            OnRefineryUpdated?.Invoke(this);
        }

        public void DepositRawOre(ResourceDefinitionSO resource, BigNumber amount)
        {
            if (resource == null || amount <= BigNumber.Zero) return;

            if (rawQueue.TryGetValue(resource.resourceId, out var existing))
            {
                rawQueue[resource.resourceId] = (resource, existing.amount + amount);
            }
            else
            {
                rawQueue[resource.resourceId] = (resource, amount);
            }

            EventBus.Publish(new OreDeliveredEvent(resource.resourceId, amount));
            if (PlanetManager.Instance != null)
            {
                PlanetManager.Instance.RecordMinedProgress(amount.ToDouble());
            }
            OnRefineryUpdated?.Invoke(this);
        }

        private void Update()
        {
            UpdateScalePulse();
            if (overchargeRemaining > 0f)
            {
                overchargeRemaining = Mathf.Max(0f, overchargeRemaining - Time.deltaTime);
            }

            if (config == null || rawQueue.Count == 0) return;

            processAccumulator += ProcessRatePerSecond * Time.deltaTime;
            if (processAccumulator < 1d) return;

            double wholeToProcess = Math.Floor(processAccumulator);
            processAccumulator -= wholeToProcess;

            BigNumber remainingBudget = new BigNumber(wholeToProcess);
            bool changed = false;

            // Kuyruktaki ilk uygun cevheri işle
            string activeKey = null;
            ResourceDefinitionSO activeDef = null;
            BigNumber activeAmount = BigNumber.Zero;

            foreach (var kvp in rawQueue)
            {
                if (kvp.Value.amount > BigNumber.Zero)
                {
                    activeKey = kvp.Key;
                    activeDef = kvp.Value.def;
                    activeAmount = kvp.Value.amount;
                    break;
                }
            }

            if (activeKey != null && activeDef != null)
            {
                BigNumber processedUnits = BigNumber.Min(activeAmount, remainingBudget);
                BigNumber left = activeAmount - processedUnits;
                if (left <= BigNumber.Zero)
                {
                    rawQueue.Remove(activeKey);
                }
                else
                {
                    rawQueue[activeKey] = (activeDef, left);
                }

                BigNumber addedValue = processedUnits * activeDef.GetRefinedValue();
                processedValueBuffer += addedValue;
                changed = true;
            }

            if (changed)
            {
                OnRefineryUpdated?.Invoke(this);
            }
        }

        /// <summary>
        /// Kargo Roketi tarafından çağrılır; işlenmiş kargo değerini rokete aktarır.
        /// </summary>
        public BigNumber CollectProcessedCargoValue(BigNumber maxValueCapacity)
        {
            if (processedValueBuffer <= BigNumber.Zero || maxValueCapacity <= BigNumber.Zero)
            {
                return BigNumber.Zero;
            }

            BigNumber taken = BigNumber.Min(processedValueBuffer, maxValueCapacity);
            processedValueBuffer -= taken;
            OnRefineryUpdated?.Invoke(this);
            return taken;
        }

        public void SetLevel(int newLevel)
        {
            level = Mathf.Max(1, newLevel);
            OnRefineryUpdated?.Invoke(this);
        }

        public void ActivateOvercharge(float durationSeconds = 10f)
        {
            overchargeRemaining = Mathf.Max(overchargeRemaining, durationSeconds);
            TriggerPulse();
            OnRefineryUpdated?.Invoke(this);
        }

        public (int count, BigNumber cost, bool canAfford) GetUpgradeQuote(int requestedCount)
        {
            double baseCost = config != null ? config.baseUpgradeCost : 60d;
            float growth = config != null ? config.costGrowthRate : 1.17f;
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
            OnRefineryUpdated?.Invoke(this);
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
            float sy = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;
            transform.localScale = new Vector3(restLocalScale.x * s, restLocalScale.y * sy, restLocalScale.z * s);
            if (pulseTimer <= 0f) transform.localScale = restLocalScale;
        }
    }
}
