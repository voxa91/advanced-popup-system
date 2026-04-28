using System;

namespace Popups
{
    /// <summary>
    /// Optional secondary mechanism for declaring asset sources / content binders per
    /// controller type. Primary is <see cref="IPopupAssetProvider"/> on the controller;
    /// the registry is for prefab references that can't be expressed in code (designer-driven)
    /// and for content binders with DI dependencies.
    /// </summary>
    public interface IPopupRegistry
    {
        void Register<TController>(IPopupAssetSource source) where TController : class, IPopupController;
        void Register<TController>(PopupRegistration registration) where TController : class, IPopupController;
        void Unregister<TController>() where TController : class, IPopupController;
        bool TryGet(Type controllerType, out PopupRegistration registration);
    }
}
