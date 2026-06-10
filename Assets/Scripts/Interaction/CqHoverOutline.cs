using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Interaction
{
    /// <summary>悬停时 2px 白边，对标 cq_outline.gdshader。</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class CqHoverOutline : MonoBehaviour
    {
        const string ShaderName = "TBH/CQ/OutlineImage";
        const float OutlinePx = 2f;

        static Shader _shader;

        Image _image;
        Material _material;
        bool _visible;

        void Awake() => EnsureMaterial();

        void OnDestroy()
        {
            if (_material != null)
                Destroy(_material);
        }

        public void SetVisible(bool on)
        {
            if (_visible == on)
                return;
            _visible = on;
            EnsureMaterial();
            if (_material != null)
                _material.SetFloat("_Hovered", on ? 1f : 0f);
        }

        void EnsureMaterial()
        {
            if (_material != null)
                return;

            _image = GetComponent<Image>();
            if (_image == null)
                return;

            if (_shader == null)
                _shader = Shader.Find(ShaderName);
            if (_shader == null)
            {
                Debug.LogWarning($"[CqHoverOutline] shader missing: {ShaderName}");
                return;
            }

            _material = new Material(_shader)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            _material.SetFloat("_OutlinePx", OutlinePx);
            _material.SetColor("_OutlineColor", Color.white);
            _material.SetFloat("_Hovered", _visible ? 1f : 0f);
            _image.material = _material;
        }
    }
}
