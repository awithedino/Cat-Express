namespace SandDrop.Sim
{
    /// <summary>Presentation data for the decorative shooter.</summary>
    public sealed class ShooterData
    {
        public ColorType ColorType { get; set; }
        public int AmmoCount { get; set; }
        public int FreezeCount { get; set; }
        public bool IsHalf { get; set; }
    }
}
