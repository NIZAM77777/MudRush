namespace MudRider.Core
{
    public enum GameState
    {
        Boot,
        Menu,
        Loading,
        Playing,
        Paused,
        Crashed,
        LevelComplete
    }

    public enum SceneId
    {
        Boot,
        MainMenu,
        WorldSelection,
        LevelSelection,
        Garage,
        Gameplay
    }
}
