using System;
using System.Collections.Generic;
using UnityEngine;

// Game flow state machine (GDD 7.3): allows only diagram transitions and publishes each change.
// A change asked for by a GameStateChanged listener waits until every listener has seen the current one.
public class GameFlowStateMachine
{
    // Allowed next states for each state.
    static readonly Dictionary<GameState, GameState[]> allowed = new Dictionary<GameState, GameState[]>
    {
        { GameState.Boot, new[] { GameState.Tutorial, GameState.Home } },
        { GameState.Tutorial, new[] { GameState.Home } },
        { GameState.Home, new[] { GameState.PreRun, GameState.Tutorial } },
        { GameState.PreRun, new[] { GameState.Run, GameState.Home } },  // Home: the order card's close button
        { GameState.Run, new[] { GameState.Quiz, GameState.Summary } },
        { GameState.Quiz, new[] { GameState.Summary } },
        { GameState.Summary, new[] { GameState.PreRun, GameState.Home } },
    };

    readonly Queue<GameState> queued = new Queue<GameState>();
    bool publishing;

    // Current state; starts at Boot.
    public GameState Current { get; private set; } = GameState.Boot;

    // True if the current state may move to the target.
    public bool CanChange(GameState to) =>
        allowed.TryGetValue(Current, out GameState[] next) && Array.IndexOf(next, to) >= 0;

    // Moves to the target and publishes GameStateChanged; warns and refuses illegal moves.
    // Called from a listener, the move is only queued (true means queued, not accepted) and checked after the publish.
    public bool TryChange(GameState to)
    {
        if (publishing)
        {
            queued.Enqueue(to);
            return true;
        }
        if (!Apply(to))
            return false;
        while (queued.Count > 0)
            Apply(queued.Dequeue());
        return true;
    }

    bool Apply(GameState to)
    {
        if (!CanChange(to))
        {
            Debug.LogWarning($"Game flow: {Current} -> {to} is not allowed");
            return false;
        }
        GameState from = Current;
        Current = to;
        publishing = true;
        try
        {
            EventBus.Publish(new GameStateChanged { From = from, To = to });
        }
        catch
        {
            queued.Clear();  // a failed publish must not leave stale moves for a later change
            throw;
        }
        finally
        {
            publishing = false;
        }
        return true;
    }
}
