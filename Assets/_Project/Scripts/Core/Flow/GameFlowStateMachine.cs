using System;
using System.Collections.Generic;
using UnityEngine;

// Game flow state machine (GDD 7.3): allows only diagram transitions and publishes each change.
public class GameFlowStateMachine
{
    // Allowed next states for each state.
    static readonly Dictionary<GameState, GameState[]> allowed = new Dictionary<GameState, GameState[]>
    {
        { GameState.Boot, new[] { GameState.Tutorial, GameState.Home } },
        { GameState.Tutorial, new[] { GameState.Home } },
        { GameState.Home, new[] { GameState.PreRun, GameState.Tutorial } },
        { GameState.PreRun, new[] { GameState.Run } },
        { GameState.Run, new[] { GameState.Quiz, GameState.Summary } },
        { GameState.Quiz, new[] { GameState.Summary } },
        { GameState.Summary, new[] { GameState.PreRun, GameState.Home } },
    };

    // Current state; starts at Boot.
    public GameState Current { get; private set; } = GameState.Boot;

    // True if the current state may move to the target.
    public bool CanChange(GameState to) =>
        allowed.TryGetValue(Current, out GameState[] next) && Array.IndexOf(next, to) >= 0;

    // Moves to the target and publishes GameStateChanged; warns and refuses illegal moves.
    public bool TryChange(GameState to)
    {
        if (!CanChange(to))
        {
            Debug.LogWarning($"Game flow: {Current} -> {to} is not allowed");
            return false;
        }
        GameState from = Current;
        Current = to;
        EventBus.Publish(new GameStateChanged { From = from, To = to });
        return true;
    }
}
