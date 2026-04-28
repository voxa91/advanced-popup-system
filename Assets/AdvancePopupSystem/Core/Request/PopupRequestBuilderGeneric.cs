using System;

namespace Popups
{
    /// <summary>
    /// Typed variant of <see cref="PopupRequestBuilder"/> — produced by
    /// <c>PopupRequest.For&lt;TController, TParam, TResult&gt;(payload)</c>.
    /// Each <c>With*</c> method is hidden via <c>new</c> so chained calls preserve the typed
    /// return; <see cref="Build"/> returns <see cref="PopupRequest{TResult}"/>.
    /// </summary>
    public sealed class PopupRequestBuilder<TResult> : PopupRequestBuilder
    {
        public PopupRequestBuilder(Type controllerType, object payload) : base(controllerType, payload) { }

        // ── With* (typed return) ──────────────────────────────────

        public new PopupRequestBuilder<TResult> WithAssetSource(IPopupAssetSource src) { _assetSource = src; return this; }
        public new PopupRequestBuilder<TResult> WithContentBinder(IPopupContentBinder b) { _contentBinder = b; return this; }
        public new PopupRequestBuilder<TResult> WithSorting(PopupSortingData s) { _sorting = s; return this; }
        public new PopupRequestBuilder<TResult> WithBackdrop(IPopupBackdropSpec b) { _backdrop = b; return this; }
        public new PopupRequestBuilder<TResult> WithLoadPolicy(LoadPolicy p) { _loadPolicy = p; return this; }
        public new PopupRequestBuilder<TResult> WithDisplayMode(PopupDisplayMode m) { _displayMode = m; return this; }
        public new PopupRequestBuilder<TResult> WithPriority(int p) { _priority = p; return this; }

        // ── Shortcuts (typed return) ──────────────────────────────

        public new PopupRequestBuilder<TResult> AsModal() { _backdrop = PopupBackdrop.Default; return this; }
        public new PopupRequestBuilder<TResult> AsHardModal() { _backdrop = PopupBackdrop.Hard; return this; }
        public new PopupRequestBuilder<TResult> AsToast()
        {
            _backdrop = null;
            _displayMode = PopupDisplayMode.OnTopShowPrevious;
            return this;
        }
        public new PopupRequestBuilder<TResult> OnTopShowPrevious() { _displayMode = PopupDisplayMode.OnTopShowPrevious; return this; }
        public new PopupRequestBuilder<TResult> OnTopHidePrevious() { _displayMode = PopupDisplayMode.OnTopHidePrevious; return this; }

        // ── Build (typed return) ──────────────────────────────────

        public new PopupRequest<TResult> Build()
        {
            return new PopupRequest<TResult>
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
