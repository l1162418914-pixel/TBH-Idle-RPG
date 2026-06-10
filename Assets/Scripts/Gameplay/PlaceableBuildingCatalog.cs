using System.Collections.Generic;

namespace TBH.CQ.Gameplay
{
    /// <summary>CQ 式可放置建筑目录（建造面板列表）。</summary>
    public static class PlaceableBuildingCatalog
    {
        public readonly struct Entry
        {
            public string Id { get; }
            public string Title { get; }
            public int PlaceCost { get; }
            /// <summary>占格宽度（格数）。</summary>
            public int GridWidth { get; }
            public float VisualWidth { get; }
            public float VisualHeight { get; }

            public Entry(string id, string title, int placeCost, int gridWidth, float visualW, float visualH)
            {
                Id = id;
                Title = title;
                PlaceCost = placeCost;
                GridWidth = gridWidth;
                VisualWidth = visualW;
                VisualHeight = visualH;
            }
        }

        static readonly Entry[] Items =
        {
            new("tent", "帐篷", 200, 1, 48f, 56f),
            new("house", "小屋", 350, 2, 80f, 72f),
            new("hall", "会堂", 500, 4, 120f, 88f),
            new("cathedral", "大教堂", 600, 5, 140f, 110f),
        };

        public static IReadOnlyList<Entry> All => Items;

        public static bool TryGet(string id, out Entry entry)
        {
            foreach (var e in Items)
            {
                if (e.Id == id)
                {
                    entry = e;
                    return true;
                }
            }
            entry = default;
            return false;
        }
    }
}
