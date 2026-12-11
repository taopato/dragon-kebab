using NUnit.Framework;

namespace DragonKebab.Tests
{
    public sealed class CoreTests
    {
        [Test]
        public void EconomyNeverGoesNegative()
        {
            var e = new Economy(10);
            Assert.IsFalse(e.TrySpend(11));
            Assert.IsTrue(e.TrySpend(10));
            Assert.AreEqual(0, e.Money);
            e.Add(-5);
            Assert.AreEqual(0, e.Money);
        }

        [Test]
        public void BillsSumToAmount()
        {
            foreach (int amount in new[] { 1, 5, 7, 15, 23, 100 })
            {
                int sum = 0;
                foreach (int b in Balance.Bills(amount)) { Assert.Greater(b, 0); sum += b; }
                Assert.AreEqual(amount, sum);
            }
            Assert.AreEqual(0, Balance.Bills(0).Length);
        }

        [Test]
        public void UnlockPaymentStopsAtPriceAndMoney()
        {
            Assert.AreEqual(2, UnlockMath.NextPayment(30, 0, 100));
            Assert.AreEqual(1, UnlockMath.NextPayment(30, 29, 100));
            Assert.AreEqual(0, UnlockMath.NextPayment(30, 30, 100));
            Assert.AreEqual(3, UnlockMath.NextPayment(300, 0, 3));
            Assert.AreEqual(0, UnlockMath.NextPayment(300, 0, 0));
        }

        [Test]
        public void SaveRoundTripKeepsPartialPayments()
        {
            var s = new SaveData { money = 42, wave = 3 };
            s.SetPaid("grill2", 12);
            s.Unlock("tower1");
            var back = SaveData.FromJson(s.ToJson());
            Assert.AreEqual(42, back.money);
            Assert.AreEqual(3, back.wave);
            Assert.AreEqual(12, back.GetPaid("grill2"));
            Assert.IsTrue(back.IsUnlocked("tower1"));
            back.Unlock("grill2");
            Assert.AreEqual(0, back.GetPaid("grill2"));
            Assert.IsNotNull(SaveData.FromJson("{broken"));
        }

        [Test]
        public void CustomerOrdersAreInRange()
        {
            for (float r = 0f; r < 1f; r += 0.05f)
            {
                int villager = Balance.CustomerOrder(false, r), knight = Balance.CustomerOrder(true, r);
                Assert.That(villager, Is.InRange(1, 3));
                Assert.That(knight, Is.InRange(3, 5));
            }
        }

        [Test]
        public void TranslationsAreComplete()
        {
            Assert.IsEmpty(Loc.Problems(), string.Join(", ", Loc.Problems()));
        }
    }
}
