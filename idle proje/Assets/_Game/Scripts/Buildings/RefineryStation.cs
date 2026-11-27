using System;
using System.Collections.Generic;
using AstroCore.Core;
using AstroCore.Data;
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

        public BuildingConfigSO Config => config;
        public int Level => level;
        public BigNumber ProcessedValueBuffer => processedValueBuffer;
        public double ProcessRatePerSecond => config != null ? config.GetRateAtLevel(level) : 3d;
        public BigNumber MaxBufferCapacity => config != null ? config.GetCapacityAtLevel(level) : new BigNumber(50);

        public Vector3 DropPosition => droneDropPoint != null
            ? droneDropPoint.position
            : transform.position + Vector3.up * 2.2f;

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
    }
}
