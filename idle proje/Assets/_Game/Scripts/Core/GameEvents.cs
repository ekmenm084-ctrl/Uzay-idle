namespace AstroCore.Core
{
    public enum CurrencyType
    {
        GalacticCredits = 0, // Space Credits (Uzay Kredisi)
        ResearchPoints = 1,
        QuantumCores = 2,
        CrystalShards = 3,   // Kristal Parçası
        PlasmaFuel = 4,      // Plazma Yakıtı
        GoldIngots = 5       // Altın Külçesi
    }

    public enum UpgradeCategory
    {
        MiningSpeed = 0,
        CargoCapacity = 1,
        DroneHangar = 2,
        FlightThrusters = 3
    }

    public readonly struct GameBootstrappedEvent : IGameEvent
    {
        public readonly int TargetFrameRate;

        public GameBootstrappedEvent(int targetFrameRate)
        {
            TargetFrameRate = targetFrameRate;
        }
    }

    public readonly struct CurrencyChangedEvent : IGameEvent
    {
        public readonly CurrencyType Currency;
        public readonly BigNumber NewBalance;
        public readonly BigNumber Delta;

        public CurrencyChangedEvent(CurrencyType currency, BigNumber newBalance, BigNumber delta)
        {
            Currency = currency;
            NewBalance = newBalance;
            Delta = delta;
        }
    }

    public readonly struct OreDeliveredEvent : IGameEvent
    {
        public readonly string ResourceId;
        public readonly BigNumber Amount;

        public OreDeliveredEvent(string resourceId, BigNumber amount)
        {
            ResourceId = resourceId;
            Amount = amount;
        }
    }

    public readonly struct CargoRocketLaunchedEvent : IGameEvent
    {
        public readonly BigNumber CargoValue;

        public CargoRocketLaunchedEvent(BigNumber cargoValue)
        {
            CargoValue = cargoValue;
        }
    }

    public readonly struct PlanetProgressChangedEvent : IGameEvent
    {
        public readonly string PlanetId;
        public readonly float CompletionRatio; // 0..1
        public readonly bool IsCompleted;

        public PlanetProgressChangedEvent(string planetId, float completionRatio, bool isCompleted)
        {
            PlanetId = planetId;
            CompletionRatio = completionRatio;
            IsCompleted = isCompleted;
        }
    }

    public readonly struct PlanetChangedEvent : IGameEvent
    {
        public readonly string PlanetId;
        public readonly string DisplayName;

        public PlanetChangedEvent(string planetId, string displayName)
        {
            PlanetId = planetId;
            DisplayName = displayName;
        }
    }

    public readonly struct UpgradePurchasedEvent : IGameEvent
    {
        public readonly UpgradeCategory Category;
        public readonly int NewLevel;

        public UpgradePurchasedEvent(UpgradeCategory category, int newLevel)
        {
            Category = category;
            NewLevel = newLevel;
        }
    }

    public readonly struct CrateOpenedEvent : IGameEvent
    {
        public readonly string CrateName;
        public readonly string RewardSummary;

        public CrateOpenedEvent(string crateName, string rewardSummary)
        {
            CrateName = crateName;
            RewardSummary = rewardSummary;
        }
    }

    public readonly struct CharacterSelectedEvent : IGameEvent
    {
        public readonly string CharacterId;
        public readonly string DisplayName;

        public CharacterSelectedEvent(string characterId, string displayName)
        {
            CharacterId = characterId;
            DisplayName = displayName;
        }
    }
}
