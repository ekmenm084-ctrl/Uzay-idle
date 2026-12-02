using System;
using System.Collections.Generic;
using AstroCore.Core;
using UnityEngine;

namespace AstroCore.Economy
{
    /// <summary>
    /// Koloninin tüm para birimlerini (Galaktik Kredi, Araştırma Puanı, Warp Çekirdeği)
    /// güvenli şekilde yöneten ve değişimleri EventBus üzerinden yayınlayan merkezi servis.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [Header("Başlangıç Bakiyeleri")]
        [SerializeField] private double startingCredits = 0d;

        private readonly Dictionary<CurrencyType, BigNumber> balances = new Dictionary<CurrencyType, BigNumber>(4);

        public BigNumber Credits => GetBalance(CurrencyType.GalacticCredits);
        public BigNumber LifetimeCreditsEarned { get; private set; } = BigNumber.Zero;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeDefaults();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeDefaults()
        {
            balances[CurrencyType.GalacticCredits] = new BigNumber(startingCredits);
            balances[CurrencyType.ResearchPoints] = BigNumber.Zero;
            balances[CurrencyType.QuantumCores] = BigNumber.Zero;
            balances[CurrencyType.CrystalShards] = BigNumber.Zero;
            balances[CurrencyType.PlasmaFuel] = BigNumber.Zero;
            balances[CurrencyType.GoldIngots] = BigNumber.Zero;
        }

        public BigNumber GetBalance(CurrencyType currency)
        {
            return balances.TryGetValue(currency, out BigNumber val) ? val : BigNumber.Zero;
        }

        public bool CanAfford(CurrencyType currency, BigNumber amount)
        {
            if (amount <= BigNumber.Zero) return true;
            return GetBalance(currency) >= amount;
        }

        public void AddCurrency(CurrencyType currency, BigNumber amount)
        {
            if (amount <= BigNumber.Zero) return;

            BigNumber next = GetBalance(currency) + amount;
            balances[currency] = next;

            if (currency == CurrencyType.GalacticCredits)
            {
                LifetimeCreditsEarned += amount;
            }

            EventBus.Publish(new CurrencyChangedEvent(currency, next, amount));
        }

        public bool TrySpend(CurrencyType currency, BigNumber amount)
        {
            if (amount <= BigNumber.Zero) return true;
            if (!CanAfford(currency, amount)) return false;

            BigNumber next = GetBalance(currency) - amount;
            balances[currency] = next;

            EventBus.Publish(new CurrencyChangedEvent(currency, next, new BigNumber(-amount.Mantissa, amount.Exponent)));
            return true;
        }

        public void SetBalanceForRestore(CurrencyType currency, BigNumber value)
        {
            balances[currency] = BigNumber.Max(BigNumber.Zero, value);
            EventBus.Publish(new CurrencyChangedEvent(currency, balances[currency], BigNumber.Zero));
        }
    }
}
