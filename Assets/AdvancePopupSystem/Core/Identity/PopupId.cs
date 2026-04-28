using System;

namespace Popups
{
    /// <summary>
    /// Stable identifier for a popup instance. Allocated by the engine on <c>Show()</c>,
    /// monotonically increasing per service.
    /// </summary>
    public readonly struct PopupId : IEquatable<PopupId>
    {
        public static readonly PopupId None = new PopupId(0);

        public int Value { get; }

        public PopupId(int value)
        {
            Value = value;
        }

        public bool IsValid => Value > 0;

        public bool Equals(PopupId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is PopupId other && Equals(other);
        public override int GetHashCode() => Value;
        public override string ToString() => Value.ToString();

        public static bool operator ==(PopupId a, PopupId b) => a.Value == b.Value;
        public static bool operator !=(PopupId a, PopupId b) => a.Value != b.Value;
    }
}
