using UnityEngine;
using UnityEngine.UI;

public class BattleUI : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private DeckManager deckManager;

    [Header("텍스트 UI")]
    [SerializeField] private TMPro.TextMeshProUGUI drawPileText;
    [SerializeField] private TMPro.TextMeshProUGUI discardPileText;
    [SerializeField] private TMPro.TextMeshProUGUI turnText;

    [Header("버튼")]
    [SerializeField] private Button endTurnButton;

    private void OnEnable()
    {
        if (deckManager != null)
        {
            deckManager.OnDeckChanged += RefreshUI;
            deckManager.OnTurnStarted += OnTurnStart;
            deckManager.OnTurnEnded += OnTurnEnd;
        }

        if (endTurnButton != null)
            endTurnButton.onClick.AddListener(OnEndTurnClicked);
    }

    private void OnDisable()
    {
        if (deckManager != null)
        {
            deckManager.OnDeckChanged -= RefreshUI;
            deckManager.OnTurnStarted -= OnTurnStart;
            deckManager.OnTurnEnded -= OnTurnEnd;
        }

        if (endTurnButton != null)
            endTurnButton.onClick.RemoveListener(OnEndTurnClicked);
    }

    private void OnEndTurnClicked()
    {
        if (deckManager != null && deckManager.IsTurnActive)
        {
            endTurnButton.interactable = false;
            deckManager.EndTurn();
        }
    }

    private void OnTurnStart()
    {
        if (endTurnButton != null)
            endTurnButton.interactable = true;
        RefreshUI();
    }

    private void OnTurnEnd()
    {
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (deckManager == null) return;

        if (drawPileText != null)
            drawPileText.text = $"{deckManager.DrawPileCount}";

        if (discardPileText != null)
            discardPileText.text = $"{deckManager.DiscardPileCount}";

        if (turnText != null)
            turnText.text = $"턴 {deckManager.CurrentTurn}";
    }
}
