using TBH.CQ.Gameplay.Expedition;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>接战占位：前后排色块 + 弹道。</summary>
    public sealed class CombatViewStub : MonoBehaviour, ICombatView
    {
        public static CombatViewStub Instance { get; private set; }

        RectTransform _root;
        RectTransform _projectile;
        float _projectileT;
        bool _visible;

        public static CombatViewStub EnsureInstance()
        {
            if (Instance != null)
                return Instance;
            var go = new GameObject(nameof(CombatViewStub));
            DontDestroyOnLoad(go);
            return go.AddComponent<CombatViewStub>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (!_visible || _projectile == null)
                return;

            _projectileT += Time.deltaTime * 2.4f;
            if (_projectileT > 1f)
                _projectileT = 0f;

            var from = new Vector2(-48f, 72f);
            var to = new Vector2(72f, 96f);
            _projectile.anchoredPosition = Vector2.Lerp(from, to, _projectileT);
        }

        public void EnsureBuilt(RectTransform mapContent)
        {
            if (_root != null || mapContent == null)
                return;

            var white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");

            var rootGo = new GameObject("CombatArena", typeof(RectTransform));
            rootGo.transform.SetParent(mapContent, false);
            _root = rootGo.GetComponent<RectTransform>();
            _root.anchorMin = _root.anchorMax = new Vector2(0f, 0f);
            _root.pivot = new Vector2(0.5f, 0f);
            _root.anchoredPosition = new Vector2(520f, ShellLayout.GroundHeight + 8f);
            _root.sizeDelta = new Vector2(280f, 140f);

            CreateBlock(_root, "Ally1", white, new Vector2(-72f, 0f), new Vector2(44f, 64f),
                new Color(0.35f, 0.62f, 0.95f, 1f));
            CreateBlock(_root, "Ally2", white, new Vector2(-24f, 0f), new Vector2(44f, 64f),
                new Color(0.42f, 0.72f, 0.88f, 1f));
            CreateBlock(_root, "Ally3", white, new Vector2(24f, 0f), new Vector2(44f, 64f),
                new Color(0.3f, 0.55f, 0.82f, 1f));

            CreateBlock(_root, "Enemy1", white, new Vector2(56f, 36f), new Vector2(52f, 72f),
                new Color(0.88f, 0.32f, 0.28f, 1f));
            CreateBlock(_root, "Enemy2", white, new Vector2(112f, 36f), new Vector2(52f, 72f),
                new Color(0.78f, 0.24f, 0.22f, 1f));

            _projectile = CreateBlock(_root, "Projectile", white, new Vector2(-48f, 72f), new Vector2(14f, 14f),
                new Color(0.98f, 0.86f, 0.28f, 1f));

            _root.gameObject.SetActive(false);
            _visible = false;
        }

        public void Show()
        {
            if (_root == null)
                return;
            _root.gameObject.SetActive(true);
            _visible = true;
            _projectileT = 0f;
        }

        public void Hide()
        {
            if (_root == null)
                return;
            _root.gameObject.SetActive(false);
            _visible = false;
        }

        public void PulseHit()
        {
            _projectileT = 0f;
        }

        static RectTransform CreateBlock(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }
    }
}
