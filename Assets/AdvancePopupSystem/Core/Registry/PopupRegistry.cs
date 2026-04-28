using System;
using System.Collections.Generic;

namespace Popups
{
    /// <summary>
    /// Default in-memory <see cref="IPopupRegistry"/>. ScriptableObject variant lives in
    /// <c>Popups.Unity</c> for designer workflows.
    /// </summary>
    public sealed class PopupRegistry : IPopupRegistry
    {
        private readonly Dictionary<Type, PopupRegistration> _map = new Dictionary<Type, PopupRegistration>();

        public void Register<TController>(IPopupAssetSource source)
            where TController : class, IPopupController
            => Register<TController>(new PopupRegistration(source));

        public void Register<TController>(PopupRegistration registration)
            where TController : class, IPopupController
        {
            if (registration == null) throw new ArgumentNullException(nameof(registration));
            _map[typeof(TController)] = registration;
        }

        public void Unregister<TController>() where TController : class, IPopupController
            => _map.Remove(typeof(TController));

        public bool TryGet(Type controllerType, out PopupRegistration registration)
            => _map.TryGetValue(controllerType, out registration);
    }
}
