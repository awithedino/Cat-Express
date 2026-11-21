using System;

namespace CatExpress.Game.Feedback
{
    /// <summary>A red flash that starts at a strength and fades linearly. A weaker trigger never cuts a stronger flash short.</summary>
    public sealed class FlashState
    {
        public float Value { get; private set; }

        public void Trigger(float strength) => Value = Math.Max(Value, strength);

        public void Advance(float deltaSeconds, float decayPerSecond) => Value = Math.Max(0f, Value - deltaSeconds * decayPerSecond);

        public void Clear() => Value = 0f;
    }
}
