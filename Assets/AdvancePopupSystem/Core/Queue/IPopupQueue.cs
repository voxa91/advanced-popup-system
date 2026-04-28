using System;

namespace Popups
{
    /// <summary>
    /// Queue strategy contract. Implementations decide ordering (priority, round-robin,
    /// rate-limited, etc.). Eligibility is supplied by the caller as a predicate.
    /// </summary>
    public interface IPopupQueue<T> where T : IPopupRequest
    {
        void Enqueue(T request);

        /// <summary>Pull the highest-priority queued item for which <paramref name="match"/>
        /// returns true. Returns false if no item matches. Used to promote the next runnable popup.</summary>
        bool TryDequeue(Predicate<T> match, out T removed);

        /// <summary>Remove a specific queued item by reference. Returns false if it isn't
        /// queued. Used by the engine to cancel a queued popup before it ever ran.</summary>
        bool Remove(T request);
    }
}
