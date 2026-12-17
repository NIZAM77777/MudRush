namespace MudRider.Terrain
{
    /// <summary>
    /// Every surface the wheels can touch. Gap produces no ground at all, so the bike falls.
    /// </summary>
    public enum SurfaceType
    {
        Dirt = 0,
        Mud = 1,
        Sand = 2,
        Rock = 3,
        Ice = 4,
        Water = 5,
        Wood = 6,
        Snow = 7,
        Grass = 8,
        Gap = 99
    }
}
