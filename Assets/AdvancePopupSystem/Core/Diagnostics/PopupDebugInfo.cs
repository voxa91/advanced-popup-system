#if UNITY_EDITOR
using System;
using UnityEngine;

namespace Popups.Diagnostics
{
    /// <summary>
    /// Editor-only snapshot of one popup's runtime state — enough for the debug panel
    /// to render a row and provide actions. Excluded from build via
    /// <c>#if UNITY_EDITOR</c>.
    /// </summary>
    public readonly struct PopupDebugInfo
    {
        public PopupId Id { get; }
        public Type ControllerType { get; }
        public PopupState State { get; }
        public PopupDisplayMode DisplayMode { get; }
        public int Priority { get; }
        public string SortingLayer { get; }
        public int SortingOrder { get; }
        public bool HasContentBinder { get; }
        public bool HasBackdrop { get; }

        /// <summary>Live handle reference — for the panel's Close action and the
        /// view's Ping target.</summary>
        public IPopupHandle Handle { get; }

        /// <summary>The instantiated view's GameObject. <c>null</c> if state &lt; Loaded.</summary>
        public GameObject ViewGameObject { get; }

        /// <summary>The backdrop's GameObject. <c>null</c> if no backdrop or state &lt; Loaded.</summary>
        public GameObject BackdropGameObject { get; }

        public PopupDebugInfo(
            PopupId id, Type controllerType, PopupState state,
            PopupDisplayMode displayMode, int priority,
            string sortingLayer, int sortingOrder,
            bool hasContentBinder, bool hasBackdrop,
            IPopupHandle handle,
            GameObject viewGameObject, GameObject backdropGameObject)
        {
            Id = id;
            ControllerType = controllerType;
            State = state;
            DisplayMode = displayMode;
            Priority = priority;
            SortingLayer = sortingLayer;
            SortingOrder = sortingOrder;
            HasContentBinder = hasContentBinder;
            HasBackdrop = hasBackdrop;
            Handle = handle;
            ViewGameObject = viewGameObject;
            BackdropGameObject = backdropGameObject;
        }
    }
}
#endif
