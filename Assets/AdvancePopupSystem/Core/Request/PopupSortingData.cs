using System;

namespace Popups
{
    /// <summary>
    /// Optional override for a popup's Canvas sorting layer + order.
    /// All-or-nothing: if a request supplies this, both fields apply.
    /// When null, the prefab Canvas's authored values are used unchanged.
    /// </summary>
    public sealed class PopupSortingData
    {
        public string SortingLayer { get; }
        public int SortingOrder { get; }

        public PopupSortingData(string sortingLayer, int sortingOrder)
        {
            if (string.IsNullOrEmpty(sortingLayer))
                throw new ArgumentException("SortingLayer must be non-empty.", nameof(sortingLayer));
            SortingLayer = sortingLayer;
            SortingOrder = sortingOrder;
        }

        public override string ToString() => $"{SortingLayer}:{SortingOrder}";
    }
}
