using System;
using System.Collections.Generic;

namespace Popups
{
    /// <summary>
    /// Priority-sorted queue (highest priority first; FIFO within same priority).
    /// Insertion is O(n); remove is O(n) in the worst case. Sufficient for popup queues,
    /// which rarely exceed a handful of pending items.
    /// </summary>
    public sealed class PriorityPopupQueue<T> : IPopupQueue<T> where T : IPopupRequest
    {
        private readonly List<T> _items = new List<T>();
        private long _insertionCounter;
        private readonly Dictionary<T, long> _insertionOrder = new Dictionary<T, long>();

        public void Enqueue(T request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            _insertionOrder[request] = ++_insertionCounter;

            int insertAt = 0;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (Compare(request, _items[i]) > 0)
                {
                    insertAt = i + 1;
                    break;
                }
            }
            _items.Insert(insertAt, request);
        }

        public bool TryDequeue(Predicate<T> match, out T removed)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));

            // Walk from highest priority down; return the first match.
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (match(_items[i]))
                {
                    removed = _items[i];
                    _insertionOrder.Remove(removed);
                    _items.RemoveAt(i);
                    return true;
                }
            }
            removed = default;
            return false;
        }

        public bool Remove(T request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_items[i], request))
                {
                    _insertionOrder.Remove(request);
                    _items.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        private int Compare(T a, T b)
        {
            int byPriority = a.Priority.CompareTo(b.Priority);
            if (byPriority != 0) return byPriority;

            long ao = _insertionOrder.TryGetValue(a, out var av) ? av : long.MaxValue;
            long bo = _insertionOrder.TryGetValue(b, out var bv) ? bv : long.MaxValue;
            return bo.CompareTo(ao);
        }
    }
}
