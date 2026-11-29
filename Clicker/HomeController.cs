using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Clicker.Core;

namespace Clicker.Gameplay
{
    /// <summary>
    /// Контроллер главного экрана. Отвечает только за связь Wallet ↔ UI и тик пассивного дохода.
    /// </summary>
    public sealed class HomeController : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Text moneyText;
        [SerializeField] private Text passiveText;
        [SerializeField] private Text tapText;
        [SerializeField] private Text doublePassivePriceText;
        [SerializeField] private Text doubleTapPriceText;
        [SerializeField] private Text doublePassiveValueText;
        [SerializeField] private Text doubleTapValueText;

        [Header("Scene")]
        [SerializeField] private string marketSceneName = "Market";
        [SerializeField] private float passiveTickSeconds = 1f;

        private Wallet _wallet;
        private SaveService _save;

        private void Awake()
        {
            _save = new SaveService();
            _wallet = new Wallet();

            // восстанавливаем деньги из сохранения
            var loaded = _save.LoadMoney(0);
            if (loaded > 0) _wallet.AddPassiveForLoad(loaded); // см. примечание ниже

            _wallet.Changed += RefreshUI;
            RefreshUI();
        }

        private void OnEnable() => StartCoroutine(PassiveTick());
        private void OnDisable() => StopAllCoroutines();
        private void OnDestroy() => _wallet.Changed -= RefreshUI;

        /// <summary>Пассивный доход тикает раз в секунду, а не один раз за Start.</summary>
        private IEnumerator PassiveTick()
        {
            var wait = new WaitForSeconds(passiveTickSeconds);
            while (true)
            {
                yield return wait;
                _wallet.AddPassive();
                _save.SaveMoney(_wallet.Money);
            }
        }

        public void OnMainButtonClick() => _wallet.AddTap();
        public void OnBuyDoubleTap() => _wallet.TryBuyDoubleTap();
        public void OnBuyDoublePassive() => _wallet.TryBuyDoublePassive();

        public void GoHome() => SceneManager.LoadScene(marketSceneName);

        private void RefreshUI()
        {
            moneyText.text = $"Money: {_wallet.Money}";
            passiveText.text = $"Passive: +{_wallet.PassivePerSecond}/s";
            tapText.text = $"Tap: +{_wallet.TapValue}";
            doublePassivePriceText.text = $"Cost: {_wallet.DoublePassivePrice}";
            doubleTapPriceText.text = $"Cost: {_wallet.DoubleTapPrice}";
            doublePassiveValueText.text = $"DoublePassive: +{_wallet.PassivePerSecond}";
            doubleTapValueText.text = $"DoubleTap: +{_wallet.TapValue}";
        }
    }
}
