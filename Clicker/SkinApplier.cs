using UnityEngine;
using Clicker.Core;

namespace Clicker.Shop
{
    /// <summary>Применяет сохранённый скин к игроку. Безопасно при пустом массиве/битом ID.</summary>
    public sealed class SkinApplier : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] skins;

        private void Start()
        {
            if (spriteRenderer == null || skins == null || skins.Length == 0) return;

            var id = new SaveService().LoadActiveSkin(0);
            if (id < 0 || id >= skins.Length) id = 0;

            spriteRenderer.sprite = skins[id];
        }
    }
}
