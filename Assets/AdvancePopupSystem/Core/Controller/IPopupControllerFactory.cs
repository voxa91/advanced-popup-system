using System;

namespace Popups
{
    /// <summary>
    /// Constructs <see cref="IPopupController"/> instances by type. Plug a DI container
    /// (Zenject, VContainer, custom) into <see cref="PopupServiceConfig.ControllerFactory"/>
    /// to resolve controller dependencies through the container instead of relying on a
    /// parameterless constructor.
    /// </summary>
    public interface IPopupControllerFactory
    {
        IPopupController Create(Type controllerType);
    }

    /// <summary>
    /// Default factory: <c>Activator.CreateInstance</c>. Requires a parameterless constructor
    /// on the controller. Used when <see cref="PopupServiceConfig.ControllerFactory"/> is null.
    /// </summary>
    public sealed class ActivatorPopupControllerFactory : IPopupControllerFactory
    {
        public static readonly ActivatorPopupControllerFactory Instance = new ActivatorPopupControllerFactory();

        public IPopupController Create(Type controllerType)
            => (IPopupController)Activator.CreateInstance(controllerType);
    }
}
