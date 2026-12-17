namespace MudRider.Input
{
    /// <summary>
    /// What the bike reads every physics step. Values are already clamped.
    /// </summary>
    public interface IBikeInput
    {
        /// <summary>0..1</summary>
        float Throttle { get; }
        /// <summary>0..1</summary>
        float Brake { get; }
        /// <summary>-1 (lean back) .. 1 (lean forward)</summary>
        float Lean { get; }
        bool Enabled { get; set; }
    }
}
