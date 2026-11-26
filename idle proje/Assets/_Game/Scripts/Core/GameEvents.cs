namespace AstroCore.Core
{
    public enum CurrencyType
    {
        GalacticCredits = 0,
        ResearchPoints = 1,
        QuantumCores = 2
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
}
