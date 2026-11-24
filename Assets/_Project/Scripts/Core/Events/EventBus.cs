using System;
using System.Collections.Generic;
using UnityEngine;

// Global publish/subscribe channel: modules talk through event structs instead of calling each other.
public static class EventBus
{
    // One combined delegate per event type.
    static readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

    // Adds a listener for events of type T.
    public static void Subscribe<T>(Action<T> handler) where T : struct
    {
        handlers.TryGetValue(typeof(T), out Delegate current);
        handlers[typeof(T)] = Delegate.Combine(current, handler);
    }

    // Removes a listener; drops the entry when nobody listens any more.
    public static void Unsubscribe<T>(Action<T> handler) where T : struct
    {
        if (!handlers.TryGetValue(typeof(T), out Delegate current))
            return;
        Delegate rest = Delegate.Remove(current, handler);
        if (rest == null)
            handlers.Remove(typeof(T));
        else
            handlers[typeof(T)] = rest;
    }

    // Sends an event to every current listener of type T.
    public static void Publish<T>(T evt) where T : struct
    {
        if (handlers.TryGetValue(typeof(T), out Delegate current))
            (current as Action<T>)?.Invoke(evt);
    }

    // Clears listeners left over from the previous Play session when domain reload is off.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => handlers.Clear();
}
