using System;

namespace DragonKebab
{
    public sealed class Economy
    {
        public int Money { get; private set; }
        public event Action<int> Changed;

        public Economy(int start) { Money = Math.Max(0, start); }

        public void Add(int value)
        {
            if (value <= 0) return;
            Money = (int)Math.Min((long)Money + value, int.MaxValue);
            Changed?.Invoke(Money);
        }

        // Switching village swaps the whole purse (each village keeps its own coins).
        public void Reset(int value)
        {
            Money = Math.Max(0, value);
            Changed?.Invoke(Money);
        }

        public bool TrySpend(int value)
        {
            if (value < 0 || value > Money) return false;
            Money -= value;
            Changed?.Invoke(Money);
            return true;
        }
    }

    public static class UnlockMath
    {
        // How much the player pays to a pad in one tick.
        public static int NextPayment(int price, int paid, int money)
        {
            int left = price - paid;
            if (left <= 0 || money <= 0) return 0;
            return Math.Min(Math.Min(Balance.PayStep(price), left), money);
        }
    }
}
