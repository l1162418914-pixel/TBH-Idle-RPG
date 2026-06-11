using TBH.CQ.Gameplay;
using TBH.CQ.Presentation;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Presentation.Camp
{
    /// <summary>L2 左营共处：营火慢闪 + 上升余烬（Quiet 态最亮）。</summary>
    public sealed class CampAmbiencePresenter : MonoBehaviour, ICampAmbiencePresenter
    {
        const int EmberPoolSize = 10;
        const float FireX = 190f;
        const float FireY = 34f;

        RectTransform _root;
        Image _fireCore;
        Image _fireGlow;
        float _intensity = 1f;
        float _pulse;
        float _spawnAccum;

        readonly EmberSlot[] _embers = new EmberSlot[EmberPoolSize];

        struct EmberSlot
        {
            public RectTransform Rt;
            public Image Img;
            public float Life;
            public float MaxLife;
            public Vector2 Velocity;
            public bool Active;
        }

        void Start() => TryAttachToCamp();

        public void Sync(in StageBandPresentationSnapshot snapshot)
        {
            if (!CqModules.CampAmbience)
                return;

            _intensity = ResolveIntensity(in snapshot);
            if (!TryAttachToCamp())
                return;

            var show = _intensity > 0.08f;
            if (_root != null)
                _root.gameObject.SetActive(show);
        }

        public void Tick(float deltaTime)
        {
            if (!CqModules.CampAmbience)
                return;

            if (_root == null && !TryAttachToCamp())
                return;

            if (_root == null || !_root.gameObject.activeInHierarchy)
                return;

            _pulse += deltaTime;
            var pulse = 0.78f + 0.22f * Mathf.Sin(_pulse * 2.2f);
            if (_fireGlow != null)
            {
                var c = new Color(1f, 0.55f, 0.18f, 0.42f * _intensity * pulse);
                _fireGlow.color = c;
            }

            if (_fireCore != null)
            {
                var corePulse = 0.85f + 0.15f * Mathf.Sin(_pulse * 3.4f);
                _fireCore.color = new Color(1f, 0.68f, 0.22f, 0.95f * _intensity * corePulse);
            }

            _spawnAccum += deltaTime * _intensity;
            while (_spawnAccum >= 0.45f)
            {
                _spawnAccum -= 0.45f;
                SpawnEmber();
            }

            TickEmbers(deltaTime);
        }

        static float ResolveIntensity(in StageBandPresentationSnapshot snapshot)
        {
            if (snapshot.IntrusionProfile == AudioIntrusionProfile.Quiet)
                return snapshot.Focus == StageBandFocus.Camp ? 1f : 0.82f;

            return snapshot.Focus == StageBandFocus.Map ? 0.22f : 0.55f;
        }

        bool TryAttachToCamp()
        {
            var content = ShellBootstrap.Instance?.CampMapContent;
            if (content == null)
                return false;

            if (_root != null)
                return true;

            BuildFire(content);
            return true;
        }

        void BuildFire(RectTransform campContent)
        {
            var white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");

            var rootGo = new GameObject("CampAmbienceRoot", typeof(RectTransform));
            rootGo.transform.SetParent(campContent, false);
            _root = rootGo.GetComponent<RectTransform>();
            _root.SetAsFirstSibling();
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.zero;
            _root.pivot = Vector2.zero;
            _root.anchoredPosition = Vector2.zero;
            _root.sizeDelta = Vector2.zero;

            var glowGo = CreateImage(rootGo.transform, "FireGlow", white,
                new Vector2(FireX, FireY), new Vector2(52f, 52f), new Color(1f, 0.55f, 0.18f, 0.42f));
            _fireGlow = glowGo.GetComponent<Image>();

            var coreGo = CreateImage(rootGo.transform, "FireCore", white,
                new Vector2(FireX, FireY + 6f), new Vector2(22f, 28f), new Color(1f, 0.68f, 0.22f, 0.95f));
            _fireCore = coreGo.GetComponent<Image>();

            var logGo = CreateImage(rootGo.transform, "Log", white,
                new Vector2(FireX, FireY - 2f), new Vector2(34f, 10f), new Color(0.35f, 0.22f, 0.14f, 1f));

            var emberRoot = new GameObject("Embers", typeof(RectTransform));
            emberRoot.transform.SetParent(rootGo.transform, false);
            var emberRootRt = emberRoot.GetComponent<RectTransform>();
            emberRootRt.anchorMin = Vector2.zero;
            emberRootRt.anchorMax = Vector2.zero;
            emberRootRt.pivot = Vector2.zero;
            emberRootRt.anchoredPosition = Vector2.zero;
            emberRootRt.sizeDelta = Vector2.zero;

            for (var i = 0; i < EmberPoolSize; i++)
            {
                var emberGo = CreateImage(emberRoot.transform, $"Ember{i}", white,
                    new Vector2(FireX, FireY + 16f), new Vector2(4f, 4f), new Color(1f, 0.72f, 0.28f, 0f));
                _embers[i] = new EmberSlot
                {
                    Rt = emberGo.GetComponent<RectTransform>(),
                    Img = emberGo.GetComponent<Image>(),
                    Active = false,
                };
                emberGo.SetActive(false);
            }
        }

        void SpawnEmber()
        {
            for (var i = 0; i < _embers.Length; i++)
            {
                ref var slot = ref _embers[i];
                if (slot.Active)
                    continue;

                slot.Active = true;
                slot.MaxLife = Random.Range(1.6f, 2.8f);
                slot.Life = slot.MaxLife;
                slot.Velocity = new Vector2(Random.Range(-10f, 10f), Random.Range(18f, 32f));
                if (slot.Rt != null)
                {
                    slot.Rt.gameObject.SetActive(true);
                    slot.Rt.anchoredPosition = new Vector2(
                        FireX + Random.Range(-8f, 8f),
                        FireY + Random.Range(14f, 22f));
                    slot.Rt.sizeDelta = new Vector2(Random.Range(3f, 5f), Random.Range(3f, 5f));
                }

                return;
            }
        }

        void TickEmbers(float deltaTime)
        {
            for (var i = 0; i < _embers.Length; i++)
            {
                ref var slot = ref _embers[i];
                if (!slot.Active || slot.Rt == null)
                    continue;

                slot.Life -= deltaTime;
                if (slot.Life <= 0f)
                {
                    slot.Active = false;
                    slot.Rt.gameObject.SetActive(false);
                    continue;
                }

                slot.Rt.anchoredPosition += slot.Velocity * deltaTime;
                slot.Velocity.x += Random.Range(-8f, 8f) * deltaTime;

                var t = slot.Life / slot.MaxLife;
                if (slot.Img != null)
                    slot.Img.color = new Color(1f, 0.65f + 0.2f * t, 0.2f, t * 0.85f * _intensity);
            }
        }

        static GameObject CreateImage(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size,
            Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }
    }
}
