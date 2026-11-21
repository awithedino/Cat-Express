namespace CatExpress.Game.Feedback
{
    /// <summary>A haptic moment. Each one maps to one Feel player. Append only.</summary>
    public enum HapticMoment
    {
        None = 0,

        /// <summary>A short pattern of light transients in a rail-joint rhythm.</summary>
        ClicketyClack = 1,
        Warning = 2,
        LightClick = 3,
        Soft = 4,
        Medium = 5,
        Success = 6,
        Failure = 7,
    }
}
