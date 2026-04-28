using System;

namespace Popups
{
    public interface IRetryDelayStrategy
    {
        TimeSpan GetDelay(int attemptNumber);
    }

    /// <summary>Common factories for <see cref="IRetryDelayStrategy"/>.</summary>
    public static class RetryDelayStrategy
    {
        public static IRetryDelayStrategy Constant(TimeSpan delay) => new ConstantStrategy(delay);
        public static IRetryDelayStrategy Linear(TimeSpan baseDelay) => new LinearStrategy(baseDelay);
        public static IRetryDelayStrategy Exponential(TimeSpan baseDelay, double factor)
            => new ExponentialStrategy(baseDelay, factor);

        private sealed class ConstantStrategy : IRetryDelayStrategy
        {
            private readonly TimeSpan _delay;
            public ConstantStrategy(TimeSpan delay) => _delay = delay;
            public TimeSpan GetDelay(int attemptNumber) => _delay;
        }

        private sealed class LinearStrategy : IRetryDelayStrategy
        {
            private readonly TimeSpan _base;
            public LinearStrategy(TimeSpan baseDelay) => _base = baseDelay;
            public TimeSpan GetDelay(int attemptNumber)
                => TimeSpan.FromMilliseconds(_base.TotalMilliseconds * Math.Max(1, attemptNumber));
        }

        private sealed class ExponentialStrategy : IRetryDelayStrategy
        {
            private readonly TimeSpan _base;
            private readonly double _factor;
            public ExponentialStrategy(TimeSpan baseDelay, double factor)
            {
                _base = baseDelay;
                _factor = factor;
            }
            public TimeSpan GetDelay(int attemptNumber)
                => TimeSpan.FromMilliseconds(_base.TotalMilliseconds * Math.Pow(_factor, Math.Max(0, attemptNumber - 1)));
        }
    }
}
