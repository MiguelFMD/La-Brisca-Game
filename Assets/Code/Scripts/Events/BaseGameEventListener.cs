using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Abstract base MonoBehaviour that listens to a <see cref="BaseGameEvent{T}"/> and invokes a typed <see cref="UnityEvent{T}"/> response when raised.
/// Must be inherited with a concrete type <typeparamref name="T"/> to be attached to a GameObject.
/// </summary>
/// <typeparam name="T">The type of data payload expected from the event.</typeparam>
public abstract class BaseGameEventListener<T> : MonoBehaviour
{
    [Tooltip("Game event to listen to")]
    [SerializeField] private BaseGameEvent<T> gameEvent;
    [Tooltip("Response when GameEvent is fired/raised")]
    [SerializeField] private UnityEvent<T> response;
    
    private void OnEnable() => gameEvent?.RegisterListener(this);
    private void OnDisable() => gameEvent?.UnRegisterListener(this);

    /// <summary>
    /// Called by the <see cref="BaseGameEvent{T}"/> when it is raised, passing the <paramref name="value"/> to the configured UnityEvent response.
    /// </summary>
    /// <param name="value">The data payload received from the event.</param>
    public void OnEventRaised(T value) => response?.Invoke(value);
}
