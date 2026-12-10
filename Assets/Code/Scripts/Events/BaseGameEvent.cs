using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Abstract base class for creating ScriptableObject events that pass a parameter of type <typeparamref name="T"/>.
/// This class does nothing on its own; to use it, you must create a concrete subclass specifying the desired type <typeparamref name="T"/> (one event class per data type).
/// </summary>
/// <typeparam name="T">The type of data payload passed when the event is raised.</typeparam>
public abstract class BaseGameEvent<T> : ScriptableObject
{
    //The list of listeners that this event will notify if is raised
    private readonly List<BaseGameEventListener<T>> listeners = new List<BaseGameEventListener<T>>();

    /// <summary>
    /// C# action invoked whenever this event is raised, passing the payload of type <typeparamref name="T"/>. Subscribe in OnEnable and unsubscribe in OnDisable.
    /// </summary>
    public event Action<T> OnRaised;

    /// <summary>
    /// Registers a <see cref="BaseGameEventListener{T}"/> to be notified when this event is raised.
    /// </summary>
    public void RegisterListener(BaseGameEventListener<T> listener)
    {
        listeners.Add(listener);
    }

    /// <summary>
    /// Unregisters a <see cref="BaseGameEventListener{T}"/> so it no longer receives notifications from this event.
    /// </summary>
    public void UnRegisterListener(BaseGameEventListener<T> listener)
    {
        listeners.Remove(listener);
    }

    /// <summary>
    /// Raises the event with the specified <paramref name="value"/>, notifying all registered listeners and invoking <see cref="OnRaised"/>.
    /// </summary>
    /// <param name="value">The data payload passed to all listeners.</param>
    public void Raise(T value)
    {

        for(int i = listeners.Count - 1; i >= 0; i--)
        {
            listeners[i].OnEventRaised(value);
        }
        OnRaised?.Invoke(value);
    }
}

