using System;
using System.Linq;

namespace Popups
{
    /// <summary>
    /// Validates incoming requests at <see cref="IPopupService.Show"/> entry. Pure functions —
    /// no service state, safe to call from anywhere.
    /// </summary>
    public static class PopupRequestValidator
    {
        public static PopupRequest ValidateAndUnwrap(IPopupRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (!(request is PopupRequest pr))
                throw new ArgumentException(
                    $"Request must be a {nameof(PopupRequest)} (or subclass).", nameof(request));

            if (pr.ControllerType == null)
                throw new InvalidOperationException(
                    $"{nameof(PopupRequest)}.{nameof(PopupRequest.ControllerType)} is required.");
            if (pr.ControllerType.IsAbstract || pr.ControllerType.IsInterface)
                throw new InvalidOperationException(
                    $"{pr.ControllerType.Name} must be a concrete class.");
            if (!typeof(IPopupController).IsAssignableFrom(pr.ControllerType))
                throw new InvalidOperationException(
                    $"{pr.ControllerType.Name} must implement {nameof(IPopupController)}.");

            ValidatePayload(pr);
            return pr;
        }

        public static void ValidateResultType<TResult>(Type controllerType)
        {
            var ok = controllerType.GetInterfaces().Any(i =>
                i.IsGenericType
                && i.GetGenericTypeDefinition() == typeof(IPopupController<,>)
                && i.GetGenericArguments()[1] == typeof(TResult));
            if (!ok)
                throw new InvalidOperationException(
                    $"{controllerType.Name} does not implement IPopupController<TParam, {typeof(TResult).Name}>. " +
                    $"Use the non-typed Show(...) overload, or change the controller signature.");
        }

        private static void ValidatePayload(PopupRequest pr)
        {
            var typedInterface = pr.ControllerType.GetInterfaces()
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IPopupController<>));
            if (typedInterface == null)
            {
                if (pr.Payload != null)
                    throw new InvalidOperationException(
                        $"{pr.ControllerType.Name} is parameterless ({nameof(IPopupController)}), but payload is not null.");
                return;
            }

            var paramType = typedInterface.GetGenericArguments()[0];
            if (pr.Payload == null)
            {
                if (paramType.IsValueType && Nullable.GetUnderlyingType(paramType) == null)
                    throw new InvalidOperationException(
                        $"{pr.ControllerType.Name} expects a non-nullable {paramType.Name} payload, but Payload is null.");
                return;
            }
            if (!paramType.IsInstanceOfType(pr.Payload))
                throw new InvalidOperationException(
                    $"Payload of type {pr.Payload.GetType().Name} is not assignable to {paramType.Name} " +
                    $"(controller {pr.ControllerType.Name}).");
        }
    }
}
