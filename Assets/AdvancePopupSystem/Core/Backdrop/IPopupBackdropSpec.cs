using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Specifies the backdrop behind a modal popup. Per-popup, nullable on the request:
    /// <c>null</c> means no backdrop and no input block.
    /// </summary>
    public interface IPopupBackdropSpec
    {
        /// <summary>Color (with alpha) painted by the backdrop's Image. Alpha 0 = visually
        /// transparent (still blocks input if <see cref="BlocksInput"/> is true).</summary>
        Color Color { get; }

        /// <summary>If true, the backdrop's GraphicRaycaster eats clicks targeted below it.</summary>
        bool BlocksInput { get; }

        /// <summary>If true, clicking the backdrop calls <c>handle.RequestClose()</c> on the popup.</summary>
        bool CloseOnClick { get; }

        /// <summary>Optional shader / decorator effect applied to the backdrop GameObject.
        /// Null = simple Image only.</summary>
        IPopupBackdropEffect Effect { get; }
    }

    /// <summary>Default mutable implementation. Use <see cref="PopupBackdrop"/> for common presets.</summary>
    public sealed class PopupBackdropSpec : IPopupBackdropSpec
    {
        public Color Color { get; init; } = new Color(0f, 0f, 0f, 0.5f);
        public bool BlocksInput { get; init; } = true;
        public bool CloseOnClick { get; init; } = true;
        public IPopupBackdropEffect Effect { get; init; }
    }

    /// <summary>Common backdrop presets, ready for one-line use at call sites.</summary>
    public static class PopupBackdrop
    {
        public static IPopupBackdropSpec Default => new PopupBackdropSpec();

        public static IPopupBackdropSpec Transparent => new PopupBackdropSpec
        {
            Color = new Color(0, 0, 0, 0),
            BlocksInput = true,
            CloseOnClick = true,
        };

        /// <summary>Heavier dim; click-to-close disabled — forces use of an in-popup button.</summary>
        public static IPopupBackdropSpec Hard => new PopupBackdropSpec
        {
            Color = new Color(0, 0, 0, 0.9f),
            BlocksInput = true,
            CloseOnClick = false,
        };

        /// <summary>Near-opaque overlay, no dismiss — for loading-style popups.</summary>
        public static IPopupBackdropSpec Loading => new PopupBackdropSpec
        {
            Color = new Color(0, 0, 0, 0.85f),
            BlocksInput = true,
            CloseOnClick = false,
        };
    }
}
