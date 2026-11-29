using UnityEngine;
using UnityEngine.UI;
using Clicker.Core;

namespace Clicker.Shop
{
    /// <summary>Один скин. Знает только про себя и сервис сохранения.</summary>
    public sealed class SkinItem : MonoBehaviour
    {
        [SerializeField] private int skinId;
        [SerializeField] private int cost;
        [SerializeField] private Button buyButton;
        [SerializeField] private Button selectButton;

        private SaveService _save;
        private SkinShop _shop;

        public int SkinId => skinId;
        public bool IsBought { get; private set; }
        public bool IsSelected { get; private set; }

        public void Init(SkinShop shop, SaveService save)
        {
            _shop = shop;
            _save = save;
            IsBought = _save.IsSkinBought(skinId);
            Refresh();
        }

        public void Buy()
        {
            if (IsBought || !_shop.TrySpend(cost)) return;

            IsBought = true;
            _save.MarkSkinBought(skinId);
            Refresh();
        }

        public void Select()
        {
            if (!IsBought) return;
            _shop.SelectSkin(this);
            Refresh();
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            Refresh();
        }

        private void Refresh()
        {
            buyButton.gameObject.SetActive(!IsBought);
            selectButton.gameObject.SetActive(IsBought && !IsSelected);
        }
    }
}
