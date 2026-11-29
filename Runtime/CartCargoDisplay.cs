using UnityEngine;

namespace MinePrototype
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class CartCargoDisplay : MonoBehaviour
    {
        [SerializeField] private CartCargo _cargo;
        [SerializeField] private TextMesh _text;
        [SerializeField] private Material _textMaterial;
        [SerializeField, Min(1f)] private float _maxViewDistance = 10f;
        private Material _runtimeMaterial;
        private Camera _viewCamera;
        private MaterialPropertyBlock _fontProperties;

        public TextMesh Text =>
            _text;

        private void OnEnable()
        {
            if (_cargo == null)
                return;

            _cargo.Changed += Refresh;
            BindMaterial();
            Refresh();
        }

        private void OnDisable()
        {
            if (_cargo != null)
                _cargo.Changed -= Refresh;

            if (_runtimeMaterial != null)
                Destroy(_runtimeMaterial);

            _runtimeMaterial = null;
        }

        private void LateUpdate()
        {
            FitText();
            BindMaterial();

            if (_text == null)
                return;

            if (Application.isPlaying == false)
            {
                _text.GetComponent<Renderer>().enabled = true;

                return;
            }

            _viewCamera = _viewCamera != null ? _viewCamera : Camera.main;
            _text.GetComponent<Renderer>().enabled = _viewCamera == null || Vector3.Distance(_viewCamera.transform.position, _text.transform.position) <= _maxViewDistance;
        }

        public void Configure(CartCargo cargo, TextMesh text, Material material = null)
        {
            if (_cargo != null)
                _cargo.Changed -= Refresh;

            _cargo = cargo;
            _text = text;

            if (material != null)
            {
                _textMaterial = material;
                _text.GetComponent<Renderer>().sharedMaterial = material;
            }

            if (isActiveAndEnabled)
                _cargo.Changed += Refresh;

            Refresh();
        }

        public void Refresh()
        {
            if (_text == null || _cargo == null)
                return;

            string value = "$" + _cargo.DollarValue;
            _text.text = value;
            _text.characterSize = 1f;
            FitText();
        }

        private void BindMaterial()
        {
            if (_text == null || _textMaterial == null)
                return;

            Renderer renderer = _text.GetComponent<Renderer>();
            _fontProperties ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_fontProperties);
            _fontProperties.SetTexture("_MainTex", _text.font.material.mainTexture);
            renderer.SetPropertyBlock(_fontProperties);

            if (Application.isPlaying == false)
            {
                renderer.sharedMaterial = _textMaterial;

                return;
            }

            if (_runtimeMaterial == null)
            {
                _runtimeMaterial = new Material(_textMaterial) { name = "World cargo font instance" };
            }

            if (_text.GetComponent<Renderer>().sharedMaterial != _runtimeMaterial)
                _text.GetComponent<Renderer>().sharedMaterial = _runtimeMaterial;

            _runtimeMaterial.mainTexture = _text.font.material.mainTexture;
        }

        private void FitText()
        {
            if (_text == null)
                return;

            Vector3 size = _text.GetComponent<Renderer>().localBounds.size;

            if (size.x < 0.001f || size.y < 0.001f)
                return;

            _text.transform.localScale = Vector3.one * CargoMath.GetTextScale(size);
        }
    }
}
