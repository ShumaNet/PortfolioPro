using UnityEngine;

namespace MinePrototype
{
    public sealed class PrototypeHud : MonoBehaviour
    {
        private const float PanelWidth = 750f;
        private const float PanelHeight = 155f;
        private const float Margin = 18f;
        private const int FontSize = 16;
        [SerializeField] private PrototypePlayer _player;
        [SerializeField] private RailCart _cart;
        [SerializeField] private MineRoute _route;
        private GUIStyle _style;
        private PlayerLoot _loot;

        private void Awake() =>
            _loot = _player.GetComponent<PlayerLoot>();

        private void OnGUI()
        {
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = FontSize, wordWrap = true };
            string prompt = _player.IsPush ? "CART ATTACHED - W / S to move; hold interact to release"
                : _cart.CanInteract(_player.transform.position) ? "Hold interact to take the cart handle" : "Approach the cart from behind";

            if (_cart.IsAtEnd)
                prompt = "END OF TEST ROUTE - S to move backward; hold interact to release";
            else if (_cart.IsAtBeginning)
                prompt = "BEGINNING OF TEST ROUTE - W to move forward";

            float width = Mathf.Min(PanelWidth, Screen.width - Margin * 2f);
            float height = PanelHeight;
            string lootPrompt = _loot != null ? "\n" + _loot.GetPrompt() : string.Empty;
            GUI.Box(new Rect(Margin, Margin, width, height), GUIContent.none);
            GUI.Label(new Rect(Margin * 1.5f, Margin * 1.5f, width - Margin, height),
                $"MINE / FOUNDATION PROTOTYPE    Seed {_route.Seed}\n{_player.GetControls()}\n{prompt}{lootPrompt}\n{_cart.Distance:F1} / {_route.Length:F1} m | {_route.Modules.Count} modules | {_route.Status}", _style);
            if (_player.IsPaused == false && _player.GetComponent<InteractionHud>() == null)
                GUI.DrawTexture(new Rect(Screen.width * 0.5f - 1.5f, Screen.height * 0.5f - 1.5f, 3f, 3f), Texture2D.whiteTexture);
        }

        public void Configure(PrototypePlayer player, RailCart cart, MineRoute route)
        {
            _player = player;
            _cart = cart;
            _route = route;
        }
    }
}
