// Raised when the game pauses or resumes.
public struct PauseChanged
{
    public bool Paused;
}

// Raised after the game flow moves to a new state.
public struct GameStateChanged
{
    public GameState From;
    public GameState To;
}

// Raised after SceneLoader finishes loading a scene.
public struct SceneLoaded
{
    public string Name;
}
