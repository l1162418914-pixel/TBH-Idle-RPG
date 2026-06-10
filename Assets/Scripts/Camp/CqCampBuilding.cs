using TBH.CQ.Gameplay;
using TBH.CQ.Interaction;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Camp
{
    /// <summary>已放置建筑：格坐标 + 体积。</summary>
    [DisallowMultipleComponent]
    public sealed class CqCampBuilding : MonoBehaviour
    {
        static int _nextInstanceId = 1;

        [SerializeField] string instanceId;
        [SerializeField] string defId;
        [SerializeField] int gridLeft;
        [SerializeField] int gridWidth;
        [SerializeField] bool isPlayerPlaced;

        RectTransform _rt;

        public string InstanceId => instanceId;
        public string DefId => defId;
        public int GridLeft => gridLeft;
        public int GridWidth => gridWidth;
        public bool IsPlayerPlaced => isPlayerPlaced;

        public void Initialize(string def, int left, int width, bool playerPlaced)
        {
            defId = def;
            gridLeft = left;
            gridWidth = width;
            isPlayerPlaced = playerPlaced;
            instanceId = $"bld_{_nextInstanceId++}";
            _rt = GetComponent<RectTransform>();
            CqCampBuildingRegistry.Register(this);
        }

        void OnEnable()
        {
            _rt = GetComponent<RectTransform>();
            if (!string.IsNullOrEmpty(instanceId))
                CqCampBuildingRegistry.Register(this);
        }

        void OnDisable() => CqCampBuildingRegistry.Unregister(this);

        public static CqCampBuilding Spawn(
            RectTransform mapContent,
            PlaceableBuildingCatalog.Entry def,
            int left)
        {
            var style = StyleFor(def.Id);
            var go = CqMapVisualFactory.BuildBuilding(mapContent, $"Placed_{def.Id}_{left}", style, def.VisualWidth, def.VisualHeight);
            var centerX = CqCampGrid.GridLeftToMapCenterX(left, def.GridWidth);
            PinBottomCenter(go, centerX, CqCampGrid.GroundY, def.VisualWidth, def.VisualHeight);

            var camp = go.gameObject.AddComponent<CqCampBuilding>();
            camp.Initialize(def.Id, left, def.GridWidth, playerPlaced: true);

            var pick = go.gameObject.GetComponent<CqPickable>() ?? go.gameObject.AddComponent<CqPickable>();
            if (PlaceableBuildingCatalog.TryGet(def.Id, out var entry))
            {
                pick.ConfigureAsBuilding(def.Id, entry.Title, $"{entry.Title}\n占格 {entry.GridWidth} · 花费 {entry.PlaceCost} 金");
            }

            return camp;
        }

        public static void RegisterExisting(RectTransform rt, string def, int left, int width)
        {
            var camp = rt.gameObject.GetComponent<CqCampBuilding>() ?? rt.gameObject.AddComponent<CqCampBuilding>();
            camp.defId = def;
            camp.gridLeft = left;
            camp.gridWidth = width;
            camp.isPlayerPlaced = false;
            camp.instanceId = $"bld_{_nextInstanceId++}";
            camp._rt = rt;
            CqCampBuildingRegistry.Register(camp);
        }

        static CqMapVisualFactory.BuildingStyle StyleFor(string id) => id switch
        {
            "tent" => new CqMapVisualFactory.BuildingStyle
            {
                Wall = new Color(0.92f, 0.88f, 0.78f, 1f),
                Roof = new Color(0.78f, 0.22f, 0.18f, 1f),
                Trim = new Color(0.55f, 0.32f, 0.22f, 1f)
            },
            "house" => new CqMapVisualFactory.BuildingStyle
            {
                Wall = new Color(0.82f, 0.58f, 0.38f, 1f),
                Roof = new Color(0.55f, 0.32f, 0.22f, 1f),
                Trim = new Color(0.42f, 0.28f, 0.18f, 1f)
            },
            "hall" => new CqMapVisualFactory.BuildingStyle
            {
                Wall = new Color(0.72f, 0.42f, 0.32f, 1f),
                Roof = new Color(0.88f, 0.28f, 0.18f, 1f),
                Trim = new Color(0.38f, 0.32f, 0.48f, 1f)
            },
            _ => new CqMapVisualFactory.BuildingStyle
            {
                Wall = new Color(0.68f, 0.62f, 0.78f, 1f),
                Roof = new Color(0.55f, 0.38f, 0.72f, 1f),
                Trim = new Color(0.38f, 0.32f, 0.48f, 1f)
            }
        };

        static void PinBottomCenter(RectTransform rt, float centerX, float y, float w, float h)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(centerX, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }

    public static class CqCampBuildingRegistry
    {
        static readonly System.Collections.Generic.List<CqCampBuilding> Items = new();

        public static System.Collections.Generic.IReadOnlyList<CqCampBuilding> All => Items;

        public static void Register(CqCampBuilding b)
        {
            if (b != null && !Items.Contains(b))
                Items.Add(b);
        }

        public static void Unregister(CqCampBuilding b) => Items.Remove(b);

        public static bool CanPlace(int gridLeft, int gridWidth, float mapWidth, string ignoreInstanceId = null)
        {
            if (!CqCampGrid.IsRangeInBounds(gridLeft, gridWidth, mapWidth))
                return false;

            foreach (var b in Items)
            {
                if (b == null || !b.isActiveAndEnabled)
                    continue;
                if (ignoreInstanceId != null && b.InstanceId == ignoreInstanceId)
                    continue;
                if (CqCampGrid.RangesOverlap(gridLeft, gridWidth, b.GridLeft, b.GridWidth))
                    return false;
            }

            return true;
        }
    }
}
