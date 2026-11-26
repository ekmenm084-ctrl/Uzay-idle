using AstroCore.Core;
using NUnit.Framework;

namespace AstroCore.Tests.EditMode
{
    public sealed class BigNumberAndEventBusTests
    {
        private readonly struct DummyTestEvent : IGameEvent
        {
            public readonly int Value;
            public DummyTestEvent(int value) => Value = value;
        }

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
        }

        [Test]
        public void BigNumber_NormalizationAndFormatting_FormatsStandardAndAlphabeticalSuffixes()
        {
            Assert.AreEqual("0", BigNumber.Zero.ToShortString());
            Assert.AreEqual("42", new BigNumber(42).ToShortString());
            Assert.AreEqual("999", new BigNumber(999).ToShortString());
            Assert.AreEqual("1.25K", new BigNumber(1250).ToShortString());
            Assert.AreEqual("4.80M", new BigNumber(4_800_000).ToShortString());
            Assert.AreEqual("2.50B", new BigNumber(2.5, 9).ToShortString());
            Assert.AreEqual("1.00T", new BigNumber(1.0, 12).ToShortString());
            Assert.AreEqual("1.00aa", new BigNumber(1.0, 36).ToShortString());
            Assert.AreEqual("3.40ab", new BigNumber(3.4, 39).ToShortString());
        }

        [Test]
        public void BigNumber_AdditionAndSubtraction_ComputesAccuratelyAcrossExponents()
        {
            var a = new BigNumber(1500);
            var b = new BigNumber(2500);
            Assert.AreEqual("4.00K", (a + b).ToShortString());

            var c = a - new BigNumber(500);
            Assert.AreEqual("1.00K", c.ToShortString());

            // Çok uzak üslerde büyük sayı korunmalı (10^40 + 5 = 10^40)
            var huge = new BigNumber(2.5, 40);
            Assert.AreEqual(huge, huge + new BigNumber(5));
        }

        [Test]
        public void BigNumber_MultiplicationDivisionAndPow_HandlesIdleGrowthBeyondDoubleLimit()
        {
            var giantA = new BigNumber(5.0, 250);
            var giantB = new BigNumber(4.0, 200);
            var product = giantA * giantB; // 20 * 10^450 = 2.0 * 10^451

            Assert.AreEqual(451, product.Exponent);
            Assert.AreEqual(2.0, product.Mantissa, 1e-9);

            var quotient = product / giantA;
            Assert.AreEqual(giantB, quotient);

            // Cost(101) = 100 * 1.15^100
            var growth = new BigNumber(100) * BigNumber.Pow(1.15, 100);
            Assert.IsTrue(growth > new BigNumber(1.0, 8));
        }

        [Test]
        public void EventBus_SubscribePublishUnsubscribe_DeliversStructEventsCleanly()
        {
            int receivedSum = 0;
            void Handler(DummyTestEvent evt) => receivedSum += evt.Value;

            EventBus.Subscribe<DummyTestEvent>(Handler);
            EventBus.Publish(new DummyTestEvent(10));
            EventBus.Publish(new DummyTestEvent(15));
            Assert.AreEqual(25, receivedSum);

            EventBus.Unsubscribe<DummyTestEvent>(Handler);
            EventBus.Publish(new DummyTestEvent(100));
            Assert.AreEqual(25, receivedSum);
        }
    }
}
