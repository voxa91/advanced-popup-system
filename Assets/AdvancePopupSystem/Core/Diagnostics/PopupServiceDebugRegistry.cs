#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace Popups.Diagnostics
{
    /// <summary>
    /// Editor-only registry that <see cref="PopupService"/> instances self-register with at
    /// construction. The debug panel discovers running services through this static.
    /// <para>
    /// Excluded from runtime builds via <c>#if UNITY_EDITOR</c> — zero cost in shipped code.
    /// Uses <see cref="WeakReference{T}"/> so a forgotten <c>Dispose</c> doesn't leak.
    /// </para>
    /// </summary>
    public static class PopupServiceDebugRegistry
    {
        private static readonly List<WeakReference<IPopupService>> _instances =
            new List<WeakReference<IPopupService>>();

        /// <summary>Fired when an instance is added or removed.</summary>
        public static event Action InstancesChanged;

        /// <summary>All currently-live registered services. Dead WeakReferences are pruned on access.</summary>
        public static IReadOnlyList<IPopupService> ActiveInstances
        {
            get
            {
                var live = new List<IPopupService>(_instances.Count);
                for (int i = _instances.Count - 1; i >= 0; i--)
                {
                    if (_instances[i].TryGetTarget(out var svc) && svc != null)
                    {
                        live.Add(svc);
                    }
                    else
                    {
                        _instances.RemoveAt(i);
                    }
                }
                return live;
            }
        }

        public static void Register(IPopupService service)
        {
            if (service == null) return;
            // De-dup
            for (int i = 0; i < _instances.Count; i++)
            {
                if (_instances[i].TryGetTarget(out var existing) && ReferenceEquals(existing, service))
                {
                    return;
                }
            }
            _instances.Add(new WeakReference<IPopupService>(service));
            try { InstancesChanged?.Invoke(); } catch { /* swallow */ }
        }

        public static void Unregister(IPopupService service)
        {
            if (service == null) return;
            for (int i = _instances.Count - 1; i >= 0; i--)
            {
                if (_instances[i].TryGetTarget(out var s) && ReferenceEquals(s, service))
                {
                    _instances.RemoveAt(i);
                    try { InstancesChanged?.Invoke(); } catch { /* swallow */ }
                    return;
                }
            }
        }

        /// <summary>Test helper — clears the registry.</summary>
        public static void ClearForTests()
        {
            _instances.Clear();
            try { InstancesChanged?.Invoke(); } catch { /* swallow */ }
        }
    }
}
#endif
