using System;

namespace Popups
{
    /// <summary>
    /// Walks the asset-source resolution chain for a request:
    /// 1. <see cref="PopupRequest.AssetSource"/> (per-call override)
    /// 2. <see cref="IPopupAssetProvider"/> on the controller (the 90% path)
    /// 3. <see cref="IPopupRegistry"/> lookup by controller type
    /// 4. Throws with a clear remediation message.
    /// </summary>
    public sealed class PopupAssetSourceResolver
    {
        private readonly IPopupRegistry _registry;

        public PopupAssetSourceResolver(IPopupRegistry registry)
        {
            _registry = registry;
        }

        public IPopupAssetSource Resolve(PopupRequest request, IPopupController controller)
        {
            if (request.AssetSource != null) return request.AssetSource;

            if (controller is IPopupAssetProvider provider)
            {
                var src = provider.GetAssetSource();
                if (src != null) return src;
            }

            if (_registry != null && _registry.TryGet(request.ControllerType, out var reg))
                return reg.AssetSource;

            throw new InvalidOperationException(
                $"Cannot resolve asset source for {request.ControllerType.Name}. Either:\n" +
                $"  • Implement IPopupAssetProvider on the controller, or\n" +
                $"  • Register it in the IPopupRegistry passed to PopupServiceConfig, or\n" +
                $"  • Set .WithAssetSource(...) on the request.");
        }
    }
}
