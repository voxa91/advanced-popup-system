namespace Popups
{
    /// <summary>
    /// Monotonic <see cref="PopupId"/> allocator. Per service. IDs start at 1 to keep
    /// <see cref="PopupId.None"/> (= 0) distinct.
    /// </summary>
    internal sealed class PopupIdGenerator
    {
        private int _next = 0;

        public PopupId Next() => new PopupId(++_next);
    }
}
