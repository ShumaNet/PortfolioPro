using UnityEngine;
using TMPro;
using Clicker.Core;

namespace Clicker.Shop
{
    /// <summary>Магазин скинов. Хранит общий кошелёк и активный скин.</summary>
    public sealed class SkinShop : MonoBehaviour
    {
        [SerializeField] private int startMoney = 500;
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private SkinItem[] skins;

        private SaveService _save;
        private int _money;
        private int _activeSkinId;

        public bool TrySpend(int amount)
        {
            if (_money < amount) return false;
            _money -= amount;
            _save.SaveMoney(_money);
            RefreshMoney();
            return true;
        }

        private void Awake()
        {
            _save = new SaveService();
            _money = _save.LoadMoney(startMoney);
            _activeSkinId = _save.LoadActiveSkin(0);
        }

        private void Start()
        {
            if (skins.Length == 0) return;

            // защита от битого сохранения: ID мог выйти за границы массива
            if (_activeSkinId < 0 || _activeSkinId >= skins.Length)
                _activeSkinId = 0;

            _save.MarkSkinBought(_activeSkinId);
            _save.SaveActiveSkin(_activeSkinId);

            foreach (var skin in skins)
            {
                skin.Init(this, _save);
                skin.SetSelected(skin.SkinId == _activeSkinId);
            }

            RefreshMoney();
        }

        public void SelectSkin(SkinItem skin)
        {
            _activeSkinId = skin.SkinId;
            _save.SaveActiveSkin(_activeSkinId);

            foreach (var s in skins)
                s.SetSelected(s.SkinId == _activeSkinId);
        }

        private void RefreshMoney() => moneyText.text = $"Монет: {_money}";
    }
}
