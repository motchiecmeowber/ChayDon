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

// Raised when the player's scooter starts moving to another lane (-1 left, 0 middle, 1 right).
public struct LaneChanged
{
    public int Lane;
}

// Raised when the scooter hits an obstacle (pothole bumps included); Damage is the Q% lost.
public struct VehicleHit
{
    public ObstacleKind Kind;
    public float Damage;
}

// Raised when the stagger after a hit starts (true) or ends (false).
public struct StaggerChanged
{
    public bool Active;
}

// Raised once when cargo integrity reaches 0%.
public struct CargoBroken
{
}

// Raised once when the order timer reaches 0.
public struct OrderTimeUp
{
}

// Raised after SceneLoader finishes loading a scene.
public struct SceneLoaded
{
    public string Name;
}
