using UnityEngine;
using UnityEngine.UI;

public class AddCardToDeck : MonoBehaviour
{
    [SerializeField] private CardGameEvent cardGameEvent;
    [SerializeField] private GameEvent onNextLevelStarted;
    private CardData cardData;
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(AddCard);
    }

    public void SetCardData(CardData newCardData)
    {
        cardData = newCardData;
    }

    private void AddCard()
    {
        if (cardData == null) return;
        CardStatus cardStatus = new CardStatus(cardData, null);
        cardGameEvent.Raise(cardStatus);
        onNextLevelStarted.Raise();
    }
}
