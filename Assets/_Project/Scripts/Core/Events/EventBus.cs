using System;
using System.Collections.Generic;
using UnityEngine;

// Global publish/subscribe channel; modules talk through event structs, not direct calls.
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

    // Removes a listener; drops the entry once empty.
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

    // Sends an event to all listeners of type T. Listeners added or removed meanwhile take effect from the next
    // publish; a listener that throws stops the ones after it, so listeners must not throw.
    public static void Publish<T>(T evt) where T : struct
    {
        if (handlers.TryGetValue(typeof(T), out Delegate current))
            (current as Action<T>)?.Invoke(evt);
    }

    // Clears listeners left from the last Play session (domain reload off).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => handlers.Clear();
}
