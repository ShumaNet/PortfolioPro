using UnityEngine;

namespace MinePrototype
{
    [DisallowMultipleComponent]
    public sealed class InteractionHud : MonoBehaviour
    {
        [SerializeField] private PrototypePlayer _player;
        [SerializeField] private PlayerLoot _loot;
        private GUIStyle _style;

        private void OnGUI()
        {
            if (_player == null || _player.IsPaused || _loot == null)
                return;

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(new Rect(Screen.width * 0.5f - 1.5f, Screen.height * 0.5f - 1.5f, 3f, 3f), Texture2D.whiteTexture);
            GUI.color = previous;
            string prompt = _loot.GetPrompt();

            if (prompt.Length == 0)
                return;

            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            Rect area = new(Screen.width * 0.5f - 230f, Screen.height * 0.5f + 14f, 460f, 44f);
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(area, prompt, _style);
        }

        public void Configure(PrototypePlayer player, PlayerLoot loot)
        {
            _player = player;
            _loot = loot;
        }
    }
}
