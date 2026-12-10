using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// MonoBehaviour component that listens to a <see cref="GameEvent"/> and invokes a <see cref="UnityEvent"/> response when the event is raised.
/// </summary>
public class GameEventListener : MonoBehaviour
{
    [Tooltip("Game event to listen to")]
    [SerializeField] private GameEvent gameEvent;
    [Tooltip("Response when GameEvent is fired/raised")]
    [SerializeField] private UnityEvent response;
    
    private void OnEnable() => gameEvent?.RegisterListener(this);
    private void OnDisable() => gameEvent?.UnRegisterListener(this);
    
    /// <summary>
    /// Called by the <see cref="GameEvent"/> when it is raised to trigger the configured UnityEvent response.
    /// </summary>
    public void OnEventRaised() => response?.Invoke();
}
