using System.Collections.Generic;
using UnityEngine;

namespace TBH.CQ.Interaction
{
    /// <summary>建筑屋顶落脚平台（MapContent 本地坐标）。</summary>
    [DisallowMultipleComponent]
    public sealed class CqRoofPlatform : MonoBehaviour
    {
        RectTransform _building;
        float _deckWidth = 60f;
        float _deckLocalY = 80f;
        float _edgeInset = 6f;

        public float DeckStandY
        {
            get
            {
                if (_building == null)
                    _building = transform as RectTransform;
                return _building != null ? _building.anchoredPosition.y + _deckLocalY : _deckLocalY;
            }
        }

        public float BuildingCenterX
        {
            get
            {
                if (_building == null)
                    _building = transform as RectTransform;
                return _building != null ? _building.anchoredPosition.x : 0f;
            }
        }

        public void Configure(float deckWidth, float deckLocalY, float edgeInset = 6f)
        {
            _deckWidth = deckWidth;
            _deckLocalY = deckLocalY;
            _edgeInset = edgeInset;
            _building = transform as RectTransform;
        }

        void OnEnable() => CqRoofRegistry.Register(this);
        void OnDisable() => CqRoofRegistry.Unregister(this);

        public bool ContainsFeetX(float mapFeetCenterX, float unitHalfWidth)
        {
            var cx = BuildingCenterX;
            var min = cx - _deckWidth * 0.5f + _edgeInset;
            var max = cx + _deckWidth * 0.5f - _edgeInset;
            return mapFeetCenterX + unitHalfWidth > min && mapFeetCenterX - unitHalfWidth < max;
        }
    }

    public static class CqRoofRegistry
    {
        static readonly List<CqRoofPlatform> Items = new();

        public static IReadOnlyList<CqRoofPlatform> All => Items;

        public static void Register(CqRoofPlatform roof)
        {
            if (!Items.Contains(roof))
                Items.Add(roof);
        }

        public static void Unregister(CqRoofPlatform roof) => Items.Remove(roof);
    }
}
