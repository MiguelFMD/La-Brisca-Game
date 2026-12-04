using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BoardVisualManager : MonoBehaviour
{
    [Header("Card Movement")]
    [SerializeField] [Range(0.1f, 2.0f)] private float cardMovementDuration;
    [SerializeField] private AnimationCurve movementCurve;
    [Header("Card Winner")]
    [SerializeField] private Color winnerCardColor;
    [SerializeField] [Range(0.75f, 2.0f)] private float cardWinnerDuration;
    [SerializeField] [Range(1.25f, 2.0f)] private float newScale;
    [SerializeField] private AnimationCurve scaleCurve;
    [Header("Game references")]
    [SerializeField] private RectTransform canvasRoot;
    [SerializeField] private RectTransform tableRectTransform;
    [SerializeField] private HandView playerHandView;
    [SerializeField] private HandView enemyHandView;
    [SerializeField] private CardPoolSO cardPoolSO;
    [SerializeField] private TMP_Text winnerSign;
    [Header("Raise Events")]
    [SerializeField] private GameEvent onCardAnimationEnded;
    [SerializeField] private GameEvent onCardWinnerAnimationEnded;
    [Header("Listener Events")]
    [SerializeField] private GameEvent onTrickStarted;
    [SerializeField] private GameEvent onTrickEnded;
    [SerializeField] private CardGameEvent onCardToTable;
    [SerializeField] private PlayerGameEvent onTrickResult;

    private List<CardDisplay> tableCards;

    void OnValidate()
    {
        if(onCardToTable == null) Debug.LogError($"[Critical] '{name}' needs 'onCardToTable' in order to work.", this);
        if(onTrickEnded == null) Debug.LogError($"[Critical] '{name}' needs 'onTrickEnded' in order to work.", this);
        if(onTrickStarted == null) Debug.LogError($"[Critical] '{name}' needs 'onTrickStarted' in order to work.", this);
        if(onTrickResult == null) Debug.LogError($"[Critical] '{name}' needs 'onTrickResult' in order to work.", this);
    
    }

    void OnEnable()
    {
        if(onCardToTable != null) onCardToTable.OnRaised += HandleOnCardToTable;
        if(onTrickEnded != null) onTrickEnded.OnRaised += HandleOnTrickEnded;
        if(onTrickStarted != null) onTrickStarted.OnRaised += ClearTableVisuals;
        if(onTrickResult != null) onTrickResult.OnRaised += HandleOnTrickResult;
    }

    void OnDisable()
    {
        if(onCardToTable != null) onCardToTable.OnRaised -= HandleOnCardToTable;
        if(onTrickEnded != null) onTrickEnded.OnRaised -= HandleOnTrickEnded;
        if(onTrickStarted != null) onTrickStarted.OnRaised -= ClearTableVisuals;
        if(onTrickResult != null) onTrickResult.OnRaised -= HandleOnTrickResult;
    }

    void Awake()
    {
        tableCards = new List<CardDisplay>();
    }

    private void HandleOnCardToTable(CardStatus cardStatus)
    {
        CardDisplay cardDisplay;
        if(cardStatus.owner == playerHandView.playerHand.playerOwner.state)
            cardDisplay = playerHandView.ExtractCardDisplay(cardStatus);
        else if(cardStatus.owner == enemyHandView.playerHand.playerOwner.state)
            cardDisplay = enemyHandView.ExtractCardDisplay(cardStatus);
        else
        {
            Debug.LogError("No owner");
            return;
        }
        tableCards.Add(cardDisplay);
        CardToCenter(cardDisplay);
    }

    private void HandleOnTrickEnded()
    {
        ClearTableVisuals();
    }

    private void CardToCenter(CardDisplay cardDisplay)
    {
        RectTransform cardRect = cardDisplay.GetComponent<RectTransform>();
        cardRect.SetParent(canvasRoot, true);
        StartCoroutine(AnimateCard(cardRect));
    }

    private IEnumerator AnimateCard(RectTransform selectedCard)
    {
        Vector2 targetPosition = tableRectTransform.position;
        Vector2 startPosition = selectedCard.position;
        float timeElapsed = 0f;
        while (timeElapsed < cardMovementDuration)
        {
            timeElapsed += Time.deltaTime;
            float percentage = timeElapsed / cardMovementDuration;
            
            // Evaluate the animation curve for smooth acceleration/deceleration
            float curveValue = movementCurve.Evaluate(percentage);
            
            selectedCard.position = Vector2.Lerp(startPosition, targetPosition, curveValue);
            yield return null; // Wait for the next frame
        }
        selectedCard.SetParent(tableRectTransform, false); // Snap to new parent
        selectedCard.anchoredPosition = Vector2.zero;
        onCardAnimationEnded.Raise();
    }

    private void HandleOnTrickResult(Player winner)
    {
        foreach(RectTransform card in tableRectTransform)
        {
            if(card.TryGetComponent(out CardDisplay cardDisplay))
            {
                if(cardDisplay.GetPlayerOwner() == winner.state)
                {
                    StartCoroutine(AnimateCardWinner(card));
                    break;
                }
            }
        }
    }

    private IEnumerator AnimateCardWinner(RectTransform selectedCard)
    {
        //0 perdedor, 1 la señal, 2 ganador
        Vector3 targetScale = new Vector3(newScale, newScale, newScale);
        Vector3 startScale = selectedCard.localScale;
        selectedCard.SetSiblingIndex(2); //winner position in the transform
        winnerSign.transform.SetSiblingIndex(1);
        Color startColor = selectedCard.GetComponent<Image>().color;
        winnerSign.gameObject.SetActive(true);
        selectedCard.GetComponent<Image>().color = winnerCardColor;
        float timeElapsed = 0f;
        while (timeElapsed < cardWinnerDuration)
        {
            timeElapsed += Time.deltaTime;
            float percentage = timeElapsed / cardWinnerDuration;
            
            float curveValue = scaleCurve.Evaluate(percentage);
            
            selectedCard.localScale = Vector3.Lerp(startScale, targetScale, curveValue);
            selectedCard.GetComponent<Image>().color = startColor;
            yield return null;
        }
        selectedCard.localScale = Vector3.one;
        winnerSign.gameObject.SetActive(false);
        onCardWinnerAnimationEnded?.Raise();
    }

    private void ClearTableVisuals()
    {
        foreach(CardDisplay card in tableCards)
        {
            cardPoolSO.ReturnCard(card);
        }
        tableCards.Clear();
    }
}
