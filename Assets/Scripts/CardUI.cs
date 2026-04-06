using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CardUI : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("카드 데이터")]
    [SerializeField] private CardData cardData;

    [Header("UI 참조")]
    [SerializeField] private Image cardImage;
    [SerializeField] private TMPro.TextMeshProUGUI cardNameText;
    [SerializeField] private TMPro.TextMeshProUGUI cardPowerText;

    [Header("드래그 설정")]
    [SerializeField] private float playLineRatio = 0.40f;   // 화면 높이의 이 비율 이상 올리면 카드 사용
    [SerializeField] private float hoverRiseAmount = 30f;
    [SerializeField] private float returnSpeed = 15f;

    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Canvas _canvas;

    private Vector2 _originalPosition;
    private Vector2 _hoverPosition;
    private int _originalSiblingIndex;

    private bool _isDragging = false;
    private bool _isReturning = false;
    [System.NonSerialized] public bool IsHovering = false;

    private HandManager _handManager;

    public CardData Data => cardData;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();

        if (_canvasGroup == null)
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();

        _canvas = GetComponentInParent<Canvas>();
    }

    /// <summary>
    /// HandManager가 카드를 손패에 추가할 때 호출.
    /// CardData를 넣어주고 비주얼을 세팅한다.
    /// </summary>
    public void Setup(CardData data, HandManager hand, Canvas canvas)
    {
        cardData = data;
        _handManager = hand;
        _canvas = canvas;

        if (cardImage != null && data.cardImage != null)
            cardImage.sprite = data.cardImage;

        if (cardNameText != null)
            cardNameText.text = data.cardName;

        if (cardPowerText != null)
            cardPowerText.text = data.basePower.ToString();
    }

    /// <summary>
    /// 손패 위치가 정해진 후 호출. 이 위치를 "원래 자리"로 기억.
    /// </summary>
    public void SetHomePosition(Vector2 pos)
    {
        _originalPosition = pos;
        _hoverPosition = pos + Vector2.up * hoverRiseAmount;
        _rectTransform.anchoredPosition = pos;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_isDragging || _isReturning) return;
        IsHovering = true;

        _originalSiblingIndex = transform.GetSiblingIndex();
        transform.SetAsLastSibling();

        _rectTransform.anchoredPosition = _hoverPosition;
        transform.localScale = Vector3.one * 1.15f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_isDragging) return;
        IsHovering = false;

        transform.SetSiblingIndex(_originalSiblingIndex);
        _rectTransform.anchoredPosition = _originalPosition;
        transform.localScale = Vector3.one;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        _isDragging = true;
        _isReturning = false;

        if (_canvas == null)
            _canvas = GetComponentInParent<Canvas>();

        // 드래그 중 다른 카드의 레이캐스트를 막으면 드롭 판정이 안 됨
        _canvasGroup.blocksRaycasts = false;

        transform.SetAsLastSibling();

        Debug.Log($"[CardUI] 드래그 시작: {cardData?.cardName}");
    }

    public void OnDrag(PointerEventData eventData)
    {
        // Canvas Scaler 보정
        float scaleFactor = _canvas != null ? _canvas.scaleFactor : 1f;
        _rectTransform.anchoredPosition += eventData.delta / scaleFactor;

        // eventData.position = 마우스 스크린 좌표 (ScreenSpaceCamera 모드에서 정확)
        float screenPlayLine = Screen.height * playLineRatio;
        float cardScreenY = eventData.position.y;
        float progress = Mathf.Clamp01(cardScreenY / screenPlayLine);

        // 위로 올릴수록 작아지고 투명해짐 — "카드가 사라질 예정" 시각 피드백
        float scale = Mathf.Lerp(1.15f, 0.7f, progress);
        transform.localScale = Vector3.one * scale;

        float alpha = Mathf.Lerp(1f, 0.5f, progress);
        _canvasGroup.alpha = alpha;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        _isDragging = false;
        _canvasGroup.blocksRaycasts = true;

        float screenPlayLine = Screen.height * playLineRatio;
        float cardScreenY = eventData.position.y;

        Debug.Log($"[CardUI] 드래그 끝: screenY={cardScreenY:F0}, playLine={screenPlayLine:F0}, 넘음={cardScreenY >= screenPlayLine}");

        if (cardScreenY >= screenPlayLine)
        {
            Debug.Log($"[CardUI] ★ 카드 사용! {cardData?.cardName}");
            PlayCard();
        }
        else
        {
            ReturnToHand();
        }
    }

    private void PlayCard()
    {
        // 마나 체크 — 드래그 완료 시점에 최종 판정
        var playerGO = GameObject.Find("player_idle_11x2_0");
        if (playerGO != null)
        {
            var playerStatus = playerGO.GetComponent<UnitStatus>();
            if (playerStatus != null && cardData.cost > 0)
            {
                if (!playerStatus.SpendMana(cardData.cost))
                {
                    Debug.Log($"[CardUI] 마나 부족으로 카드 복귀: {cardData.cardName} (코스트 {cardData.cost})");
                    ReturnToHand();
                    return;
                }
            }
        }

        if (_handManager != null)
            _handManager.OnCardPlayed(this);

        var deckMgr = FindFirstObjectByType<DeckManager>();
        if (deckMgr != null)
        {
            deckMgr.OnCardUsed(cardData);
            deckMgr.EnterClashPhase(cardData);
        }
        else
        {
            // DeckManager 없으면 레거시 직접 호출 (안전망)
            var player = FindFirstObjectByType<PlayerBattle>();
            if (player != null)
                player.UseCard(cardData);
        }

        if (CardPool.Instance != null)
            CardPool.Instance.ReleaseCard(gameObject);
        else
            gameObject.SetActive(false);
    }

    private void ReturnToHand()
    {
        _isReturning = true;
        _canvasGroup.alpha = 1f;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        if (_isReturning)
        {
            _rectTransform.anchoredPosition = Vector2.Lerp(
                _rectTransform.anchoredPosition,
                _originalPosition,
                returnSpeed * Time.deltaTime
            );

            if (Vector2.Distance(_rectTransform.anchoredPosition, _originalPosition) < 1f)
            {
                _rectTransform.anchoredPosition = _originalPosition;
                _isReturning = false;
            }
        }
    }
}
