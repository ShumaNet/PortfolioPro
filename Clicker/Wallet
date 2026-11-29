using System;

namespace Clicker.Core
{
    /// <summary>
    /// Чистая модель экономики. Не знает про Unity — легко покрыть юнит-тестами.
    /// События позволяют UI подписаться и обновляться только при изменениях.
    /// </summary>
    public sealed class Wallet
    {
        public int Money { get; private set; }
        public int TapValue { get; private set; } = 1;
        public int PassivePerSecond { get; private set; } = 1;

        public int DoubleTapPrice { get; private set; } = 75;
        public int DoublePassivePrice { get; private set; } = 75;

        private const int DoubleTapPriceStep = 125;
        private const int DoublePassivePriceStep = 50;

        public event Action Changed;
        public event Action<string> UpgradeFailed; // причина для UI/лога

        public void AddTap() => SetMoney(Money + TapValue);
        public void AddPassive() => SetMoney(Money + PassivePerSecond);

        public bool TryBuyDoubleTap()
        {
            if (Money < DoubleTapPrice)
            {
                UpgradeFailed?.Invoke($"Need {DoubleTapPrice - Money} more");
                return false;
            }

            SetMoney(Money - DoubleTapPrice);
            TapValue *= 2;                 // умножаем текущее значение, а не снапшот
            DoubleTapPrice += DoubleTapPriceStep;
            Changed?.Invoke();
            return true;
        }

        public bool TryBuyDoublePassive()
        {
            if (Money < DoublePassivePrice)
            {
                UpgradeFailed?.Invoke($"Need {DoublePassivePrice - Money} more");
                return false;
            }

            SetMoney(Money - DoublePassivePrice);
            PassivePerSecond *= 2;
            DoublePassivePrice += DoublePassivePriceStep;
            Changed?.Invoke();
            return true;
        }

        private void SetMoney(int value)
        {
            Money = value;
            Changed?.Invoke();
        }
    }
}
