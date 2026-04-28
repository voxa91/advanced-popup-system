using System;

namespace Popups
{
    /// <summary>
    /// Fluent builder for <see cref="PopupRequest"/>.
    /// Construct via <c>PopupRequest.For&lt;...&gt;()</c>, chain <c>With*</c> methods,
    /// call <c>Build()</c>.
    /// </summary>
    public class PopupRequestBuilder
    {
        protected readonly Type _controllerType;
        protected readonly object _payload;

        protected IPopupAssetSource _assetSource;
        protected IPopupContentBinder _contentBinder;
        protected PopupSortingData _sorting;
        protected IPopupBackdropSpec _backdrop;
        protected LoadPolicy _loadPolicy = LoadPolicy.Default;
        protected PopupDisplayMode _displayMode = PopupDisplayMode.Regular;
        protected int _priority;

        public PopupRequestBuilder(Type controllerType, object payload)
        {
            _controllerType = controllerType ?? throw new ArgumentNullException(nameof(controllerType));
            _payload = payload;
        }

        // ── Primitive With* methods ────────────────────────────────

        public PopupRequestBuilder WithAssetSource(IPopupAssetSource src) { _assetSource = src; return this; }
        public PopupRequestBuilder WithContentBinder(IPopupContentBinder b) { _contentBinder = b; return this; }
        public PopupRequestBuilder WithSorting(PopupSortingData s) { _sorting = s; return this; }
        public PopupRequestBuilder WithBackdrop(IPopupBackdropSpec b) { _backdrop = b; return this; }
        public PopupRequestBuilder WithLoadPolicy(LoadPolicy p) { _loadPolicy = p; return this; }
        public PopupRequestBuilder WithDisplayMode(PopupDisplayMode m) { _displayMode = m; return this; }
        public PopupRequestBuilder WithPriority(int p) { _priority = p; return this; }

        // ── Convenience shortcuts ──────────────────────────────────

        public PopupRequestBuilder AsModal() { _backdrop = PopupBackdrop.Default; return this; }
        public PopupRequestBuilder AsHardModal() { _backdrop = PopupBackdrop.Hard; return this; }
        public PopupRequestBuilder AsToast()
        {
            _backdrop = null;
            _displayMode = PopupDisplayMode.OnTopShowPrevious;
            return this;
        }
        public PopupRequestBuilder OnTopShowPrevious() { _displayMode = PopupDisplayMode.OnTopShowPrevious; return this; }
        public PopupRequestBuilder OnTopHidePrevious() { _displayMode = PopupDisplayMode.OnTopHidePrevious; return this; }

        // ── Build ──────────────────────────────────────────────────

        public virtual PopupRequest Build()
        {
            return new PopupRequest
            {
                ControllerType = _controllerType,
                Payload = _payload,
                AssetSource = _assetSource,
                ContentBinder = _contentBinder,
                Sorting = _sorting,
                Backdrop = _backdrop,
                LoadPolicy = _loadPolicy,
                DisplayMode = _displayMode,
                Priority = _priority,
            };
        }
    }
}
