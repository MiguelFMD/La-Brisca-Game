using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject-based event used to broadcast and decouple communication across scenes and GameObjects.
/// </summary>
[CreateAssetMenu(fileName = "NewGameEvent", menuName = "Events/Game Event")]
public class GameEvent : ScriptableObject
{
    //The list of listeners that this event will notify if is raised
    private readonly List<GameEventListener> listeners = new List<GameEventListener>();

    /// <summary>
    /// C# action invoked whenever this event is raised. Subscribe in OnEnable and unsubscribe in OnDisable.
    /// </summary>
    public event Action OnRaised;

    /// <summary>
    /// Registers a <see cref="GameEventListener"/> to be notified when this event is raised.
    /// </summary>
    public void RegisterListener(GameEventListener listener)
    {
        listeners.Add(listener);
    }

    /// <summary>
    /// Unregisters a <see cref="GameEventListener"/> so it no longer receives notifications from this event.
    /// </summary>
    public void UnRegisterListener(GameEventListener listener)
    {
        listeners.Remove(listener);
    }

    /// <summary>
    /// Raises the event, notifying all registered <see cref="GameEventListener"/> components and invoking <see cref="OnRaised"/>.
    /// </summary>
    public void Raise()
    {

        for(int i = listeners.Count - 1; i >= 0; i--)
        {
            listeners[i].OnEventRaised();
        }
        OnRaised?.Invoke();
    }
}

