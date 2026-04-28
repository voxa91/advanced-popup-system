using System;

namespace Popups
{
    /// <summary>
    /// Diagnostic data passed to <see cref="LoadPolicy.OnFailure"/> on final load failure.
    /// </summary>
    public readonly struct PopupLoadFailure
    {
        public PopupId PopupId { get; }
        public Type ControllerType { get; }
        public PopupLoadPhase Phase { get; }
        public Exception Exception { get; }
        public int AttemptsMade { get; }

        public PopupLoadFailure(PopupId popupId, Type controllerType, PopupLoadPhase phase, Exception exception, int attemptsMade)
        {
            PopupId = popupId;
            ControllerType = controllerType;
            Phase = phase;
            Exception = exception;
            AttemptsMade = attemptsMade;
        }
    }
}
