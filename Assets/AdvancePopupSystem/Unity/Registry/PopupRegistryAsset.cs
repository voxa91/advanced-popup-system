using System;
using System.Collections.Generic;
using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Designer-driven <see cref="IPopupRegistry"/> implementation (secondary mechanism).
    /// Drag prefabs / type assembly-qualified names into the inspector. The engine consults
    /// this only after <see cref="IPopupAssetProvider"/> on the controller has been checked.
    /// <para>
    /// Content binders aren't serialized here — they typically have DI-injected dependencies
    /// (<c>ICmsService</c>, <c>IRemoteImageLoader</c>, etc.). Use a code-side
    /// <see cref="PopupRegistry"/> wrapper for those.
    /// </para>
    /// </summary>
    [CreateAssetMenu(menuName = "Popups/Asset Registry", fileName = "PopupAssetRegistry")]
    public sealed class PopupRegistryAsset : ScriptableObject, IPopupRegistry
    {
        [Tooltip("Direct prefab references. Use the assembly-qualified type name " +
                 "(e.g. \"MyGame.Popups.ConfirmDialogController, MyGame\").")]
        [SerializeField] private List<PrefabEntry> _prefabs = new List<PrefabEntry>();

        [Tooltip("Resources/-folder path lookups. Use the assembly-qualified type name.")]
        [SerializeField] private List<ResourceEntry> _resources = new List<ResourceEntry>();

        // Type-name-to-Type cache to avoid per-Show reflection.
        private readonly Dictionary<string, Type> _typeCache = new Dictionary<string, Type>();
        // Resolved registration cache (built lazily on first lookup, invalidated when entries change in editor).
        private readonly Dictionary<Type, PopupRegistration> _registrationCache = new Dictionary<Type, PopupRegistration>();
        private bool _cacheBuilt;

        [Serializable]
        private struct PrefabEntry
        {
            [ControllerTypePicker] public string ControllerTypeName;
            public GameObject Prefab;
        }

        [Serializable]
        private struct ResourceEntry
        {
            [ControllerTypePicker] public string ControllerTypeName;
            public string ResourcesPath;
        }

        // ── IPopupRegistry ─────────────────────────────────────────

        // The asset is a fixed data source — Register/Unregister are not supported.
        public void Register<TController>(IPopupAssetSource source) where TController : class, IPopupController
            => throw new InvalidOperationException(
                $"{nameof(PopupRegistryAsset)} is read-only at runtime. Edit the asset in the Inspector.");

        public void Register<TController>(PopupRegistration registration) where TController : class, IPopupController
            => throw new InvalidOperationException(
                $"{nameof(PopupRegistryAsset)} is read-only at runtime. Edit the asset in the Inspector.");

        public void Unregister<TController>() where TController : class, IPopupController
            => throw new InvalidOperationException(
                $"{nameof(PopupRegistryAsset)} is read-only at runtime. Edit the asset in the Inspector.");

        public bool TryGet(Type controllerType, out PopupRegistration registration)
        {
            if (!_cacheBuilt) BuildCache();
            return _registrationCache.TryGetValue(controllerType, out registration);
        }

        // ── Cache build & invalidation ─────────────────────────────

        private void BuildCache()
        {
            _registrationCache.Clear();
            _typeCache.Clear();

            foreach (var e in _prefabs)
            {
                if (e.Prefab == null) continue;
                var t = ResolveType(e.ControllerTypeName);
                if (t == null) continue;
                _registrationCache[t] = new PopupRegistration(new PrefabRefAssetSource(e.Prefab));
            }

            foreach (var e in _resources)
            {
                if (string.IsNullOrEmpty(e.ResourcesPath)) continue;
                var t = ResolveType(e.ControllerTypeName);
                if (t == null) continue;
                if (_registrationCache.ContainsKey(t)) continue;   // prefab entry takes precedence
                _registrationCache[t] = new PopupRegistration(new ResourcesAssetSource(e.ResourcesPath));
            }

            _cacheBuilt = true;
        }

        private Type ResolveType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) return null;
            if (_typeCache.TryGetValue(typeName, out var t)) return t;

            t = Type.GetType(typeName);
            if (t == null)
            {
                Debug.LogWarning($"[{nameof(PopupRegistryAsset)}] Unable to resolve type '{typeName}'. " +
                                 $"Use assembly-qualified name (e.g. \"Namespace.TypeName, AssemblyName\").",
                                 this);
            }
            _typeCache[typeName] = t;   // cache the null too — don't keep retrying
            return t;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            _cacheBuilt = false;   // rebuild on next access
            _registrationCache.Clear();
            _typeCache.Clear();
        }
#endif

        // ── Editor-time API for tests / programmatic setup ─────────

        /// <summary>Test/setup helper — adds an in-memory prefab entry without going through serialization.
        /// Used by tests; in production, edit the asset in the Inspector.</summary>
        public void AddPrefabEntry_ForTests<TController>(GameObject prefab) where TController : class, IPopupController
        {
            var typeName = typeof(TController).AssemblyQualifiedName;
            _prefabs.Add(new PrefabEntry { ControllerTypeName = typeName, Prefab = prefab });
            _cacheBuilt = false;
        }

        /// <summary>Test/setup helper — adds an in-memory Resources entry.</summary>
        public void AddResourceEntry_ForTests<TController>(string resourcesPath) where TController : class, IPopupController
        {
            var typeName = typeof(TController).AssemblyQualifiedName;
            _resources.Add(new ResourceEntry { ControllerTypeName = typeName, ResourcesPath = resourcesPath });
            _cacheBuilt = false;
        }
    }
}
