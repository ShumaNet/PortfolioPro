using UnityEngine;

namespace Clicker.Core
{
    /// <summary>
    /// Инкапсулирует PlayerPrefs. Если завтра захотим JSON/облако — меняем только этот класс.
    /// </summary>
    public sealed class SaveService
    {
        private const string MoneyKey = "money";
        private const string SkinKey = "scinsID";
        private const string SkinBoughtPrefix = "buy";

        public int LoadMoney(int fallback) => PlayerPrefs.GetInt(MoneyKey, fallback);
        public void SaveMoney(int value) { PlayerPrefs.SetInt(MoneyKey, value); PlayerPrefs.Save(); }

        public int LoadActiveSkin(int fallback) => PlayerPrefs.GetInt(SkinKey, fallback);
        public void SaveActiveSkin(int id) { PlayerPrefs.SetInt(SkinKey, id); PlayerPrefs.Save(); }

        public bool IsSkinBought(int id) => PlayerPrefs.GetInt(SkinBoughtPrefix + id, 0) == 1;
        public void MarkSkinBought(int id) { PlayerPrefs.SetInt(SkinBoughtPrefix + id, 1); PlayerPrefs.Save(); }
    }
}
