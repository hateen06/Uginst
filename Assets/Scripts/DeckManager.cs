using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeckManager : MonoBehaviour
{
    [Header("덱 구성")]
    [SerializeField] private List<CardData> deckList = new List<CardData>();

    [Header("드로우 설정")]
    [SerializeField] private int drawCount = 5;

    [Header("참조")]
    [SerializeField] private HandManager handManager;

    [SerializeField] private UnitStatus playerStatus;
    [SerializeField] private UnitStatus enemyStatus;

    [SerializeField] private ClashManager clashManager;

    [Header("클래시 통합 설정")]
    [SerializeField] private bool useClashSystem = true;
    // false = 레거시 직접 공격 모드 (테스트용)

    // 3개 더미 — List가 셔플/중간접근에 유연
    private List<CardData> _drawPile = new List<CardData>();
    private List<CardData> _hand = new List<CardData>();
    private List<CardData> _discardPile = new List<CardData>();

    private int _currentTurn = 0;
    private bool _isTurnActive = false;

    public int DrawPileCount => _drawPile.Count;
    public int DiscardPileCount => _discardPile.Count;
    public int HandCount => _hand.Count;
    public int CurrentTurn => _currentTurn;
    public bool IsTurnActive => _isTurnActive;

    public event System.Action OnDeckChanged;
    public event System.Action OnTurnStarted;
    public event System.Action OnTurnEnded;
    public event System.Action OnClashPhaseStarted;

    private void Start()
    {
        if (clashManager == null)
            clashManager = FindFirstObjectByType<ClashManager>();

        if (clashManager != null && useClashSystem)
        {
            clashManager.OnClashComplete += OnClashComplete;
            Debug.Log("[DeckManager] ClashManager.OnClashComplete 구독 완료");
        }

        InitializeDeck();
        StartTurn();
    }

    private void OnDestroy()
    {
        if (clashManager != null)
            clashManager.OnClashComplete -= OnClashComplete;
    }

    private void OnClashComplete()
    {
        Debug.Log("[DeckManager] 클래시 완료 → 자동 턴 종료");
        if (useClashSystem && _isTurnActive)
        {
            EndTurn();
        }
    }

    /// <summary>
    /// CardUI에서 카드를 드래그해서 사용할 때 호출.
    /// 클래시 시스템 사용 여부에 따라 분기.
    /// </summary>
    public void EnterClashPhase(CardData card)
    {
        if (card == null) return;

        Debug.Log($"[DeckManager] 클래시 페이즈 진입: {card.cardName}");
        OnClashPhaseStarted?.Invoke();

        if (useClashSystem && clashManager != null)
        {
            clashManager.RequestClash(card);
        }
        else
        {
            // 레거시: 직접 공격 (클래시 없음)
            var player = FindFirstObjectByType<PlayerBattle>();
            if (player != null)
                player.UseCard(card);
        }
    }

    /// <summary>
    /// 전투 시작 시 덱 초기화 — 전체 카드를 DrawPile에 넣고 셔플.
    /// </summary>
    public void InitializeDeck()
    {
        _drawPile.Clear();
        _hand.Clear();
        _discardPile.Clear();

        // 원본 deckList는 건드리지 않고 복사
        foreach (var card in deckList)
        {
            _drawPile.Add(card);
        }

        Shuffle(_drawPile);

        _currentTurn = 0;
        Debug.Log($"[DeckManager] 덱 초기화 완료: {_drawPile.Count}장");
        OnDeckChanged?.Invoke();
    }

    public void StartTurn()
    {
        _currentTurn++;
        _isTurnActive = true;

        Debug.Log($"[DeckManager] === 턴 {_currentTurn} 시작 ===");

        if (playerStatus != null) playerStatus.OnTurnStart();
        if (enemyStatus != null) enemyStatus.OnTurnStart();

        Debug.Log($"[DeckManager] 드로우 전: DrawPile={_drawPile.Count}, Discard={_discardPile.Count}");

        for (int i = 0; i < drawCount; i++)
        {
            DrawOneCard();
        }

        Debug.Log($"[DeckManager] 드로우 후: Hand={_hand.Count}, DrawPile={_drawPile.Count}");

        OnTurnStarted?.Invoke();
        OnDeckChanged?.Invoke();
    }

    public void EndTurn()
    {
        if (!_isTurnActive) return;
        _isTurnActive = false;

        Debug.Log($"[DeckManager] === 턴 {_currentTurn} 종료 ===");

        // 손패에 남은 카드 전부 버림 더미로 (슬레이 규칙)
        int discarded = _hand.Count;
        _discardPile.AddRange(_hand);
        _hand.Clear();

        if (handManager != null)
            handManager.DiscardAllCards();

        Debug.Log($"[DeckManager] {discarded}장 버림. Discard={_discardPile.Count}");

        if (playerStatus != null) playerStatus.OnTurnEnd();
        if (enemyStatus != null) enemyStatus.OnTurnEnd();

        OnTurnEnded?.Invoke();
        OnDeckChanged?.Invoke();

        // 클래시 모드에서 패널 페이드아웃 시간을 감안한 딜레이
        float nextTurnDelay = useClashSystem ? 1.2f : 0.8f;
        StartCoroutine(DelayedStartTurn(nextTurnDelay));
    }

    private IEnumerator DelayedStartTurn(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartTurn();
    }

    private void DrawOneCard()
    {
        if (_drawPile.Count == 0)
        {
            RecycleDiscardPile();
        }

        if (_drawPile.Count == 0)
        {
            Debug.LogWarning("[DeckManager] 뽑을 카드 없음!");
            return;
        }

        // List 마지막 인덱스 제거가 O(1)
        int lastIndex = _drawPile.Count - 1;
        CardData card = _drawPile[lastIndex];
        _drawPile.RemoveAt(lastIndex);

        _hand.Add(card);

        if (handManager != null)
            handManager.AddCard(card);
    }

    /// <summary>
    /// 카드를 사용했을 때 호출. Hand에서 제거 → DiscardPile로.
    /// </summary>
    public void OnCardUsed(CardData card)
    {
        _hand.Remove(card);
        _discardPile.Add(card);

        Debug.Log($"[DeckManager] '{card.cardName}' 사용 → 버림패. Hand={_hand.Count}, Discard={_discardPile.Count}");
        OnDeckChanged?.Invoke();
    }

    private void RecycleDiscardPile()
    {
        if (_discardPile.Count == 0) return;

        Debug.Log($"[DeckManager] 리사이클! Discard({_discardPile.Count}장) → DrawPile로 셔플");

        _drawPile.AddRange(_discardPile);
        _discardPile.Clear();

        Shuffle(_drawPile);
    }

    // Fisher-Yates 셔플 — O(n), 모든 순열 균등 확률
    private void Shuffle(List<CardData> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
